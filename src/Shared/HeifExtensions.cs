using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Metadata;

namespace ImageSharp.Heif;

/// <summary>HEIF metadata and save helpers for ImageSharp.</summary>
public static class HeifExtensions
{
#if IMAGESHARP3
    // ImageSharp 3.1 replaced the extension method with a public instance property.
    private static readonly Func<Image, Configuration> ConfigurationGetter =
        (typeof(Image).GetProperty("Configuration")?.GetMethod
            ?? typeof(SixLabors.ImageSharp.Advanced.AdvancedImageExtensions).GetMethod("GetConfiguration", new[] { typeof(Image) })!)
        .CreateDelegate<Func<Image, Configuration>>();

    internal static Configuration ImageConfiguration(this Image image) => ConfigurationGetter(image);
#else
    internal static Configuration ImageConfiguration(this Image image) => image.Configuration;
#endif

    /// <summary>Gets the HEIF properties of the image, creating the default metadata if needed.</summary>
    public static HeifMetadata GetHeifMetadata(this ImageMetadata metadata)
        => metadata.GetFormatMetadata(HeifFormat.Instance);

    /// <summary>Gets the HEIF item, size and timing information for this frame.</summary>
    public static HeifFrameMetadata GetHeifMetadata(this ImageFrameMetadata metadata)
        => metadata.GetFormatMetadata(HeifFormat.Instance);

    /// <summary>Gets the HEIF metadata for a frame returned by Identify.</summary>
    public static HeifFrameMetadata GetHeifFrameMetadata(this ImageFrameMetadata metadata)
        => metadata.GetHeifMetadata();

    /// <summary>Gets the HEIF properties reported by Identify without decoding pixels.</summary>
    public static HeifMetadata GetHeifMetadata(this ImageInfo info) => info.Metadata.GetHeifMetadata();

    /// <summary>Gets the HEIF properties of a decoded image or its playback settings for encoding.</summary>
    public static HeifMetadata GetHeifMetadata(this Image image) => image.Metadata.GetHeifMetadata();

    /// <summary>Gets the source item and timing information for a decoded frame.</summary>
    public static HeifFrameMetadata GetHeifFrameMetadata(this ImageFrame frame) => frame.Metadata.GetHeifMetadata();

    /// <summary>Saves a HEVC image or sequence to a file using the configured or default HEIF encoder.</summary>
    public static void SaveAsHeif(this Image image, string path)
        => image.SaveAsHeif(path, null);

    /// <summary>Saves to a HEIF file. A null encoder selects the configured or default encoder.</summary>
    public static void SaveAsHeif(this Image image, string path, HeifEncoder? encoder)
        => image.Save(path, ResolveEncoder(image, encoder));

    /// <summary>Writes HEIF data using the configured or default encoder and leaves the stream open.</summary>
    public static void SaveAsHeif(this Image image, Stream stream)
        => image.SaveAsHeif(stream, null);

    /// <summary>Writes HEIF data and leaves the stream open. Pass null to use the configured or default encoder.</summary>
    public static void SaveAsHeif(this Image image, Stream stream, HeifEncoder? encoder)
        => image.Save(stream, ResolveEncoder(image, encoder));

    /// <summary>Writes HEVC in a HEIF container, using the configured encoder by default.</summary>
    public static void SaveAsHeic(this Image image, string path, HeifEncoder? encoder = null)
        => image.SaveAsHeif(path, encoder);

    /// <summary>Writes HEIC and leaves the caller's stream open.</summary>
    public static void SaveAsHeic(this Image image, Stream stream, HeifEncoder? encoder = null)
        => image.SaveAsHeif(stream, encoder);

    /// <summary>Asynchronously saves a HEIF file using the configured or default encoder.</summary>
    public static Task SaveAsHeifAsync(this Image image, string path, CancellationToken cancellationToken = default)
        => image.SaveAsHeifAsync(path, null, cancellationToken);

    /// <summary>Asynchronously writes HEIF data using the configured or default encoder and leaves the stream open.</summary>
    public static Task SaveAsHeifAsync(this Image image, Stream stream, CancellationToken cancellationToken = default)
        => image.SaveAsHeifAsync(stream, null, cancellationToken);

    /// <summary>Asynchronously saves a HEIF file. Pass null to use the configured or default encoder.</summary>
    public static Task SaveAsHeifAsync(
        this Image image,
        string path,
        HeifEncoder? encoder,
        CancellationToken cancellationToken = default)
        => image.SaveAsync(path, ResolveEncoder(image, encoder), cancellationToken);

    /// <summary>Asynchronously writes HEIF data and leaves the stream open. Cancellation is cooperative.</summary>
    public static Task SaveAsHeifAsync(
        this Image image,
        Stream stream,
        HeifEncoder? encoder,
        CancellationToken cancellationToken = default)
        => image.SaveAsync(stream, ResolveEncoder(image, encoder), cancellationToken);

    /// <summary>Asynchronously saves a HEIC file using the configured or default encoder.</summary>
    public static Task SaveAsHeicAsync(this Image image, string path, CancellationToken cancellationToken = default)
        => image.SaveAsHeifAsync(path, cancellationToken);

    /// <summary>Asynchronously writes HEIC data using the configured or default encoder and leaves the stream open.</summary>
    public static Task SaveAsHeicAsync(this Image image, Stream stream, CancellationToken cancellationToken = default)
        => image.SaveAsHeifAsync(stream, cancellationToken);

    /// <summary>Asynchronously saves a HEIC file. Pass null to use the configured or default encoder.</summary>
    public static Task SaveAsHeicAsync(
        this Image image,
        string path,
        HeifEncoder? encoder,
        CancellationToken cancellationToken = default)
        => image.SaveAsHeifAsync(path, encoder, cancellationToken);

    /// <summary>Asynchronously writes HEIC data and leaves the stream open. Cancellation is cooperative.</summary>
    public static Task SaveAsHeicAsync(
        this Image image,
        Stream stream,
        HeifEncoder? encoder,
        CancellationToken cancellationToken = default)
        => image.SaveAsHeifAsync(stream, encoder, cancellationToken);

    private static IImageEncoder ResolveEncoder(Image image, HeifEncoder? encoder)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (encoder is not null)
        {
            return encoder;
        }

        ImageFormatManager manager = image.ImageConfiguration().ImageFormatsManager;
        return manager.ImageFormats.Contains(HeifFormat.Instance) ? manager.GetEncoder(HeifFormat.Instance) : new HeifEncoder();
    }
}
