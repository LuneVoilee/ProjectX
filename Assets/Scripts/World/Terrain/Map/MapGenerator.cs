#region

using System;
using Sirenix.OdinInspector;
using Tools.Attribute;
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

    public class MapGenerator : SerializedMonoBehaviour
    {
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

        [Required] private MapDrawer Drawer;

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

        [BoxGroup("生成")]
        [Button("生成地图", ButtonStyle.Box)]
        public void UpdateMap()
        {
            if (!gameObject.TryGetComponent(out Drawer))
            {
                Debug.LogError("请添加NoiseDrawer组件");
            }

            var noises = PerlinNoise.GetNoiseMap(MapChunkSize, MapChunkSize, Scale, Seed, LevelCount, AmplitudePower,
                FrequencyPower,
                Offset);

            Drawer.DrawMap(EDrawMode, noises, TerrainDatas, HeightCurve, HeightCtrl, LODLevel);
        }


        private void OnValueChanged()
        {
            UpdateMap();
        }
    }
}