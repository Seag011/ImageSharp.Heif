using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Metadata;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ImageSharp.Heif.Tests;

[Collection("Native")]
[Trait("Category", "Integration")]
[Trait("Area", "Camera")]
public sealed class CameraCompatibilityTests
{
    public static TheoryData<string> IPhones => new(HeifFiles.IPhones);
    public static TheoryData<string> IPads => new(HeifFiles.IPads);
    public static TheoryData<string> Samsung => new(HeifFiles.Samsung);
    public static TheoryData<string> Cameras => new(HeifFiles.Cameras);

    [Theory]
    [MemberData(nameof(IPhones))]
    [MemberData(nameof(IPads))]
    [MemberData(nameof(Samsung))]
    [MemberData(nameof(Cameras))]
    public void CameraPhotoDecodesAndSurvivesReencoding(string relative)
    {
        SourceSample sample = HeifSamples.Manifest[relative];
        DecoderOptions options = HeifSamples.Options;
        string path = HeifSamples.FilePath(relative);
        bool rotated = relative == HeifFiles.ExifOnlyRotation;
        Size size = new(sample.Width!.Value, sample.Height!.Value);
        Size display = rotated ? new Size(size.Height, size.Width) : size;

        ImageInfo info = Image.Identify(options, path);
        Assert.Equal(display, info.Size);
        AssertMetadata(sample, info.Metadata);
        AssertFrame(sample, Assert.Single(info.FrameMetadataCollection).GetHeifFrameMetadata());

        using Image<Rgba32> photo = Image.Load<Rgba32>(options, path);
        Assert.Equal(display, photo.Size);
        AssertMetadata(sample, photo.Metadata);
        Assert.Single(photo.Frames);
        AssertFrame(sample, photo.Frames.RootFrame.GetHeifFrameMetadata());
        photo.Mutate(x => x.AutoOrient());
        Assert.Equal(display, photo.Size);
        if (rotated)
        {
            // The direct libheif reference has container transforms but no EXIF fallback.
            using Image<Rgba32> raw = photo.Clone(x => x.Rotate(RotateMode.Rotate270));
            HeifSamples.AssertPixels(relative, raw.Frames.RootFrame);
        }
        else
        {
            HeifSamples.AssertPixels(relative, photo.Frames.RootFrame);
        }

        photo.Mutate(x => x.Resize(new ResizeOptions { Mode = ResizeMode.Max, Size = new Size(384, 384) }));
        using MemoryStream output = new();
        photo.SaveAsHeic(output, new HeifEncoder { Quality = 95 });
        output.Position = 0;
        using Image<Rgba32> saved = Image.Load<Rgba32>(options, output);
        AssertMetadata(sample, saved.Metadata);
        Assert.Equal(photo.Metadata.IccProfile?.ToByteArray(), saved.Metadata.IccProfile?.ToByteArray());
        Assert.Single(saved.Frames);
        HeifSamples.AssertReconstruction(photo.Frames.RootFrame, saved.Frames.RootFrame);
    }

    private static void AssertFrame(SourceSample sample, HeifFrameMetadata frame)
    {
        Assert.Equal(sample.Bits, frame.BitDepth);
        Assert.Equal(HeifChromaSubsampling.Yuv420, frame.ChromaSubsampling);
        Assert.Equal(sample.Features.Contains("alpha"), frame.HasAlpha);
        Assert.Equal(sample.Features.Contains("thumbnail") ? 1 : 0, frame.ThumbnailCount);
        Assert.Equal(sample.Features.Contains("depth") ? 1 : 0, frame.DepthImageCount);
        Assert.Equal(sample.Aux!.Values.Sum(ids => ids.Length), frame.AuxiliaryImageCount);
        Assert.Equal(sample.Path == HeifFiles.ExifOnlyRotation ? 6 : 1, frame.AppliedExifOrientation);
    }

    private static void AssertMetadata(SourceSample sample, ImageMetadata metadata)
    {
        ExifProfile? exif = metadata.ExifProfile;
        Assert.NotNull(exif);
        Assert.True(exif.TryGetValue(ExifTag.Make, out var make));
        Assert.True(exif.TryGetValue(ExifTag.Model, out var model));
        exif.TryGetValue(ExifTag.Software, out var software);
        Assert.Equal(sample.Make, make.Value);
        Assert.Equal(sample.Model, model.Value);
        Assert.Equal(sample.Software, software?.Value);
        Assert.False(exif.TryGetValue(ExifTag.Orientation, out _));
        Assert.Equal(sample.Features.Contains("icc"), metadata.IccProfile is not null);
        Assert.Equal(sample.Features.Contains("xmp"), metadata.XmpProfile is not null);
    }
}
