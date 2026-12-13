using System.Buffers.Binary;
using System.Text;
using ImageSharp.Heif.Interop;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif.Tests;

[Trait("Category", "Unit")]
public sealed class FrameSelectionTests
{
    [Theory]
    [InlineData(1u, 1u, 2u, 3u)]
    [InlineData(2u, 2u, 1u, 3u)]
    [InlineData(3u, 3u, 1u, 2u)]
    [InlineData(9u, 9u, 1u, 2u)]
    public void PrimaryKeepsOtherItemsInOrderEvenOutsidePrefix(uint primary, uint first, uint second, uint third)
    {
        uint[] ids = { 1, 2, 3 };
        ReadContext.PutPrimaryFirst(ids, primary);
        Assert.Equal(new[] { first, second, third }, ids);
    }

    [Fact]
    public void RejectsZeroFrameBudget()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HeifDecoder(new HeifDecoderOptions { MaxFrameCount = 0 }));
    }

    [Fact]
    public void SequenceTimingUsesTrackTimescaleAndRoundsToTicks()
    {
        Assert.Equal(3333333, SequenceTiming.ToDuration(1, 3).Ticks);
        Assert.Equal(6666667, SequenceTiming.ToDuration(2, 3).Ticks);
        Assert.Equal(TimeSpan.FromSeconds(1), SequenceTiming.ToDuration(90000, 90000));
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(7u)]
    [InlineData(uint.MaxValue)]
    public void RejectsInvalidSequenceBoxLength(uint length)
    {
        byte[] box = new byte[8];
        BinaryPrimitives.WriteUInt32BigEndian(box, length);
        "moov"u8.CopyTo(box.AsSpan(4));
        Assert.Throws<InvalidImageContentException>(() => ReadTiming(box));
    }

    [Fact]
    public void SequenceTimingChecksSampleCountsBeforeAllocating()
    {
        byte[] header = new byte[16];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(12), 1); // Track ID.
        byte[] timing = new byte[16];
        BinaryPrimitives.WriteUInt32BigEndian(timing.AsSpan(4), 1); // One run of samples.
        BinaryPrimitives.WriteUInt32BigEndian(timing.AsSpan(8), uint.MaxValue);
        BinaryPrimitives.WriteUInt32BigEndian(timing.AsSpan(12), 100);

        byte[] Track()
        {
            byte[] table = Box("stbl", Box("stts", timing));
            byte[] media = Box("mdia", Box("minf", table));
            return Box("moov", Box("trak", [.. Box("tkhd", header), .. media]));
        }

        Assert.Throws<InvalidImageContentException>(() => ReadTiming(Track()));
        Assert.Equal(TimeSpan.FromMilliseconds(100), Assert.Single(ReadTiming(Track(), 1)).Duration);
        BinaryPrimitives.WriteUInt32BigEndian(timing.AsSpan(4), uint.MaxValue);
        Assert.Throws<InvalidImageContentException>(() => ReadTiming(Track()));
    }

    private static byte[] Box(string type, byte[] payload)
    {
        byte[] data = new byte[8 + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(data, data.Length);
        Encoding.ASCII.GetBytes(type, data.AsSpan(4, 4));
        payload.CopyTo(data, 8);

        return data;
    }

    private static IReadOnlyList<FrameDescriptor> ReadTiming(byte[] data, int requested = int.MaxValue)
    {
        return SequenceTiming.Read(data, 1, 1000, new Size(64, 64), requested, 10, TestContext.Current.CancellationToken);
    }
}

[Collection("Native")]
[Trait("Category", "Integration")]
[Trait("Area", "Features")]
public sealed class MultiFrameTests
{
    [Fact]
    public void ReadsPrimaryThenOtherItemsWithoutTheirThumbnail()
    {
        byte[] data = Fixture("collection.heic");
        ImageInfo info = Image.Identify(Options(), data);
        using Image<Rgba32> image = Image.Load<Rgba32>(Options(), data);
        Assert.Equal(3, image.Frames.Count);
        Assert.Equal(3, info.FrameMetadataCollection.Count);
        Assert.False(image.Metadata.GetFormatMetadata(HeifFormat.Instance).IsSequence);
        Assert.Equal(new Size(64, 64), image.Size);
        Assert.Equal(image.Size, info.Size);
        Assert.True(image.Frames[0][20, 20].G > 220);
        Assert.True(image.Frames[1][20, 20].R > 220);
        Assert.True(image.Frames[2][20, 20].B > 220);
        Assert.Contains("<id>1</id>", Encoding.UTF8.GetString(image.Metadata.XmpProfile!.ToByteArray()));
        uint[] expectedIds = { 3, 1, 6 };
        int[] colors = { 1, 0, 2 };
        for (int i = 0; i < expectedIds.Length; i++)
        {
            HeifFrameMetadata format = image.Frames[i].Metadata.GetFormatMetadata(HeifFormat.Instance);
            Assert.Equal(expectedIds[i], format.ItemId);
            Assert.Equal(format.ItemId, info.FrameMetadataCollection[i].GetFormatMetadata(HeifFormat.Instance).ItemId);
            Assert.Equal(TimeSpan.Zero, format.Duration);
            Assert.Contains($"<id>{colors[i]}</id>", Encoding.UTF8.GetString(image.Frames[i].Metadata.XmpProfile!.ToByteArray()));
        }
    }

