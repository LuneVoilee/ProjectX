#region

using System.Collections.Generic;
using UnityEngine;

#endregion

namespace World.Terrain.Pool
{
    /// <summary>
    ///     Chunk数据对象池 (单一职责原则 - SRP)
    ///     减少GC压力，提高性能
    /// </summary>
    public class ChunkDataPool
    {
        private readonly Stack<Color[]> m_ColorArrayPool = new();
        private readonly Stack<float[,]> m_NoiseArrayPool = new();
        private readonly Stack<Vector3[]> m_VertexArrayPool = new();
        private readonly Stack<Vector2[]> m_UVArrayPool = new();
        private readonly Stack<int[]> m_TriangleArrayPool = new();

        private readonly int m_MapSize;
        private readonly int m_MaxPoolSize;

        public ChunkDataPool(int mapSize, int maxPoolSize = 20)
        {
            m_MapSize = mapSize;
            m_MaxPoolSize = maxPoolSize;
        }

        #region 颜色数组池

        public Color[] RentColorArray()
        {
            if (m_ColorArrayPool.Count > 0)
            {
                return m_ColorArrayPool.Pop();
            }
            return new Color[m_MapSize * m_MapSize];
        }

        public void ReturnColorArray(Color[] array)
        {
            if (array == null || array.Length != m_MapSize * m_MapSize) return;
            if (m_ColorArrayPool.Count < m_MaxPoolSize)
            {
                System.Array.Clear(array, 0, array.Length);
                m_ColorArrayPool.Push(array);
            }
        }

        #endregion

        #region 噪声数组池

        public float[,] RentNoiseArray()
        {
            if (m_NoiseArrayPool.Count > 0)
            {
                return m_NoiseArrayPool.Pop();
            }
            return new float[m_MapSize, m_MapSize];
        }

        public void ReturnNoiseArray(float[,] array)
        {
            if (array == null || array.GetLength(0) != m_MapSize) return;
            if (m_NoiseArrayPool.Count < m_MaxPoolSize)
            {
                System.Array.Clear(array, 0, array.Length);
                m_NoiseArrayPool.Push(array);
            }
        }

        #endregion

        #region 顶点数组池

        public Vector3[] RentVertexArray(int size)
        {
            if (m_VertexArrayPool.Count > 0)
            {
                var array = m_VertexArrayPool.Pop();
                if (array.Length >= size) return array;
            }
            return new Vector3[size];
        }

        public void ReturnVertexArray(Vector3[] array)
        {
            if (array == null) return;
            if (m_VertexArrayPool.Count < m_MaxPoolSize)
            {
                System.Array.Clear(array, 0, array.Length);
                m_VertexArrayPool.Push(array);
            }
        }

        #endregion

        #region UV数组池

        public Vector2[] RentUVArray(int size)
        {
            if (m_UVArrayPool.Count > 0)
            {
                var array = m_UVArrayPool.Pop();
                if (array.Length >= size) return array;
            }
            return new Vector2[size];
        }

        public void ReturnUVArray(Vector2[] array)
        {
            if (array == null) return;
            if (m_UVArrayPool.Count < m_MaxPoolSize)
            {
                System.Array.Clear(array, 0, array.Length);
                m_UVArrayPool.Push(array);
            }
        }

        #endregion

        #region 三角形数组池

        public int[] RentTriangleArray(int size)
        {
            if (m_TriangleArrayPool.Count > 0)
            {
                var array = m_TriangleArrayPool.Pop();
                if (array.Length >= size) return array;
            }
            return new int[size];
        }

        public void ReturnTriangleArray(int[] array)
        {
            if (array == null) return;
            if (m_TriangleArrayPool.Count < m_MaxPoolSize)
            {
                System.Array.Clear(array, 0, array.Length);
                m_TriangleArrayPool.Push(array);
            }
        }

        #endregion

        /// <summary>
        ///     清空所有池
        /// </summary>
        public void Clear()
        {
            m_ColorArrayPool.Clear();
            m_NoiseArrayPool.Clear();
            m_VertexArrayPool.Clear();
            m_UVArrayPool.Clear();
            m_TriangleArrayPool.Clear();
        }

        /// <summary>
        ///     获取池统计信息
        /// </summary>
        public string GetPoolStats()
        {
            return $"Color: {m_ColorArrayPool.Count}, Noise: {m_NoiseArrayPool.Count}, " +
                   $"Vertex: {m_VertexArrayPool.Count}, UV: {m_UVArrayPool.Count}, " +
                   $"Triangle: {m_TriangleArrayPool.Count}";
        }
    }
}
