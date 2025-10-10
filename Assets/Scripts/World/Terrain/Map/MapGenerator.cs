#region

using System;
using System.Collections.Generic;
using System.Threading;
using Sirenix.OdinInspector;
using Tools.Attribute;
using Tools.Extensions;
using UnityEngine;

#endregion

namespace World.Terrain
{
    [Serializable]
    public enum TerrainType
    {
        Land,
        Water
    }

    [Serializable]
    public enum DrawMode
    {
        Noise,
        Color,
        Height
    }

    [Serializable]
    public struct TerrainData
    {
        public Color Color;
        public float MaxHeight;
    }

    public struct MapData
    {
        public Color[] ColorMap;
        public float[,] NoiseMap;
    }

    public class MapGenerator : SerializedMonoBehaviour
    {
        #region 单例

        public static MapGenerator Instance
        {
            get
            {
                if (!s_Instance)
                {
                    s_Instance = FindFirstObjectByType<MapGenerator>();
                    if (!s_Instance)
                    {
                        Debug.LogError("场景中未找到 MapGenerator 实例！");
                    }
                }

                return s_Instance;
            }
        }

        private static MapGenerator s_Instance;

        #endregion


        [BoxGroup("类型")] [LabelText("绘制模式")] [OnValueChanged("OnValueChanged")]
        public DrawMode EDrawMode;

        public const int MapChunkSize = 241;

        [BoxGroup("噪声设置")] [LabelText("缩放")] [AutoMin(0)] [OnValueChanged("OnValueChanged")]
        public float Scale;

        [BoxGroup("噪声设置")] [LabelText("振幅调整")] [Range(0, 1)] [OnValueChanged("OnValueChanged")]
        public float AmplitudePower;

        [BoxGroup("噪声设置")] [LabelText("频率调整")] [AutoMin(1)] [OnValueChanged("OnValueChanged")]
        public float FrequencyPower;

        [BoxGroup("噪声设置")] [LabelText("分型层数")] [AutoMin(1)] [OnValueChanged("OnValueChanged")]
        public int LevelCount;

        [BoxGroup("噪声设置")] [LabelText("种子参数")] [OnValueChanged("OnValueChanged")]
        public int Seed;

        [BoxGroup("噪声设置")] [LabelText("偏移")] [OnValueChanged("OnValueChanged")]
        public Vector2 Offset;

        private bool ShowTerrainDatas => EDrawMode == DrawMode.Color || EDrawMode == DrawMode.Height;

        [BoxGroup("颜色设置")] [ShowIf("ShowTerrainDatas")] [OnValueChanged("OnValueChanged")]
        public TerrainData[] TerrainDatas = { };

        [BoxGroup("细节设置")]
        [LabelText("LOD等级")]
        [ShowIf("EDrawMode", DrawMode.Height)]
        [OnValueChanged("OnValueChanged")]
        [Range(0, 6)]
        public int LODLevel;

        [BoxGroup("高度设置")] [LabelText("高度曲线")] [ShowIf("EDrawMode", DrawMode.Height)] [OnValueChanged("OnValueChanged")]
        public AnimationCurve HeightCurve;

        [BoxGroup("高度设置")] [LabelText("高度调整")] [ShowIf("EDrawMode", DrawMode.Height)] [OnValueChanged("OnValueChanged")]
        public float HeightCtrl;

        private MeshRenderer m_TextureRenderer;

        private MeshFilter m_MeshFilter;

        #region 数值限制

        public void AutoClampFields()
        {
            AutoClampUtility.ClampFields(this);
        }

        protected void OnValidate()
        {
            AutoClampFields();

            // 在Unity的OnValidate()方法中修改MeshFilter的mesh属性，会触发内部验证流程，
            // 导致Unity在编辑器模式下抛出
            // SendMessage cannot be called during Awake, CheckConsistency, or OnValidate错误。
            /*UpdateTexture();*/
        }

        #endregion


        #region Unity编辑器模式生成地图预览

        private void OnValueChanged()
        {
            GenerateMapInEditor();
        }

