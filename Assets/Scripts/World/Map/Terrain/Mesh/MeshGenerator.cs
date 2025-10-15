#region

using Unity.Mathematics;
using UnityEngine;

#endregion

namespace World.Map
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

            // 裙边偏移：数据包含裙边，但mesh顶点位置需要对应到实际的chunk区域
            // width/height 现在是 MapChunkSize+2 (例如 243)
            // 实际mesh应该覆盖的范围是 MapChunkSize (例如 241)
            var meshSize = width - 2; // 去掉裙边后的实际尺寸

            var topLeftW = (meshSize - 1) / -2f;
            var topLeftH = (meshSize - 1) / 2f;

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

                    // 顶点位置：减去1以补偿裙边偏移，使mesh顶点对齐到正确的世界坐标
                    // 裙边数据从索引0开始，对应世界坐标 topLeftW-1
                    // 实际chunk数据从索引1开始，对应世界坐标 topLeftW
                    meshData.Vertices[curIndex] = new Vector3(w - 1 + topLeftW, curHeight, h - 1 - topLeftH);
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