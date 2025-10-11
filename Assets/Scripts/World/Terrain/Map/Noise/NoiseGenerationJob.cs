#region

using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

#endregion

namespace World.Terrain
{
    /// <summary>
    ///     使用Job System + Burst编译的柏林噪声生成器
    ///     性能提升：Burst编译可获得接近C++的性能，支持SIMD向量化
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast)]
    public struct NoiseGenerationJob : IJobParallelFor
    {
        // 输出
        [WriteOnly] public NativeArray<float> NoiseMap;

        // 输入参数
        [ReadOnly] public int Width;
        [ReadOnly] public int Height;
        [ReadOnly] public float Scale;
        [ReadOnly] public int LevelCount;
        [ReadOnly] public float AmplitudePower;
        [ReadOnly] public float FrequencyPower;
        [ReadOnly] public NativeArray<float2> SeedOffsets;

        public void Execute(int index)
        {
            int w = index % Width;
            int h = index / Width;

            float halfWidth = Width / 2f;
            float halfHeight = Height / 2f;

            float frequency = 1f;
            float amplitude = 1f;
            float noiseValue = 0f;

            for (int i = 0; i < LevelCount; i++)
            {
                float sampleW = (w - halfWidth) / Scale * frequency + SeedOffsets[i].x * frequency;
                float sampleH = (h - halfHeight) / Scale * frequency + SeedOffsets[i].y * frequency;

                // 使用Unity.Mathematics的noise函数，Burst优化
                float currentNoise = noise.cnoise(new float2(sampleW, sampleH));
                noiseValue += currentNoise * amplitude;

                frequency *= FrequencyPower;
                amplitude *= AmplitudePower;
            }

            NoiseMap[index] = noiseValue;
        }
    }

    /// <summary>
    ///     归一化噪声值到0-1范围
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast)]
    public struct NormalizeNoiseJob : IJobParallelFor
    {
        public NativeArray<float> NoiseMap;
        [ReadOnly] public float MinValue;
        [ReadOnly] public float MaxValue;

        public void Execute(int index)
        {
            NoiseMap[index] = math.unlerp(MinValue, MaxValue, NoiseMap[index]);
        }
    }

    /// <summary>
    ///     计算噪声图的最小值和最大值（用于归一化）
    /// </summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct FindMinMaxJob : IJob
    {
        [ReadOnly] public NativeArray<float> NoiseMap;
        public NativeArray<float> MinMax; // [0]=min, [1]=max

        public void Execute()
        {
            float minVal = float.MaxValue;
            float maxVal = float.MinValue;

            for (int i = 0; i < NoiseMap.Length; i++)
            {
                float val = NoiseMap[i];
                minVal = math.min(minVal, val);
                maxVal = math.max(maxVal, val);
            }

            MinMax[0] = minVal;
            MinMax[1] = maxVal;
        }
    }
}
