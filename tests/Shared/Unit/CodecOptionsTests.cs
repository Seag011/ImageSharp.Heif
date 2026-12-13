using ImageSharp.Heif.Interop;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif.Tests;

[Trait("Category", "Unit")]
public sealed class CodecOptionsTests
{
    [Fact]
    public void ItemSelectionRequiresANonzeroStillImageId()
    {
        Assert.Throws<ArgumentException>(() => new HeifDecoderOptions { ItemId = 0 }.Validate());
        Assert.Throws<ArgumentException>(() => new HeifDecoderOptions { ItemId = 1, Mode = HeifDecodingMode.Sequence }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => new HeifDecoderOptions { Mode = (HeifDecodingMode)10 }.Validate());
        new HeifDecoderOptions { ItemId = 1, Mode = HeifDecodingMode.Collection }.Validate();
    }

    [Fact]
    public void BufferLimitsApplyBeforeOpeningNativeContext()
    {
        byte[] bytes = new byte[17];
        HeifDecoderOptions limits = new() { MaxInputBytes = 16 };
        HeifDecoder decoder = new(limits);
        Assert.Throws<InvalidImageContentException>(() => decoder.Identify(bytes));
        Assert.Throws<InvalidImageContentException>(() => decoder.Decode(bytes));
        Assert.Throws<InvalidImageContentException>(() => decoder.Decode<Rgb24>(bytes));
        Assert.Throws<InvalidImageContentException>(() => HeifDecoder.Instance.Identify(limits, bytes));
        Assert.Throws<InvalidImageContentException>(() => HeifDecoder.Instance.Decode(limits, bytes));
    }

    [Fact]
    public void SaveHelpersRespectConfiguredLimitsAndExplicitEncoder()
    {
        Configuration configuration = new(new HeifConfigurationModule(encoder: new HeifEncoder { MaxPixels = 1 }));
        using Image<Rgba32> image = new(configuration, 2, 2);
        using MemoryStream stream = new();
        Assert.Throws<InvalidImageContentException>(() => image.SaveAsHeif(stream));
        Assert.Throws<InvalidImageContentException>(() => image.SaveAsHeic(stream));
        Assert.Throws<ArgumentOutOfRangeException>(() => image.SaveAsHeif(stream, new HeifEncoder { Quality = -1 }));
        Assert.Equal(0, stream.Length);
    }

    [Fact]
    public void InvalidFrameSelectionDoesNotWriteAnything()
    {
        using Image<Rgba32> image = new(8, 8);
        image.Frames.CreateFrame();
        using MemoryStream output = new();
        Assert.Throws<ArgumentOutOfRangeException>(() => image.SaveAsHeif(output, new HeifEncoder { PrimaryFrameIndex = 2 }));
        Assert.Throws<InvalidImageContentException>(() => image.SaveAsHeif(output, new HeifEncoder { MaxFrameCount = 1 }));
        Assert.Throws<ArgumentException>(() => image.SaveAsHeif(output,
            new HeifEncoder { Mode = HeifEncodingMode.Sequence, PrimaryFrameIndex = 1 }));
        Assert.Equal(0, output.Length);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SequenceAlphaIncludesTheLastFrame(bool transparent)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using Image<Rgba32> image = new(8, 8, new Rgba32(12, 34, 56));
        image.Frames.AddFrame(image.Frames.RootFrame);
        if (transparent)
        {
            image.Frames[1][7, 7] = new Rgba32(12, 34, 56, 128);
        }

        Assert.Equal(transparent, HeifPixels.HasTransparency(image, token));
        using Image<Bgra32> bgra = image.CloneAs<Bgra32>();
        Assert.Equal(transparent, HeifPixels.HasTransparency(bgra, token));
        using Image<Rgb24> rgb = image.CloneAs<Rgb24>();
        Assert.False(HeifPixels.HasTransparency(rgb, token));
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(0, 2)]
    [InlineData(2, 2)]
    public void ModifiedPaddingMustNotBeTrimmed(int x, int y)
    {
        using Image<Rgba32> image = new(3, 3);
        image[1, 1] = new Rgba32(12, 34, 56);
        ImageFrame<Rgba32> frame = image.Frames.RootFrame;
        CancellationToken token = TestContext.Current.CancellationToken;
        Assert.True(HeifPixels.HasEmptyPadding(frame, new Size(2, 2), token));
        Assert.False(HeifPixels.HasEmptyPadding(frame, new Size(4, 2), token));
        image[x, y] = new Rgba32(12, 34, 56);
        Assert.False(HeifPixels.HasEmptyPadding(frame, new Size(2, 2), token));
    }
}
