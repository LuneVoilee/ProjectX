#region

using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Setting;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using Random = System.Random;

#endregion

namespace World.Terrain.Strategy
{
    /// <summary>
    ///     Job System + Burst 策略
    ///     优点: 真正的多核并行，Burst编译接近C++性能，无GC压力
    ///     缺点: 需要使用NativeArray，代码复杂度较高
    /// </summary>
    public class JobSystemStrategy : IChunkGenerationStrategy
    {
        public string StrategyName => "JobSystem+Burst";
        private readonly bool m_EnableProfiling;

        public JobSystemStrategy(bool enableProfiling = false)
        {
            m_EnableProfiling = enableProfiling;
        }

        public async UniTask<MapData> GenerateMapDataAsync(MapGenerationConfig config)
        {
            Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

            // 准备Native数据
            int totalSize = config.Width * config.Height;
            var noiseMap = new NativeArray<float>(totalSize, Allocator.TempJob);
            var seedOffsets = new NativeArray<float2>(config.LevelCount, Allocator.TempJob);

            // 生成种子偏移
            var seedRandom = new Random(config.Seed);
            for (int i = 0; i < config.LevelCount; i++)
            {
                seedOffsets[i] = new float2(
                    seedRandom.Next(-100000, 100000) + config.Offset.x,
                    seedRandom.Next(-100000, 100000) + config.Offset.y);
            }

            // Job 1: 生成噪声
            var noiseJob = new NoiseGenerationJob
            {
                NoiseMap = noiseMap,
                Width = config.Width,
                Height = config.Height,
                Scale = Mathf.Max(config.Scale, 0.001f),
                LevelCount = config.LevelCount,
                AmplitudePower = config.AmplitudePower,
                FrequencyPower = config.FrequencyPower,
                SeedOffsets = seedOffsets
            };

            var noiseHandle = noiseJob.Schedule(totalSize, 64);

            // Job 2: 查找最小最大值
            var minMax = new NativeArray<float>(2, Allocator.TempJob);
            var findMinMaxJob = new FindMinMaxJob
            {
                NoiseMap = noiseMap,
                MinMax = minMax
            };
            var minMaxHandle = findMinMaxJob.Schedule(noiseHandle);

            // Job 3: 归一化
            await minMaxHandle.ToUniTask(PlayerLoopTiming.Update);

            var normalizeJob = new NormalizeNoiseJob
            {
                NoiseMap = noiseMap,
                MinValue = minMax[0],
                MaxValue = minMax[1]
            };
            var normalizeHandle = normalizeJob.Schedule(totalSize, 64);

            // Job 4: 生成颜色（如果需要）
            var colors = new NativeArray<float4>(totalSize, Allocator.TempJob);
            var terrainColors = new NativeArray<float4>(config.TerrainDatas.Length, Allocator.TempJob);
            var terrainHeights = new NativeArray<float>(config.TerrainDatas.Length, Allocator.TempJob);

            for (int i = 0; i < config.TerrainDatas.Length; i++)
            {
                var c = config.TerrainDatas[i].Color;
                terrainColors[i] = new float4(c.r, c.g, c.b, c.a);
                terrainHeights[i] = config.TerrainDatas[i].MaxHeight;
            }

            var colorJob = new ColorGenerationJob
            {
                Colors = colors,
                NoiseMap = noiseMap,
                TerrainColors = terrainColors,
                TerrainHeights = terrainHeights
            };
            var colorHandle = colorJob.Schedule(totalSize, 64, normalizeHandle);

            // 等待所有Job完成
            await colorHandle.ToUniTask(PlayerLoopTiming.Update);

            // 转换为托管数组
            var noiseArray = new float[config.Width, config.Height];
            var colorArray = new Color[totalSize];

            for (int h = 0; h < config.Height; h++)
            {
                for (int w = 0; w < config.Width; w++)
                {
                    int index = w + h * config.Width;
                    noiseArray[w, h] = noiseMap[index];
                    var c = colors[index];
                    colorArray[index] = new Color(c.x, c.y, c.z, c.w);
                }
            }

            // 释放Native数组
            noiseMap.Dispose();
            seedOffsets.Dispose();
            minMax.Dispose();
            colors.Dispose();
            terrainColors.Dispose();
            terrainHeights.Dispose();

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MapData生成", sw.ElapsedMilliseconds);
            }

            return new MapData { ColorMap = colorArray, NoiseMap = noiseArray };
        }

        public async UniTask<MeshData> GenerateMeshDataAsync(MapData mapData, MeshGenerationConfig config)
        {
            Stopwatch sw = m_EnableProfiling ? Stopwatch.StartNew() : null;

            int width = mapData.NoiseMap.GetLength(0);
            int height = mapData.NoiseMap.GetLength(1);
            int loopJumper = config.LODLevel == 0 ? 1 : config.LODLevel * 2;
            int countPerRow = (width - 1) / loopJumper + 1;
            int vertexCount = countPerRow * countPerRow;
            int triangleCount = (countPerRow - 1) * (countPerRow - 1);

            // 准备Native数据
            var noiseMap = new NativeArray<float>(width * height, Allocator.TempJob);
            for (int h = 0; h < height; h++)
            {
                for (int w = 0; w < width; w++)
                {
                    noiseMap[w + h * width] = mapData.NoiseMap[w, h];
                }
            }

            // 预采样高度曲线（AnimationCurve无法在Job中使用）
            int curveSamples = 256;
            var heightCurveSamples = new NativeArray<float>(curveSamples, Allocator.TempJob);
            for (int i = 0; i < curveSamples; i++)
            {
                float t = i / (float)(curveSamples - 1);
                heightCurveSamples[i] = config.HeightCurve.Evaluate(t);
            }

            var vertices = new NativeArray<float3>(vertexCount, Allocator.TempJob);
            var uvs = new NativeArray<float2>(vertexCount, Allocator.TempJob);
            var triangles = new NativeArray<int>(triangleCount * 6, Allocator.TempJob);

            // Job 1: 生成顶点
            var vertexJob = new MeshVertexJob
            {
                Vertices = vertices,
                UVs = uvs,
                NoiseMap = noiseMap,
                HeightCurveSamples = heightCurveSamples,
                Width = width,
                Height = height,
                HeightCtrl = config.HeightCtrl,
                LodLevel = config.LODLevel,
                LoopJumper = loopJumper,
                CountPerRow = countPerRow
            };
            var vertexHandle = vertexJob.Schedule(vertexCount, 64);

            // Job 2: 生成三角形
            var triangleJob = new MeshTriangleJob
            {
                Triangles = triangles,
                CountPerRow = countPerRow,
                Width = width,
                Height = height,
                LoopJumper = loopJumper
            };
            var triangleHandle = triangleJob.Schedule(triangleCount, 64);

            // 等待完成
            await JobHandle.CombineDependencies(vertexHandle, triangleHandle).ToUniTask(PlayerLoopTiming.Update);

            // 转换为托管数组
            var meshData = new MeshData(countPerRow, countPerRow);
            vertices.CopyTo(meshData.Vertices);
            uvs.CopyTo(meshData.UVs);
            triangles.CopyTo(meshData.Triangles);

            // 释放Native数组
            noiseMap.Dispose();
            heightCurveSamples.Dispose();
            vertices.Dispose();
            uvs.Dispose();
            triangles.Dispose();

            if (m_EnableProfiling)
            {
                sw.Stop();
                PLog.LogTiming(StrategyName, "MeshData生成", sw.ElapsedMilliseconds);
            }

            return meshData;
        }

        public void Dispose()
        {
            // Job System会自动管理资源
        }
    }
}