#region

using System;
using Unity.Mathematics;
using UnityEngine;

#endregion

namespace World.Terrain
{
    public static class MapHelper
    {
        #region 纹理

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
            render.sharedMaterial.mainTexture = texture;
            // 不要修改localScale，让mesh自己的顶点坐标决定大小
            // render.transform.localScale = new Vector3(texture.width, 1, texture.height);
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