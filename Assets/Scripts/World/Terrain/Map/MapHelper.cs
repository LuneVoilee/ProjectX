#region

using System;
using Setting;
using Unity.Mathematics;
using UnityEngine;
using World.Terrain.Strategy;

#endregion

namespace World.Terrain
{
    public static class MapHelper
    {
        #region 纹理

        public static Color SelectColor(float terrainHeight, TerrainData[] terrainDatas)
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

        public static void DrawTexture(Renderer render, Color[] colors)
        {
            try
            {
                var texture = GenerateTexture(colors);
                DrawTexture(render, texture);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public static void DrawTexture(Renderer render, Texture texture)
        {
            // 使用material而不是sharedMaterial，确保每个Chunk有独立的材质实例
            // sharedMaterial会导致所有Chunk共享同一个材质，最后加载的纹理会覆盖之前的
            render.material.mainTexture = texture;
            // 不要修改localScale，让mesh自己的顶点坐标决定大小
            // render.transform.localScale = new Vector3(texture.width, 1, texture.height);
        }

        public static void DrawTextureInEditor(Renderer render, Color[] colors)
        {
            try
            {
                var texture = GenerateTexture(colors);
                render.sharedMaterial.mainTexture = texture;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public static Texture2D GenerateTexture(Color[] colors)
        {
            var size = MapGenerator.MapChunkSize;
            var texture = new Texture2D(size, size);

            texture.SetPixels(colors);

            texture.Apply();
            return texture;
        }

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

            var colors = new Color[config.Width * config.Height];

            for (var h = 0; h < config.Height; h++)
            {
                for (var w = 0; w < config.Width; w++)
                {
                    var terrainHeight = noises[w, h];
                    colors[w + config.Width * h] = SelectColor(terrainHeight, config.TerrainDatas);
                }
            }

            PLog.Log("MapHelper",
                $"Generated {colors.Length} colors, corner[0,0] noise={noises[0, 0]:F3}, color={colors[0]}");

            return new MapData { ColorMap = colors, HeightMap = noises };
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