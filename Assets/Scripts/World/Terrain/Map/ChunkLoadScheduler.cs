#region

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Setting;
using Sirenix.OdinInspector;
using UnityEngine;

#endregion

namespace World.Terrain
{
    /// <summary>
    ///     Chunk加载并发调度器
    ///     负责控制同时生成的Chunk数量，避免内存峰值过高
    ///     注意：
    ///     - 控制并发的Chunk生成数量
    ///     - 主要目的是限制内存占用和主线程压力
    /// </summary>
    public class ChunkLoadScheduler : MonoBehaviour
    {
        #region 单例

        public static ChunkLoadScheduler Instance
        {
            get
            {
                if (!s_Instance)
                {
                    s_Instance = FindFirstObjectByType<ChunkLoadScheduler>();
                    if (!s_Instance)
                    {
                        // 自动创建GameObject
                        var go = new GameObject("ChunkLoadScheduler");
                        s_Instance = go.AddComponent<ChunkLoadScheduler>();
                        DontDestroyOnLoad(go);
                    }
                }

                return s_Instance;
            }
        }

        private static ChunkLoadScheduler s_Instance;

        #endregion

        #region 配置参数

        [BoxGroup("并发设置")] [LabelText("启用并发控制")] [InfoBox("禁用后将不限制并发数，可能导致性能下降")]
        public bool EnableConcurrencyControl = true;

        [BoxGroup("并发设置")] [LabelText("手动设置并发数")] [InfoBox("启用后使用手动设置的值，否则根据CPU核心数自动计算")]
        public bool UseManualConcurrency;

        [BoxGroup("并发设置")]
        [LabelText("最大并发数")]
        [ShowIf("UseManualConcurrency")]
        [Range(1, 16)]
        [Tooltip("同时加载的Chunk数量")]
        public int ManualMaxConcurrency = 4;

        [BoxGroup("并发设置")]
        [LabelText("CPU核心系数")]
        [InfoBox("根据CPU核心数自动计算并发数")]
        [HideIf("UseManualConcurrency")]
        [Range(0.1f, 2.0f)]
        public float CpuCoreMultiplier = 0.5f;

        [BoxGroup("调试信息")]
        [LabelText("CPU核心数")]
        [ReadOnly]
        [ShowInInspector]
        public int CpuCoreCount { get; private set; }

        [BoxGroup("调试信息")]
        [LabelText("当前并发数")]
        [ReadOnly]
        [ShowInInspector]
        public int CurrentConcurrency => m_CurrentLoadingCount;

        [BoxGroup("调试信息")]
        [LabelText("最大允许并发数")]
        [ReadOnly]
        [ShowInInspector]
        public int MaxAllowedConcurrency { get; private set; }

        #endregion

        #region 内部状态

        // 当前正在加载的Chunk数量
        private int m_CurrentLoadingCount;


        // 信号量（用于UniTask）
        private SemaphoreSlim m_Semaphore;

        // 统计数据
        private int m_TotalLoadedCount;

        #endregion

        #region 生命周期

        private void Awake()
        {
            if (s_Instance != null && s_Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeScheduler();
        }

        private void OnDestroy()
        {
            m_Semaphore?.Dispose();
        }

        #endregion

        #region 初始化

        private void InitializeScheduler()
        {
            // 获取CPU核心数
            CpuCoreCount = SystemInfo.processorCount;

            // 计算最大并发数
            CalculateMaxConcurrency();

            // 初始化信号量
            m_Semaphore = new SemaphoreSlim(MaxAllowedConcurrency, MaxAllowedConcurrency);

            PLog.Log("ChunkLoadScheduler", $"初始化完成 - CPU核心数: {CpuCoreCount}, 最大并发数: {MaxAllowedConcurrency}");
        }

        private void CalculateMaxConcurrency()
        {
            if (UseManualConcurrency)
            {
                MaxAllowedConcurrency = ManualMaxConcurrency;
            }
            else
            {
                // 根据CPU核心数自动计算
                // 对于多核CPU，不是所有核心都用于Chunk生成
                MaxAllowedConcurrency = Mathf.Max(1, Mathf.RoundToInt(CpuCoreCount * CpuCoreMultiplier));
            }

            // 重新创建信号量（如果运行时修改了设置）
            if (m_Semaphore != null)
            {
                m_Semaphore.Dispose();
                m_Semaphore = new SemaphoreSlim(MaxAllowedConcurrency, MaxAllowedConcurrency);
            }
        }

        /// <summary>
        ///     在Inspector中修改参数时重新计算
        /// </summary>
        private void OnValidate()
        {
            if (Application.isPlaying && m_Semaphore != null)
            {
                CalculateMaxConcurrency();
            }
        }

        #endregion

        #region 公共API - UniTask模式

        /// <summary>
        ///     异步等待获取加载槽位（UniTask模式）
        /// </summary>
        public async UniTask<IDisposable> AcquireLoadSlotAsync()
        {
            if (!EnableConcurrencyControl)
            {
                return new EmptyToken();
            }

            await m_Semaphore.WaitAsync();
            Interlocked.Increment(ref m_CurrentLoadingCount);

            return new NormalToken(this);
        }

        /// <summary>
        ///     释放加载槽位（UniTask模式）
        /// </summary>
        private void UpdateSemaphoreAndCount()
        {
            Interlocked.Decrement(ref m_CurrentLoadingCount);
            Interlocked.Increment(ref m_TotalLoadedCount);
            m_Semaphore.Release();
        }

        #endregion

        #region 内部类型

        /// <summary>
        ///     加载槽位令牌（用于UniTask的using模式）
        /// </summary>
        private class NormalToken : IDisposable
        {
            private readonly ChunkLoadScheduler m_Scheduler;
            private bool m_Disposed;

            public NormalToken(ChunkLoadScheduler scheduler)
            {
                m_Scheduler = scheduler;
            }

            public void Dispose()
            {
                if (!m_Disposed)
                {
                    m_Scheduler.UpdateSemaphoreAndCount();
                    m_Disposed = true;
                }
            }
        }

        /// <summary>
        ///     空令牌（禁用并发控制时使用）
        /// </summary>
        private class EmptyToken : IDisposable
        {
            public void Dispose()
            {
                // 什么都不做
            }
        }

        #endregion
    }
}