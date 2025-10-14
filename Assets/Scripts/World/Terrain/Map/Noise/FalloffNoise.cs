#region

using UnityEngine;

#endregion

namespace World.Terrain
{
    public static class FalloffNoise
    {
        public static float[,] Falloff(int size)
        {
            float[,] map = new float[size, size];

            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    float x = i / (float)size * 2 - 1;
                    float y = j / (float)size * 2 - 1;

                    float value = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                    map[i, j] = value * MapGenerator.Instance.FalloffCtrl;
                }
            }

            return map;
        }
    }
}