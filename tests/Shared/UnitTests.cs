using System.Buffers.Binary;
using System.Text;
using ImageSharp.Heif.Interop;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif.Tests;

[Trait("Category", "Unit")]
public sealed class UnitTests
{
    [Theory]
    [InlineData("heic")]
    [InlineData("heix")]
    [InlineData("hevc")]
    [InlineData("hevx")]
    public void DetectsHevcMajorBrands(string brand)
    {
        Assert.True(new HeifImageFormatDetector().TryDetectFormat(Header(brand), out IImageFormat? format));
        Assert.Same(HeifFormat.Instance, format);
    }

    [Theory]
    [InlineData("avif")]
    [InlineData("avis")]
    [InlineData("mif1")]
    [InlineData("jpeg")]
    public void DoesNotClaimOtherCodecs(string brand)
    {
        Assert.False(new HeifImageFormatDetector().TryDetectFormat(Header(brand), out IImageFormat? format));
        Assert.Null(format);
    }

    [Fact]
    public void ImageSharpDetectsCompactHeicBeforeDecoding()
    {
        byte[] file = new byte[388];
        Header("heic", "mif1").CopyTo(file, 0);
        Configuration configuration = new(new HeifConfigurationModule());
        DecoderOptions options = new() { Configuration = configuration };

        Assert.Same(HeifFormat.Instance, Image.DetectFormat(options, file));
    }

    [Fact]
    public void FindsCompatibleHevcBrandButNotMinorVersion()
    {
        Assert.True(new HeifImageFormatDetector().TryDetectFormat(Header("mif1", "heic"), out _));
        byte[] header = Header("mif1");
        Encoding.ASCII.GetBytes("heic").CopyTo(header, 12);
        Assert.False(new HeifImageFormatDetector().TryDetectFormat(header, out _));
    }

    [Fact]
    public void DoesNotReadBrandsFromFollowingBoxes()
    {
        byte[] header = Header("mif1", "heic");
        BinaryPrimitives.WriteUInt32BigEndian(header, 16);
        Assert.False(new HeifImageFormatDetector().TryDetectFormat(header, out _));
    }

