#region

using System;
using System.IO;
using System.Text;
using UnityEngine;

#endregion

namespace Setting
{
    /// <summary>
    ///     统一的性能分析接口
    ///     将性能日志输出到文件而不是Debug.Log
    /// </summary>
    public static class PLog
    {
        private static string s_LogFilePath;
        private static bool s_IsEnabled = true;
        private static readonly object s_LockObject = new object();
        private static StringBuilder s_BufferBuilder = new StringBuilder(1024);

        /// <summary>
        ///     初始化性能分析器
        /// </summary>
        /// <param name="fileName">日志文件名（不含路径）</param>
        /// <param name="enabled">是否启用</param>
        public static void Initialize(string fileName = "PerformanceLog.txt", bool enabled = true)
        {
            s_IsEnabled = enabled;

            if (!s_IsEnabled) return;

            // 使用 Report 目录
            string reportDir = Path.Combine(Application.dataPath, "Report");

            // 确保目录存在
            if (!Directory.Exists(reportDir))
            {
                Directory.CreateDirectory(reportDir);
            }

            // 生成带时间戳的文件名
            //string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            //string fileNameWithTimestamp = Path.GetFileNameWithoutExtension(fileName) +
            //"_" + timestamp +
            //Path.GetExtension(fileName);

            s_LogFilePath = Path.Combine(reportDir, Path.GetFileNameWithoutExtension(fileName));

            // 创建文件并写入头部信息
            try
            {
                lock (s_LockObject)
                {
                    using (StreamWriter writer = new StreamWriter(s_LogFilePath, true, Encoding.UTF8))
                    {
                        writer.WriteLine("=================================================");
                        writer.WriteLine("Performance Profiling Report");
                        writer.WriteLine($"Start Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                        writer.WriteLine($"Unity Version: {Application.unityVersion}");
                        writer.WriteLine($"Platform: {Application.platform}");
                        writer.WriteLine($"CPU Cores: {SystemInfo.processorCount}");
                        writer.WriteLine($"System Memory: {SystemInfo.systemMemorySize} MB");
                        writer.WriteLine("=================================================");
                        writer.WriteLine();
                    }
                }

                Debug.Log($"[PerformanceProfiler] 性能日志已初始化: {s_LogFilePath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[PerformanceProfiler] 初始化失败: {e.Message}");
                s_IsEnabled = false;
            }
        }

        /// <summary>
        ///     记录性能日志
        /// </summary>
        public static void Log(string message)
        {
            if (!s_IsEnabled) return;

            try
            {
                lock (s_LockObject)
                {
                    if (string.IsNullOrEmpty(s_LogFilePath))
                    {
                        Initialize();
                    }

                    using (StreamWriter writer = new StreamWriter(s_LogFilePath, true, Encoding.UTF8))
                    {
                        writer.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[PerformanceProfiler] 写入日志失败: {e.Message}");
            }
        }

        /// <summary>
        ///     记录带标签的性能日志
        /// </summary>
        public static void Log(string tag, string message)
        {
            Log($"[{tag}] {message}");
        }

        /// <summary>
        ///     记录耗时日志
        /// </summary>
        public static void LogTiming(string tag, string operation, long milliseconds)
        {
            Log(tag, $"{operation}耗时: {milliseconds}ms");
        }

        /// <summary>
        ///     记录分隔线
        /// </summary>
        public static void LogSeparator(string title = "")
        {
            if (!s_IsEnabled) return;

            string separator = string.IsNullOrEmpty(title)
                ? "------------------------------------------------"
                : $"---------- {title} ----------";

            Log(separator);
        }

        public static void ClearLogFile()
        {
            var reportDir = Path.Combine(Application.dataPath, "Report");
            var path = Path.Combine(reportDir, Path.GetFileNameWithoutExtension(PerformanceHub.Instance.LogFileName));
            File.Delete(path);
        }

        /// <summary>
        ///     刷新并关闭日志
        /// </summary>
        public static void Shutdown()
        {
            if (!s_IsEnabled) return;

            try
            {
                lock (s_LockObject)
                {
                    using (StreamWriter writer = new StreamWriter(s_LogFilePath, true, Encoding.UTF8))
                    {
                        writer.WriteLine();
                        writer.WriteLine("=================================================");
                        writer.WriteLine($"End Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                        writer.WriteLine("=================================================");
                    }

                    Debug.Log($"[PerformanceProfiler] 性能日志已保存: {s_LogFilePath}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[PerformanceProfiler] 关闭日志失败: {e.Message}");
            }
        }

        /// <summary>
        ///     启用/禁用性能分析
        /// </summary>
        public static void SetEnabled(bool enabled)
        {
            s_IsEnabled = enabled;
        }
    }
}