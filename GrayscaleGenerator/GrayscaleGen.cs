using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace GrayscaleGenerator
{
    public class GrayscaleGen
    {
        private Random _random;

        public void Generate(GenerationConfig config)
        {
            _random = config.Seed >= 0 ? new Random(config.Seed) : new Random();

            if (!Directory.Exists(config.OutputDirectory))
            {
                Directory.CreateDirectory(config.OutputDirectory);
            }

            Console.WriteLine($"开始生成 {config.Count} 张 {config.Width}x{config.Height} 图像...");
            Console.WriteLine($"位深度: {config.BitDepth}位, 模式: {config.Mode}, 格式: {config.Format}");

            for (int i = 0; i < config.Count; i++)
            {
                string fileName = $"{config.FileNamePrefix}_{i + 1:D4}.{GetExtension(config.Format)}";
                string filePath = Path.Combine(config.OutputDirectory, fileName);

                GenerateSingleImage(filePath, config);

                Console.WriteLine($"已生成: {fileName}");
            }

            Console.WriteLine($"完成！保存在: {Path.GetFullPath(config.OutputDirectory)}");
        }

        private void GenerateSingleImage(string filePath, GenerationConfig config)
        {
            switch (config.BitDepth)
            {
                case BitDepth.Bit8:
                    Generate8BitImage(filePath, config);
                    break;
                case BitDepth.Bit16:
                    Generate16BitImage(filePath, config);
                    break;
                case BitDepth.Bit24:
                    Generate24BitImage(filePath, config);
                    break;
                case BitDepth.Bit32:
                    Generate32BitImage(filePath, config);
                    break;
                default:
                    throw new ArgumentException("不支持的位深度");
            }
        }

        #region 8位灰度生成 (标准灰度图像)

        private void Generate8BitImage(string filePath, GenerationConfig config)
        {
            // 创建8位索引格式位图
            Bitmap bitmap = new Bitmap(config.Width, config.Height, PixelFormat.Format8bppIndexed);

            // 创建灰度调色板
            ColorPalette palette = bitmap.Palette;
            for (int i = 0; i < 256; i++)
            {
                palette.Entries[i] = Color.FromArgb(i, i, i);
            }
            bitmap.Palette = palette;

            // 填充像素数据
            BitmapData data = bitmap.LockBits(
                new Rectangle(0, 0, config.Width, config.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format8bppIndexed);

            try
            {
                int stride = data.Stride;
                byte[] pixels = new byte[stride * config.Height];

                for (int y = 0; y < config.Height; y++)
                {
                    for (int x = 0; x < config.Width; x++)
                    {
                        byte gray = CalculateGrayValue(x, y, config.Width, config.Height, config.Mode, 255);
                        pixels[y * stride + x] = gray;
                    }
                }

                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            SaveImage(bitmap, filePath, config.Format);
            bitmap.Dispose();
        }

        #endregion

        #region 16位灰度生成 (高动态范围)

        private void Generate16BitImage(string filePath, GenerationConfig config)
        {
            // 16位灰度使用Format16bppGrayScale或Format48bppRgb
            // 但标准GDI+对16位灰度支持有限，我们使用16bppGrayscale或生成16位PNG

            // 方法1: 使用WIC或其他库保存真正的16位灰度
            // 这里我们使用Format48bppRgb（16位每通道）然后转换为灰度

            Bitmap bitmap = new Bitmap(config.Width, config.Height, PixelFormat.Format48bppRgb);

            BitmapData data = bitmap.LockBits(
                new Rectangle(0, 0, config.Width, config.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format48bppRgb);

            try
            {
                int stride = data.Stride;
                byte[] pixels = new byte[stride * config.Height];

                for (int y = 0; y < config.Height; y++)
                {
                    for (int x = 0; x < config.Width; x++)
                    {
                        // 16位值 (0-65535)
                        ushort gray16 = (ushort)CalculateGrayValue16(x, y, config.Width, config.Height, config.Mode);

                        // 转换为字节 (小端序: 低字节在前)
                        int offset = y * stride + x * 6; // 6字节每像素 (R+G+B各2字节)

                        byte low = (byte)(gray16 & 0xFF);
                        byte high = (byte)(gray16 >> 8);

                        // R = G = B = gray16
                        pixels[offset] = low;      // R low
                        pixels[offset + 1] = high; // R high
                        pixels[offset + 2] = low;  // G low
                        pixels[offset + 3] = high; // G high
                        pixels[offset + 4] = low;  // B low
                        pixels[offset + 5] = high; // B high
                    }
                }

                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            // 保存为支持16位的格式（PNG或TIFF）
            SaveHighBitDepthImage(bitmap, filePath, config.Format, 16);
            bitmap.Dispose();
        }

        #endregion

        #region 24位灰度生成 (标准RGB灰度)

        private void Generate24BitImage(string filePath, GenerationConfig config)
        {
            Bitmap bitmap = new Bitmap(config.Width, config.Height, PixelFormat.Format24bppRgb);

            BitmapData data = bitmap.LockBits(
                new Rectangle(0, 0, config.Width, config.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format24bppRgb);

            try
            {
                unsafe
                {
                    byte* ptr = (byte*)data.Scan0;
                    int stride = data.Stride;

                    for (int y = 0; y < config.Height; y++)
                    {
                        for (int x = 0; x < config.Width; x++)
                        {
                            byte gray = CalculateGrayValue(x, y, config.Width, config.Height, config.Mode, 255);
                            int offset = y * stride + x * 3;
                            ptr[offset] = gray;     // B
                            ptr[offset + 1] = gray; // G
                            ptr[offset + 2] = gray; // R
                        }
                    }
                }
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            SaveImage(bitmap, filePath, config.Format);
            bitmap.Dispose();
        }

        #endregion

        #region 32位灰度生成 (带Alpha通道)

        private void Generate32BitImage(string filePath, GenerationConfig config)
        {
            PixelFormat format = config.IncludeAlpha ? PixelFormat.Format32bppArgb : PixelFormat.Format32bppRgb;
            Bitmap bitmap = new Bitmap(config.Width, config.Height, format);

            BitmapData data = bitmap.LockBits(
                new Rectangle(0, 0, config.Width, config.Height),
                ImageLockMode.WriteOnly,
                format);

            try
            {
                unsafe
                {
                    byte* ptr = (byte*)data.Scan0;
                    int stride = data.Stride;

                    for (int y = 0; y < config.Height; y++)
                    {
                        for (int x = 0; x < config.Width; x++)
                        {
                            byte gray = CalculateGrayValue(x, y, config.Width, config.Height, config.Mode, 255);
                            int offset = y * stride + x * 4;

                            ptr[offset] = gray;     // B
                            ptr[offset + 1] = gray; // G
                            ptr[offset + 2] = gray; // R
                            ptr[offset + 3] = config.IncludeAlpha ?
                                CalculateAlpha(x, y, config.Width, config.Height) : (byte)255; // A
                        }
                    }
                }
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            SaveImage(bitmap, filePath, config.Format);
            bitmap.Dispose();
        }

        #endregion

        #region 灰度值计算

        private byte CalculateGrayValue(int x, int y, int width, int height, GrayscaleMode mode, int maxValue)
        {
            double value = 0;
            switch (mode)
            {
                case GrayscaleMode.RandomNoise:
                    value = _random.NextDouble();
                    break;
                case GrayscaleMode.PureRandom:
                    value = _random.NextDouble();
                    break;
                case GrayscaleMode.HorizontalGradient:
                    value = (double)x / (width - 1);
                    break;
                case GrayscaleMode.VerticalGradient:
                    value = (double)y / (height - 1);
                    break;
                case GrayscaleMode.DiagonalGradient:
                    value = (x + y) / (double)(width + height - 2);
                    break;
                case GrayscaleMode.RadialGradient:
                    value = CalculateRadial(x, y, width, height);
                    break;
                case GrayscaleMode.Checkerboard:
                    value = ((x / (width / 8) + y / (height / 8)) % 2 == 0) ? 0 : 1;
                    break;
                case GrayscaleMode.SineWave:
                    value = CalculateSineWave(x, y, width, height);
                    break;
                case GrayscaleMode.GradientStripes:
                    value = CalculateStripes(x, width);
                    break;
                default:
                    value = _random.NextDouble();
                    break;
            }
            return (byte)(Clamp(value, 0, 1) * maxValue);
        }

        private ushort CalculateGrayValue16(int x, int y, int width, int height, GrayscaleMode mode)
        {
            // 16位版本，返回0-65535
            double value = 0;
            switch (mode)
            {
                case GrayscaleMode.RandomNoise:
                    value = _random.NextDouble();
                    break;
                case GrayscaleMode.HorizontalGradient:
                    value = (double)x / (width - 1);
                    break;
                case GrayscaleMode.VerticalGradient:
                    value = (double)y / (height - 1);
                    break;
                case GrayscaleMode.DiagonalGradient:
                    value = (x + y) / (double)(width + height - 2);
                    break;
                case GrayscaleMode.RadialGradient:
                    value = CalculateRadial(x, y, width, height);
                    break;
                case GrayscaleMode.SineWave:
                    value = CalculateSineWave(x, y, width, height);
                    break;
                    default:
                    value = _random.NextDouble();
                    break;
            }
            return (ushort)(Clamp(value, 0, 1) * 65535);
        }

        private double CalculateRadial(int x, int y, int width, int height)
        {
            float cx = width / 2f;
            float cy = height / 2f;
            float maxDist = (float)Math.Sqrt(cx * cx + cy * cy);
            float dist = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            return 1.0 - (dist / maxDist);
        }

        private double CalculateSineWave(int x, int y, int width, int height)
        {
            double wave1 = Math.Sin(x * 0.05) * 0.5 + 0.5;
            double wave2 = Math.Sin(y * 0.05) * 0.5 + 0.5;
            return (wave1 + wave2) / 2;
        }

        private double CalculateStripes(int x, int width)
        {
            int stripeWidth = width / 10;
            return (x / stripeWidth % 2 == 0) ? 0 : 1;
        }

        private byte CalculateAlpha(int x, int y, int width, int height)
        {
            // 创建渐变Alpha通道（中心不透明，边缘透明）
            float cx = width / 2f;
            float cy = height / 2f;
            float maxDist = (float)Math.Sqrt(cx * cx + cy * cy);
            float dist = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            return (byte)(255 * (1 - dist / maxDist));
        }

        #endregion

        #region 保存方法

        private void SaveImage(Bitmap bitmap, string filePath, ImageFormat format)
        {
            if (format == ImageFormat.Jpeg)
            {
                EncoderParameters encoderParams = new EncoderParameters(1);
                encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, 95L);
                ImageCodecInfo jpegCodec = GetEncoder(ImageFormat.Jpeg);
                bitmap.Save(filePath, jpegCodec, encoderParams);
            }
            else
            {
                bitmap.Save(filePath, format);
            }
        }

        private void SaveHighBitDepthImage(Bitmap bitmap, string filePath, ImageFormat format, int bits)
        {
            // 对于16位图像，优先使用PNG或TIFF格式
            if (format == ImageFormat.Jpeg)
            {
                Console.WriteLine("警告: JPEG不支持16位，将保存为PNG格式");
                filePath = Path.ChangeExtension(filePath, ".png");
                bitmap.Save(filePath, ImageFormat.Png);
            }
            else
            {
                bitmap.Save(filePath, format);
            }
        }

        private ImageCodecInfo GetEncoder(ImageFormat format)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageDecoders();
            foreach (ImageCodecInfo codec in codecs)
            {
                if (codec.FormatID == format.Guid)
                {
                    return codec;
                }
            }
            return null;
        }

        private string GetExtension(ImageFormat format)
        {
            if (format == ImageFormat.Png) return "png";
            if (format == ImageFormat.Jpeg) return "jpg";
            if (format == ImageFormat.Bmp) return "bmp";
            if (format == ImageFormat.Gif) return "gif";
            if (format == ImageFormat.Tiff) return "tiff";
            return "png";
        }

        public static T Clamp<T>(T value, T min, T max) where T : IComparable<T>
        {
            if (min.CompareTo(max) > 0)
                throw new ArgumentException("min 不能大于 max", nameof(min));

            if (value.CompareTo(min) < 0)
                return min;
            else if (value.CompareTo(max) > 0)
                return max;
            else
                return value;
        }
        #endregion
    }
}
