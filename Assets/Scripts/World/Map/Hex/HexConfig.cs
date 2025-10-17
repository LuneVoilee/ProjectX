#region

using UnityEngine;

#endregion

namespace World.Map.Hex
{
    /// <summary>
    ///     六边形网格的配置
    ///     定义六边形的尺寸、角点位置等基础几何参数
    ///
    ///     重要：Hex与地形顶点降采样对应
    ///     - 地形顶点间距 = 1 Unity单位
    ///     - 每N×N个顶点对应1个Hex（N=SampleStep，默认4）
    ///     - Hex外半径固定为 0.5（视觉大小，实际代表区域为N×N）
    ///     - 例如: SampleStep=4时，1个Hex代表4×4=16个顶点的区域
    /// </summary>
    public static class HexConfig
    {
        /// <summary>
        ///     六边形外半径(中心到角点的距离)
        ///     固定为0.5，使得相邻Hex中心距离为1，与地形顶点间距匹配
        /// </summary>
        public const float OuterRadius = 0.5f;

        /// <summary>
        ///     六边形内半径(中心到边中点的距离)
        ///     计算公式: innerRadius = outerRadius * √3/2 ≈ 0.433
        /// </summary>
        public const float InnerRadius = OuterRadius * 0.866025404f;

        /// <summary>
        ///     六边形的六个角点位置(顺时针,从正上方开始)
        ///     注意:使用XZ平面,因为Unity的地面是XZ平面
        ///     最后一个角点重复第一个,方便循环遍历
        /// </summary>
        public static readonly Vector3[] Corners =
        {
            new Vector3(0f, 0f, OuterRadius),                    // 0: 正上
            new Vector3(InnerRadius, 0f, 0.5f * OuterRadius),    // 1: 右上
            new Vector3(InnerRadius, 0f, -0.5f * OuterRadius),   // 2: 右下
            new Vector3(0f, 0f, -OuterRadius),                   // 3: 正下
            new Vector3(-InnerRadius, 0f, -0.5f * OuterRadius),  // 4: 左下
            new Vector3(-InnerRadius, 0f, 0.5f * OuterRadius),   // 5: 左上
            new Vector3(0f, 0f, OuterRadius)                     // 6: 重复第一个角点
        };

        /// <summary>
        ///     六个方向的单位向量(用于邻居查找)
        /// </summary>
        public static readonly HexCoordinates[] Directions =
        {
            new HexCoordinates(0, 1),   // 北
            new HexCoordinates(1, 0),   // 东北
            new HexCoordinates(1, -1),  // 东南
            new HexCoordinates(0, -1),  // 南
            new HexCoordinates(-1, 0),  // 西南
            new HexCoordinates(-1, 1)   // 西北
        };
    }
}
