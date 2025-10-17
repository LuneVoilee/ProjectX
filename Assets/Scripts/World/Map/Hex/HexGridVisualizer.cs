#region

using System.Collections.Generic;
using UnityEngine;

#endregion

namespace World.Map.Hex
{
    /// <summary>
    ///     六边形网格可视化组件
    ///     职责:将HexGrid渲染为可见的网格线和高亮效果
    ///     注意:纯视觉组件,不包含逻辑
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class HexGridVisualizer : MonoBehaviour
    {
        [Header("可视化设置")]
        [Tooltip("网格线宽度(Unity单位)")]
        public float LineWidth = 0.2f;

        [Tooltip("网格线颜色")]
        public Color GridLineColor = new Color(1f, 1f, 1f, 0.3f);

        [Tooltip("高亮颜色")]
        public Color HighlightColor = Color.yellow;

        [Tooltip("网格线高度偏移(避免与地形Z-Fighting)")]
        public float HeightOffset = 0.1f;

        private Mesh gridMesh;
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;

        private List<Vector3> vertices = new List<Vector3>();
        private List<int> triangles = new List<int>();
        private List<Color> colors = new List<Color>();

        private void Awake()
        {
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();

            gridMesh = new Mesh { name = "Hex Grid Mesh" };
            meshFilter.mesh = gridMesh;
        }

        /// <summary>
        ///     生成整个网格的可视化Mesh
        /// </summary>
        public void GenerateGridMesh(IEnumerable<HexCell> cells)
        {
            ClearMesh();

            foreach (var cell in cells)
            {
                DrawHexOutline(cell, GridLineColor);
            }

            ApplyMesh();
        }

        /// <summary>
        ///     绘制单个Hex的轮廓(作为细线带)
        /// </summary>
        private void DrawHexOutline(HexCell cell, Color color)
        {
            Vector3 center = cell.Position + Vector3.up * HeightOffset;

            // 为每条边绘制四边形(构成线条)
            for (int i = 0; i < 6; i++)
            {
                Vector3 corner1 = center + HexConfig.Corners[i];
                Vector3 corner2 = center + HexConfig.Corners[i + 1];

                // 计算垂直于边的方向向量
                Vector3 edge = (corner2 - corner1).normalized;
                Vector3 perpendicular = Vector3.Cross(edge, Vector3.up) * LineWidth * 0.5f;

                // 四边形的四个顶点
                Vector3 v1 = corner1 - perpendicular;
                Vector3 v2 = corner1 + perpendicular;
                Vector3 v3 = corner2 + perpendicular;
                Vector3 v4 = corner2 - perpendicular;

                AddQuad(v1, v2, v3, v4, color);
            }
        }

        /// <summary>
        ///     添加四边形(两个三角形)
        /// </summary>
        private void AddQuad(Vector3 v1, Vector3 v2, Vector3 v3, Vector3 v4, Color color)
        {
            int vertexIndex = vertices.Count;

            vertices.Add(v1);
            vertices.Add(v2);
            vertices.Add(v3);
            vertices.Add(v4);

            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);

            // 第一个三角形
            triangles.Add(vertexIndex);
            triangles.Add(vertexIndex + 2);
            triangles.Add(vertexIndex + 1);

            // 第二个三角形
            triangles.Add(vertexIndex);
            triangles.Add(vertexIndex + 3);
            triangles.Add(vertexIndex + 2);
        }

        /// <summary>
        ///     高亮显示指定的Hex单元格
        /// </summary>
        public void HighlightCell(HexCell cell)
        {
            if (cell == null) return;

            // 暂时使用简单的重绘方案
            // 未来优化:使用独立的高亮Mesh层
            ClearMesh();
            DrawHexFill(cell, HighlightColor);
            ApplyMesh();
        }

        /// <summary>
        ///     绘制填充的Hex(用于高亮)
        /// </summary>
        private void DrawHexFill(HexCell cell, Color color)
        {
            Vector3 center = cell.Position + Vector3.up * HeightOffset;

            // 六个三角形扇形
            for (int i = 0; i < 6; i++)
            {
                Vector3 corner1 = center + HexConfig.Corners[i];
                Vector3 corner2 = center + HexConfig.Corners[i + 1];
                AddTriangle(center, corner1, corner2, color);
            }
        }

        /// <summary>
        ///     添加三角形
        /// </summary>
        private void AddTriangle(Vector3 v1, Vector3 v2, Vector3 v3, Color color)
        {
            int vertexIndex = vertices.Count;

            vertices.Add(v1);
            vertices.Add(v2);
            vertices.Add(v3);

            colors.Add(color);
            colors.Add(color);
            colors.Add(color);

            triangles.Add(vertexIndex);
            triangles.Add(vertexIndex + 1);
            triangles.Add(vertexIndex + 2);
        }

        /// <summary>
        ///     清空Mesh数据
        /// </summary>
        private void ClearMesh()
        {
            vertices.Clear();
            triangles.Clear();
            colors.Clear();
        }

        /// <summary>
        ///     应用Mesh数据
        /// </summary>
        private void ApplyMesh()
        {
            gridMesh.Clear();
            gridMesh.SetVertices(vertices);
            gridMesh.SetTriangles(triangles, 0);
            gridMesh.SetColors(colors);
            gridMesh.RecalculateNormals();
        }
    }
}
