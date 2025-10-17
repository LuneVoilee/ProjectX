#region

using UnityEngine;
using UnityEngine.EventSystems;

#endregion

namespace World.Map.Hex
{
    /// <summary>
    ///     六边形选择器 - 处理玩家与Hex网格的交互
    ///     职责:
    ///     1. 射线检测识别鼠标指向的Hex
    ///     2. 触发选择事件
    ///     3. 协调可视化反馈
    /// </summary>
    public class HexSelector : MonoBehaviour
    {
        [Header("依赖引用")]
        [Tooltip("主摄像机(自动获取)")]
        public Camera MainCamera;

        [Tooltip("网格可视化组件")]
        public HexGridVisualizer Visualizer;

        [Header("交互设置")]
        [Tooltip("射线检测层级")]
        public LayerMask RaycastLayer = -1; // 默认检测所有层

        [Tooltip("最大射线距离")]
        public float MaxRayDistance = 1000f;

        private HexCell currentHoveredCell;
        private HexCell currentSelectedCell;

        private void Awake()
        {
            if (MainCamera == null)
            {
                MainCamera = Camera.main;
            }
        }

        private void Update()
        {
            HandleHover();
            HandleClick();
        }

        /// <summary>
        ///     处理鼠标悬停
        /// </summary>
        private void HandleHover()
        {
            // 检测鼠标是否在UI上
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                ClearHover();
                return;
            }

            HexCell cell = GetCellUnderMouse();

            if (cell != currentHoveredCell)
            {
                currentHoveredCell = cell;
                OnHoverChanged(cell);
            }
        }

        /// <summary>
        ///     处理点击选择
        /// </summary>
        private void HandleClick()
        {
            if (Input.GetMouseButtonDown(0))
            {
                // 检测鼠标是否在UI上
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                HexCell cell = GetCellUnderMouse();
                if (cell != null)
                {
                    SelectCell(cell);
                }
            }
        }

        /// <summary>
        ///     获取鼠标指向的HexCell
        /// </summary>
        private HexCell GetCellUnderMouse()
        {
            Ray ray = MainCamera.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit, MaxRayDistance, RaycastLayer))
            {
                // 使用击中点的世界坐标查询Hex
                return HexGridManager.Instance.GetCellFromPosition(hit.point);
            }

            return null;
        }

        /// <summary>
        ///     选择Hex单元格
        /// </summary>
        public void SelectCell(HexCell cell)
        {
            if (cell == null) return;

            currentSelectedCell = cell;
            OnCellSelected(cell);

            Debug.Log($"[HexSelector] 选中: {cell}");
        }

        /// <summary>
        ///     清除悬停状态
        /// </summary>
        private void ClearHover()
        {
            if (currentHoveredCell != null)
            {
                currentHoveredCell = null;
                OnHoverChanged(null);
            }
        }

        #region 事件回调

        /// <summary>
        ///     悬停变化回调
        /// </summary>
        private void OnHoverChanged(HexCell cell)
        {
            // 这里可以触发可视化效果
            // 例如高亮边框、显示信息面板等
            if (cell != null)
            {
                Debug.Log($"[HexSelector] 悬停: {cell.Coordinates}");
            }
        }

        /// <summary>
        ///     选中回调
        /// </summary>
        private void OnCellSelected(HexCell cell)
        {
            // 触发可视化高亮
            if (Visualizer != null)
            {
                Visualizer.HighlightCell(cell);
            }

            // 这里可以触发其他游戏逻辑
            // 例如:打开省份编辑器、显示资源信息等
        }

        #endregion

        #region 公共接口

        /// <summary>
        ///     获取当前选中的Hex
        /// </summary>
        public HexCell GetSelectedCell()
        {
            return currentSelectedCell;
        }

        /// <summary>
        ///     获取当前悬停的Hex
        /// </summary>
        public HexCell GetHoveredCell()
        {
            return currentHoveredCell;
        }

        #endregion
    }
}
