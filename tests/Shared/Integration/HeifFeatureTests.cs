using System.Security.Cryptography;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ImageSharp.Heif.Tests;

[Collection("Native")]
[Trait("Category", "Integration")]
[Trait("Area", "Features")]
public sealed class HeifFeatureTests
{
    public static TheoryData<string> PixelFormats => new(HeifFiles.PixelFormats);
    public static TheoryData<string> Grids => new(HeifFiles.Grids);
    public static TheoryData<string> Orientations => new(HeifFiles.Orientations);

    [Fact]
    public void FileCollectionsCoverTheOriginalManifestAndMatchItsHashes()
    {
        string[] paths = HeifFiles.All.Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(HeifSamples.Manifest.Keys.Order(StringComparer.Ordinal), paths);
        foreach (string relative in paths)
        {
            Assert.False(Path.IsPathRooted(relative));
            Assert.DoesNotContain("..", relative.Split('/'));
            using FileStream stream = File.OpenRead(HeifSamples.FilePath(relative));
            string hash = Convert.ToHexString(SHA256.HashData(stream));
            Assert.True(string.Equals(HeifSamples.Manifest[relative].Sha256, hash, StringComparison.OrdinalIgnoreCase),
                $"Checksum mismatch for {relative}");
        }
    }

    [Theory]
    [MemberData(nameof(PixelFormats))]
    public void SourcePrecisionAndChromaAreDistinctFromRgbaOutput(string relative)
    {
        SourceSample sample = HeifSamples.Manifest[relative];
        HeifChromaSubsampling chroma = sample.Chroma switch
        {
            400 => HeifChromaSubsampling.Monochrome,
            420 => HeifChromaSubsampling.Yuv420,
            422 => HeifChromaSubsampling.Yuv422,
            444 => HeifChromaSubsampling.Yuv444,
            _ => throw new InvalidDataException(relative)
        };

        string path = HeifSamples.FilePath(relative);
        DecoderOptions options = HeifSamples.Options;
        ImageInfo info = Image.Identify(options, path);
        HeifFrameMetadata frame = Assert.Single(info.FrameMetadataCollection).GetHeifFrameMetadata();
        Assert.Equal(sample.Bits, info.GetHeifMetadata().BitDepth);
        Assert.Equal(sample.Bits, frame.BitDepth);
        Assert.Equal(chroma, frame.ChromaSubsampling);
        Assert.Equal(32, info.PixelType.BitsPerPixel);
        using Image<Rgba32> image = Image.Load<Rgba32>(options, path);
        Assert.Equal(new Size(sample.Width!.Value, sample.Height!.Value), image.Size);
        Assert.Equal(sample.Bits, image.GetHeifMetadata().BitDepth);
        Assert.Equal(chroma, image.Frames.RootFrame.GetHeifFrameMetadata().ChromaSubsampling);
        Assert.Equal(sample.Features.Contains("icc"), image.Metadata.IccProfile is not null);
        HeifSamples.AssertPixels(relative, image.Frames.RootFrame);
    }

    [Theory]
    [MemberData(nameof(Grids))]
    public void GridDecodesAsOnePictureIncludingTileEdges(string relative)
    {
        SourceSample sample = HeifSamples.Manifest[relative];
        string path = HeifSamples.FilePath(relative);
        using Image<Rgba32> image = HeifDecoder.Instance.Decode<Rgba32>(path);
        Assert.Single(image.Frames);
        Assert.Equal(new Size(sample.Width!.Value, sample.Height!.Value), image.Size);
        HeifSamples.AssertPixels(relative, image.Frames.RootFrame);
    }

    [Theory]
    [MemberData(nameof(Orientations))]
    public void ContainerRotationAndMirroringAreAppliedExactlyOnce(string relative)
    {
        SourceSample sample = HeifSamples.Manifest[relative];
        string path = HeifSamples.FilePath(relative);
        using Image<Rgba32> image = HeifDecoder.Instance.Decode<Rgba32>(path);
        HeifFrameMetadata metadata = image.Frames.RootFrame.GetHeifFrameMetadata();
        Assert.Equal(sample.Features.Contains("irot") || sample.Features.Contains("imir"), metadata.HasContainerOrientation);
        Assert.Equal(1, metadata.AppliedExifOrientation);
        Assert.False(image.Metadata.ExifProfile!.TryGetValue(ExifTag.Orientation, out _));
        Assert.Equal(new Size(1200, 800), image.Size);
        HeifSamples.AssertPixels(relative, image.Frames.RootFrame);
        image.Mutate(x => x.AutoOrient());
        HeifSamples.AssertPixels(relative, image.Frames.RootFrame);
    }

    [Fact]
    public void ExifOnlyRotationCanBeDisabledAndStillWorksWithSkipMetadata()
    {
        string path = HeifSamples.FilePath(HeifFiles.ExifOnlyRotation);
        HeifDecoder decoder = HeifDecoder.Instance;
        HeifDecoderOptions options = new() { GeneralOptions = new DecoderOptions { SkipMetadata = true } };
        ImageInfo oriented = decoder.Identify(options, path);
        Assert.Equal(new Size(3024, 4032), oriented.Size);
        Assert.Equal(6, oriented.FrameMetadataCollection[0].GetHeifFrameMetadata().AppliedExifOrientation);
        Assert.Null(oriented.Metadata.ExifProfile);
        using Image<Rgba32> raw = decoder.Decode<Rgba32>(options with { UseExifOrientation = false }, path);
        Assert.Equal(new Size(4032, 3024), raw.Size);
        Assert.Null(raw.Metadata.ExifProfile);
        HeifSamples.AssertPixels(HeifFiles.ExifOnlyRotation, raw.Frames.RootFrame);
    }

