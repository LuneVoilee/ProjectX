#region

using Setting;
using UnityEngine;

#endregion

namespace World.Map.Hex
{
    /// <summary>
    ///     Hex数据管理器 - 从Chunk数据初始化Hex
    ///     职责:
    ///     1. 接收Chunk的临时NoiseMap数据，提取到HexCell
    ///     2. 不缓存NoiseMap（用完即释放，节省内存）
    ///     3. 生成派生数据（灵气、元素等）
    ///     设计理念：
    ///     - NoiseMap是临时数据，只在初始化时使用一次
    ///     - HexCell存储持久数据，可序列化保存
    ///     - 如需重新生成，可调用MapGenerator重新计算NoiseMap
    /// </summary>
    public class HexDataManager : MonoBehaviour
    {
        #region 单例

        public static HexDataManager Instance { get; private set; }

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

        /// <summary>
        ///     Chunk尺寸常量
        /// </summary>
        private const int ChunkSize = 241; // MapGenerator.MapChunkSize

        [Header("资源生成配置")] [Tooltip("灵气值计算基数")]
        public float SpiritualEnergyBase = 50f;

        [Tooltip("高度对灵气的影响系数")] public float HeightToEnergyMultiplier = 100f;

        [Tooltip("初始人口范围")] public Vector2Int PopulationRange = new Vector2Int(100, 1000);

        #endregion

        #region 统计数据

        private int totalInitializedHexes;

        #endregion

        #region 数据初始化

        /// <summary>
        ///     从Chunk的NoiseMap初始化对应的Hex数据（降采样）
        ///     注意：heightMap是临时数据，此方法执行完后会被GC回收
        /// </summary>
        /// <param name="chunkCoord">Chunk坐标</param>
        /// <param name="heightMap">高度图数据[241,241]</param>
        public void InitializeHexFromChunk(Vector2 chunkCoord, float[,] heightMap)
        {
            if (HexGridManager.Instance == null)
            {
                Debug.LogWarning("[HexDataManager] HexGridManager未初始化，跳过数据同步");
                return;
            }

            int sampleStep = HexGridManager.Instance.SampleStep;

            // 计算该Chunk对应的顶点范围（全局坐标）
            int baseVertexX = (int)chunkCoord.x * ChunkSize;
            int baseVertexZ = (int)chunkCoord.y * ChunkSize;

            int initializedCount = 0;

            // 降采样遍历: 每隔sampleStep个顶点提取1个Hex的数据
            for (int localZ = 0; localZ < ChunkSize; localZ += sampleStep)
            {
                for (int localX = 0; localX < ChunkSize; localX += sampleStep)
                {
                    // 计算全局顶点坐标
                    int globalVertexX = baseVertexX + localX;
                    int globalVertexZ = baseVertexZ + localZ;

                    // 获取对应的HexCell
                    HexCell cell = HexGridManager.Instance.GetCell(globalVertexX, globalVertexZ);
                    if (cell != null)
                    {
                        // 采样区域的平均高度（提高精度）
                        float avgHeight = SampleAverageHeight(heightMap, localX, localZ, sampleStep);
                        cell.TerrainHeight = avgHeight;

                        // 生成派生数据
                        GenerateDerivedData(cell, avgHeight, globalVertexX, globalVertexZ);

                        initializedCount++;
                    }
                }
            }

            totalInitializedHexes += initializedCount;

            PLog.Log("HexData",
                $"初始化Chunk{chunkCoord}的{initializedCount}个Hex (总计:{totalInitializedHexes})");

            // heightMap在这里离开作用域，等待GC回收
        }

        /// <summary>
        ///     采样区域的平均高度（提高Hex数据精度）
        /// </summary>
        private float SampleAverageHeight(float[,] heightMap, int startX, int startZ, int step)
        {
            float sum = 0f;
            int count = 0;

            // 采样step×step区域的平均值
            for (int z = 0; z < step && startZ + z < ChunkSize; z++)
            {
                for (int x = 0; x < step && startX + x < ChunkSize; x++)
                {
                    sum += heightMap[startX + x, startZ + z];
                    count++;
                }
            }

            return count > 0 ? sum / count : 0f;
        }

        /// <summary>
        ///     根据高度和位置生成派生数据
        /// </summary>
        private void GenerateDerivedData
        (
            HexCell cell, float height, int x,
            int z
        )
        {
            // 1. 判断是否可通行（基于高度）
            const float waterLevel = 0.3f;
            cell.IsWalkable = height > waterLevel;

            // 2. 生成灵气值（高地灵气更高 + 随机扰动）
            float heightBonus = Mathf.Clamp01(height) * HeightToEnergyMultiplier;
            float randomFactor = Random.Range(0.8f, 1.2f);
            cell.SpiritualEnergy = (SpiritualEnergyBase + heightBonus) * randomFactor;

            // 3. 随机生成六行元素（示例：0-5代表不同元素）
            for (int i = 0; i < 6; i++)
            {
                cell.Elements[i] = Random.Range(0, 6);
            }

            // 4. 生成初始人口（可通行的陆地才有人口）
            if (cell.IsWalkable)
            {
                cell.Population = Random.Range(PopulationRange.x, PopulationRange.y);
            }
            else
            {
                cell.Population = 0; // 水域无人口
            }

            // 5. 计算灵石产出（基于灵气值）
            cell.SpiritStoneYield = cell.SpiritualEnergy * 0.1f;
        }

        #endregion

        #region 数据查询

        /// <summary>
        ///     根据世界坐标查询高度（从HexCell读取）
        /// </summary>
        public float GetHeightAtPosition(Vector3 worldPosition)
        {
            HexCell cell = HexGridManager.Instance?.GetCellFromPosition(worldPosition);
            return cell?.TerrainHeight ?? 0f;
        }

        /// <summary>
        ///     获取已初始化的Hex总数
        /// </summary>
        public int GetInitializedHexCount()
        {
            return totalInitializedHexes;
        }

        #endregion

        #region 生命周期

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            totalInitializedHexes = 0;
        }

        #endregion
    }
}