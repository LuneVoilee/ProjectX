#region

using Setting;
using UnityEngine;

#endregion

namespace World.Terrain
{
    /// <summary>
    ///     Chunk类 - 地形块的视图表示
    ///     职责：管理地形块的GameObject、渲染组件、可见性和边界检测
    ///     不关心数据如何生成，只负责展示和可见性管理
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
        private readonly Bounds m_Bounds;
        private readonly MeshFilter m_MeshFilter;
        private readonly MeshRenderer m_MeshRenderer;

        /// <summary>
        ///     Chunk坐标
        /// </summary>
        public Vector2 Coord { get; }

        /// <summary>
        ///     构造函数 - 只负责创建视图
        /// </summary>
        public Chunk
        (
            Vector2 coord, int size, Transform parent,
            Material material
        )
        {
            Coord = coord;
            m_CenterPos = coord * size;
            m_Bounds = new Bounds(m_CenterPos, Vector2.one * size);
            Vector3 positionV3 = new Vector3(m_CenterPos.x, 0, m_CenterPos.y);

            m_MeshObj = new GameObject($"Chunk|{coord.x},{coord.y}")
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

            SetVisible(false);
        }

        /// <summary>
        ///     设置Chunk的网格和纹理数据（由外部加载器调用）
        /// </summary>
        public void SetMeshData(Mesh mesh, Color[] colorMap)
        {
            PLog.Log("Chunk",
                $"SetMeshData Chunk{Coord}: mesh.vertexCount={mesh.vertexCount}, colorMap.Length={colorMap.Length}, colorMap[0]={colorMap[0]}");

            m_MeshFilter.mesh = mesh;
            MapHelper.DrawTexture(m_MeshRenderer, colorMap);
        }

        /// <summary>
        ///     更新Chunk的可见性（基于距离）
        /// </summary>
        public void UpdateVisibility(float visibleRadius, Vector3 playerPosition)
        {
            float viewerDstFromNearestEdge = Mathf.Sqrt(m_Bounds.SqrDistance(playerPosition));
            bool visible = viewerDstFromNearestEdge <= visibleRadius;
            SetVisible(visible);
        }

        /// <summary>
        ///     设置可见性
        /// </summary>
        public void SetVisible(bool visible)
        {
            m_MeshObj.SetActive(visible);
        }

        /// <summary>
        ///     获取可见性状态
        /// </summary>
        public bool IsVisible()
        {
            return m_MeshObj.activeSelf;
        }

        /// <summary>
        ///     销毁Chunk的GameObject
        /// </summary>
        public void Destroy()
        {
            if (m_MeshObj != null)
            {
                Object.Destroy(m_MeshObj);
            }
        }
    }
}