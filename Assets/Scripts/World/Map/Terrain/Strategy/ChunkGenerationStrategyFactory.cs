#region

using System;
using World.Map;

#endregion

namespace TerrainData
{
    /// <summary>
    ///     Chunk生成策略工厂 (开闭原则 - OCP)
    ///     新增策略时只需添加枚举和创建逻辑，无需修改现有代码
    /// </summary>
    public static class ChunkGenerationStrategyFactory
    {
        public enum StrategyType
        {
            MainThread,
            UniTask,
            JobSystem
        }

        /// <summary>
        ///     创建策略实例
        /// </summary>
        public static IChunkGenerationStrategy Create(StrategyType type, bool enableProfiling = false)
        {
            return type switch
            {
                StrategyType.MainThread => new MainThreadStrategy(enableProfiling),
                StrategyType.UniTask => new UniTaskStrategy(enableProfiling),
                StrategyType.JobSystem => new JobSystemStrategy(enableProfiling),
                _ => throw new ArgumentException($"Unknown strategy type: {type}")
            };
        }
    }
}
