#region

using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

#endregion

namespace World.Map.Hex
{
    /// <summary>
    ///     六边形网格全局管理器
    ///     职责:
    ///     1. 管理所有HexCell的生命周期
    ///     2. 提供坐标/位置查询功能
    ///     3. 提供全局Hex映射
    ///     注意:与TerrainManager平级,只负责逻辑数据,不负责渲染
    /// </summary>
    public class HexGridManager : MonoBehaviour
    {
        #region 单例

        public static HexGridManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        #endregion

        #region 配置参数

        [Header("Hex密度配置")]
        [Tooltip("降采样倍数: N个顶点对应1个Hex\n推荐值: 4 (减少到1/16)")]
        [Range(1, 10)]
        public int SampleStep = 4;

        private int ChunkWidth;

        private int ChunkHeight;

        [Tooltip("是否启用调试可视化(Gizmos)")]
        public bool EnableDebugVisualization;

        #endregion

        #region 数据存储

        /// <summary>
        ///     所有HexCell的字典映射(坐标->Cell)
        ///     使用字典以支持稀疏网格和快速查询
        /// </summary>
        private readonly Dictionary<HexCoordinates, HexCell> cellDictionary = new Dictionary<HexCoordinates, HexCell>();

        /// <summary>
        ///     获取Hex总数
        /// </summary>
        public int CellCount => cellDictionary.Count;

        /// <summary>
        ///     可视化组件(可选,会自动查找)
        /// </summary>
        private HexGridVisualizer visualizer;

        #endregion

        #region 生命周期

