#region

using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Setting;
using UnityEngine;

#endregion

namespace World.Terrain.Strategy
{
    /// <summary>
    ///     UniTask多线程策略
    ///     优点: 不阻塞主线程，易于使用
    ///     缺点: 线程切换开销，可能存在线程竞争
    /// </summary>
    public class UniTaskStrategy : IChunkGenerationStrategy
    {
        public string StrategyName => "UniTask";
        private readonly bool m_EnableProfiling;

        public UniTaskStrategy(bool enableProfiling = false)
        {
            m_EnableProfiling = enableProfiling;
        }

        public async UniTask<MapData> GenerateMapDataAsync(MapGenerationConfig config)
        {
            Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

            // 在线程池执行
            var mapData = await UniTask.RunOnThreadPool(() =>
            {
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

                return new MapData { ColorMap = colors, NoiseMap = noises };
            });

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MapData生成", sw.ElapsedMilliseconds);
            }

            return mapData;
        }

        public async UniTask<MeshData> GenerateMeshDataAsync(MapData mapData, MeshGenerationConfig config)
        {
            Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

            var meshData = await UniTask.RunOnThreadPool(() =>
                MapHelper.GenerateMesh(mapData.NoiseMap, config.HeightCurve, config.HeightCtrl, config.LODLevel));

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MeshData生成", sw.ElapsedMilliseconds);
            }

            return meshData;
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
            // UniTask策略无需释放资源
        }
    }
}