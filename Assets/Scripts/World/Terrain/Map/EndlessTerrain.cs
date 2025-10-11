#region

using System.Collections.Generic;
using Setting;
using UnityEngine;
using World.Terrain.Strategy;

#endregion

namespace World.Terrain
{
    /// <summary>
    ///     无限地形管理器 - 重构后使用策略模式
    /// </summary>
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

        // 策略模式相关
        private IChunkGenerationStrategy m_CurrentStrategy;
        private MapGenerationConfig m_MapConfig;
        private MeshGenerationConfig m_MeshConfig;

        void Start()
        {
            //相邻顶点之间的距离是1，MapGenerator.MapChunkSize代表每条边上顶点的个数，
            //所以一个Chunk的边长是MapGenerator.MapChunkSize - 1
            m_ChunkSize = MapGenerator.MapChunkSize - 1;
            m_NumOfVisibleChunk = Mathf.RoundToInt(VisibleRadius / m_ChunkSize);

            // 初始化策略和配置
            m_CurrentStrategy = MapGenerator.Instance.CreateStrategy();
            m_MapConfig = MapGenerator.Instance.GetMapGenerationConfig();
            m_MeshConfig = MapGenerator.Instance.GetMeshGenerationConfig();
        }

        void OnDestroy()
        {
            // 释放策略资源
            m_CurrentStrategy?.Dispose();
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
                        terrainChunkDictionary[viewedChunkCoord].ChunkUpdate(VisibleRadius, PlayerPosition);
                        if (terrainChunkDictionary[viewedChunkCoord].IsVisible())
                        {
                            terrainChunksVisibleLastUpdate.Add(terrainChunkDictionary[viewedChunkCoord]);
                        }
                    }
                    else
                    {
                        terrainChunkDictionary.Add(viewedChunkCoord,
                            new Chunk(
                                viewedChunkCoord,
                                m_ChunkSize,
                                transform,
                                MapMaterial,
                                m_CurrentStrategy,
                                m_MapConfig,
                                m_MeshConfig,
                                PerformanceHub.Instance.EnablePerformanceLog));
                    }
                }
            }
        }
    }
}