#region

using Sirenix.OdinInspector;
using Tools.Attribute;
using UnityEngine;
using World.Terrain;

#endregion

public class TerrainGenerator : SerializedMonoBehaviour
{
    [LabelText("宽度")] [AutoMin(1)] public int Width;

    [LabelText("长度")] [AutoMin(1)] public int Height;

    [LabelText("缩放")] [AutoMin(0)] public float Scale;

    [LabelText("振幅调整")] [Range(0, 1)] public float AmplitudePower;

    [LabelText("频率调整")] [AutoMin(1)] public float FrequencyPower;

    [LabelText("分型层数")] [AutoMin(1)] public int LevelCount;

    [LabelText("种子参数")] public int Seed;

    [LabelText("偏移")] public Vector2 Offset;

    [Required] private TextureDrawer Drawer;

    private void Awake()
    {
    }


    private void Start()
    {
    }

    // Update is called once per frame
    private void Update()
    {
    }

    public void AutoClampFields()
    {
        AutoClampUtility.ClampFields(this);
    }

    protected void OnValidate()
    {
        AutoClampFields();

        UpdateTexture();
    }

    [Button("更新纹理", ButtonStyle.Box)]
    public void UpdateTexture()
    {
        if (!gameObject.TryGetComponent(out Drawer))
        {
            Debug.LogError("请添加NoiseDrawer组件");
        }

        var noises = PerlinNoise.Get(Width, Height, Scale, Seed, LevelCount, AmplitudePower, FrequencyPower, Offset);

        Drawer.UpdateTexture(noises);
    }
}