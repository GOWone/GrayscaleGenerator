using System.Drawing.Imaging;

namespace GrayscaleGenerator
{
    /// <summary>
    /// 图像生成配置
    /// </summary>
    public class GenerationConfig
    {
        public int Width { get; set; } = 512;
        public int Height { get; set; } = 512;
        public int Count { get; set; } = 1;
        public string OutputDirectory { get; set; } = "output";
        public string FileNamePrefix { get; set; } = "grayscale";
        public ImageFormat Format { get; set; } = ImageFormat.Png;

        public BitDepth BitDepth { get; set; } = BitDepth.Bit8;
        public GrayscaleMode Mode { get; set; } = GrayscaleMode.RandomNoise;
        public int Seed { get; set; } = -1; // -1表示使用随机种子

        public bool IncludeAlpha { get; set; } = false;
    }
}
