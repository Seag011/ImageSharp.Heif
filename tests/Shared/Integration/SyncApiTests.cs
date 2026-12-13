using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ImageSharp.Heif.Tests;

[Collection("Native")]
[Trait("Category", "Integration")]
[Trait("Area", "Api")]
public sealed class SyncApiTests
{
    public static TheoryData<string> DetectionCases => new(HeifFiles.DetectionCases);
    public static TheoryData<string> Unsupported => new(HeifFiles.Unsupported);

    [Theory]
    [MemberData(nameof(DetectionCases))]
    public void RegisteredFormatDetectsContentAndLoadsFromPathStreamAndSpan(string relative)
    {
        string path = HeifSamples.FilePath(relative);
        DecoderOptions options = HeifSamples.Options;
        byte[] file = File.ReadAllBytes(path);
        using MemoryStream input = new(file);
        Assert.Same(HeifFormat.Instance, Image.DetectFormat(options, path));
        Assert.Same(HeifFormat.Instance, Image.DetectFormat(options, input));
        Assert.Same(HeifFormat.Instance, Image.DetectFormat(options, file.AsSpan()));
        input.Position = 0;
        ImageInfo info = Image.Identify(options, input);
        Assert.Same(HeifFormat.Instance, info.Metadata.DecodedImageFormat);
        Assert.Equal(Image.Identify(options, path).Size, info.Size);
        Assert.Equal(Image.Identify(options, file.AsSpan()).Size, info.Size);

        input.Position = 0;
        using Image untyped = Image.Load(options, input);
        using Image<Rgba32> fromPath = Image.Load<Rgba32>(options, path);
        using Image<Rgba32> fromSpan = Image.Load<Rgba32>(options, file.AsSpan());
        Assert.IsType<Image<Rgba32>>(untyped);
        Assert.Same(HeifFormat.Instance, untyped.Metadata.DecodedImageFormat);
        Assert.Equal(info.Size, untyped.Size);
        Assert.Equal(info.Size, fromPath.Size);
        Assert.Equal(info.FrameMetadataCollection.Count, fromSpan.Frames.Count);
        Assert.Equal(fromPath[100, 100], fromSpan[100, 100]);
        Assert.True(input.CanRead);
        if (!info.GetHeifMetadata().IsSequence)
        {
            HeifSamples.AssertPixels(relative, fromSpan.Frames.RootFrame);
        }
    }

    [Theory]
    [MemberData(nameof(Unsupported))]
    public void UnsupportedContentIsNotClaimedEvenWithHeicExtension(string relative)
    {
        string path = HeifSamples.FilePath(relative);
        DecoderOptions options = HeifSamples.Options;
        Assert.Throws<UnknownImageFormatException>(() => Image.DetectFormat(options, path));
        Assert.Throws<UnknownImageFormatException>(() => Image.Identify(options, path));
        Assert.Throws<UnknownImageFormatException>(() => Image.Load(options, path));
    }

    [Fact]
    public void DirectDecoderAcceptsSlicedBufferAndDoesNotRequireGlobalRegistration()
    {
        string path = HeifSamples.FilePath(HeifFiles.OddCrop);
        byte[] bytes = [0, 0, .. File.ReadAllBytes(path), 0];
        ReadOnlySpan<byte> slice = bytes.AsSpan(2, bytes.Length - 3);
        HeifDecoder decoder = HeifDecoder.Instance;
        Assert.Equal(new Size(320, 427), decoder.Identify(path).Size);
        Assert.Equal(new Size(320, 427), decoder.Identify(slice).Size);
        using Image fromPath = decoder.Decode(path);
        using Image fromBuffer = decoder.Decode(slice);
        using Image<Rgba32> rgb = decoder.Decode<Rgba32>(slice);
        HeifSamples.AssertPixels(HeifFiles.OddCrop, rgb.Frames.RootFrame);
        Assert.Equal(fromPath.Size, fromBuffer.Size);

        using FileStream stream = File.OpenRead(path);
        Assert.Equal(fromBuffer.Size, decoder.Identify(stream).Size);
        stream.Position = 0;
        using Image fromStream = decoder.Decode(stream);
        Assert.Equal(rgb.Size, fromStream.Size);
        Assert.True(stream.CanRead);
        Assert.False(Configuration.Default.ImageFormatsManager.TryFindFormatByFileExtension("heic", out _));
    }

