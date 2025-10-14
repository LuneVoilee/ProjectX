#region

using UnityEngine;
using Random = System.Random;

#endregion

namespace World.Terrain
{
    public static class PerlinNoise
    {
        //频率Frequency 振幅Amplitude
        public static float[,] GetNoiseMap
        (
            int width, int height, float scale,
            int seed,
            int levelCount,
            float amplitudePower,
            float frequencyPower,
            float smoothCtrl,
            Vector2 offset
        )
        {
            if (scale <= 0)
            {
                scale = 0.001f;
            }

            var seedRandom = new Random(seed);
            var seedOffsets = new Vector2[levelCount];

            for (var i = 0; i < levelCount; i++)
            {
                seedOffsets[i] = new Vector2(seedRandom.Next(-100000, 100000),
                    seedRandom.Next(-100000, 100000));
            }

            var noises = new float[width, height];


            //var minVal = float.MaxValue;
            //var maxVal = float.MinValue;

            var halfWidth = width / 2f;
            var halfHeight = height / 2f;

            var maxPossibleHeight = 0f;
            var amplitude0 = 1f;
            for (var i = 0; i < levelCount; i++)
            {
                maxPossibleHeight += amplitude0;
                amplitude0 *= amplitudePower;
            }

            for (var h = 0; h < height; h++)
            {
                for (var w = 0; w < width; w++)
                {
                    var amplitude = 1f;
                    var frequency = 1f;
                    var noiseValue = 0f;

                    for (var i = 0; i < levelCount; i++)
                    {
                        // offset 在坐标空间应用（受scale影响），seedOffsets 在噪声空间应用（不受scale影响）
                        // 这样既能保证 scale 正确工作，又能保证不同 chunk 之间无缝衔接
                        var sampleW = (w - halfWidth + offset.x) / scale * frequency + seedOffsets[i].x * frequency;
                        var sampleH = (h - halfHeight + offset.y) / scale * frequency + seedOffsets[i].y * frequency;

                        var currentNoise = Mathf.PerlinNoise(sampleW, sampleH);

                        noiseValue += currentNoise * amplitude;

                        frequency *= frequencyPower;
                        amplitude *= amplitudePower;
                    }

                    //maxVal = Mathf.Max(maxVal, noiseValue);
                    //minVal = Mathf.Min(minVal, noiseValue);

                    //归一化到0-1
                    var normalized = noiseValue / maxPossibleHeight;

                    // 公式：(x - 0.5) * contrast + 0.5
                    //效果：低于0.5的变得更小，高于0.5的变大
                    //目的：柏林噪声符合正态分布，这样可以让噪声更均匀地分布在[0,1]区间上
                    normalized = (normalized - 0.5f) * smoothCtrl + 0.5f;
                    normalized = Mathf.Clamp01(normalized);

                    noises[w, h] = normalized;
                }
            }

            return noises;
        }
    }
}