#region

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Setting;
using Sirenix.OdinInspector;
using Tools.Attribute;
using Tools.Extensions;
using UnityEngine;
using World.Terrain.Strategy;
using Debug = UnityEngine.Debug;

#endregion

namespace World.Terrain
{
    [Serializable]
    public enum ETerrainType
    {
        Land,
        Water
    }

    [Serializable]
    public enum EDrawMode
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
        public EDrawMode DrawMode;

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

        private bool ShowTerrainDatas => DrawMode == EDrawMode.Color || DrawMode == EDrawMode.Height;

        [BoxGroup("颜色设置")] [ShowIf("ShowTerrainDatas")] [OnValueChanged("OnValueChanged")]
        public TerrainData[] TerrainDatas = { };

        [BoxGroup("细节设置")]
        [LabelText("LOD等级")]
        [ShowIf("DrawMode", EDrawMode.Height)]
        [OnValueChanged("OnValueChanged")]
        [Range(0, 6)]
        public int LODLevel;

        [BoxGroup("高度设置")] [LabelText("高度曲线")] [ShowIf("DrawMode", EDrawMode.Height)] [OnValueChanged("OnValueChanged")]
        public AnimationCurve HeightCurve;

        [BoxGroup("高度设置")] [LabelText("高度调整")] [ShowIf("DrawMode", EDrawMode.Height)] [OnValueChanged("OnValueChanged")]
        public float HeightCtrl;


        [BoxGroup("性能设置")]
        [LabelText("生成策略")]
        [InfoBox("MainThread: 主线程执行(快速但阻塞)\n" +
                 "UniTask: 多线程(避免阻塞)\n" +
                 "JobSystem: Job+Burst(最快，推荐)")]
        public ChunkGenerationStrategyFactory.StrategyType GenerationStrategy =
            ChunkGenerationStrategyFactory.StrategyType.JobSystem;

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

            MapHelper.DrawTexture(meshRenderer, mapData.ColorMap);
            if (DrawMode == EDrawMode.Height)
            {
                MapHelper.DrawMesh(filter, mapData.NoiseMap, HeightCurve, HeightCtrl, LODLevel);
            }
        }

        private Color SelectColor(float terrainHeight, TerrainData[] terrainDatas)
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

        #endregion


        #region UniTask实现多线程

        /// <summary>
        ///     使用UniTask异步生成地图数据
        /// </summary>
        public async UniTask<MapData> RequestMapDataAsync()
        {
            Stopwatch sw = null;
            if (PerformanceHub.Instance.EnablePerformanceLog)
            {
                sw = Stopwatch.StartNew();
            }

            // 使用UniTask.RunOnThreadPool在后台线程池执行计算密集型任务
            var mapData = await UniTask.RunOnThreadPool(CalculateMapData);

            if (PerformanceHub.Instance.EnablePerformanceLog && sw != null)
            {
                sw.Stop();
                PLog.LogTiming("UniTask", "MapData计算", sw.ElapsedMilliseconds);
            }

            return mapData;
        }


        /// <summary>
        ///     使用UniTask异步生成网格数据
        /// </summary>
        public async UniTask<MeshData> RequestMeshDataAsync(MapData data)
        {
            Stopwatch sw = null;
            if (PerformanceHub.Instance.EnablePerformanceLog)
            {
                sw = Stopwatch.StartNew();
            }

            // MapDrawer.GenerateMesh内部会复制AnimationCurve，所以这里直接传递即可
            var meshData = await UniTask.RunOnThreadPool(() =>
                MapHelper.GenerateMesh(data.NoiseMap, HeightCurve, HeightCtrl, LODLevel));

            if (PerformanceHub.Instance.EnablePerformanceLog && sw != null)
            {
                sw.Stop();
                PLog.LogTiming("UniTask", "MeshData计算", sw.ElapsedMilliseconds);
            }

            return meshData;
        }

        #endregion

        #region 配置生成器 (工厂方法)

        /// <summary>
        ///     获取当前地图生成配置
        /// </summary>
        public MapGenerationConfig GetMapGenerationConfig()
        {
            return new MapGenerationConfig
            {
                Width = MapChunkSize,
                Height = MapChunkSize,
                Scale = Scale,
                Seed = Seed,
                LevelCount = LevelCount,
                AmplitudePower = AmplitudePower,
                FrequencyPower = FrequencyPower,
                Offset = Offset,
                TerrainDatas = TerrainDatas
            };
        }

        /// <summary>
        ///     获取当前网格生成配置
        /// </summary>
        public MeshGenerationConfig GetMeshGenerationConfig()
        {
            return new MeshGenerationConfig
            {
                HeightCurve = HeightCurve,
                HeightCtrl = HeightCtrl,
                LODLevel = LODLevel
            };
        }

        /// <summary>
        ///     创建当前配置的生成策略
        /// </summary>
        public IChunkGenerationStrategy CreateStrategy()
        {
            return ChunkGenerationStrategyFactory.Create(GenerationStrategy,
                PerformanceHub.Instance.EnablePerformanceLog);
        }

        #endregion

        #region 向后兼容接口

        public MapData CalculateMapData()
        {
            var noises = PerlinNoise.GetNoiseMap(MapChunkSize, MapChunkSize, Scale, Seed, LevelCount, AmplitudePower,
                FrequencyPower,
                Offset);

            var colors = new Color[MapChunkSize * MapChunkSize];
            if (DrawMode == EDrawMode.Color || DrawMode == EDrawMode.Height)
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
            else if (DrawMode == EDrawMode.Noise)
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