    [Fact]
    public void ExplicitOptionsOverrideInstanceSelectionAndRespectGeneralOptions()
    {
        string path = HeifSamples.FilePath(HeifFiles.Burst);
        byte[] data = File.ReadAllBytes(path);
        HeifDecoder decoder = new(new HeifDecoderOptions { ItemId = 1 });
        HeifDecoderOptions options = new()
        {
            ItemId = 2,
            GeneralOptions = new DecoderOptions { TargetSize = new Size(160, 120), SkipMetadata = true }
        };

        Assert.Equal(1u, decoder.Identify(data).GetHeifMetadata().RootItemId);
        Assert.Equal(2u, decoder.Identify(options, path).GetHeifMetadata().RootItemId);
        Assert.Equal(2u, decoder.Identify(options, data).GetHeifMetadata().RootItemId);
        using Image selected = decoder.Decode(options, path);
        using Image<Rgb24> rgb = decoder.Decode<Rgb24>(options, data);
        using Image<Rgb24> fromPath = decoder.Decode<Rgb24>(options, path);
        Assert.Equal(new Size(160, 120), selected.Size);
        Assert.Equal(selected.Size, rgb.Size);
        Assert.Equal(rgb[50, 50], fromPath[50, 50]);
        Assert.Equal(2u, rgb.GetHeifMetadata().RootItemId);
        Assert.Single(rgb.Frames);
        using Image other = decoder.Decode(data);
        Assert.Equal(1u, other.GetHeifMetadata().RootItemId);
    }

    [Theory]
    [InlineData(".heic")]
    [InlineData(".heif")]
    [InlineData(".hif")]
    public void SaveByExtensionAndExplicitHelpersWriteReadableFiles(string extension)
    {
        DecoderOptions options = HeifSamples.Options;
        using Image<Rgba32> image = Image.Load<Rgba32>(options, HeifSamples.FilePath(HeifFiles.OddCrop));
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}{extension}");
        try
        {
            image.Save(path);
            Assert.Same(HeifFormat.Instance, Image.DetectFormat(options, path));
            image.SaveAsHeif(path);
            Assert.Equal(image.Size, Image.Identify(options, path).Size);
            image.SaveAsHeic(path, new HeifEncoder { Quality = 95 });
            using Image<Rgba32> saved = Image.Load<Rgba32>(options, path);
            HeifSamples.AssertReconstruction(image.Frames.RootFrame, saved.Frames.RootFrame);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void RegisteredCodecWorksThroughImageSharpInterfaces()
    {
        string path = HeifSamples.FilePath(HeifFiles.OddCrop);
        DecoderOptions options = HeifSamples.Options;
        ImageFormatManager manager = options.Configuration.ImageFormatsManager;
        IImageDecoder decoder = manager.GetDecoder(HeifFormat.Instance);
        IImageEncoder encoder = manager.GetEncoder(HeifFormat.Instance);
        using FileStream source = File.OpenRead(path);
        ImageInfo header = decoder.Identify(options, source);
        source.Position = 0;
        using Image<Rgba32> photo = decoder.Decode<Rgba32>(options, source);
        Assert.Equal(header.Size, photo.Size);
        using MemoryStream output = new();
        encoder.Encode(photo, output);
        output.Position = 0;
        using Image saved = decoder.Decode(options, output);
        Assert.Equal(photo.Size, saved.Size);
        Assert.True(source.CanRead);
        Assert.True(output.CanWrite);
    }

    [Fact]
    public void SynchronousOperationsLeaveNonSeekableStreamsOpen()
    {
        using FileStream input = File.OpenRead(HeifSamples.FilePath(HeifFiles.OddCrop));
        using NonSeekableStream reader = new(input);
        using Image<Rgba32> photo = HeifDecoder.Instance.Decode<Rgba32>(reader);
        using MemoryStream data = new();
        using NonSeekableStream writer = new(data);
        photo.SaveAsHeif(writer);
        Assert.True(reader.CanRead);
        Assert.True(writer.CanWrite);
        data.Position = 0;
        using Image restored = HeifDecoder.Instance.Decode(data);
        Assert.Equal(photo.Size, restored.Size);
    }

    [Fact]
    public void RegisteredEncoderAndExplicitEncoderRespectSkipMetadata()
    {
        Configuration configuration = new(new HeifConfigurationModule(encoder: new HeifEncoder { SkipMetadata = true }));
        DecoderOptions options = new() { Configuration = configuration };
        using Image<Rgba32> image = Image.Load<Rgba32>(options, HeifSamples.FilePath(HeifFiles.ExifGps));
        image.Mutate(x => x.Resize(160, 120));
        using MemoryStream stream = new();
        image.SaveAsHeic(stream);
        ImageInfo stripped = Image.Identify(options, stream.ToArray());
        Assert.Null(stripped.Metadata.ExifProfile);
        Assert.Null(stripped.Metadata.XmpProfile);
        stream.SetLength(0);
        image.SaveAsHeif(stream, new HeifEncoder());
        ImageInfo preserved = Image.Identify(options, stream.ToArray());
        Assert.NotNull(preserved.Metadata.ExifProfile);
        Assert.NotNull(preserved.Metadata.XmpProfile);
    }
}
