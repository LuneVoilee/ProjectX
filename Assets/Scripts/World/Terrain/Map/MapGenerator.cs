#region

using System;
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
        Height,
        Falloff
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
        public float[,] HeightMap;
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

        [BoxGroup("噪声设置")] [LabelText("噪声分布平滑度")] [Range(1, 2)] [OnValueChanged("OnValueChanged")]
        public float SmoothCtrl;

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


        [BoxGroup("衰减设置")] [LabelText("是否开启")] [OnValueChanged("OnValueChanged")]
        public bool EnableFalloff;

        [BoxGroup("衰减设置")]
        [LabelText("衰减控制")]
        [ShowIf("@DrawMode == EDrawMode.Falloff || EnableFalloff")]
        [Range(0, 5)]
        [OnValueChanged("OnValueChanged")]
        public float FalloffCtrl;

        /*[BoxGroup("衰减设置")]
        [LabelText("衰减曲线")]
        [ShowIf("@DrawMode == EDrawMode.Falloff || EnableFalloff")]
        [OnValueChanged("OnValueChanged")]
        public AnimationCurve FallOffCurve;*/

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

            var mapData = CalculateMapDataInEditor();

            MapHelper.DrawTextureInEditor(meshRenderer, mapData.ColorMap);
            if (DrawMode == EDrawMode.Height)
            {
                MapHelper.DrawMesh(filter, mapData.HeightMap, HeightCurve, HeightCtrl, LODLevel);
            }
        }

        public MapData CalculateMapDataInEditor()
        {
            var noises = PerlinNoise.GetNoiseMap(MapChunkSize, MapChunkSize, Scale, Seed, LevelCount, AmplitudePower,
                FrequencyPower,
                SmoothCtrl, Offset);

            if (EnableFalloff)
            {
                MapHelper.ApplyFalloff(noises);
            }

            var colors = new Color[MapChunkSize * MapChunkSize];
            if (DrawMode == EDrawMode.Color || DrawMode == EDrawMode.Height)
            {
                for (var h = 0; h < MapChunkSize; h++)
                {
                    for (var w = 0; w < MapChunkSize; w++)
                    {
                        var terrainHeight = noises[w, h];
                        colors[w + MapChunkSize * h] = MapHelper.SelectColor(terrainHeight, TerrainDatas);
                    }
                }
            }

            else if (DrawMode == EDrawMode.Noise || DrawMode == EDrawMode.Falloff)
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
                HeightMap = noises,
            };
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
                SmoothCtrl = SmoothCtrl,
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
            return ChunkGenerationStrategyFactory.Create(GenerationStrategy);
        }

        #endregion
    }
}