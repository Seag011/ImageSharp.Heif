using ImageSharp.Heif.Interop;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Metadata;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif;

/// <summary>Decodes HEIF collections and timed picture sequences via 8-bit RGBA.</summary>
public sealed partial class HeifDecoder : SpecializedImageDecoder<HeifDecoderOptions>
{
    private readonly HeifDecoderOptions defaults;

    /// <summary>Shared decoder with the default selection and resource limits.</summary>
    public static HeifDecoder Instance { get; } = new();

    /// <summary>Creates a decoder using the given defaults. Per-call options can override these settings.</summary>
    public HeifDecoder(HeifDecoderOptions? options = null)
    {
        defaults = options ?? new HeifDecoderOptions();
        defaults.Validate();
    }

    /// <inheritdoc />
    protected override HeifDecoderOptions CreateDefaultSpecializedOptions(DecoderOptions options)
        => defaults with { GeneralOptions = options };

    /// <summary>Reads image and frame metadata with the specified HEIF options and leaves the stream open.</summary>
    public ImageInfo Identify(HeifDecoderOptions options, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(options);

        return new HeifDecoder(options).Identify(options.GeneralOptions, stream);
    }

    /// <summary>Asynchronously reads image and frame metadata without decoding pixels and leaves the stream open.</summary>
    public Task<ImageInfo> IdentifyAsync(
        HeifDecoderOptions options,
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        return new HeifDecoder(options).IdentifyAsync(options.GeneralOptions, stream, cancellationToken);
    }

    /// <inheritdoc />
    protected override Image Decode(HeifDecoderOptions options, Stream stream, CancellationToken cancellationToken)
        => Decode<Rgba32>(options, stream, cancellationToken);

