#region

using System.Collections.Generic;
using UnityEngine;

#endregion

namespace World.Terrain
{
    public class EndlessTerrain : MonoBehaviour
    {
        public const float VisibleRadius = 450;
        public Transform Player;
        public Material MapMaterial;
        public static Vector2 PlayerPosition;

        private int m_ChunkSize;
        private int m_NumOfVisibleChunk;
        private readonly Dictionary<Vector2, Chunk> terrainChunkDictionary = new();
        private readonly List<Chunk> terrainChunksVisibleLastUpdate = new();

        void Start()
        {
            //相邻顶点之间的距离是1，MapGenerator.MapChunkSize代表每条边上顶点的个数，
            //所以一个Chunk的边长是MapGenerator.MapChunkSize - 1
            m_ChunkSize = MapGenerator.MapChunkSize - 1;

            m_NumOfVisibleChunk = Mathf.RoundToInt(VisibleRadius / m_ChunkSize);
        }


        void Update()
        {
            PlayerPosition = new Vector2(Player.position.x, Player.position.z);
            UpdateVisibleChunks();
        }

        void UpdateVisibleChunks()
        {
            for (int i = 0; i < terrainChunksVisibleLastUpdate.Count; i++)
            {
                terrainChunksVisibleLastUpdate[i].SetVisible(false);
            }

            terrainChunksVisibleLastUpdate.Clear();

            int curChunkCoordX = Mathf.RoundToInt(PlayerPosition.x / m_ChunkSize);
            int curChunkCoordY = Mathf.RoundToInt(PlayerPosition.y / m_ChunkSize);

            for (int yOffset = -m_NumOfVisibleChunk; yOffset <= m_NumOfVisibleChunk; yOffset++)
            {
                for (int xOffset = -m_NumOfVisibleChunk; xOffset <= m_NumOfVisibleChunk; xOffset++)
                {
                    Vector2 viewedChunkCoord = new Vector2(curChunkCoordX + xOffset, curChunkCoordY + yOffset);

                    if (terrainChunkDictionary.ContainsKey(viewedChunkCoord))
                    {
                        terrainChunkDictionary[viewedChunkCoord].UpdateTerrainChunk();
                        if (terrainChunkDictionary[viewedChunkCoord].IsVisible())
                        {
                            terrainChunksVisibleLastUpdate.Add(terrainChunkDictionary[viewedChunkCoord]);
                        }
                    }
                    else
                    {
                        terrainChunkDictionary.Add(viewedChunkCoord,
                            new Chunk(viewedChunkCoord, m_ChunkSize, transform, MapMaterial));
                    }
                }
            }
        }

        public class Chunk
        {
            /*
            Chunk GameObject (coord=0,0)
            ├─ 世界位置: (0, 0, 0)
            ├─ 局部缩放: (1, 1, 1)
            └─ Mesh顶点范围:
            ├─ X: [-120, 120]
            ├─ Y: [0, heightCtrl]（由HeightCurve决定）
            └─ Z: [-120, 120]
            最终世界坐标 = GameObject位置 + 顶点局部坐标 × 局部缩放
            = (0,0,0) + ([-120,120], [0,h], [-120,120]) × (1,1,1)
            = ([-120,120], [0,h], [-120,120])
            */

            private readonly GameObject m_MeshObj;
            private readonly Vector2 m_CenterPos;
            private Bounds m_Bounds;
            private readonly MeshFilter m_MeshFilter;
            private readonly MeshRenderer m_MeshRenderer;
            private Material m_Material;

            public Chunk
            (
                Vector2 coord, int size, Transform parent,
                Material material
            )
            {
                m_CenterPos = coord * size;
                m_Bounds = new Bounds(m_CenterPos, Vector2.one * size);
                Vector3 positionV3 = new Vector3(m_CenterPos.x, 0, m_CenterPos.y);

                m_MeshObj = new GameObject("Chunk|" + coord.x + "," + coord.y)
                {
                    transform =
                    {
                        position = positionV3,
                        
                        parent = parent
                    }
                };

                m_MeshFilter = m_MeshObj.AddComponent<MeshFilter>();
                m_MeshRenderer = m_MeshObj.AddComponent<MeshRenderer>();

                m_Material = material;
                m_MeshRenderer.material = material;
                /*
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.parent = m_MeshObj.transform;
                cube.transform.localScale = Vector3.one;
                cube.transform.localPosition = Vector3.zero;
                cube.transform.localRotation = Quaternion.identity;
                */

                SetVisible(false);

                MapGenerator.Instance.RequestMapData(OnMapDataReceived);
            }

            private void OnMapDataReceived(MapData data)
            {
                Debug.Log("MapDataReceived");
                MapGenerator.Instance.RequestMeshData(data, OnMeshDataReceived);

                MapDrawer.DrawTexture(m_MeshRenderer, data.ColorMap);
            }

            private void OnMeshDataReceived(MeshData data)
            {
                Debug.Log("MeshDataReceived");
                var mesh = data.ToMesh();
                Debug.Log($"Mesh vertices: {mesh.vertexCount}, triangles: {mesh.triangles.Length / 3}");
                Debug.Log($"Mesh bounds: {mesh.bounds}");
                m_MeshFilter.mesh = mesh;
                Debug.Log(
                    $"GameObject position: {m_MeshObj.transform.position}, scale: {m_MeshObj.transform.localScale}");
                Debug.Log($"Material: {m_MeshRenderer.material}, Texture: {m_MeshRenderer.material.mainTexture}");
            }

            public void UpdateTerrainChunk()
            {
                float viewerDstFromNearestEdge = Mathf.Sqrt(m_Bounds.SqrDistance(PlayerPosition));

                bool visible = viewerDstFromNearestEdge <= VisibleRadius;

                SetVisible(visible);

                /*
                if ((Mathf.Approximately(m_CenterPos.x / m_Bounds.size.x, 243) &&
                     Mathf.Approximately(m_CenterPos.y / m_Bounds.size.x, -43)) ||
                    (Mathf.Approximately(m_CenterPos.x / m_Bounds.size.x, 247) &&
                     Mathf.Approximately(m_CenterPos.y / m_Bounds.size.x, -43)))
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Chunk_" + m_CenterPos.x / m_Bounds.size.x + "," +
                                  m_Bounds.center.y / m_Bounds.size.x +
                                  ":");
                    sb.AppendLine("visible:" + visible);
                    sb.AppendLine("SqrDistance:" + m_Bounds.SqrDistance(PlayerPosition));
                    sb.AppendLine("viewerDstFromNearestEdge:" + viewerDstFromNearestEdge);

                    Debug.Log(sb.ToString());
                }
                */
            }

            public void SetVisible(bool visible)
            {
                m_MeshObj.SetActive(visible);
            }

            public bool IsVisible()
            {
                return m_MeshObj.activeSelf;
            }
        }
    }
}