#region

using System;
using Sirenix.OdinInspector;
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
        Color
    }

    [Serializable]
    public struct TerrainData
    {
        public TerrainType ETerrain;
        public Color Color;
        public float MaxHeight;
    }

    public class TextureDrawer : SerializedMonoBehaviour
    {
        public TerrainData[] TerrainDatas = { };
        public DrawMode EDrawMode;
        private Renderer TextureRenderer;


        public void UpdateTexture(float[,] noises)
        {
            if (!gameObject.TryGetComponentInChildren(out TextureRenderer))
            {
                Debug.LogError("请添加Renderer组件");
            }

            var width = noises.GetLength(0);
            var height = noises.GetLength(1);
            var texture = new Texture2D(width, height);
            var colors = new Color[width * height];

            switch (EDrawMode)
            {
                case DrawMode.Color:
                    for (var w = 0; w < width; w++)
                    {
                        for (var h = 0; h < height; h++)
                        {
                            var terrainHeight = noises[w, h];
                            colors[w * height + h] = SelectColor(terrainHeight);
                        }
                    }

                    break;
                case DrawMode.Noise:
                    for (var w = 0; w < width; w++)
                    {
                        for (var h = 0; h < height; h++)
                        {
                            colors[w * height + h] = Color.Lerp(Color.black, Color.white,
                                noises[w, h]);
                        }
                    }

                    break;
            }

            texture.SetPixels(colors);
            texture.Apply();

            TextureRenderer.sharedMaterial.mainTexture = texture;
            TextureRenderer.transform.localScale = new Vector3(width, 1, height);
        }

        private Color SelectColor(float terrainHeight)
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
    }
}