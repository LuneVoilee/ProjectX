#region

using UnityEngine;

#endregion

namespace Tools.Extensions
{
    public static class BoundsExtensions
    {
        public static Vector3 GetRandomPosition(this Bounds bounds)
        {
            var min = bounds.min;
            var max = bounds.max;

            var randomX = Random.Range(min.x, max.x);
            var randomY = Random.Range(min.y, max.y);
            var randomZ = Random.Range(min.z, max.z);

            return new Vector3(randomX, randomY, randomZ);
        }
    }
}