    /// <inheritdoc />
    protected override Image<TPixel> Decode<TPixel>(HeifDecoderOptions options, Stream stream, CancellationToken cancellationToken)
    {
        using ReadContext context = Open(options, stream, cancellationToken);
        DecoderOptions general = options.GeneralOptions;
        Image<TPixel> image = new(general.Configuration, context.Canvas.Width, context.Canvas.Height);
        try
        {
            PopulateMetadata(image.Metadata, context);
            int remaining = context.RemainingMetadataBytes;
            for (int i = 0; i < context.Frames.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ImageFrame<TPixel> frame = i == 0 ? image.Frames.RootFrame : image.Frames.CreateFrame();
                using HeifHandle? item = PrepareFrame(context, i, image.Metadata, frame.Metadata, general.SkipMetadata, ref remaining);
                using HeifHandle decoded = DecodeFrame(context, item);
                if (context.Track is not null)
                {
                    uint duration = NativeMethods.heif_image_get_duration(decoded);
                    HeifAnimation.SetDuration(frame.Metadata, SequenceTiming.ToDuration(duration, context.Timescale));
                }

                CopyPixels(decoded, frame, context.Frames[i], general.Configuration, cancellationToken);
            }

            ScaleToTargetSize(general, image);
            cancellationToken.ThrowIfCancellationRequested();
#if IMAGESHARP4
            if (context.Track is not null)
            {
                HeifAnimation.CopyPlaybackForUnregisteredDecoder(image);
            }
#endif

            return image;
        }
        catch
        {
            image.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    protected override ImageInfo Identify(DecoderOptions options, Stream stream, CancellationToken cancellationToken)
    {
        using ReadContext context = Open(CreateDefaultSpecializedOptions(options), stream, cancellationToken);
        ImageMetadata metadata = new();
        PopulateMetadata(metadata, context);
        int remaining = context.RemainingMetadataBytes;
        // ImageSharp 3 and 4 expose no public ImageFrameMetadata constructor.
        using Image<L8> template = new(options.Configuration, 1, 1);
        ImageFrameMetadata[] frames = new ImageFrameMetadata[context.Frames.Count];
        for (int i = 0; i < frames.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            frames[i] = template.Frames.RootFrame.Metadata.DeepClone();
            using HeifHandle? item = PrepareFrame(context, i, metadata, frames[i], options.SkipMetadata, ref remaining);
        }

        cancellationToken.ThrowIfCancellationRequested();
#if IMAGESHARP4
        return new ImageInfo(context.Canvas, metadata, frames);
#else
        return new ImageInfo(PixelOperations<Rgba32>.Instance.GetPixelTypeInfo(), context.Canvas, metadata, frames);
#endif
    }

    private static ReadContext Open(HeifDecoderOptions options, Stream stream, CancellationToken cancellationToken)
    {
        options.Validate();
#if IMAGESHARP4
        if (options.GeneralOptions.ColorProfileHandling == ColorProfileHandling.Convert)
        {
            throw new NotSupportedException("HEIF ICC conversion is not supported. Use ColorProfileHandling.Preserve (the default) or Compact.");
        }
#endif
        ReadOnlyMemory<byte> data = stream is BufferedInput { Position: 0 } buffer
            ? buffer.Data
            : ReadContext.Read(stream, options.MaxInputBytes, cancellationToken);

        return new ReadContext(data, options, cancellationToken);
    }

    private static void PopulateMetadata(ImageMetadata metadata, ReadContext context)
    {
        HeifMetadata format = metadata.GetHeifMetadata();
        format.FrameCount = context.SourceFrameCount;
        format.PrimaryItemId = context.PrimaryItemId;
        format.RootItemId = context.Frames[0].ItemId;
        format.IsSequence = context.Track is not null;
        if (format.IsSequence)
        {
            HeifAnimation.SetRepeatCount(metadata, context.RepeatCount);
        }
    }

    private static HeifHandle? PrepareFrame(
        ReadContext context,
        int index,
        ImageMetadata metadata,
        ImageFrameMetadata frame,
        bool skipMetadata,
        ref int remaining)
    {
        FrameDescriptor descriptor = context.Frames[index];
        HeifFrameMetadata format = frame.GetHeifMetadata();
        format.ItemId = descriptor.ItemId;
        format.OriginalSize = descriptor.Size;
        format.OriginalCanvas = context.Canvas;
        format.AppliedExifOrientation = descriptor.Orientation;
        format.HasContainerOrientation = descriptor.HasContainerOrientation;
        HeifMetadata imageFormat = metadata.GetHeifMetadata();
        if (descriptor.ItemId is not uint id)
        {
            format.HasAlpha = imageFormat.HasAlpha = context.TrackInfo.HasAlpha;
            format.BitDepth = imageFormat.BitDepth = context.TrackInfo.BitDepth;
            format.ChromaBitDepth = context.TrackInfo.ChromaBitDepth;
            format.ChromaSubsampling = context.TrackInfo.ChromaSubsampling;
            HeifAnimation.SetDuration(frame, descriptor.Duration);

            return null;
        }

        HeifHandle item = context.OpenItem(id);
        try
        {
            HeifMetadataReader.ReadProperties(item, format);
            imageFormat.HasAlpha |= format.HasAlpha;
            if (index == 0)
            {
                imageFormat.BitDepth = format.BitDepth;
            }

            if (!skipMetadata)
            {
                frame.ExifProfile = descriptor.Exif;
                HeifMetadataReader.Populate(metadata, frame, item, index == 0, ref remaining);
            }

            return item;
        }
        catch
        {
            item.Dispose();
            throw;
        }
    }

    private static HeifHandle DecodeFrame(ReadContext context, HeifHandle? item)
    {
        IntPtr pointer;
        HeifError error = item is not null
            ? NativeMethods.heif_decode_image(item, out pointer, NativeMethods.Rgb, NativeMethods.Rgba, IntPtr.Zero)
            : NativeMethods.heif_track_decode_next_image(context.Track!, out pointer, NativeMethods.Rgb, NativeMethods.Rgba, IntPtr.Zero);
        error.ThrowIfError("Decode HEIF frame");

        return new HeifHandle(pointer, HandleKind.Image);
    }

    private static unsafe void CopyPixels<TPixel>(
        HeifHandle nativeImage,
        ImageFrame<TPixel> frame,
        FrameDescriptor descriptor,
        Configuration configuration,
        CancellationToken cancellationToken)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        cancellationToken.ThrowIfCancellationRequested();
        int width = NativeMethods.heif_image_get_width(nativeImage, NativeMethods.Interleaved);
        int height = NativeMethods.heif_image_get_height(nativeImage, NativeMethods.Interleaved);
        Size expected = descriptor.DecodedSize;

        // Kvazaar pads decoded HEVC samples to 8-pixel blocks on the right and bottom.
        // The visual sample entry holds the visible size. Still image cropping belongs to libheif.
        bool alignedTrack = descriptor.ItemId is null
            && width == ((expected.Width + 7) & ~7)
            && height == ((expected.Height + 7) & ~7);
        if (!alignedTrack && (width != expected.Width || height != expected.Height))
        {
            throw new InvalidImageContentException("Decoded HEIF frame dimensions differ from the declared size.");
        }

        IntPtr plane = NativeMethods.heif_image_get_plane_readonly(nativeImage, NativeMethods.Interleaved, out int stride);
        if (plane == IntPtr.Zero || stride < checked(width * 4))
        {
            throw new InvalidImageContentException("libheif returned an invalid RGBA plane.");
        }

        // Transform before padding. A transposed item needs just one scratch row.
        Size size = descriptor.Size;
        ushort orientation = descriptor.Orientation;
        using var buffer = orientation >= 5 ? configuration.MemoryAllocator.Allocate<Rgba32>(size.Width) : null;
        frame.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < size.Height; y++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Span<TPixel> target = accessor.GetRowSpan(y)[..size.Width];
                if (orientation < 5)
                {
                    int sourceY = orientation is 3 or 4 ? height - 1 - y : y;
                    ReadOnlySpan<Rgba32> row = new((byte*)plane + (long)sourceY * stride, size.Width);
                    PixelOperations<TPixel>.Instance.FromRgba32(configuration, row, target);
                    if (orientation is 2 or 3)
                    {
                        target.Reverse();
                    }
                }
                else
                {
                    int sourceX = orientation is 7 or 8 ? width - 1 - y : y;
                    bool reverse = orientation is 6 or 7;
                    Span<Rgba32> row = buffer!.Memory.Span[..size.Width];
                    for (int x = 0; x < row.Length; x++)
                    {
                        int sourceY = reverse ? height - 1 - x : x;
                        row[x] = ((Rgba32*)((byte*)plane + (long)sourceY * stride))[sourceX];
                    }

                    PixelOperations<TPixel>.Instance.FromRgba32(configuration, row, target);
                }
            }
        });
    }
}
