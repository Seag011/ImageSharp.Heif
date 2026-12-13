using SixLabors.ImageSharp.Formats;

namespace ImageSharp.Heif;

/// <summary>HEVC still images, image collections and picture sequences in HEIF.</summary>
public sealed class HeifFormat : IImageFormat<HeifMetadata, HeifFrameMetadata>
{
    /// <summary>Shared HEIF format identifier for ImageSharp registration and metadata.</summary>
    public static HeifFormat Instance { get; } = new();

    /// <summary>Format name used by ImageSharp.</summary>
    public string Name => "HEIF";

    /// <summary>Default media type for an HEVC still image.</summary>
    public string DefaultMimeType => "image/heic";

    /// <summary>Supported still image and sequence media types.</summary>
    public IEnumerable<string> MimeTypes => new[] { "image/heic", "image/heif", "image/heic-sequence", "image/heif-sequence" };

    /// <summary>Supported file extensions without a leading dot.</summary>
    public IEnumerable<string> FileExtensions => new[] { "heic", "heif", "hif", "heics", "heifs" };

    private HeifFormat()
    {
    }

    /// <summary>Creates image metadata with one playback by default.</summary>
    public HeifMetadata CreateDefaultFormatMetadata() => new();

    /// <summary>Creates frame metadata with no source item or duration.</summary>
    public HeifFrameMetadata CreateDefaultFormatFrameMetadata() => new();
}
