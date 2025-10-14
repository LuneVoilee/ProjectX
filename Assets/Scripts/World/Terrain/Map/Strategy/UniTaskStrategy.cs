#region

using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Setting;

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
            var mapData = await UniTask.RunOnThreadPool(() => MapHelper.GenerateMapData(config));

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
                MapHelper.GenerateMesh(mapData.HeightMap, config.HeightCurve, config.HeightCtrl, config.LODLevel));

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MeshData生成", sw.ElapsedMilliseconds);
            }

            return meshData;
        }

        public void Dispose()
        {
            // UniTask策略无需释放资源
        }
    }
}