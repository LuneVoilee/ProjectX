#region

using System;
using Sirenix.OdinInspector;
using TerrainData;
using Tools.Attribute;
using Tools.Extensions;
using UnityEngine;
using Debug = UnityEngine.Debug;

#endregion

namespace World.Map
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
        [BoxGroup("世界设置")] [LabelText("地图宽度")] public int MapWidth;
        [BoxGroup("世界设置")] [LabelText("地图高度")] public int MapHeight;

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

        [BoxGroup("Shader设置")] [LabelText("最小高度")]
        private float MinHeight;

        [BoxGroup("Shader设置")] [LabelText("最大高度")]
        private float MaxHeight;

        [BoxGroup("Shader设置")] [LabelText("材质")]
        private Material Material;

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

            SetShaderParameters();

            return new MapData
            {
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
                // 添加裙边：每边+1顶点，总共+2
                Width = MapChunkSize + 2,
                Height = MapChunkSize + 2,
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

        public void SetShaderParameters()
        {
            Material.SetFloat("minHeight", MinHeight);
            Material.SetFloat("maxHeight", MaxHeight);

            // 设置地形层数据到Shader
            int layerCount = Mathf.Min(TerrainDatas.Length, 8); // Shader中maxLayerCount=8
            Material.SetInt("layerCount", layerCount);

            // 准备数组数据
            Vector4[] baseColours = new Vector4[8];
            float[] baseStartHeights = new float[8];
            float[] baseBlends = new float[8];
            float[] baseColourStrength = new float[8];
            float[] baseTextureScales = new float[8];

            for (int i = 0; i < layerCount; i++)
            {
                Color c = TerrainDatas[i].Color;
                baseColours[i] = new Vector4(c.r, c.g, c.b, c.a);
                baseStartHeights[i] = TerrainDatas[i].MaxHeight;
                baseBlends[i] = 0.1f; // 默认混合值，可以后续添加到TerrainData中
                baseColourStrength[i] = 1.0f; // 默认纯色强度，可以后续添加到TerrainData中
                baseTextureScales[i] = 1.0f; // 默认纹理缩放，可以后续添加到TerrainData中
            }

            Material.SetVectorArray("baseColours", baseColours);
            Material.SetFloatArray("baseStartHeights", baseStartHeights);
            Material.SetFloatArray("baseBlends", baseBlends);
            Material.SetFloatArray("baseColourStrength", baseColourStrength);
            Material.SetFloatArray("baseTextureScales", baseTextureScales);
        }
    }
}