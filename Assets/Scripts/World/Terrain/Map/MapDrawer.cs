#region

using Sirenix.OdinInspector;
using Tools.Extensions;
using UnityEngine;

#endregion

namespace World.Terrain
{
    public class MapDrawer : SerializedMonoBehaviour
    {
        private MeshRenderer TextureRenderer;

        private MeshFilter MeshFilter;

        public void DrawMap
        (
            DrawMode EDrawMode, float[,] noises, TerrainData[] TerrainDatas,
            AnimationCurve heightCurve, float heightCtrl, int lodLevel
        )
        {
            if (!gameObject.TryGetComponentInChildren(out TextureRenderer))
            {
                Debug.Log("请添加Renderer组件");
            }

            if (!gameObject.TryGetComponentInChildren(out MeshFilter))
            {
                Debug.Log("请添加MeshFilter组件");
            }

            var width = noises.GetLength(0);
            var height = noises.GetLength(1);
            var texture = new Texture2D(width, height);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Repeat;
            var colors = new Color[width * height];

            switch (EDrawMode)
            {
                case DrawMode.Color:
                    for (var h = 0; h < height; h++)
                    {
                        for (var w = 0; w < width; w++)
                        {
                            var terrainHeight = noises[w, h];
                            colors[w + width * h] = SelectColor(terrainHeight, TerrainDatas);
                        }
                    }

                    break;

                case DrawMode.Noise:
                    for (var h = 0; h < height; h++)
                    {
                        for (var w = 0; w < width; w++)
                        {
                            colors[w + width * h] = Color.Lerp(Color.black, Color.white,
                                noises[w, h]);
                        }
                    }

                    break;

                case DrawMode.Height:
                    var meshData = MeshGenerator.Generate(noises, heightCurve, heightCtrl, lodLevel);
                    var mesh = meshData.ToMesh();

                    MeshFilter.mesh = mesh;

                    for (var h = 0; h < height; h++)
                    {
                        for (var w = 0; w < width; w++)
                        {
                            var terrainHeight = noises[w, h];
                            colors[w + width * h] = SelectColor(terrainHeight, TerrainDatas);
                        }
                    }

                    break;
            }

            texture.SetPixels(colors);
            texture.Apply();

            TextureRenderer.sharedMaterial.mainTexture = texture;
            TextureRenderer.transform.localScale = new Vector3(width, 1, height);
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
    }
}