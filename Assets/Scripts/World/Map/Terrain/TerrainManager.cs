#region

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Setting;
using UnityEngine;
using Debug = UnityEngine.Debug;

#endregion

namespace World.Map
{
    /// <summary>
    ///     地形管理器 - 负责管理视距范围内的地形块
    ///     职责：
    ///     1. 管理Chunk的生命周期（创建、加载、可见性、销毁）
    ///     2. 编排Chunk的异步加载流程
    ///     3. 维护视距范围内的Chunk集合
    /// </summary>
    public class TerrainManager : MonoBehaviour
    {
        public const float VisibleRadius = 450;
        public Transform Player;
        public Material MapMaterial;
        public static Vector2 PlayerPosition;

        private int m_ChunkSize;
        private int m_NumOfVisibleChunk;
        private readonly Dictionary<Vector2, Chunk> m_TerrainChunkDict = new();
        private readonly List<Chunk> m_VisibleChunksLastFrame = new();

        // 策略模式相关
        private IChunkGenerationStrategy m_CurrentStrategy;
        private MapGenerationConfig m_MapConfig;
        private MeshGenerationConfig m_MeshConfig;
        private bool m_EnableProfiling;

        void Start()
        {
            // 相邻顶点之间的距离是1，MapGenerator.MapChunkSize代表每条边上顶点的个数，
            // 所以一个Chunk的边长是MapGenerator.MapChunkSize - 1
            m_ChunkSize = MapGenerator.MapChunkSize - 1;
            m_NumOfVisibleChunk = Mathf.RoundToInt(VisibleRadius / m_ChunkSize);

            // 初始化策略和配置
            m_CurrentStrategy = MapGenerator.Instance.CreateStrategy();
            m_MapConfig = MapGenerator.Instance.GetMapGenerationConfig();
            m_MeshConfig = MapGenerator.Instance.GetMeshGenerationConfig();
            m_EnableProfiling = PerformanceHub.Instance.EnablePerformanceLog;

            CreateChunks();
        }

        private void CreateChunks()
        {
            var centerChunkCoord = PlayerPosition / m_ChunkSize;
            var halfWidth = (MapGenerator.Instance.MapWidth + 1) / 2;
            var halfHeight = (MapGenerator.Instance.MapHeight + 1) / 2;
            for (var h = -halfHeight; h <= MapGenerator.Instance.MapWidth - halfHeight; h++)
            {
                for (var w = -halfWidth; w <= MapGenerator.Instance.MapHeight - halfWidth; w++)
                {
                    var chunkCoord = centerChunkCoord - new Vector2(w, h);
                    CreateAndLoadChunk(chunkCoord);
                }
            }
        }

        void OnDestroy()
        {
            // 释放策略资源
            m_CurrentStrategy?.Dispose();

            // 清理所有Chunk
            foreach (var chunk in m_TerrainChunkDict.Values)
            {
                chunk.Destroy();
            }

            m_TerrainChunkDict.Clear();
        }

        void Update()
        {
            PlayerPosition = new Vector2(Player.position.x, Player.position.z);
            UpdateVisibleChunks();
        }

        /// <summary>
        ///     更新可见的Chunk集合
        /// </summary>
        void UpdateVisibleChunks()
        {
            if (false)
            {
                // 隐藏上一帧可见的Chunk
                for (int i = 0; i < m_VisibleChunksLastFrame.Count; i++)
                {
                    m_VisibleChunksLastFrame[i].SetVisible(false);
                }

                m_VisibleChunksLastFrame.Clear();

                // 计算玩家当前所在的Chunk坐标
                int curChunkCoordX = Mathf.RoundToInt(PlayerPosition.x / m_ChunkSize);
                int curChunkCoordY = Mathf.RoundToInt(PlayerPosition.y / m_ChunkSize);

                // 遍历视距范围内的所有Chunk坐标
                for (int yOffset = -m_NumOfVisibleChunk; yOffset <= m_NumOfVisibleChunk; yOffset++)
                {
                    for (int xOffset = -m_NumOfVisibleChunk; xOffset <= m_NumOfVisibleChunk; xOffset++)
                    {
                        Vector2 chunkCoord = new Vector2(curChunkCoordX + xOffset, curChunkCoordY + yOffset);

                        if (m_TerrainChunkDict.TryGetValue(chunkCoord, out var chunk))
                        {
                            // 已存在的Chunk，更新可见性
                            chunk.UpdateVisibility(VisibleRadius, PlayerPosition);
                            if (chunk.IsVisible())
                            {
                                m_VisibleChunksLastFrame.Add(chunk);
                            }
                        }
                        else
                        {
                            // 新Chunk，创建并加载
                            CreateAndLoadChunk(chunkCoord);
                        }
                    }
                }
            }
        }

        /// <summary>
        ///     创建并异步加载Chunk
        /// </summary>
        private void CreateAndLoadChunk(Vector2 chunkCoord)
        {
            // 创建Chunk（只负责视图）
            var chunk = new Chunk(chunkCoord, m_ChunkSize, transform, MapMaterial);
            m_TerrainChunkDict.Add(chunkCoord, chunk);

            // 异步加载Chunk数据
            LoadChunkAsync(chunk, chunkCoord).Forget();
        }

        /// <summary>
        ///     加载Chunk数据
        /// </summary>
        private async UniTaskVoid LoadChunkAsync(Chunk chunk, Vector2 chunkCoord)
        {
            // 获取并发槽位（使用using模式自动释放）
            using (await ChunkLoadScheduler.Instance.AcquireTokenAsync())
            {
                try
                {
                    Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

                    // 为每个Chunk创建独立的配置副本，避免并发加载时共享m_MapConfig导致Offset错乱
                    var chunkMapConfig = m_MapConfig.DeepClone();
                    chunkMapConfig.Offset += chunkCoord * m_ChunkSize;

                    // 使用策略生成地图数据
                    var mapData = await m_CurrentStrategy.GenerateMapDataAsync(chunkMapConfig);

                    // 使用策略生成网格数据
                    var meshData = await m_CurrentStrategy.GenerateMeshDataAsync(mapData, m_MeshConfig);

                    // 在主线程应用网格和纹理
                    var mesh = meshData.ToMesh();
                    chunk.SetMeshData(mesh);

                    // 立即同步数据到Hex系统（临时数据，用完即释放）
                    if (Hex.HexDataManager.Instance != null)
                    {
                        Hex.HexDataManager.Instance.InitializeHexFromChunk(chunkCoord, mapData.HeightMap);
                    }
                    // mapData.HeightMap在这里离开作用域，等待GC回收

                    if (m_EnableProfiling && sw != null)
                    {
                        sw.Stop();
                        PLog.LogTiming(m_CurrentStrategy.StrategyName, $"Chunk{chunkCoord}加载", sw.ElapsedMilliseconds);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError(
                        $"加载Chunk失败 [{chunkCoord}] [{m_CurrentStrategy.StrategyName}]: {e.Message}\n{e.StackTrace}");
                }
            }
        }
    }
}