    [Theory]
    [InlineData(1, 64, 64)]
    [InlineData(2, 96, 64)]
    [InlineData(3, 96, 80)]
    [InlineData(10, 96, 80)]
    public void OnlySelectedItemsContributeToCanvas(int limit, int width, int height)
    {
        DecoderOptions options = Options((uint)limit);
        byte[] data = Fixture("mixed-sizes.heic");
        ImageInfo info = Image.Identify(options, data);
        using Image<Rgba32> image = Image.Load<Rgba32>(options, data);
        Assert.Equal(new Size(width, height), image.Size);
        Assert.Equal(image.Size, info.Size);
        Assert.Equal(Math.Min(limit, 3), image.Frames.Count);
        Assert.Equal(image.Frames.Count, info.FrameMetadataCollection.Count);
#if IMAGESHARP4
        Assert.Equal(image.Frames.Count, info.FrameCount);
#endif
        Assert.True(image[63, 63].G > 220);
        Size[] sizes = { new(64, 64), new(96, 64), new(64, 80) };
        for (int i = 0; i < image.Frames.Count; i++)
        {
            Assert.Equal(sizes[i], image.Frames[i].Metadata.GetFormatMetadata(HeifFormat.Instance).OriginalSize);
            Assert.Equal(sizes[i], info.FrameMetadataCollection[i].GetFormatMetadata(HeifFormat.Instance).OriginalSize);
        }

        if (image.Frames.Count >= 2)
        {
            Assert.Equal(default(Rgba32), image.Frames[0][64, 0]);
            Assert.True(image.Frames[1][95, 63].R > 220);
        }

        if (image.Frames.Count == 3)
        {
            Assert.Equal(default(Rgba32), image.Frames[1][95, 64]);
            Assert.Equal(default(Rgba32), image.Frames[2][64, 79]);
            Assert.True(image.Frames[2][63, 79].B > 220);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(8)]
    public void PictureTrackDecodesOneCycleAndKeepsDurations(int limit)
    {
        DecoderOptions options = Options((uint)limit);
        byte[] data = Fixture("sequence.heics");
        ImageInfo info = Image.Identify(options, data);
        using Image<Rgba32> image = Image.Load<Rgba32>(options, data);
        Assert.Equal(new Size(64, 64), image.Size);
        Assert.Equal(Math.Min(limit, 3), image.Frames.Count);
        Assert.Equal(image.Frames.Count, info.FrameMetadataCollection.Count);
        HeifMetadata metadata = image.Metadata.GetFormatMetadata(HeifFormat.Instance);
        Assert.True(metadata.IsSequence);
        Assert.Equal(2u, metadata.RepeatCount);
        Assert.Equal(metadata.RepeatCount, info.Metadata.GetFormatMetadata(HeifFormat.Instance).RepeatCount);
        for (int i = 0; i < image.Frames.Count; i++)
        {
            HeifFrameMetadata frame = image.Frames[i].Metadata.GetFormatMetadata(HeifFormat.Instance);
            Assert.Null(frame.ItemId);
            Assert.Equal(TimeSpan.FromMilliseconds(100 * (i + 1)), frame.Duration);
            Assert.Equal(frame.Duration, info.FrameMetadataCollection[i].GetFormatMetadata(HeifFormat.Instance).Duration);
            Rgba32 pixel = image.Frames[i][30, 30];
            Assert.True((i == 0 ? pixel.R : i == 1 ? pixel.G : pixel.B) > 220);
        }
    }

    [Theory]
    [InlineData("loop.heics", 0u)]
    [InlineData("poster.heic", 1u)]
    public void NeitherAnInfiniteLoopNorAPosterAddsFrames(string name, uint repeatCount)
    {
        byte[] data = Fixture(name);
        ImageInfo info = Image.Identify(Options(), data);
        using Image<Rgba32> image = Image.Load<Rgba32>(Options(), data);
        Assert.Equal(3, image.Frames.Count);
        Assert.Equal(3, info.FrameMetadataCollection.Count);
        Assert.Equal(new Size(64, 64), image.Size);
        Assert.Equal(repeatCount, image.Metadata.GetFormatMetadata(HeifFormat.Instance).RepeatCount);
        Assert.True(image[20, 20].R > 220);
    }

    [Theory]
    [InlineData("sequence.heics")]
    [InlineData("collection.heic")]
    public void HardLimitsApplyAfterMaxFrames(string file)
    {
        byte[] data = Fixture(file);
        foreach (HeifDecoderOptions limits in new[]
        {
            new HeifDecoderOptions { MaxFrameCount = 2 },
            new HeifDecoderOptions { MaxPixels = 2 * 64 * 64 }
        })
        {
            DecoderOptions options = Options(limits: limits);
            Assert.Throws<InvalidImageContentException>(() => Image.Identify(options, data));
            Assert.Throws<InvalidImageContentException>(() => Image.Load(options, data));
            using Image image = Image.Load(Options(2, limits), data);
            Assert.Equal(2, image.Frames.Count);
        }
    }

    [Fact]
    public void BudgetIncludesPaddingAndAllFrameMetadata()
    {
        byte[] data = Fixture("mixed-sizes.heic");
        DecoderOptions pixels = Options(limits: new HeifDecoderOptions { MaxPixels = 96 * 80 * 3 - 1 });
        Assert.Throws<InvalidImageContentException>(() => Image.Identify(pixels, data));
        Assert.Throws<InvalidImageContentException>(() => Image.Load(pixels, data));
        HeifDecoderOptions metadata = new() { MaxMetadataBytes = 100 };
        using Image first = Image.Load(Options(1, metadata), data);
        Assert.NotNull(first.Metadata.XmpProfile);
        Assert.Throws<InvalidImageContentException>(() => Image.Load(Options(2, metadata), data));
        using Image skipped = Image.Load(Options(3, metadata, skip: true), data);
        Assert.Null(skipped.Metadata.XmpProfile);
        Assert.All(skipped.Frames, frame => Assert.Null(frame.Metadata.XmpProfile));
    }

    [Theory]
    [InlineData("sequence.heics")]
    [InlineData("collection.heic")]
    public async Task ResizesAllSelectedFramesFromNonSeekableStream(string file)
    {
        using MemoryStream data = new(Fixture(file));
        using NonSeekableStream input = new(data);
        DecoderOptions options = Options(2, size: new Size(32, 32));
        using Image<Bgra32> image = await Image.LoadAsync<Bgra32>(options, input, TestContext.Current.CancellationToken);
        Assert.True(input.CanRead);
        Assert.Equal(new Size(32, 32), image.Size);
        Assert.Equal(2, image.Frames.Count);
        Assert.True(image.Frames[0][12, 12].R != image.Frames[1][12, 12].R);
        Assert.Equal(new Size(64, 64), image.Frames[1].Metadata.GetFormatMetadata(HeifFormat.Instance).OriginalSize);
        using Image<Bgra32> clone = image.Clone();
        Assert.Equal(image.Metadata.GetFormatMetadata(HeifFormat.Instance).RepeatCount, clone.Metadata.GetFormatMetadata(HeifFormat.Instance).RepeatCount);
        Assert.Equal(image.Frames[1].Metadata.GetFormatMetadata(HeifFormat.Instance).Duration, clone.Frames[1].Metadata.GetFormatMetadata(HeifFormat.Instance).Duration);
    }

    [Fact]
    public void AuxiliaryAlphaDoesNotBecomeASeparateFrame()
    {
        using Image image = Image.Load(Options(), Fixture("with-alpha-512x512.heic"));
        Assert.Single(image.Frames);
    }

    private static DecoderOptions Options(
        uint maxFrames = int.MaxValue,
        HeifDecoderOptions? limits = null,
        bool skip = false,
        Size? size = null)
    {
        return new DecoderOptions
        {
            Configuration = new Configuration(new HeifConfigurationModule(new HeifDecoder(limits))),
            MaxFrames = maxFrames,
            TargetSize = size,
            SkipMetadata = skip
        };
    }

    private static byte[] Fixture(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
}
