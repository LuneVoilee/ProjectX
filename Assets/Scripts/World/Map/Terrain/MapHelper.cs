#region

using System;
using Setting;
using Unity.Mathematics;
using UnityEngine;

#endregion

namespace World.Map
{
    public static class MapHelper
    {
        #region 纹理

        // 纹理相关方法已移除，现在使用Shader进行着色

        #endregion

        #region 地图数据

        public static MapData GenerateMapData(MapGenerationConfig config)
        {
            PLog.Log("MapHelper",
                $"GenerateMapData called: Offset={config.Offset}, Width={config.Width}, Height={config.Height}");

            var noises = PerlinNoise.GetNoiseMap(
                config.Width, config.Height, config.Scale, config.Seed,
                config.LevelCount, config.AmplitudePower, config.FrequencyPower, config.SmoothCtrl, config.Offset);

            if (MapGenerator.Instance.EnableFalloff)
            {
                noises = ApplyFalloff(noises);
            }

            return new MapData { HeightMap = noises };
        }

        public static float[,] ApplyFalloff(float[,] noises)
        {
            var size = MapGenerator.MapChunkSize;
            var falloffMap = FalloffNoise.Falloff(size);

            for (var h = 0; h < size; h++)
            {
                for (var w = 0; w < size; w++)
                {
                    noises[w, h] -= falloffMap[w, h];
                }
            }

            return noises;
        }

        #endregion

        #region 网格

        public static void DrawMesh
        (
            MeshFilter filter, float[,] noises, AnimationCurve curve,
            float heightCtrl, int lodLevel
        )
        {
            try
            {
                var meshData = GenerateMesh(noises, curve, heightCtrl, lodLevel);
                DrawMesh(filter, meshData.ToMesh());
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public static MeshData GenerateMesh
        (
            float[,] noises,
            AnimationCurve curve, float heightCtrl, int lodLevel
        )
        {
            return MeshGenerator.Generate(noises, curve, heightCtrl, lodLevel);
        }

        public static void DrawMesh(MeshFilter filter, Mesh mesh)
        {
            filter.mesh = mesh;
        }

        #endregion

        #region 转换

        public static Vector3[] float3ArrayToVector3Array(float3[] arr)
        {
            return Array.ConvertAll(arr, x => (Vector3)x);
        }

        public static Vector2[] float2ArrayToVector2Array(float2[] arr)
        {
            return Array.ConvertAll(arr, x => (Vector2)x);
        }

        public static float2[] Vector2ArrayToFloat2Array(Vector2[] arr)
        {
            return Array.ConvertAll(arr, x => (float2)x);
        }

        public static float3[] Vector3ArrayToFloat3Array(Vector3[] arr)
        {
            return Array.ConvertAll(arr, x => (float3)x);
        }

        #endregion
    }
}