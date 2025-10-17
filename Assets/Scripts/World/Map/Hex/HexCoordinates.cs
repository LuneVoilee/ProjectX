#region

using System;
using UnityEngine;

#endregion

namespace World.Map.Hex
{
    /// <summary>
    ///     六边形立方体坐标系统
    ///     使用三维坐标(X, Y, Z)表示,满足约束: X + Y + Z = 0
    ///     只存储X和Z,Y可以动态计算
    /// </summary>
    [Serializable]
    public struct HexCoordinates : IEquatable<HexCoordinates>
    {
        [SerializeField] private int x, z;

        public int X => x;
        public int Z => z;

        /// <summary>
        ///     Y坐标通过X和Z计算得出
        /// </summary>
        public int Y => -x - z;

        public HexCoordinates(int x, int z)
        {
            this.x = x;
            this.z = z;
        }

        /// <summary>
        ///     从偏移坐标(Offset Coordinates)创建
        ///     偏移坐标是常见的行列表示方式,但在六边形中需要转换
        /// </summary>
        public static HexCoordinates FromOffsetCoordinates(int x, int z)
        {
            // 抵消每行的水平偏移,得到轴向坐标
            return new HexCoordinates(x - z / 2, z);
        }

        /// <summary>
        ///     从世界坐标转换为六边形坐标
        ///     这是最核心的转换函数,用于射线检测等功能
        /// </summary>
        public static HexCoordinates FromPosition(Vector3 position)
        {
            // 1. 计算浮点坐标
            float x = position.x / (HexConfig.InnerRadius * 2f);
            float y = -x;

            // 2. 考虑Z方向的偏移
            float offset = position.z / (HexConfig.OuterRadius * 3f);
            x -= offset;
            y -= offset;

            // 3. 转换为整数坐标
            int iX = Mathf.RoundToInt(x);
            int iY = Mathf.RoundToInt(y);
            int iZ = Mathf.RoundToInt(-x - y);

            // 4. 修正舍入误差
            // 由于X + Y + Z = 0的约束,三个坐标不可能同时完美舍入
            // 需要重新计算舍入误差最大的那个坐标
            if (iX + iY + iZ != 0)
            {
                float dX = Mathf.Abs(x - iX);
                float dY = Mathf.Abs(y - iY);
                float dZ = Mathf.Abs(-x - y - iZ);

                if (dX > dY && dX > dZ)
                {
                    iX = -iY - iZ;
                }
                else if (dZ > dY)
                {
                    iZ = -iX - iY;
                }
            }

            return new HexCoordinates(iX, iZ);
        }

        /// <summary>
        ///     转换为世界坐标(六边形中心点)
        /// </summary>
        public Vector3 ToPosition()
        {
            float x = (X + Z * 0.5f) * (HexConfig.InnerRadius * 2f);
            float z = Z * (HexConfig.OuterRadius * 1.5f);
            return new Vector3(x, 0f, z);
        }

        /// <summary>
        ///     计算两个六边形之间的距离(以六边形为单位)
        /// </summary>
        public int DistanceTo(HexCoordinates other)
        {
            return (Mathf.Abs(X - other.X) + Mathf.Abs(Y - other.Y) + Mathf.Abs(Z - other.Z)) / 2;
        }

        /// <summary>
        ///     获取指定方向的邻居坐标
        /// </summary>
        public HexCoordinates GetNeighbor(int direction)
        {
            HexCoordinates offset = HexConfig.Directions[direction];
            return new HexCoordinates(X + offset.X, Z + offset.Z);
        }

        #region 相等性比较和哈希

        public bool Equals(HexCoordinates other)
        {
            return x == other.x && z == other.z;
        }

        public override bool Equals(object obj)
        {
            return obj is HexCoordinates other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(x, z);
        }

        public static bool operator ==(HexCoordinates left, HexCoordinates right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(HexCoordinates left, HexCoordinates right)
        {
            return !left.Equals(right);
        }

        public static HexCoordinates operator +(HexCoordinates a, HexCoordinates b)
        {
            return new HexCoordinates(a.X + b.X, a.Z + b.Z);
        }

        public static HexCoordinates operator -(HexCoordinates a, HexCoordinates b)
        {
            return new HexCoordinates(a.X - b.X, a.Z - b.Z);
        }

        #endregion

        #region 字符串表示

        public override string ToString()
        {
            return $"({X}, {Y}, {Z})";
        }

        /// <summary>
        ///     用于UI显示的多行格式
        /// </summary>
        public string ToStringOnSeparateLines()
        {
            return $"{X}\n{Y}\n{Z}";
        }

        #endregion
    }
}
