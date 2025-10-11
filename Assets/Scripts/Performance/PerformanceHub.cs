#region

using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Profiling;

#endregion

namespace Setting
{
    public class PerformanceHub : SerializedMonoBehaviour
    {
        public static PerformanceHub Instance
        {
            get
            {
                if (!m_Instance)
                {
                    m_Instance = FindFirstObjectByType<PerformanceHub>();
                }

                return m_Instance;
            }
        }

        private static PerformanceHub m_Instance;

        [Header("Profiler内存配置")] [SerializeField]
        private int GB = 1;

        [Header("性能分析日志配置")] [SerializeField] public bool EnablePerformanceLog = true;
        [SerializeField] public string LogFileName = "PerformanceLog.txt";

        [Button("清空对应文件")]
        public void ClearLogFile()
        {
            PLog.ClearLogFile();
        }

        void Awake()
        {
            ConfigureProfilerMemory();
            InitializePerformanceProfiler();
        }

        void ConfigureProfilerMemory()
        {
            Profiler.maxUsedMemory = 1024 * 1024 * 1024 * GB;
            Debug.Log($"Profiler最大内存设置为: {Profiler.maxUsedMemory / (1024 * 1024 * 1024)} GB");
        }

        void InitializePerformanceProfiler()
        {
            PLog.Initialize(LogFileName, EnablePerformanceLog);
        }

        void OnApplicationQuit()
        {
            PLog.Shutdown();
        }
    }
}