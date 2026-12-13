using System.Runtime.ExceptionServices;
using ImageSharp.Heif.Interop;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ImageSharp.Heif;

/// <summary>Determines how multiple frames are represented in the container.</summary>
public enum HeifEncodingMode
{
    /// <summary>Preserve the source kind. Untimed frames without a source require an explicit choice.</summary>
    Auto,

    /// <summary>Write individual still images with one primary item.</summary>
    Collection,

    /// <summary>Write a timed picture track, using the default delay for untimed frames.</summary>
    Sequence
}

/// <summary>Encodes HEVC still images, collections or timed HEIF picture sequences.</summary>
public sealed class HeifEncoder : ImageEncoder
{
    /// <summary>HEVC lossy quality, from 0 to 100. 100 is not RGB lossless.</summary>
    public int Quality { get; init; } = 90;

    /// <summary>Output container layout. Auto writes single frames as still images.</summary>
    public HeifEncodingMode Mode { get; init; }

    /// <summary>Zero-based index of the primary picture in a collection.</summary>
    public int PrimaryFrameIndex { get; init; }

    /// <summary>Restore item dimensions when the original padded canvas is still intact.</summary>
    public bool PreserveFrameSizes { get; init; } = true;

    /// <summary>Used for sequence frames without an explicit duration.</summary>
    public TimeSpan DefaultFrameDuration { get; init; } = TimeSpan.FromMilliseconds(100);

    /// <summary>Total playbacks. Null inherits the source setting. Zero means infinite.</summary>
    public uint? RepeatCount { get; init; }

    /// <summary>Maximum total pixels across the input frames before trimming padding.</summary>
    public long MaxPixels { get; init; } = 100_000_000;

    /// <summary>Maximum number of source frames accepted by the encoder. Defaults to 4096.</summary>
    public int MaxFrameCount { get; init; } = 4096;

