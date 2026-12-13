using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Metadata;

namespace ImageSharp.Heif;

// ImageSharp 4 converts via FormatConnectingMetadata. In v3 the individual
// encoders only read their own metadata, with a different time unit per format.
internal static class HeifAnimation
{
    internal static void SetRepeatCount(ImageMetadata metadata, uint repetitions)
    {
        metadata.GetHeifMetadata().RepeatCount = repetitions;
#if IMAGESHARP3
        SetPlaybackCount(metadata, repetitions);
#endif
    }

    private static void SetPlaybackCount(ImageMetadata metadata, uint repetitions)
    {
        ushort count = (ushort)Math.Min(repetitions, ushort.MaxValue);
        metadata.GetGifMetadata().RepeatCount = count;
#if IMAGESHARP3
        ImageSharp3Animation.SetRepeatCount(metadata, count, repetitions);
#else
        metadata.GetWebpMetadata().RepeatCount = count;
        metadata.GetPngMetadata().RepeatCount = repetitions;
        metadata.GetPngMetadata().AnimateRootFrame = true;
#endif
    }

#if IMAGESHARP4
    // A direct decoder call without registration leaves DecodedImageFormat unset.
    // In that case ImageSharp cannot discover the source of connecting metadata.
    internal static void CopyPlaybackForUnregisteredDecoder(Image image)
    {
        if (image.Configuration.ImageFormatsManager.ImageFormats.Contains(HeifFormat.Instance))
        {
            return;
        }

        SetPlaybackCount(image.Metadata, image.GetHeifMetadata().RepeatCount);
        foreach (ImageFrame frame in image.Frames)
        {
            var timing = frame.GetHeifFrameMetadata().ToFormatConnectingFrameMetadata();
            frame.Metadata.SetFormatMetadata(GifFormat.Instance, GifFrameMetadata.FromFormatConnectingFrameMetadata(timing));
            frame.Metadata.SetFormatMetadata(WebpFormat.Instance, WebpFrameMetadata.FromFormatConnectingFrameMetadata(timing));
            frame.Metadata.SetFormatMetadata(PngFormat.Instance, PngFrameMetadata.FromFormatConnectingFrameMetadata(timing));
        }
    }
#endif

    internal static void SetDuration(ImageFrameMetadata frame, TimeSpan duration)
    {
        frame.GetHeifMetadata().Duration = duration;
#if IMAGESHARP3
        GifFrameMetadata gif = frame.GetGifMetadata();
        gif.FrameDelay = (int)Delay(duration, 100, ushort.MaxValue);
        gif.DisposalMethod = GifDisposalMethod.RestoreToBackground;
        ImageSharp3Animation.SetDuration(frame, duration);
#endif
    }

#if IMAGESHARP3
    internal static uint Delay(TimeSpan duration, uint frequency, uint maximum)
    {
        if (duration == TimeSpan.Zero)
        {
            return 0;
        }

        return (uint)Math.Clamp(Math.Round(duration.TotalSeconds * frequency, MidpointRounding.AwayFromZero), 1, maximum);
    }
#endif

    internal static HeifMetadata ReadImage(ImageMetadata metadata)
    {
#if IMAGESHARP4
        return metadata.CloneFormatMetadata(HeifFormat.Instance);
#else
        return ImageSharp3Animation.ReadImage(metadata);
#endif
    }

    internal static HeifFrameMetadata ReadFrame(ImageFrameMetadata metadata)
    {
#if IMAGESHARP4
        return metadata.CloneFormatMetadata(HeifFormat.Instance);
#else
        if (metadata.TryGetFormatMetadata(HeifFormat.Instance, out var heif) && heif is not null)
        {
            return heif;
        }

        TimeSpan duration = metadata.TryGetGifMetadata(out var gif)
            ? TimeSpan.FromMilliseconds(gif.FrameDelay * 10L)
            : ImageSharp3Animation.ReadDuration(metadata);

        return new HeifFrameMetadata { Duration = duration };
#endif
    }

    internal static uint[] GetDurations(
        HeifFrameMetadata[] frames,
        TimeSpan fallback,
        uint repetitions,
        out uint timescale)
    {
        if (fallback <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(HeifEncoder.DefaultFrameDuration));
        }

        if (repetitions == uint.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(HeifEncoder.RepeatCount), "Use zero for infinite playback.");
        }

        // Choose a common clock that represents each TimeSpan exactly, including
        // fractional milliseconds. Keep at least millisecond resolution.
        long step = TimeSpan.TicksPerMillisecond;
        foreach (HeifFrameMetadata frame in frames)
        {
            if (frame.Duration < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(HeifFrameMetadata.Duration));
            }

            long ticks = frame.Duration == TimeSpan.Zero ? fallback.Ticks : frame.Duration.Ticks;
            while (ticks != 0)
            {
                (step, ticks) = (ticks, step % ticks);
            }
        }

        timescale = (uint)(TimeSpan.TicksPerSecond / step);
        uint[] durations = new uint[frames.Length];
        ulong total = 0;
        for (int i = 0; i < frames.Length; i++)
        {
            long ticks = frames[i].Duration == TimeSpan.Zero ? fallback.Ticks : frames[i].Duration.Ticks;
            long units = ticks / step;
            if (units > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(HeifFrameMetadata.Duration), "Frame duration exceeds the HEVC encoder range.");
            }

            durations[i] = (uint)units;
            total += durations[i];
        }

        if (repetitions > 0 && total > (ulong.MaxValue - 1) / repetitions)
        {
            throw new ArgumentOutOfRangeException(nameof(HeifEncoder.RepeatCount), "Total playback time is too large.");
        }

        return durations;
    }

    internal static bool IsAnimation(ImageMetadata metadata)
        => metadata.DecodedImageFormat is GifFormat or WebpFormat or PngFormat;
}
