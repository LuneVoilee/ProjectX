#region

using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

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
        public float SmoothCtrl;
        public Vector2 Offset;
        public TerrainData[] TerrainDatas;

        public MapGenerationConfig(MapGenerationConfig mapConfig)
        {
            // 值类型直接拷贝
            Width = mapConfig.Width;
            Height = mapConfig.Height;
            Scale = mapConfig.Scale;
            Seed = mapConfig.Seed;
            LevelCount = mapConfig.LevelCount;
            AmplitudePower = mapConfig.AmplitudePower;
            FrequencyPower = mapConfig.FrequencyPower;
            SmoothCtrl = mapConfig.SmoothCtrl;
            Offset = mapConfig.Offset;

            // 数组深拷贝
            if (mapConfig.TerrainDatas != null)
            {
                TerrainDatas = new TerrainData[mapConfig.TerrainDatas.Length];
                for (int i = 0; i < mapConfig.TerrainDatas.Length; i++)
                {
                    TerrainDatas[i] = mapConfig.TerrainDatas[i];
                }
            }
            else
            {
                TerrainDatas = null;
            }
        }

        public MapGenerationConfig DeepClone()
        {
            return new MapGenerationConfig(this);
        }
    }

    /// <summary>
    ///     网格生成配置
    /// </summary>
    public struct MeshGenerationConfig
    {
        public AnimationCurve HeightCurve;
        public float HeightCtrl;
        public int LODLevel;

        public MeshGenerationConfig(MeshGenerationConfig other)
        {
            HeightCtrl = other.HeightCtrl;
            LODLevel = other.LODLevel;

            if (other.HeightCurve != null)
            {
                HeightCurve = new AnimationCurve(other.HeightCurve.keys)
                {
                    preWrapMode = other.HeightCurve.preWrapMode,
                    postWrapMode = other.HeightCurve.postWrapMode
                };
            }
            else
            {
                HeightCurve = null;
            }
        }

        // 线程安全的深拷贝方法
        public MeshGenerationConfig DeepClone()
        {
            return new MeshGenerationConfig(this);
        }
    }
}