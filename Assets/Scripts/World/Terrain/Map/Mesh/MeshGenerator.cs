#region

using Unity.Mathematics;
using UnityEngine;

#endregion

namespace World.Terrain
{
    public static class MeshGenerator
    {
        public static MeshData Generate
        (
            float[,] noises,
            AnimationCurve curve, float heightCtrl, int lodLevel
        )
        {
            var heightCurve = new AnimationCurve(curve.keys);

            var width = noises.GetLength(0);
            var height = noises.GetLength(1);

            var topLeftW = (width - 1) / -2f;
            var topLeftH = (height - 1) / 2f;

            var LoopJumper = lodLevel == 0 ? 1 : lodLevel * 2;
            var CountPerRow = (width - 1) / LoopJumper + 1;

            var vertexIndex = 0;

            var meshData = new MeshData(CountPerRow, CountPerRow);

            /*for (var h = 0; h < height; h += LoopJumper)
            {
                for (var w = 0; w < width; w += LoopJumper)
                {
                    var curHeight = heightCurve.Evaluate(noises[w, h]) * heightCtrl;
                    var curIndex = w + h * width;

                    meshData.Vertices[curIndex] = new Vector3(w - topLeftW, curHeight, h - topLeftH);
                    meshData.UVs[curIndex] = new Vector2(w / (float)width, h / (float)height);

                    if (w < width - 1 && h < height - 1)
                    {
                        meshData.AddTriangle(curIndex, curIndex + CountPerRow + 1, curIndex + CountPerRow);
                        meshData.AddTriangle(curIndex + CountPerRow + 1, curIndex, curIndex + 1);
                    }
                }
            }*/
            for (var h = 0; h < height; h += LoopJumper)
            {
                for (var w = 0; w < width; w += LoopJumper)
                {
                    var curHeight = heightCurve.Evaluate(noises[w, h]) * heightCtrl;
                    var curIndex = vertexIndex;

                    meshData.Vertices[curIndex] = new Vector3(w + topLeftW, curHeight, h - topLeftH);
                    meshData.UVs[curIndex] = new Vector2(w / (float)width, h / (float)height);

                    if (w < width - 1 && h < height - 1)
                    {
                        meshData.AddTriangle(curIndex, curIndex + CountPerRow, curIndex + CountPerRow + 1);
                        meshData.AddTriangle(curIndex + CountPerRow + 1, curIndex + 1, curIndex);
                    }

                    vertexIndex++;
                }
            }

            return meshData;
        }
    }

    public class MeshData
    {
        public float3[] Vertices;
        public int[] Triangles;
        public float2[] UVs;
        public int TriangleIndex;

        public MeshData(int width, int height)
        {
            Vertices = new float3[width * height];
            Triangles = new int[(width - 1) * (height - 1) * 6];
            UVs = new float2[width * height];

            TriangleIndex = 0;
        }

        public void AddTriangle(int a, int b, int c)
        {
            Triangles[TriangleIndex] = a;
            Triangles[TriangleIndex + 1] = b;
            Triangles[TriangleIndex + 2] = c;
            TriangleIndex += 3;
        }

        public Mesh ToMesh()
        {
            Mesh mesh = new Mesh
            {
                vertices = MapHelper.float3ArrayToVector3Array(Vertices),
                triangles = Triangles,
                uv = MapHelper.float2ArrayToVector2Array(UVs)
            };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}