        [BoxGroup("生成")]
        [Button("生成地图", ButtonStyle.Box)]
        public void GenerateMapInEditor()
        {
            if (!gameObject.TryGetComponentInChildren(out MeshRenderer meshRenderer))
            {
                Debug.LogError("请添加MeshRenderer");
            }

            if (!gameObject.TryGetComponentInChildren(out MeshFilter filter))
            {
                Debug.LogError("请添加MeshFilter");
            }

            var mapData = CalculateMapData();

            MapDrawer.DrawTexture(meshRenderer, mapData.ColorMap);
            if (EDrawMode == DrawMode.Height)
            {
                MapDrawer.DrawMesh(filter, mapData.NoiseMap, HeightCurve, HeightCtrl, LODLevel);
            }
        }

        private Color SelectColor(float terrainHeight, TerrainData[] TerrainDatas)
        {
            foreach (var terrain in TerrainDatas)
            {
                if (terrainHeight <= terrain.MaxHeight)
                {
                    return terrain.Color;
                }
            }

            return Color.black;
        }

        #endregion

        #region 运行期通过多线程处理MapData

        private Queue<DataThreadInfo<MapData>> m_MapDataThreadInfoQueue = new();
        private Queue<DataThreadInfo<MeshData>> m_MeshDataThreadInfoQueue = new();

        private struct DataThreadInfo<T>
        {
            public Action<T> Callback;
            public T Data;
        }

        public void RequestMapData(Action<MapData> callback)
        {
            ThreadStart threadStart = () => MapDataThread(callback);
            var newThread = new Thread(threadStart);
            newThread.Start();
        }

        public void RequestMeshData(MapData data, Action<MeshData> callback)
        {
            ThreadStart threadStart = () => MeshDataThread(data, callback);
            var newThread = new Thread(threadStart);
            newThread.Start();
        }

        private void MapDataThread(Action<MapData> callback)
        {
            var mapData = CalculateMapData();
            lock (m_MapDataThreadInfoQueue)
            {
                m_MapDataThreadInfoQueue.Enqueue(new DataThreadInfo<MapData> { Callback = callback, Data = mapData });
            }
        }

        private void MeshDataThread(MapData data, Action<MeshData> callback)
        {
            var meshData = MapDrawer.GenerateMesh(data.NoiseMap, HeightCurve, HeightCtrl, LODLevel);
            lock (m_MeshDataThreadInfoQueue)
            {
                m_MeshDataThreadInfoQueue.Enqueue(new DataThreadInfo<MeshData>
                    { Callback = callback, Data = meshData });
            }
        }

        private void Update()
        {
            if (m_MapDataThreadInfoQueue.Count > 0)
            {
                for (var i = 0; i < m_MapDataThreadInfoQueue.Count; i++)
                {
                    var threadInfo = m_MapDataThreadInfoQueue.Dequeue();
                    threadInfo.Callback.Invoke(threadInfo.Data);
                }
            }

            if (m_MeshDataThreadInfoQueue.Count > 0)
            {
                for (var i = 0; i < m_MeshDataThreadInfoQueue.Count; i++)
                {
                    var threadInfo = m_MeshDataThreadInfoQueue.Dequeue();
                    threadInfo.Callback.Invoke(threadInfo.Data);
                }
            }
        }

        public MapData CalculateMapData()
        {
            var noises = PerlinNoise.GetNoiseMap(MapChunkSize, MapChunkSize, Scale, Seed, LevelCount, AmplitudePower,
                FrequencyPower,
                Offset);

            var colors = new Color[MapChunkSize * MapChunkSize];
            if (EDrawMode == DrawMode.Color || EDrawMode == DrawMode.Height)
            {
                for (var h = 0; h < MapChunkSize; h++)
                {
                    for (var w = 0; w < MapChunkSize; w++)
                    {
                        var terrainHeight = noises[w, h];
                        colors[w + MapChunkSize * h] = SelectColor(terrainHeight, TerrainDatas);
                    }
                }
            }
            else if (EDrawMode == DrawMode.Noise)
            {
                for (var h = 0; h < MapChunkSize; h++)
                {
                    for (var w = 0; w < MapChunkSize; w++)
                    {
                        colors[w + MapChunkSize * h] = Color.Lerp(Color.black, Color.white, noises[w, h]);
                    }
                }
            }

            return new MapData
            {
                ColorMap = colors,
                NoiseMap = noises,
            };
        }

        #endregion
    }
}