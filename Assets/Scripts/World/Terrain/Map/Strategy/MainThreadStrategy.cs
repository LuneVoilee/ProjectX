#region

using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Setting;
using UnityEngine;

#endregion

namespace World.Terrain.Strategy
{
    /// <summary>
    ///     主线程生成策略
    ///     优点: 简单直接，无线程开销
    ///     缺点: 阻塞主线程
    /// </summary>
    public class MainThreadStrategy : IChunkGenerationStrategy
    {
        public string StrategyName => "MainThread";
        private readonly bool m_EnableProfiling;

        public MainThreadStrategy(bool enableProfiling = false)
        {
            m_EnableProfiling = enableProfiling;
        }

        public UniTask<MapData> GenerateMapDataAsync(MapGenerationConfig config)
        {
            Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

            var noises = PerlinNoise.GetNoiseMap(
                config.Width, config.Height, config.Scale, config.Seed,
                config.LevelCount, config.AmplitudePower, config.FrequencyPower, config.Offset);

            var colors = new Color[config.Width * config.Height];
            for (var h = 0; h < config.Height; h++)
            {
                for (var w = 0; w < config.Width; w++)
                {
                    var terrainHeight = noises[w, h];
                    colors[w + config.Width * h] = SelectColor(terrainHeight, config.TerrainDatas);
                }
            }

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MapData生成", sw.ElapsedMilliseconds);
            }

            return UniTask.FromResult(new MapData { ColorMap = colors, NoiseMap = noises });
        }

        public UniTask<MeshData> GenerateMeshDataAsync(MapData mapData, MeshGenerationConfig config)
        {
            Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

            var meshData = MapHelper.GenerateMesh(
                mapData.NoiseMap, config.HeightCurve, config.HeightCtrl, config.LODLevel);

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MeshData生成", sw.ElapsedMilliseconds);
            }

            return UniTask.FromResult(meshData);
        }

        private Color SelectColor(float terrainHeight, TerrainData[] terrainDatas)
        {
            foreach (var terrain in terrainDatas)
            {
                if (terrainHeight <= terrain.MaxHeight)
                {
                    return terrain.Color;
                }
            }

            return Color.black;
        }

        public void Dispose()
        {
            // 主线程策略无需释放资源
        }
    }
}