#region

using System;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Setting;
using UnityEngine;
using World.Terrain.Strategy;
using Debug = UnityEngine.Debug;

#endregion

namespace World.Terrain
{
    /// <summary>
    ///     Chunk类 - 重构后遵循依赖倒置原则(DIP)
    ///     依赖于抽象接口IChunkGenerationStrategy而非具体实现
    /// </summary>
    public class Chunk
    {
        /*
        Chunk GameObject (coord=0,0)
        ├─ 世界位置: (0, 0, 0)
        ├─ 局部缩放: (1, 1, 1)
        └─ Mesh顶点范围:
        ├─ X: [-120, 120]
        ├─ Y: [0, heightCtrl]（由HeightCurve决定）
        └─ Z: [-120, 120]
        最终世界坐标 = GameObject位置 + 顶点局部坐标 × 局部缩放
        = (0,0,0) + ([-120,120], [0,h], [-120,120]) × (1,1,1)
        = ([-120,120], [0,h], [-120,120])
        */

        private readonly GameObject m_MeshObj;
        private readonly Vector2 m_CenterPos;
        private Bounds m_Bounds;
        private readonly MeshFilter m_MeshFilter;
        private readonly MeshRenderer m_MeshRenderer;
        private readonly IChunkGenerationStrategy m_Strategy; // 依赖抽象接口

        // 性能分析相关
        private readonly Stopwatch m_EndToEndStopwatch;
        private readonly bool m_EnableProfiling;

        public Chunk
        (
            Vector2 coord,
            int size,
            Transform parent,
            Material material,
            IChunkGenerationStrategy strategy,
            MapGenerationConfig mapConfig,
            MeshGenerationConfig meshConfig,
            bool enableProfiling = false
        )
        {
            m_CenterPos = coord * size;
            m_Bounds = new Bounds(m_CenterPos, Vector2.one * size);
            Vector3 positionV3 = new Vector3(m_CenterPos.x, 0, m_CenterPos.y);

            m_MeshObj = new GameObject("Chunk|" + coord.x + "," + coord.y)
            {
                transform =
                {
                    position = positionV3,
                    parent = parent
                }
            };

            m_MeshFilter = m_MeshObj.AddComponent<MeshFilter>();
            m_MeshRenderer = m_MeshObj.AddComponent<MeshRenderer>();
            m_MeshRenderer.material = material;

            m_Strategy = strategy;
            m_EnableProfiling = enableProfiling;

            SetVisible(false);

            // 立即开始异步加载
            LoadChunkAsync(mapConfig, meshConfig).Forget();
        }

        #region 统一加载接口（策略模式）

        /// <summary>
        ///     异步加载Chunk数据
        /// </summary>
        private async UniTaskVoid LoadChunkAsync(MapGenerationConfig mapConfig, MeshGenerationConfig meshConfig)
        {
            // 获取并发槽位（使用using模式自动释放）
            using (await ChunkLoadScheduler.Instance.AcquireLoadSlotAsync())
            {
                try
                {
                    Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

                    // 使用策略生成地图数据
                    var mapData = await m_Strategy.GenerateMapDataAsync(mapConfig);

                    // 在主线程绘制纹理
                    MapHelper.DrawTexture(m_MeshRenderer, mapData.ColorMap);

                    // 使用策略生成网格数据
                    var meshData = await m_Strategy.GenerateMeshDataAsync(mapData, meshConfig);

                    // 在主线程应用网格
                    var mesh = meshData.ToMesh();
                    m_MeshFilter.mesh = mesh;

                    if (m_EnableProfiling && sw != null)
                    {
                        sw.Stop();
                        PLog.LogTiming(m_Strategy.StrategyName, "Chunk端到端", sw.ElapsedMilliseconds);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"加载Chunk失败 [{m_Strategy.StrategyName}]: {e.Message}\n{e.StackTrace}");
                }
            }
        }

        #endregion

        public void ChunkUpdate(float visibleRadius, Vector3 playerPosition)
        {
            float viewerDstFromNearestEdge = Mathf.Sqrt(m_Bounds.SqrDistance(playerPosition));

            bool visible = viewerDstFromNearestEdge <= visibleRadius;

            SetVisible(visible);
        }

        public void SetVisible(bool visible)
        {
            m_MeshObj.SetActive(visible);
        }

        public bool IsVisible()
        {
            return m_MeshObj.activeSelf;
        }
    }
}