    [Theory]
    [InlineData(HeifFiles.Thumbnail, 1, 0, 0)]
    [InlineData(HeifFiles.Depth, 0, 1, 0)]
    [InlineData(HeifFiles.Portrait, 1, 1, 9)]
    public void RelatedImagesAreCountedButDoNotBecomeFrames(string relative, int thumbnails, int depth, int auxiliary)
    {
        using Image<Rgba32> photo = HeifDecoder.Instance.Decode<Rgba32>(HeifSamples.FilePath(relative));
        Assert.Single(photo.Frames);
        HeifFrameMetadata frame = photo.Frames.RootFrame.GetHeifFrameMetadata();
        Assert.Equal(thumbnails, frame.ThumbnailCount);
        Assert.Equal(depth, frame.DepthImageCount);
        Assert.Equal(auxiliary, frame.AuxiliaryImageCount);
        HeifSamples.AssertPixels(relative, photo.Frames.RootFrame);
    }

    [Fact]
    public void PartialTransparencySurvivesEncoding()
    {
        using Image<Rgba32> photo = HeifDecoder.Instance.Decode<Rgba32>(HeifSamples.FilePath(HeifFiles.Alpha));
        Assert.True(photo.GetHeifMetadata().HasAlpha);
        Assert.Equal(0, photo[0, 0].A);
        Assert.Equal(127, photo[600, 600].A);
        Assert.Equal(255, photo[200, 200].A);
        HeifSamples.AssertPixels(HeifFiles.Alpha, photo.Frames.RootFrame);
        using MemoryStream stream = new();
        photo.SaveAsHeif(stream, new HeifEncoder { Quality = 95 });
        stream.Position = 0;
        using Image<Rgba32> saved = HeifDecoder.Instance.Decode<Rgba32>(stream);
        Assert.True(saved.GetHeifMetadata().HasAlpha);
        Assert.Single(saved.Frames);
        HeifSamples.AssertReconstruction(photo.Frames.RootFrame, saved.Frames.RootFrame);
    }

    [Fact]
    public void ExifGpsCaptureTimeAndXmpSurviveEncodingAndCanBeSkipped()
    {
        string path = HeifSamples.FilePath(HeifFiles.ExifGps);
        using Image<Rgba32> photo = HeifDecoder.Instance.Decode<Rgba32>(path);
        HeifSamples.AssertPixels(HeifFiles.ExifGps, photo.Frames.RootFrame);
        Assert.NotNull(photo.Metadata.XmpProfile);
        photo.Mutate(x => x.Resize(160, 120));
        using MemoryStream stream = new();
        photo.SaveAsHeif(stream);
        byte[] bytes = stream.ToArray();
        using Image saved = HeifDecoder.Instance.Decode(bytes);
        Assert.Equal(photo.Metadata.XmpProfile.ToByteArray(), saved.Metadata.XmpProfile!.ToByteArray());
        ExifProfile exif = saved.Metadata.ExifProfile!;
        Assert.True(exif.TryGetValue(ExifTag.DateTimeOriginal, out var date));
        Assert.Equal("2026:01:01 12:00:00", date.Value);
        Assert.True(photo.Metadata.ExifProfile!.TryGetValue(ExifTag.GPSLatitude, out var original));
        Assert.True(exif.TryGetValue(ExifTag.GPSLatitude, out var latitude));
        Assert.Equal(original.Value, latitude.Value);
        Assert.True(exif.TryGetValue(ExifTag.GPSLongitude, out _));
        DecoderOptions skip = new() { Configuration = HeifSamples.Options.Configuration, SkipMetadata = true };
        ImageInfo info = Image.Identify(skip, bytes);
        Assert.Null(info.Metadata.ExifProfile);
        Assert.Null(info.Metadata.XmpProfile);
        using Image withoutMetadata = Image.Load(skip, bytes);
        Assert.Null(withoutMetadata.Metadata.ExifProfile);
        Assert.Null(withoutMetadata.Metadata.XmpProfile);
    }

    [Fact]
    public void TruncatedPayloadAllowsHeaderInspectionButCannotBeDecoded()
    {
        string path = HeifSamples.FilePath(HeifFiles.Truncated);
        DecoderOptions options = HeifSamples.Options;
        Assert.Same(HeifFormat.Instance, Image.DetectFormat(options, path));
        Assert.Equal(new Size(1600, 1200), Image.Identify(options, path).Size);
        HeifCodecException error = Assert.Throws<HeifCodecException>(() => Image.Load(options, path));
        Assert.Equal((2, 100), (error.ErrorCode, error.SuberrorCode));
    }

    [Fact]
    public void NativeItemLimitAppliesToHeaderAndPixelReads()
    {
        string path = HeifSamples.FilePath(HeifFiles.ItemLimit);
        DecoderOptions options = HeifSamples.Options;
        Assert.Same(HeifFormat.Instance, Image.DetectFormat(options, path));
        HeifCodecException header = Assert.Throws<HeifCodecException>(() => Image.Identify(options, path));
        HeifCodecException pixels = Assert.Throws<HeifCodecException>(() => Image.Load(options, path));
        Assert.Equal((6, 1000), (header.ErrorCode, header.SuberrorCode));
        Assert.Equal((6, 1000), (pixels.ErrorCode, pixels.SuberrorCode));
    }
}