    /// <inheritdoc />
    protected override void Encode<TPixel>(Image<TPixel> image, Stream stream, CancellationToken cancellationToken)
    {
        Validate(image);
        cancellationToken.ThrowIfCancellationRequested();
        HeifMetadata source = HeifAnimation.ReadImage(image.Metadata);
        HeifFrameMetadata[] frames = image.Frames
            .Select(f => HeifAnimation.ReadFrame(f.Metadata))
            .ToArray();
        bool sequence = IsSequence(image, source, frames);
        if (sequence && PrimaryFrameIndex != 0)
        {
            throw new ArgumentException("PrimaryFrameIndex is only valid for a collection.", nameof(PrimaryFrameIndex));
        }

        HeifRuntime.EnsureInitialized();
        using HeifHandle context = new(NativeMethods.heif_context_alloc(), HandleKind.Context);
        NativeMethods.heif_context_get_encoder_for_format(context, NativeMethods.Hevc, out IntPtr encoderPointer).ThrowIfError("Get HEVC encoder");
        using HeifHandle encoder = new(encoderPointer, HandleKind.Encoder);
        NativeMethods.heif_encoder_set_lossy_quality(encoder, Quality).ThrowIfError("Set HEVC quality");

        if (sequence)
        {
            EncodeSequence(image, frames, RepeatCount ?? source.RepeatCount, context, encoder, cancellationToken);
        }
        else
        {
            EncodeCollection(image, frames, source.RootItemId, context, encoder, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
        Write(context, stream, cancellationToken);
    }

    private bool IsSequence(Image image, HeifMetadata source, HeifFrameMetadata[] frames)
    {
        if (Mode != HeifEncodingMode.Auto || frames.Length == 1)
        {
            return Mode == HeifEncodingMode.Sequence;
        }

        if (source.IsSequence || RepeatCount.HasValue || frames.Any(f => f.Duration != TimeSpan.Zero))
        {
            return true;
        }

        if (source.PrimaryItemId.HasValue || PrimaryFrameIndex != 0)
        {
            return false;
        }

        if (HeifAnimation.IsAnimation(image.Metadata))
        {
            return true;
        }

        throw new NotSupportedException("For untimed frames with no HEIF source, choose HeifEncodingMode.Collection or HeifEncodingMode.Sequence.");
    }

    private unsafe void EncodeCollection<TPixel>(
        Image<TPixel> image,
        HeifFrameMetadata[] frames,
        uint? rootItemId,
        HeifHandle context,
        HeifHandle encoder,
        CancellationToken cancellationToken)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        using HeifHandle options = new(NativeMethods.heif_encoding_options_alloc(), HandleKind.EncodingOptions);
        EncodingOptionsPrefix* prefix = (EncodingOptionsPrefix*)options.DangerousGetHandle();
        uint maxItems = ((SecurityLimits*)NativeMethods.heif_context_get_security_limits(context))->MaxItems;
        int items = 0;
        for (int i = 0; i < frames.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ImageFrame<TPixel> frame = image.Frames[i];

            // The root's global profiles may have been edited or cleared by the caller.
            // A frame cloned out of a collection must keep its own profiles instead.
            bool root = i == 0 && frames[i].ItemId == rootItemId;
            bool fromFile = root && rootItemId.HasValue;
            ExifProfile? exif = root && (fromFile || image.Metadata.ExifProfile is not null)
                ? image.Metadata.ExifProfile
                : frame.Metadata.ExifProfile;
            var icc = root && (fromFile || image.Metadata.IccProfile is not null)
                ? image.Metadata.IccProfile
                : frame.Metadata.IccProfile;
            var xmp = root && (fromFile || image.Metadata.XmpProfile is not null)
                ? image.Metadata.XmpProfile
                : frame.Metadata.XmpProfile;

            using Image<TPixel>? oriented = OrientFrame(image, i, exif);
            ImageFrame<TPixel> pixels = oriented?.Frames.RootFrame ?? frame;
            Size size = oriented?.Size ?? image.Size;
            if (oriented is null && PreserveFrameSizes && frames[i].OriginalCanvas == image.Size)
            {
                Size original = frames[i].OriginalSize;
                if (original != size && HeifPixels.HasEmptyPadding(pixels, original, cancellationToken))
                {
                    size = original;
                }
            }

            using HeifHandle native = HeifPixels.Create(
                image.ImageConfiguration(),
                pixels,
                size,
                image.PixelType.AlphaRepresentation != PixelAlphaRepresentation.None,
                out bool transparent,
                cancellationToken);
            byte[]? exifBytes = null;
            byte[]? xmpBytes = null;
            if (!SkipMetadata)
            {
                if (icc is not null)
                {
                    byte[] profile = icc.ToByteArray();
                    NativeMethods.heif_image_set_raw_color_profile(native, "prof", profile, (UIntPtr)profile.Length).ThrowIfError("Write ICC");
                }

                if (exif is not null)
                {
                    ExifProfile copy = exif.DeepClone();
                    copy.RemoveValue(ExifTag.Orientation);
                    exifBytes = copy.ToByteArray();
                }

                xmpBytes = xmp?.ToByteArray();
            }

            // Do not write a collection that libheif would reject on the next read.
            items += 1 + (transparent ? 1 : 0) + (exifBytes?.Length > 0 ? 1 : 0) + (xmpBytes?.Length > 0 ? 1 : 0);
            if (maxItems > 0 && items > maxItems)
            {
                throw new InvalidImageContentException("The HEIF collection exceeds libheif's item limit.");
            }

            prefix->SaveAlphaChannel = transparent ? (byte)1 : (byte)0;
            NativeMethods.heif_context_encode_image(context, native, encoder, options, out IntPtr pointer).ThrowIfError("Encode HEVC image");
            using HeifHandle handle = new(pointer, HandleKind.ImageHandle);
            if (i == PrimaryFrameIndex)
            {
                NativeMethods.heif_context_set_primary_image(context, handle).ThrowIfError("Set primary HEIF image");
            }

            if (exifBytes is { Length: > 0 })
            {
                NativeMethods.heif_context_add_exif_metadata(context, handle, exifBytes, exifBytes.Length).ThrowIfError("Write EXIF");
            }

            if (xmpBytes is { Length: > 0 })
            {
                NativeMethods.heif_context_add_XMP_metadata(context, handle, xmpBytes, xmpBytes.Length).ThrowIfError("Write XMP");
            }
        }
    }

    private unsafe void EncodeSequence<TPixel>(
        Image<TPixel> image,
        HeifFrameMetadata[] frames,
        uint repetitions,
        HeifHandle context,
        HeifHandle encoder,
        CancellationToken cancellationToken)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        if (image.Width > ushort.MaxValue || image.Height > ushort.MaxValue)
        {
            throw new InvalidImageContentException("HEIF sequence dimensions must fit in 16 bits.");
        }

        uint[] durations = HeifAnimation.GetDurations(frames, DefaultFrameDuration, repetitions, out uint timescale);
        using HeifHandle trackOptions = new(NativeMethods.heif_track_options_alloc(), HandleKind.TrackOptions);
        using HeifHandle options = new(NativeMethods.heif_sequence_encoding_options_alloc(), HandleKind.SequenceOptions);
        SequenceOptionsPrefix* prefix = (SequenceOptionsPrefix*)options.DangerousGetHandle();
        prefix->GopStructure = 0; // Independent pictures, no reordering.
        prefix->SaveAlphaChannel = HeifPixels.HasTransparency(image, cancellationToken) ? 1 : 0;
        NativeMethods.heif_track_options_set_timescale(trackOptions, timescale);
        NativeMethods.heif_context_set_number_of_sequence_repetitions(context, repetitions);

        ExifProfile? exif = image.Metadata.ExifProfile;
        bool swap = exif is not null && exif.TryGetValue(ExifTag.Orientation, out var tag) && tag.Value is >= 5 and <= 8;
        Size size = swap ? new Size(image.Height, image.Width) : image.Size;
        NativeMethods.heif_context_add_visual_sequence_track(
            context,
            (ushort)size.Width,
            (ushort)size.Height,
            NativeMethods.PictureTrack,
            trackOptions,
            options,
            out IntPtr pointer).ThrowIfError("Create HEIF sequence");

        using HeifHandle track = new(pointer, HandleKind.Track);
        for (int i = 0; i < frames.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using Image<TPixel>? oriented = OrientFrame(image, i, exif);
            ImageFrame<TPixel> pixels = oriented?.Frames.RootFrame ?? image.Frames[i];
            using HeifHandle native = HeifPixels.Create(
                image.ImageConfiguration(),
                pixels,
                size,
                checkTransparency: false,
                out _,
                cancellationToken);
            NativeMethods.heif_image_set_duration(native, durations[i]);
            NativeMethods.heif_track_encode_sequence_image(track, native, encoder, options).ThrowIfError("Encode HEIF sequence frame");
        }

        NativeMethods.heif_track_encode_end_of_sequence(track, encoder).ThrowIfError("Finish HEIF sequence");
    }

