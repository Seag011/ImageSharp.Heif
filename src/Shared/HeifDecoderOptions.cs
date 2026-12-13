using SixLabors.ImageSharp.Formats;

namespace ImageSharp.Heif;

/// <summary>Chooses the content of a HEIF file containing both photos and a picture track.</summary>
public enum HeifDecodingMode
{
    /// <summary>Prefer the first picture track, falling back to top-level still images.</summary>
    Auto,

    /// <summary>Read still images with the primary image first, including the poster of a sequence.</summary>
    Collection,

    /// <summary>Require a picture track and decode its samples in playback order.</summary>
    Sequence
}

/// <summary>Per-decoder limits and selection. libheif's other security limits remain enabled.</summary>
public sealed record HeifDecoderOptions : ISpecializedDecoderOptions
{
    /// <summary>ImageSharp settings for configuration, resizing, frame selection and metadata handling.</summary>
    public DecoderOptions GeneralOptions { get; init; } = new();

    /// <summary>Auto prefers the first picture track over a still poster.</summary>
    public HeifDecodingMode Mode { get; init; }

    /// <summary>Select one top-level image by its HEIF item ID, including a sequence poster.</summary>
    public uint? ItemId { get; init; }

    /// <summary>Use EXIF orientation only when the item has neither irot nor imir.</summary>
    public bool UseExifOrientation { get; init; } = true;

    /// <summary>Maximum encoded bytes accepted by the decoder. Defaults to 256 MiB. ImageSharp may buffer the stream first.</summary>
    public int MaxInputBytes { get; init; } = 256 * 1024 * 1024;

    /// <summary>Maximum total pixels across the selected frames, including padding before resizing.</summary>
    public long MaxPixels { get; init; } = 100_000_000;

    /// <summary>Reject larger selections. Use DecoderOptions.MaxFrames to read only a prefix.</summary>
    public int MaxFrameCount { get; init; } = 4096;

    /// <summary>Total EXIF, ICC and XMP byte budget across selected items. Defaults to 16 MiB.</summary>
    public int MaxMetadataBytes { get; init; } = 16 * 1024 * 1024;

    /// <summary>Upper bound for native context allocations tracked by libheif. Defaults to 1 GiB.</summary>
    public long MaxNativeMemoryBytes { get; init; } = 1024L * 1024 * 1024;

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(GeneralOptions);
        if (!Enum.IsDefined(Mode))
        {
            throw new ArgumentOutOfRangeException(nameof(Mode));
        }

        if (ItemId == 0 || (ItemId.HasValue && Mode == HeifDecodingMode.Sequence))
        {
            throw new ArgumentException("ItemId requires a nonzero still image ID and Auto or Collection mode.", nameof(ItemId));
        }

        if (MaxInputBytes < 16 || MaxPixels <= 0 || MaxFrameCount <= 0 || MaxMetadataBytes <= 0 || MaxNativeMemoryBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(HeifDecoderOptions), "All limits must be positive. MaxInputBytes must be at least 16.");
        }
    }
}
