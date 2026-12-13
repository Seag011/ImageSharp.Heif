using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif;

public sealed partial class HeifDecoder
{
    /// <summary>Reads headers using the decoder's defaults. The input stream stays open.</summary>
    public ImageInfo Identify(Stream stream) => Identify(defaults.GeneralOptions, stream);

    /// <summary>Reads metadata from a file using the decoder defaults.</summary>
    public ImageInfo Identify(string path) => Identify(defaults, path);

    /// <summary>Reads metadata from encoded bytes using the decoder defaults.</summary>
    public ImageInfo Identify(ReadOnlySpan<byte> data) => Identify(defaults, data);

    /// <summary>Reads file metadata for the selected HEIF images or sequence.</summary>
    public ImageInfo Identify(HeifDecoderOptions options, string path)
    {
        ArgumentNullException.ThrowIfNull(options);
        using FileStream stream = File.OpenRead(path);

        return Identify(options, stream);
    }

    /// <summary>Reads metadata for the requested selection after checking the encoded byte limit.</summary>
    public ImageInfo Identify(HeifDecoderOptions options, ReadOnlySpan<byte> data)
    {
        using BufferedInput stream = OpenBuffer(options, data);

        return Identify(options, stream);
    }

    /// <summary>Decodes to RGBA32 using the decoder's defaults. The input stream stays open.</summary>
    public Image Decode(Stream stream) => Decode(defaults, stream);

    /// <summary>Decodes the selected frames from a file to RGBA32.</summary>
    public Image Decode(string path) => Decode(defaults, path);

    /// <summary>Decodes the selected frames from an encoded buffer to RGBA32.</summary>
    public Image Decode(ReadOnlySpan<byte> data) => Decode(defaults, data);

    /// <summary>Decodes a file to RGBA32 using the supplied limits and frame selection.</summary>
    public Image Decode(HeifDecoderOptions options, string path) => Decode<Rgba32>(options, path);

    /// <summary>Decodes an encoded buffer to RGBA32 using the supplied limits and frame selection.</summary>
    public Image Decode(HeifDecoderOptions options, ReadOnlySpan<byte> data) => Decode<Rgba32>(options, data);

    /// <summary>Decodes to the requested pixel type via RGBA8 and leaves the stream open.</summary>
    public Image<TPixel> Decode<TPixel>(Stream stream)
        where TPixel : unmanaged, IPixel<TPixel> => Decode<TPixel>(defaults, stream);

    /// <summary>Decodes a file to the requested pixel type via RGBA8.</summary>
    public Image<TPixel> Decode<TPixel>(string path)
        where TPixel : unmanaged, IPixel<TPixel> => Decode<TPixel>(defaults, path);

    /// <summary>Decodes an encoded buffer to the requested pixel type via RGBA8.</summary>
    public Image<TPixel> Decode<TPixel>(ReadOnlySpan<byte> data)
        where TPixel : unmanaged, IPixel<TPixel> => Decode<TPixel>(defaults, data);

    /// <summary>Decodes the selected frames of a file to the requested pixel type via RGBA8.</summary>
    public Image<TPixel> Decode<TPixel>(HeifDecoderOptions options, string path)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        ArgumentNullException.ThrowIfNull(options);
        using FileStream stream = File.OpenRead(path);

        return Decode<TPixel>(options, stream);
    }

    /// <summary>Decodes selected frames from an encoded buffer to the requested pixel type via RGBA8.</summary>
    public Image<TPixel> Decode<TPixel>(HeifDecoderOptions options, ReadOnlySpan<byte> data)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        using BufferedInput stream = OpenBuffer(options, data);

        return Decode<TPixel>(options, stream);
    }

    private static BufferedInput OpenBuffer(HeifDecoderOptions options, ReadOnlySpan<byte> data)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        if (data.Length > options.MaxInputBytes)
        {
            throw new InvalidImageContentException("HEIF input exceeds MaxInputBytes.");
        }

        return new BufferedInput(data.ToArray());
    }

    // Only buffers owned by this decoder can be pinned directly by libheif.
    private sealed class BufferedInput(byte[] data) : MemoryStream(data, writable: false)
    {
        public byte[] Data { get; } = data;
    }
}
