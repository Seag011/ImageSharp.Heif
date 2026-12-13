using System.Numerics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif;

/// <summary>Chroma layout in the source bitstream, when available.</summary>
public enum HeifChromaSubsampling
{
    /// <summary>The source chroma layout was unavailable or unsupported.</summary>
    Unknown,

    /// <summary>Luma only, without chroma samples.</summary>
    Monochrome,

    /// <summary>One chroma sample per two-by-two block of luma samples.</summary>
    Yuv420,

    /// <summary>One chroma sample per horizontal pair of luma samples.</summary>
    Yuv422,

    /// <summary>One chroma sample per luma sample.</summary>
    Yuv444
}

/// <summary>Source geometry and timing before padding and optional resizing.</summary>
#if IMAGESHARP4
public sealed class HeifFrameMetadata : IFormatFrameMetadata<HeifFrameMetadata>
#else
public sealed class HeifFrameMetadata : IDeepCloneable<HeifFrameMetadata>, IDeepCloneable
#endif
{
    /// <summary>Top-level item ID, or null for a sample from a timed track.</summary>
    public uint? ItemId { get; internal set; }

    /// <summary>Display size after orientation and before canvas padding or resizing.</summary>
    public Size OriginalSize { get; internal set; }

    /// <summary>Luma precision in bits, or null if unavailable.</summary>
    public int? BitDepth { get; internal set; }

    /// <summary>Chroma precision in bits, or null for monochrome or unknown precision.</summary>
    public int? ChromaBitDepth { get; internal set; }

    /// <summary>Chroma layout reported for the source frame.</summary>
    public HeifChromaSubsampling ChromaSubsampling { get; internal set; }

    /// <summary>Whether the source item or track has an alpha channel.</summary>
    public bool HasAlpha { get; internal set; }

    /// <summary>Number of embedded thumbnails associated with this still image.</summary>
    public int ThumbnailCount { get; internal set; }

    /// <summary>Number of depth images associated with this still image.</summary>
    public int DepthImageCount { get; internal set; }

    /// <summary>Number of auxiliary images excluding alpha and depth.</summary>
    public int AuxiliaryImageCount { get; internal set; }

    /// <summary>Whether the container declares a rotation or reflection for this item.</summary>
    public bool HasContainerOrientation { get; internal set; }

    /// <summary>EXIF transformation used for display. One means no extra transformation.</summary>
    public ushort AppliedExifOrientation { get; internal set; } = 1;

    internal Size OriginalCanvas { get; set; }

    /// <summary>Display time for a timed sample. Still images have zero duration.</summary>
    public TimeSpan Duration { get; set; }

    /// <summary>Creates an independent copy of the frame metadata.</summary>
    public HeifFrameMetadata DeepClone() => (HeifFrameMetadata)MemberwiseClone();

    IDeepCloneable IDeepCloneable.DeepClone() => DeepClone();

#if IMAGESHARP4
    /// <summary>Exports display duration and blending information to other animation encoders.</summary>
    public FormatConnectingFrameMetadata ToFormatConnectingFrameMetadata() => new()
    {
        Duration = Duration,
        BlendMode = FrameBlendMode.Source,
        PixelTypeInfo = Rgba32.GetPixelTypeInfo()
    };

    /// <summary>Imports display duration from another animation format.</summary>
    public static HeifFrameMetadata FromFormatConnectingFrameMetadata(FormatConnectingFrameMetadata metadata) => new()
    {
        Duration = metadata.Duration
    };

    /// <summary>Keeps the original geometry after an ImageSharp frame transformation.</summary>
    public void AfterFrameApply<TPixel>(ImageFrame<TPixel> source, ImageFrame<TPixel> destination, Matrix4x4 matrix)
        where TPixel : unmanaged, IPixel<TPixel>
    {
    }
#endif
}