        private void Start()
        {
            // 查找可视化组件
            visualizer = GetComponentInChildren<HexGridVisualizer>();

            // 从MapGenerator读取Chunk数量
            if (MapGenerator.Instance != null)
            {
                ChunkWidth = MapGenerator.Instance.MapWidth;
                ChunkHeight = MapGenerator.Instance.MapHeight;
            }
            else
            {
                Debug.LogWarning("[HexGridManager] 未找到MapGenerator实例，使用默认网格尺寸");
            }

                GenerateGrid();

                // 自动生成可视化网格
                if (visualizer != null)
                {
                    visualizer.GenerateGridMesh(cellDictionary.Values);
                }
            
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        #endregion

        #region 网格生成

        /// <summary>
        ///     生成与地形Chunk对应的Hex网格（降采样）
        ///     每SampleStep个顶点对应1个Hex
        /// </summary>
        public void GenerateGrid()
        {
            ClearGrid();

            // 计算降采样后的Hex数量
            int hexPerChunkSide = MapGenerator.MapChunkSize / SampleStep; // 例如: 241÷4=60
            int totalWidth = ChunkWidth * hexPerChunkSide;
            int totalHeight = ChunkHeight * hexPerChunkSide;

            Debug.Log($"[HexGridManager] 开始生成Hex网格: {ChunkWidth}×{ChunkHeight} Chunks, " +
                      $"降采样倍数={SampleStep}, 每Chunk={hexPerChunkSide}×{hexPerChunkSide}, " +
                      $"总计={totalWidth}×{totalHeight} Hexes");

            // 降采样遍历: 每隔SampleStep个顶点创建1个Hex
            for (int z = 0; z < totalHeight; z++)
            {
                for (int x = 0; x < totalWidth; x++)
                {
                    // 实际对应的顶点坐标（乘以SampleStep）
                    int vertexX = x * SampleStep;
                    int vertexZ = z * SampleStep;
                    CreateCell(vertexX, vertexZ);
                }
            }

            // 建立邻居关系
            EstablishNeighborLinks();

            Debug.Log($"[HexGridManager] 生成网格完成: {CellCount} 个Hex单元格 " +
                      $"(降采样节省: {(1 - 1.0f / (SampleStep * SampleStep)) * 100:F1}%)");
        }

        /// <summary>
        ///     创建单个HexCell
        /// </summary>
        private void CreateCell(int offsetX, int offsetZ)
        {
            HexCoordinates coordinates = HexCoordinates.FromOffsetCoordinates(offsetX, offsetZ);

            if (cellDictionary.ContainsKey(coordinates))
            {
                Debug.LogWarning($"[HexGridManager] 坐标 {coordinates} 已存在,跳过创建");
                return;
            }

            HexCell cell = new HexCell(coordinates);
            cellDictionary.Add(coordinates, cell);
        }

        /// <summary>
        ///     建立所有Cell之间的邻居关系
        /// </summary>
        private void EstablishNeighborLinks()
        {
            foreach (var cell in cellDictionary.Values)
            {
                for (int dir = 0; dir < 6; dir++)
                {
                    HexCoordinates neighborCoord = cell.Coordinates.GetNeighbor(dir);
                    if (cellDictionary.TryGetValue(neighborCoord, out HexCell neighbor))
                    {
                        cell.SetNeighbor(dir, neighbor);
                    }
                }
            }
        }

        /// <summary>
        ///     清空所有Hex
        /// </summary>
        public void ClearGrid()
        {
            cellDictionary.Clear();
        }

        #endregion

        #region 查询功能

        /// <summary>
        ///     根据坐标获取HexCell
        /// </summary>
        public HexCell GetCell(HexCoordinates coordinates)
        {
            cellDictionary.TryGetValue(coordinates, out HexCell cell);
            return cell;
        }

        /// <summary>
        ///     根据偏移坐标获取HexCell
        /// </summary>
        public HexCell GetCell(int offsetX, int offsetZ)
        {
            return GetCell(HexCoordinates.FromOffsetCoordinates(offsetX, offsetZ));
        }

        /// <summary>
        ///     根据世界坐标获取HexCell
        ///     这是最常用的查询方法(用于射线检测等)
        /// </summary>
        public HexCell GetCellFromPosition(Vector3 worldPosition)
        {
            HexCoordinates coordinates = HexCoordinates.FromPosition(worldPosition);
            return GetCell(coordinates);
        }

        /// <summary>
        ///     检查坐标是否在网格范围内
        /// </summary>
        public bool IsValidCoordinate(HexCoordinates coordinates)
        {
            return cellDictionary.ContainsKey(coordinates);
        }

        /// <summary>
        ///     获取所有HexCell(用于遍历)
        /// </summary>
        public IEnumerable<HexCell> GetAllCells()
        {
            return cellDictionary.Values;
        }

        #endregion

        #region 调试可视化

        private void OnDrawGizmos()
        {
            if (!EnableDebugVisualization || cellDictionary == null || cellDictionary.Count == 0)
            {
                return;
            }

            // 绘制每个Hex的轮廓
            foreach (var cell in cellDictionary.Values)
            {
                DrawHexOutline(cell);
            }
        }

        /// <summary>
        ///     绘制单个Hex的轮廓
        /// </summary>
        private void DrawHexOutline(HexCell cell)
        {
            Vector3 center = cell.Position;

            // 根据省份ID设置颜色
            Gizmos.color = cell.ProvinceID >= 0
                ? GetProvinceColor(cell.ProvinceID)
                : Color.gray;

            // 绘制六条边
            for (int i = 0; i < 6; i++)
            {
                Vector3 corner1 = center + HexConfig.Corners[i];
                Vector3 corner2 = center + HexConfig.Corners[i + 1];
                Gizmos.DrawLine(corner1, corner2);
            }
        }

        /// <summary>
        ///     根据省份ID生成调试颜色
        /// </summary>
        private Color GetProvinceColor(int provinceID)
        {
            // 使用哈希生成稳定的伪随机颜色
            Random.InitState(provinceID);
            Color color = new Color(Random.value, Random.value, Random.value, 0.5f);
            Random.InitState((int)DateTime.Now.Ticks); // 恢复随机状态
            return color;
        }

        #endregion
    }
}