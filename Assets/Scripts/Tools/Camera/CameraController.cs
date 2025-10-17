#region

using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

#endregion

namespace Tools.Camera
{
    /// <summary>
    /// 相机控制器，管理多个 Cinemachine 虚拟相机之间的切换
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        [Header("虚拟相机列表")]
        [Tooltip("所有可用的虚拟相机，通过索引或名称进行切换")]
        public List<CinemachineCamera> virtualCameras = new List<CinemachineCamera>();

        [Header("当前设置")]
        [Tooltip("默认激活的相机索引")]
        public int defaultCameraIndex = 0;

        private int m_CurrentCameraIndex = -1;
        private Dictionary<string, CinemachineCamera> m_CameraMap = new Dictionary<string, CinemachineCamera>();

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeCameras();
        }

        private void Start()
        {
            // 激活默认相机
            SwitchToCamera(defaultCameraIndex);
        }

        private void Update()
        {
            // 可以在这里添加自动切换逻辑或者监听输入
            HandleCameraSwitchInput();
        }

        #endregion

        #region Initialization

        private void InitializeCameras()
        {
            // 构建相机名称映射
            m_CameraMap.Clear();
            for (var i = 0; i < virtualCameras.Count; i++)
            {
                if (virtualCameras[i] != null)
                {
                    m_CameraMap[virtualCameras[i].gameObject.name] = virtualCameras[i];
                    // 初始时禁用所有相机
                    virtualCameras[i].Priority.Value = 0;
                }
            }
        }

        #endregion

        #region Camera Switching

        /// <summary>
        /// 切换到指定索引的相机
        /// </summary>
        public void SwitchToCamera(int index)
        {
            if (index < 0 || index >= virtualCameras.Count)
            {
                Debug.LogWarning($"CameraController: 无效的相机索引 {index}");
                return;
            }

            if (virtualCameras[index] == null)
            {
                Debug.LogWarning($"CameraController: 索引 {index} 的相机为空");
                return;
            }

            // 如果已经是当前相机，不需要切换
            if (m_CurrentCameraIndex == index)
                return;

            // 禁用之前的相机
            if (m_CurrentCameraIndex >= 0 && m_CurrentCameraIndex < virtualCameras.Count)
            {
                if (virtualCameras[m_CurrentCameraIndex] != null)
                {
                    virtualCameras[m_CurrentCameraIndex].Priority.Value = 0;
                }
            }

            // 激活新相机
            virtualCameras[index].Priority.Value = 10;
            m_CurrentCameraIndex = index;

            Debug.Log($"CameraController: 切换到相机 [{index}] {virtualCameras[index].gameObject.name}");
        }

        /// <summary>
        /// 通过相机名称切换
        /// </summary>
        public void SwitchToCamera(string cameraName)
        {
            if (m_CameraMap.TryGetValue(cameraName, out var camera))
            {
                var index = virtualCameras.IndexOf(camera);
                if (index >= 0)
                {
                    SwitchToCamera(index);
                }
            }
            else
            {
                Debug.LogWarning($"CameraController: 找不到名为 '{cameraName}' 的相机");
            }
        }

        /// <summary>
        /// 切换到下一个相机
        /// </summary>
        public void SwitchToNextCamera()
        {
            if (virtualCameras.Count == 0)
                return;

            var nextIndex = (m_CurrentCameraIndex + 1) % virtualCameras.Count;
            SwitchToCamera(nextIndex);
        }

        /// <summary>
        /// 切换到上一个相机
        /// </summary>
        public void SwitchToPreviousCamera()
        {
            if (virtualCameras.Count == 0)
                return;

            var previousIndex = m_CurrentCameraIndex - 1;
            if (previousIndex < 0)
                previousIndex = virtualCameras.Count - 1;

            SwitchToCamera(previousIndex);
        }

        #endregion

        #region Input Handling

        private void HandleCameraSwitchInput()
        {
            // 示例：使用数字键 1-9 切换相机
            for (var i = 0; i < Mathf.Min(virtualCameras.Count, 9); i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SwitchToCamera(i);
                }
            }

            // 使用方括号切换相机
            if (Input.GetKeyDown(KeyCode.LeftBracket))
            {
                SwitchToPreviousCamera();
            }

            if (Input.GetKeyDown(KeyCode.RightBracket))
            {
                SwitchToNextCamera();
            }
        }

        #endregion

        #region Public Getters

        /// <summary>
        /// 获取当前激活的相机
        /// </summary>
        public CinemachineCamera GetCurrentCamera()
        {
            if (m_CurrentCameraIndex >= 0 && m_CurrentCameraIndex < virtualCameras.Count)
            {
                return virtualCameras[m_CurrentCameraIndex];
            }

            return null;
        }

        /// <summary>
        /// 获取当前相机索引
        /// </summary>
        public int GetCurrentCameraIndex()
        {
            return m_CurrentCameraIndex;
        }

        #endregion
    }
}