    private static Image<TPixel>? OrientFrame<TPixel>(Image<TPixel> image, int index, ExifProfile? exif)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        if (exif is null || !exif.TryGetValue(ExifTag.Orientation, out var orientation) || orientation.Value is < 2 or > 8)
        {
            return null;
        }

        Image<TPixel> copy = image.Frames.CloneFrame(index);
        try
        {
            copy.Metadata.ExifProfile = exif.DeepClone();
            copy.Mutate(operation => operation.AutoOrient());

            return copy;
        }
        catch
        {
            copy.Dispose();
            throw;
        }
    }

    private void Validate(Image image)
    {
        if (Quality is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(Quality));
        }

        if (!Enum.IsDefined(Mode))
        {
            throw new ArgumentOutOfRangeException(nameof(Mode));
        }

        if (MaxPixels <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxPixels));
        }

        if (MaxFrameCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxFrameCount));
        }

        if (image.Frames.Count > MaxFrameCount)
        {
            throw new InvalidImageContentException("HEIF input exceeds MaxFrameCount.");
        }

        if ((uint)PrimaryFrameIndex >= image.Frames.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(PrimaryFrameIndex));
        }

        ReadContext.ValidateDimensions(image.Width, image.Height, MaxPixels / image.Frames.Count);
    }

    private static unsafe void Write(HeifHandle context, Stream stream, CancellationToken cancellationToken)
    {
        ExceptionDispatchInfo? failure = null;
        HeifWriter writer = new()
        {
            Version = 1,
            Write = (_, data, size, _) =>
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    stream.Write(new ReadOnlySpan<byte>((void*)data, checked((int)size.ToUInt64())));

                    return default;
                }
                catch (Exception exception)
                {
                    failure ??= ExceptionDispatchInfo.Capture(exception);
                    // A managed exception must never unwind through native libheif frames.
                    return new HeifError(9, 5000);
                }
            }
        };
        HeifError error = NativeMethods.heif_context_write(context, ref writer, IntPtr.Zero);
        GC.KeepAlive(writer.Write);
        failure?.Throw();
        error.ThrowIfError("Write HEIF");
    }
}
