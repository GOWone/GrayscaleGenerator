using System;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using System.Windows;

namespace GrayscaleGenerator
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            //var generator = new GrayscaleGen();

            //// 示例1：生成10张256x256的随机噪点PNG图像
            //var config1 = new GenerationConfig
            //{
            //    Width = 1024,
            //    Height = 1024,
            //    Count = 4000,
            //    BitDepth = BitDepth.Bit8,
            //    OutputDirectory = "output_noise",
            //    FileNamePrefix = "gray8",
            //    Format = ImageFormat.Png,
            //    Mode = GrayscaleMode.HorizontalGradient,
            //};
            //Task.Run(() =>
            //{

            //    generator.Generate(config1);
            //});
            this.SystemMonitorInit();
        }

        private void SystemMonitorInit()
        {
            var monitor = new SystemMonitor();

            //Console.WriteLine("按任意键开始监控，按Q退出...");
            //Console.ReadKey();


            Console.WriteLine("=== 系统资源监控 ===");
            Console.WriteLine($"时间: {DateTime.Now:HH:mm:ss}");
            Console.WriteLine(new string('-', 40));

            var usage = monitor.GetResourceUsage();
            Console.WriteLine(usage);

            // 详细内存信息
            Console.WriteLine("\n--- 内存详情 ---");
            Console.WriteLine($"工作集(物理): {usage.MemoryUsage.WorkingSetMB} MB");
            Console.WriteLine($"私有内存: {usage.MemoryUsage.PrivateMemoryMB} MB");
            Console.WriteLine($"虚拟内存: {usage.MemoryUsage.VirtualMemoryMB} MB");
            Console.WriteLine($"托管内存: {usage.MemoryUsage.ManagedMemoryMB} MB");

            // GPU详情
            if (usage.GpuMemoryUsage.IsAvailable)
            {
                Console.WriteLine("\n--- GPU详情 ---");
                Console.WriteLine($"总显存: {usage.GpuMemoryUsage.TotalMB} MB");
                Console.WriteLine($"已用显存: {usage.GpuMemoryUsage.UsedMB} MB");
                Console.WriteLine($"空闲显存: {usage.GpuMemoryUsage.FreeMB} MB");
            }


            monitor.Dispose();
        }
    }
}
