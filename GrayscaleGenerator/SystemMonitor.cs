/***********************************************************************************************
 * Copyright(c)  2016-2026 LANScientific co., ltd.  All rights reserved. / Confidential
 * 
 * File Infomation:
 *      Class Name : SystemMonitor
 *      Description : class description
 *      Author : ChenYa
 *      Create Date : 2026/3/3 16:34:00
 * 
 * Revision Record:
 *      1.Create this file at 2026/3/3 16:34:00 by ChenYa.
 ***********************************************************************************************/
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace GrayscaleGenerator
{
    public class SystemMonitor
    {
        // ========== CPU 相关 ==========
        private PerformanceCounter _cpuCounter;
        private DateTime _lastCpuTime;
        private TimeSpan _lastTotalProcessorTime;

        // ========== GPU 相关 (NVIDIA) ==========
        [DllImport("nvml.dll", EntryPoint = "nvmlInit_v2")]
        private static extern int nvmlInit();

        [DllImport("nvml.dll", EntryPoint = "nvmlShutdown")]
        private static extern int nvmlShutdown();

        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetCount")]
        private static extern int nvmlDeviceGetCount(out uint deviceCount);

        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetHandleByIndex")]
        private static extern int nvmlDeviceGetHandleByIndex(uint index, out IntPtr device);

        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetMemoryInfo")]
        private static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out NvmlMemory memory);

        [StructLayout(LayoutKind.Sequential)]
        private struct NvmlMemory
        {
            public ulong Total;
            public ulong Free;
            public ulong Used;
        }

        private bool _nvmlInitialized = false;

        public SystemMonitor()
        {
            InitializeCpuCounter();
            InitializeGpu();
        }

        /// <summary>
        /// 初始化CPU计数器
        /// </summary>
        private void InitializeCpuCounter()
        {
            try
            {
                var process = Process.GetCurrentProcess();
                _lastCpuTime = DateTime.Now;
                _lastTotalProcessorTime = process.TotalProcessorTime;

                // 使用进程的CPU计数器
                _cpuCounter = new PerformanceCounter(
                    "Process",
                    "% Processor Time",
                    process.ProcessName,
                    true
                );
                // 首次读取总是0，需要先调用一次
                _cpuCounter.NextValue();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CPU计数器初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 初始化NVIDIA GPU (NVML)
        /// </summary>
        private void InitializeGpu()
        {
            try
            {
                int result = nvmlInit();
                if (result == 0)
                {
                    _nvmlInitialized = true;
                    Console.WriteLine("NVML初始化成功");
                }
            }
            catch (DllNotFoundException)
            {
                Console.WriteLine("未找到nvml.dll，请确保已安装NVIDIA驱动");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GPU初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取当前程序的系统资源使用情况
        /// </summary>
        public ResourceUsage GetResourceUsage()
        {
            return new ResourceUsage
            {
                CpuUsage = GetCpuUsage(),
                MemoryUsage = GetMemoryUsage(),
                GpuMemoryUsage = GetGpuMemoryUsage()
            };
        }

        /// <summary>
        /// 获取当前进程CPU使用率 (%)
        /// </summary>
        private double GetCpuUsage()
        {
            try
            {
                var process = Process.GetCurrentProcess();
                var currentTime = DateTime.Now;
                var currentProcessorTime = process.TotalProcessorTime;

                // 计算时间差
                var timeDiff = (currentTime - _lastCpuTime).TotalMilliseconds;
                var cpuTimeDiff = (currentProcessorTime - _lastTotalProcessorTime).TotalMilliseconds;

                // 更新上次记录
                _lastCpuTime = currentTime;
                _lastTotalProcessorTime = currentProcessorTime;

                if (timeDiff <= 0) return 0;

                // CPU使用率 = (进程CPU时间 / 实际经过时间) / 处理器核心数 * 100
                var cpuUsage = (cpuTimeDiff / timeDiff) / Environment.ProcessorCount * 100;

                // 使用PerformanceCounter作为备选/验证
                if (_cpuCounter != null)
                {
                    // 注意：PerformanceCounter需要间隔采样，这里结合两种方式
                    var counterValue = _cpuCounter.NextValue() / Environment.ProcessorCount;
                    if (counterValue > 0) return Math.Round(counterValue, 2);
                }

                return Math.Round(Math.Max(0, Math.Min(100, cpuUsage)), 2);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取CPU使用率失败: {ex.Message}");
                return -1;
            }
        }

        /// <summary>
        /// 获取当前进程内存使用情况
        /// </summary>
        private MemoryInfo GetMemoryUsage()
        {
            try
            {
                var process = Process.GetCurrentProcess();
                process.Refresh(); // 刷新进程信息

                // 工作集内存（物理内存）
                var workingSet = process.WorkingSet64;
                // 私有内存（提交大小）
                var privateMemory = process.PrivateMemorySize64;
                // 虚拟内存
                var virtualMemory = process.VirtualMemorySize64;
                // 托管内存（GC）
                var managedMemory = GC.GetTotalMemory(false);

                return new MemoryInfo
                {
                    WorkingSetMB = BytesToMB(workingSet),
                    PrivateMemoryMB = BytesToMB(privateMemory),
                    VirtualMemoryMB = BytesToMB(virtualMemory),
                    ManagedMemoryMB = BytesToMB(managedMemory),
                    TotalUsedMB = BytesToMB(workingSet) // 主要关注物理内存占用
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取内存使用失败: {ex.Message}");
                return new MemoryInfo();
            }
        }

        /// <summary>
        /// 获取GPU显存使用情况 (NVIDIA)
        /// </summary>
        private GpuMemoryInfo GetGpuMemoryUsage()
        {
            var info = new GpuMemoryInfo();

            if (!_nvmlInitialized)
            {
                info.Error = "NVML未初始化";
                return info;
            }

            try
            {
                uint deviceCount;
                if (nvmlDeviceGetCount(out deviceCount) != 0 || deviceCount == 0)
                {
                    info.Error = "未找到NVIDIA GPU";
                    return info;
                }

                // 获取第一个GPU的信息（多GPU可扩展）
                IntPtr device;
                if (nvmlDeviceGetHandleByIndex(0, out device) != 0)
                {
                    info.Error = "无法获取GPU句柄";
                    return info;
                }

                NvmlMemory memory;
                if (nvmlDeviceGetMemoryInfo(device, out memory) == 0)
                {
                    info.TotalMB = BytesToMB((long)memory.Total);
                    info.UsedMB = BytesToMB((long)memory.Used);
                    info.FreeMB = BytesToMB((long)memory.Free);
                    info.UsagePercent = Math.Round((double)memory.Used / memory.Total * 100, 2);
                    info.IsAvailable = true;
                }
                else
                {
                    info.Error = "无法获取显存信息";
                }
            }
            catch (Exception ex)
            {
                info.Error = $"GPU查询异常: {ex.Message}";
            }

            return info;
        }

        /// <summary>
        /// 使用WMI获取更详细的系统信息（备选方案）
        /// </summary>
        public void GetDetailedInfoByWMI()
        {
            try
            {
                // CPU信息
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_PerfFormattedData_PerfProc_Process WHERE Name='" +
                    Process.GetCurrentProcess().ProcessName + "'"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        var percentProcessorTime = obj["PercentProcessorTime"];
                        Console.WriteLine($"WMI CPU使用率: {percentProcessorTime}%");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WMI查询失败: {ex.Message}");
            }
        }

        private double BytesToMB(long bytes)
        {
            return Math.Round(bytes / (1024.0 * 1024.0), 2);
        }

        public void Dispose()
        {
            _cpuCounter?.Dispose();
            if (_nvmlInitialized)
            {
                nvmlShutdown();
            }
        }
    }

    // ========== 数据模型 ==========

    public class ResourceUsage
    {
        public double CpuUsage { get; set; } // CPU使用率 %
        public MemoryInfo MemoryUsage { get; set; }
        public GpuMemoryInfo GpuMemoryUsage { get; set; }

        public override string ToString()
        {
            return $"CPU: {CpuUsage}%\n" +
                   $"内存: {MemoryUsage.TotalUsedMB} MB (工作集)\n" +
                   $"显存: {(GpuMemoryUsage.IsAvailable ? $"{GpuMemoryUsage.UsedMB}/{GpuMemoryUsage.TotalMB} MB ({GpuMemoryUsage.UsagePercent}%)" : GpuMemoryUsage.Error)}";
        }
    }

    public class MemoryInfo
    {
        public double WorkingSetMB { get; set; }      // 物理内存
        public double PrivateMemoryMB { get; set; }   // 私有内存
        public double VirtualMemoryMB { get; set; }   // 虚拟内存
        public double ManagedMemoryMB { get; set; }   // .NET托管内存
        public double TotalUsedMB { get; set; }       // 总使用（推荐看这个）
    }

    public class GpuMemoryInfo
    {
        public bool IsAvailable { get; set; }
        public double TotalMB { get; set; }
        public double UsedMB { get; set; }
        public double FreeMB { get; set; }
        public double UsagePercent { get; set; }
        public string Error { get; set; }
    }
}
