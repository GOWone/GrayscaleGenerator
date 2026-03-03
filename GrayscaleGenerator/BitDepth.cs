namespace GrayscaleGenerator
{
    /// <summary>
    /// 支持的位深度
    /// </summary>
    public enum BitDepth
    {
        /// <summary>8位灰度 (256级灰度)</summary>
        Bit8 = 8,
        /// <summary>16位灰度 (65536级灰度)</summary>
        Bit16 = 16,
        /// <summary>24位RGB灰度 (8位每通道)</summary>
        Bit24 = 24,
        /// <summary>32位ARGB灰度 (8位每通道+Alpha)</summary>
        Bit32 = 32
    }
}
