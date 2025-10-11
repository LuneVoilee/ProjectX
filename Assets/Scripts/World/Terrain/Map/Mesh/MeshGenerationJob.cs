#region

using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

#endregion

namespace World.Terrain
{
    /// <summary>
    ///     使用Job System生成顶点数据
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast)]
    public struct MeshVertexJob : IJobParallelFor
    {
        // 输出
        [WriteOnly] public NativeArray<float3> Vertices;
        [WriteOnly] public NativeArray<float2> UVs;

        // 输入
        [ReadOnly] public NativeArray<float> NoiseMap;
        [ReadOnly] public NativeArray<float> HeightCurveSamples; // 预采样的高度曲线
        [ReadOnly] public int Width;
        [ReadOnly] public int Height;
        [ReadOnly] public float HeightCtrl;
        [ReadOnly] public int LodLevel;
        [ReadOnly] public int LoopJumper;
        [ReadOnly] public int CountPerRow;

        public void Execute(int vertexIndex)
        {
            int row = vertexIndex / CountPerRow;
            int col = vertexIndex % CountPerRow;

            int w = col * LoopJumper;
            int h = row * LoopJumper;

            if (w >= Width || h >= Height) return;

            float topLeftW = (Width - 1) / -2f;
            float topLeftH = (Height - 1) / 2f;

            int noiseIndex = w + h * Width;
            float noiseValue = NoiseMap[noiseIndex];

            // 使用预采样的高度曲线（AnimationCurve无法在Job中使用，需要预采样）
            int curveIndex = (int)(noiseValue * (HeightCurveSamples.Length - 1));
            curveIndex = math.clamp(curveIndex, 0, HeightCurveSamples.Length - 1);
            float curHeight = HeightCurveSamples[curveIndex] * HeightCtrl;

            Vertices[vertexIndex] = new float3(w + topLeftW, curHeight, h - topLeftH);
            UVs[vertexIndex] = new float2(w / (float)Width, h / (float)Height);
        }
    }

    /// <summary>
    ///     生成三角形索引
    /// </summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct MeshTriangleJob : IJobParallelFor
    {
        [WriteOnly]
        [NativeDisableParallelForRestriction]
        public NativeArray<int> Triangles;
        [ReadOnly] public int CountPerRow;
        [ReadOnly] public int Width;
        [ReadOnly] public int Height;
        [ReadOnly] public int LoopJumper;

        public void Execute(int index)
        {
            int row = index / (CountPerRow - 1);
            int col = index % (CountPerRow - 1);

            int w = col * LoopJumper;
            int h = row * LoopJumper;

            if (w >= Width - 1 || h >= Height - 1) return;

            int curIndex = col + row * CountPerRow;
            int triangleIndex = index * 6;

            // 第一个三角形
            Triangles[triangleIndex + 0] = curIndex;
            Triangles[triangleIndex + 1] = curIndex + CountPerRow;
            Triangles[triangleIndex + 2] = curIndex + CountPerRow + 1;

            // 第二个三角形
            Triangles[triangleIndex + 3] = curIndex + CountPerRow + 1;
            Triangles[triangleIndex + 4] = curIndex + 1;
            Triangles[triangleIndex + 5] = curIndex;
        }
    }

    /// <summary>
    ///     生成颜色数据（从噪声图和地形数据）
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast)]
    public struct ColorGenerationJob : IJobParallelFor
    {
        [WriteOnly] public NativeArray<float4> Colors; // RGBA
        [ReadOnly] public NativeArray<float> NoiseMap;
        [ReadOnly] public NativeArray<float4> TerrainColors; // 地形颜色
        [ReadOnly] public NativeArray<float> TerrainHeights; // 地形高度阈值

        public void Execute(int index)
        {
            float terrainHeight = NoiseMap[index];

            // 根据高度选择颜色
            float4 selectedColor = TerrainColors[TerrainColors.Length - 1];
            for (int i = 0; i < TerrainHeights.Length; i++)
            {
                if (terrainHeight <= TerrainHeights[i])
                {
                    selectedColor = TerrainColors[i];
                    break;
                }
            }

            Colors[index] = selectedColor;
        }
    }
}
