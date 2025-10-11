#region

using System;
using Cysharp.Threading.Tasks;

#endregion

namespace World.Terrain.Strategy
{
    /// <summary>
    ///     Chunk生成策略接口 (接口隔离原则 - ISP)
    ///     定义了生成地图数据和网格数据的契约
    /// </summary>
    public interface IChunkGenerationStrategy : IDisposable
    {
        /// <summary>
        ///     异步生成地图数据
        /// </summary>
        UniTask<MapData> GenerateMapDataAsync(MapGenerationConfig config);

        /// <summary>
        ///     异步生成网格数据
        /// </summary>
        UniTask<MeshData> GenerateMeshDataAsync(MapData mapData, MeshGenerationConfig config);

        /// <summary>
        ///     策略名称（用于调试和性能分析）
        /// </summary>
        string StrategyName { get; }
    }

    /// <summary>
    ///     地图生成配置 (单一职责原则 - SRP)
    /// </summary>
    public struct MapGenerationConfig
    {
        public int Width;
        public int Height;
        public float Scale;
        public int Seed;
        public int LevelCount;
        public float AmplitudePower;
        public float FrequencyPower;
        public UnityEngine.Vector2 Offset;
        public TerrainData[] TerrainDatas;
    }

    /// <summary>
    ///     网格生成配置 (单一职责原则 - SRP)
    /// </summary>
    public struct MeshGenerationConfig
    {
        public UnityEngine.AnimationCurve HeightCurve;
        public float HeightCtrl;
        public int LODLevel;
    }
}
