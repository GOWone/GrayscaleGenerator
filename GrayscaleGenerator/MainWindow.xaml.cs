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

            var generator = new GrayscaleGen();

            // 示例1：生成10张256x256的随机噪点PNG图像
            var config1 = new GenerationConfig
            {
                Width = 1024,
                Height = 1024,
                Count = 4000,
                BitDepth = BitDepth.Bit8,
                OutputDirectory = "output_noise",
                FileNamePrefix = "gray8",
                Format = ImageFormat.Png,
                Mode = GrayscaleMode.HorizontalGradient,
            };
            Task.Run(() =>
            {

                generator.Generate(config1);
            });
        }
    }
}