    [Fact]
    public void DoesNotClaimAvifWithAnHevcCompatibleBrand()
    {
        Assert.False(new HeifImageFormatDetector().TryDetectFormat(Header("avif", "heic"), out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(15)]
    public void RejectsShortHeaders(int length)
    {
        Assert.False(new HeifImageFormatDetector().TryDetectFormat(new byte[length], out _));
    }

    [Theory]
    [InlineData(8u)]
    [InlineData(17u)]
    public void RejectsMalformedFtypSize(uint size)
    {
        byte[] header = Header("heic");
        BinaryPrimitives.WriteUInt32BigEndian(header, size);
        Assert.False(new HeifImageFormatDetector().TryDetectFormat(header, out _));
    }

    [Fact]
    public void SupportsExtendedBoxSize()
    {
        byte[] header = new byte[24];
        BinaryPrimitives.WriteUInt32BigEndian(header, 1);
        Encoding.ASCII.GetBytes("ftyp").CopyTo(header, 4);
        BinaryPrimitives.WriteUInt64BigEndian(header.AsSpan(8), 24);
        Encoding.ASCII.GetBytes("heic").CopyTo(header, 16);
        Assert.True(new HeifImageFormatDetector().TryDetectFormat(header, out _));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void RejectsInvalidQualityBeforeNativeLoading(int quality)
    {
        using Image<Rgba32> image = new(8, 8);
        using MemoryStream output = new();
        Assert.Throws<ArgumentOutOfRangeException>(() => image.Save(output, new HeifEncoder { Quality = quality }));
        Assert.Equal(0, output.Length);
    }

    [Fact]
    public void RejectsAmbiguousUntimedFramesInAutoModeBeforeWriting()
    {
        using Image<Rgba32> image = new(8, 8);
        image.Frames.AddFrame(image.Frames.RootFrame);
        using MemoryStream output = new();
        Assert.Throws<NotSupportedException>(() => image.Save(output, new HeifEncoder()));
        Assert.Equal(0, output.Length);
    }

    [Fact]
    public void RegisteredEncoderRejectsExcessPixelsBeforeWriting()
    {
        Configuration configuration = new(new HeifConfigurationModule(encoder: new HeifEncoder { MaxPixels = 63 }));
        using Image<Rgba32> image = new(configuration, 8, 8);
        using MemoryStream output = new();
        Assert.Throws<InvalidImageContentException>(() => image.Save(output, HeifFormat.Instance));
        Assert.Equal(0, output.Length);
    }

    [Fact]
    public void RejectsInvalidDecoderLimits()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HeifDecoder(new HeifDecoderOptions { MaxPixels = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HeifDecoder(new HeifDecoderOptions { MaxInputBytes = 1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HeifDecoder(new HeifDecoderOptions { MaxMetadataBytes = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HeifDecoder(new HeifDecoderOptions { MaxNativeMemoryBytes = 0 }));
    }

    [Fact]
    public void RegisteredDecoderEnforcesInputLimitOnIdentifyAndLoad()
    {
        byte[] bytes = new byte[new HeifImageFormatDetector().HeaderSize];
        Header("heic", "mif1").CopyTo(bytes, 0);
        HeifDecoder decoder = new(new HeifDecoderOptions { MaxInputBytes = bytes.Length - 1 });
        DecoderOptions options = new() { Configuration = new Configuration(new HeifConfigurationModule(decoder)) };
        Assert.Throws<InvalidImageContentException>(() => Image.Identify(options, bytes));
        Assert.Throws<InvalidImageContentException>(() => Image.Load(options, bytes));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, -1)]
    [InlineData(int.MaxValue, int.MaxValue)]
    [InlineData(11, 10)]
    public void RejectsInvalidOrExcessiveDimensions(int width, int height)
    {
        Assert.Throws<InvalidImageContentException>(() => ReadContext.ValidateDimensions(width, height, 100));
    }

    [Fact]
    public void ReadsFromCurrentPositionAndLeavesStreamOpen()
    {
        using MemoryStream stream = new(new byte[] { 1, 2, 3, 4 });
        stream.Position = 2;
        Assert.Equal(new byte[] { 3, 4 }, ReadContext.Read(stream, 2, TestContext.Current.CancellationToken).ToArray());
        Assert.True(stream.CanRead);
    }

    [Theory]
    [InlineData(0, 16)]
    [InlineData(16, 16)]
    [InlineData(81921, 100000)]
    public void NonSeekableInputUsesOnlyTheBytesRead(int length, int limit)
    {
        byte[] bytes = new byte[length];
        new Random(23).NextBytes(bytes);
        using MemoryStream source = new(bytes);
        using NonSeekableStream stream = new(source);
        ReadOnlyMemory<byte> data = ReadContext.Read(stream, limit, TestContext.Current.CancellationToken);

        Assert.Equal(bytes, data.ToArray());
    }

    [Fact]
    public void InputLimitWorksWithNonSeekableStreams()
    {
        using NonSeekableStream stream = new(new MemoryStream(new byte[17]));
        Assert.Throws<InvalidImageContentException>(() => ReadContext.Read(stream, 16, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void HonorsCancellationBeforeReading()
    {
        using MemoryStream stream = new(new byte[16]);
        Assert.Throws<OperationCanceledException>(() => ReadContext.Read(stream, 16, new CancellationToken(true)));
        Assert.Equal(0, stream.Position);
    }

    [Fact]
    public void ParsesExifOffsetRelativeToTheEndOfOffsetField()
    {
        byte[] exif = new byte[14];
        BinaryPrimitives.WriteUInt32BigEndian(exif, 2);
        exif[6] = 73;
        exif[7] = 73;
        Assert.Equal(exif[6..], HeifMetadataReader.ExtractExif(exif));
        BinaryPrimitives.WriteUInt32BigEndian(exif, uint.MaxValue);
        Assert.Throws<InvalidImageContentException>(() => HeifMetadataReader.ExtractExif(exif));
        Assert.Throws<InvalidImageContentException>(() => HeifMetadataReader.ExtractExif(new byte[3]));
    }

    [Fact]
    public void RegistrationIsLocalAndProvidesBothFileExtensions()
    {
        Configuration configuration = new(new HeifConfigurationModule());
        Assert.True(configuration.ImageFormatsManager.TryFindFormatByFileExtension("heic", out IImageFormat? heic));
        Assert.True(configuration.ImageFormatsManager.TryFindFormatByFileExtension("heif", out IImageFormat? heif));
        Assert.Same(heic, heif);
        Assert.IsType<HeifDecoder>(configuration.ImageFormatsManager.GetDecoder(heic!));
        Assert.IsType<HeifEncoder>(configuration.ImageFormatsManager.GetEncoder(heif!));
        Assert.False(Configuration.Default.ImageFormatsManager.TryFindFormatByFileExtension("heic", out _));
    }

#if IMAGESHARP4
    [Fact]
    public void DoesNotSilentlyDiscardIccForUnsupportedConversion()
    {
        using MemoryStream stream = new(new byte[16]);
        DecoderOptions options = new() { ColorProfileHandling = ColorProfileHandling.Convert };
        Assert.Throws<NotSupportedException>(() => new HeifDecoder().Decode(options, stream));
    }
#endif

    private static byte[] Header(string major, params string[] brands)
    {
        byte[] header = new byte[16 + brands.Length * 4];
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)header.Length);
        Encoding.ASCII.GetBytes("ftyp").CopyTo(header, 4);
        Encoding.ASCII.GetBytes(major).CopyTo(header, 8);
        for (int i = 0; i < brands.Length; i++)
        {
            Encoding.ASCII.GetBytes(brands[i]).CopyTo(header, 16 + i * 4);
        }

        return header;
    }
}
