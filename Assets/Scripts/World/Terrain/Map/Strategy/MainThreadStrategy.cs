#region

using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Setting;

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

            var mapData = MapHelper.GenerateMapData(config);

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MapData生成", sw.ElapsedMilliseconds);
            }

            return UniTask.FromResult(mapData);
        }

        public UniTask<MeshData> GenerateMeshDataAsync(MapData mapData, MeshGenerationConfig config)
        {
            Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

            var meshData = MapHelper.GenerateMesh(
                mapData.HeightMap, config.HeightCurve, config.HeightCtrl, config.LODLevel);

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MeshData生成", sw.ElapsedMilliseconds);
            }

            return UniTask.FromResult(meshData);
        }


        public void Dispose()
        {
            // 主线程策略无需释放资源
        }
    }
}