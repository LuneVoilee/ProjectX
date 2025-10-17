#region

using UnityEngine;

#endregion

namespace World.Map.Hex
{
    /// <summary>
    ///     六边形单元格 - 地图的最小逻辑单位
    ///     职责:存储单个六边形的所有游戏逻辑数据
    ///     注意:这是纯数据类,不包含任何渲染组件
    /// </summary>
    public class HexCell
    {
        /// <summary>
        ///     六边形坐标
        /// </summary>
        public HexCoordinates Coordinates { get; private set; }

        /// <summary>
        ///     世界空间位置(六边形中心点)
        /// </summary>
        public Vector3 Position { get; private set; }

        #region 省份与政治数据

        /// <summary>
        ///     所属省份ID (-1表示未分配)
        /// </summary>
        public int ProvinceID { get; set; } = -1;

        /// <summary>
        ///     所属国家ID (-1表示未分配)
        /// </summary>
        public int CountryID { get; set; } = -1;

        #endregion

        #region 资源数据

        /// <summary>
        ///     灵气值 (由噪声图生成)
        /// </summary>
        public float SpiritualEnergy { get; set; }

        /// <summary>
        ///     人口 (信众数量)
        /// </summary>
        public int Population { get; set; }

        /// <summary>
        ///     灵石产出(定时固定产出,受灵气影响)
        /// </summary>
        public float SpiritStoneYield { get; set; }

        #endregion

        #region 元素数据

        /// <summary>
        ///     六行元素类型
        ///     元素枚举待定义: 金、木、水、火、土、风等
        /// </summary>
        public int[] Elements { get; private set; } = new int[6];

        #endregion

        #region 地形数据

        /// <summary>
        ///     地形高度(从TerrainManager查询)
        /// </summary>
        public float TerrainHeight { get; set; }

        /// <summary>
        ///     是否可通行
        /// </summary>
        public bool IsWalkable { get; set; } = true;

        #endregion

        #region 邻居关系

        /// <summary>
        ///     六个方向的邻居单元格
        ///     索引对应HexConfig.Directions的方向
        /// </summary>
        private HexCell[] neighbors = new HexCell[6];

        /// <summary>
        ///     获取指定方向的邻居
        /// </summary>
        public HexCell GetNeighbor(int direction)
        {
            return neighbors[direction];
        }

        /// <summary>
        ///     设置指定方向的邻居(双向链接)
        /// </summary>
        public void SetNeighbor(int direction, HexCell neighbor)
        {
            neighbors[direction] = neighbor;
            // 双向链接:对方的相反方向也指向自己
            neighbor.neighbors[(direction + 3) % 6] = this;
        }

        #endregion

        #region 构造函数

        public HexCell(HexCoordinates coordinates)
        {
            Coordinates = coordinates;
            Position = coordinates.ToPosition();
        }

        public HexCell(int x, int z) : this(new HexCoordinates(x, z))
        {
        }

        #endregion

        #region 调试信息

        public override string ToString()
        {
            return $"HexCell {Coordinates} | Province:{ProvinceID} | Population:{Population}";
        }

        #endregion
    }
}
