using System.Numerics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif;

/// <summary>Describes the RGBA8 output and optional HEIF sequence playback.</summary>
#if IMAGESHARP4
public sealed class HeifMetadata : IFormatMetadata<HeifMetadata>
#else
public sealed class HeifMetadata : IDeepCloneable<HeifMetadata>, IDeepCloneable
#endif
{
    /// <summary>True when the selected frames belong to a timed picture track.</summary>
    public bool IsSequence { get; internal set; }

    /// <summary>Number of pictures in the source before applying MaxFrames or ItemId.</summary>
    public long FrameCount { get; internal set; }

    /// <summary>Primary still image ID in the source collection, or null when reading a track.</summary>
    public uint? PrimaryItemId { get; internal set; }

    /// <summary>First selected still image, which can differ from the primary when ItemId is set.</summary>
    public uint? RootItemId { get; internal set; }

    /// <summary>Source luma precision of the first selected picture, independent of the RGBA8 output.</summary>
    public int? BitDepth { get; internal set; }

    /// <summary>True if any selected image has an alpha channel in the file.</summary>
    public bool HasAlpha { get; internal set; }

    /// <summary>Total playbacks. Zero denotes infinite repetition.</summary>
    public uint RepeatCount { get; set; } = 1;

    /// <summary>Creates an independent copy of the image metadata.</summary>
    public HeifMetadata DeepClone() => (HeifMetadata)MemberwiseClone();

    IDeepCloneable IDeepCloneable.DeepClone() => DeepClone();

#if IMAGESHARP4

    /// <summary>Describes the RGBA8 output of the native decoder.</summary>
    public PixelTypeInfo GetPixelTypeInfo() => Rgba32.GetPixelTypeInfo();

    /// <summary>Exports playback and pixel information for conversion to other formats.</summary>
    public FormatConnectingMetadata ToFormatConnectingMetadata() => new()
    {
        EncodingType = EncodingType.Lossy,
        PixelTypeInfo = GetPixelTypeInfo(),
        RepeatCount = (ushort)Math.Min(RepeatCount, ushort.MaxValue),
        AnimateRootFrame = true
    };

    /// <summary>Imports the repeat count when converting an animation to HEIF.</summary>
    public static HeifMetadata FromFormatConnectingMetadata(FormatConnectingMetadata metadata) => new()
    {
        RepeatCount = metadata.RepeatCount
    };

    /// <summary>Preserves source information and playback settings after an ImageSharp transformation.</summary>
    public void AfterImageApply<TPixel>(Image<TPixel> destination, Matrix4x4 matrix)
        where TPixel : unmanaged, IPixel<TPixel>
    {
    }
#endif
}
