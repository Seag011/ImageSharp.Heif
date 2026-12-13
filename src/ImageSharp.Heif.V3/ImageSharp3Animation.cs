using System.Reflection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Metadata;

namespace ImageSharp.Heif;

// ImageSharp 3.0 has HEIF and GIF timing but no public WebP/APNG timing API.
// Bind optional public members once so a single net6.0 assembly supports 3.0 through 3.2.
internal static class ImageSharp3Animation
{
    private delegate bool TryReadHeif(ImageMetadata metadata, IImageFormat<HeifMetadata> format, out HeifMetadata? heif);

    private static readonly TryReadHeif? TryRead = typeof(ImageMetadata)
        .GetMethod("TryGetFormatMetadata")?
        .MakeGenericMethod(typeof(HeifMetadata))
        .CreateDelegate<TryReadHeif>();

    private static readonly PropertyInfo? WebpRepeats = typeof(WebpMetadata).GetProperty("RepeatCount");
    private static readonly PropertyInfo? WebpDelay = typeof(WebpFrameMetadata).GetProperty("FrameDelay");
    private static readonly PropertyInfo? WebpBlend = typeof(WebpFrameMetadata).GetProperty("BlendMethod");
    private static readonly PropertyInfo? PngRepeats = typeof(PngMetadata).GetProperty("RepeatCount");
    private static readonly PropertyInfo? AnimateRoot = typeof(PngMetadata).GetProperty("AnimateRootFrame");
    private static readonly MethodInfo? PngFrame = typeof(MetadataExtensions).GetMethod("GetPngMetadata", new[] { typeof(ImageFrameMetadata) });
    private static readonly MethodInfo? TryReadPng = PngFrame is null
        ? null
        : typeof(MetadataExtensions).GetMethod("TryGetPngMetadata", new[] { typeof(ImageFrameMetadata), PngFrame.ReturnType.MakeByRefType() });
    private static readonly PropertyInfo? PngDelay = PngFrame?.ReturnType.GetProperty("FrameDelay");
    private static readonly PropertyInfo? PngBlend = PngFrame?.ReturnType.GetProperty("BlendMethod");

    internal static void SetRepeatCount(ImageMetadata metadata, ushort count, uint repetitions)
    {
        WebpRepeats?.SetValue(metadata.GetWebpMetadata(), count);
        PngRepeats?.SetValue(metadata.GetPngMetadata(), repetitions);
        AnimateRoot?.SetValue(metadata.GetPngMetadata(), true);
    }

    internal static void SetDuration(ImageFrameMetadata frame, TimeSpan duration)
    {
        if (WebpDelay is not null)
        {
            WebpFrameMetadata webp = frame.GetWebpMetadata();
            WebpDelay.SetValue(webp, HeifAnimation.Delay(duration, 1000, 0xFFFFFF));
            WebpBlend?.SetValue(webp, Enum.Parse(WebpBlend.PropertyType, "Source"));
        }

        if (PngFrame?.Invoke(null, new object[] { frame }) is { } png)
        {
            uint denominator = duration.TotalSeconds <= 65 ? 1000u : duration.TotalSeconds <= 655 ? 100u : 1u;
            PngDelay?.SetValue(png, new Rational(HeifAnimation.Delay(duration, denominator, ushort.MaxValue), denominator));
            PngBlend?.SetValue(png, Enum.Parse(PngBlend.PropertyType, "Source"));
        }
    }

    internal static HeifMetadata ReadImage(ImageMetadata metadata)
    {
        if (TryRead is null)
        {
            HeifMetadata existing = metadata.GetHeifMetadata();
            if (metadata.DecodedImageFormat is GifFormat && existing.RepeatCount == 1)
            {
                return new HeifMetadata { RepeatCount = metadata.GetGifMetadata().RepeatCount };
            }

            return existing;
        }

        if (TryRead(metadata, HeifFormat.Instance, out HeifMetadata? heif) && heif is not null)
        {
            return heif;
        }

        uint repetitions = metadata.DecodedImageFormat switch
        {
            GifFormat => metadata.GetGifMetadata().RepeatCount,
            WebpFormat => Convert.ToUInt32(WebpRepeats?.GetValue(metadata.GetWebpMetadata())),
            PngFormat => Convert.ToUInt32(PngRepeats?.GetValue(metadata.GetPngMetadata())),
            _ => 1,
        };

        return new HeifMetadata { RepeatCount = repetitions };
    }

    internal static TimeSpan ReadDuration(ImageFrameMetadata frame)
    {
        if (WebpDelay is not null && frame.TryGetFormatMetadata(WebpFormat.Instance, out var webp) && webp is not null)
        {
            return TimeSpan.FromMilliseconds(Convert.ToDouble(WebpDelay.GetValue(webp)));
        }

        if (TryReadPng is not null)
        {
            object?[] arguments = { frame, null };
            if (TryReadPng.Invoke(null, arguments) is true && PngDelay?.GetValue(arguments[1]) is Rational delay)
            {
                return TimeSpan.FromSeconds(delay.Numerator / (delay.Denominator == 0 ? 100d : delay.Denominator));
            }
        }

        return TimeSpan.Zero;
    }
}
