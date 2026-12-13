using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace ImageSharp.Heif.Tests;

[Collection("Native")]
[Trait("Category", "Integration")]
[Trait("Area", "Features")]
public sealed class FrameEncodingTests
{
    [Fact]
    public void BurstLoadsPrimaryFirstAndCanBeSavedWithADifferentPrimary()
    {
        string path = HeifSamples.FilePath(HeifFiles.Burst);
        using Image<Rgba32> burst = HeifDecoder.Instance.Decode<Rgba32>(path);
        Assert.Equal(4, burst.Frames.Count);
        Assert.False(burst.GetHeifMetadata().IsSequence);
        Assert.Equal(3u, burst.GetHeifMetadata().PrimaryItemId);
        uint[] ids = [3, 1, 2, 4];
        for (int i = 0; i < ids.Length; i++)
        {
            Assert.Equal(ids[i], burst.Frames[i].GetHeifFrameMetadata().ItemId);
            HeifSamples.AssertPixels($"{HeifFiles.Burst}#{ids[i]}", burst.Frames[i]);
        }

        burst.Mutate(x => x.Resize(320, 240));
        using MemoryStream data = new();
        burst.SaveAsHeif(data, new HeifEncoder { PrimaryFrameIndex = 2, Quality = 95 });
        data.Position = 0;
        using Image<Rgba32> saved = HeifDecoder.Instance.Decode<Rgba32>(data);
        Assert.False(saved.GetHeifMetadata().IsSequence);
        Assert.Equal(4, saved.Frames.Count);
        int[] order = [2, 0, 1, 3];
        for (int i = 0; i < order.Length; i++)
        {
            HeifSamples.AssertReconstruction(burst.Frames[order[i]], saved.Frames[i]);
        }
    }

    [Fact]
    public void ItemSelectionPreservesSourceCountAndRejectsMissingImages()
    {
        string path = HeifSamples.FilePath(HeifFiles.Burst);
        HeifDecoderOptions options = new() { ItemId = 4 };
        HeifDecoder decoder = HeifDecoder.Instance;
        using Image<Rgba32> image = decoder.Decode<Rgba32>(options, path);
        Assert.Single(image.Frames);
        Assert.Equal(4L, image.GetHeifMetadata().FrameCount);
        Assert.Equal(3u, image.GetHeifMetadata().PrimaryItemId);
        Assert.Equal(4u, image.GetHeifMetadata().RootItemId);
        HeifSamples.AssertPixels($"{HeifFiles.Burst}#4", image.Frames.RootFrame);
        Assert.Throws<InvalidImageContentException>(() => decoder.Identify(options with { ItemId = 9999 }, path));
        Assert.Throws<InvalidImageContentException>(() => decoder.Decode(new HeifDecoderOptions { Mode = HeifDecodingMode.Sequence }, path));
    }

    [Fact]
    public void SequenceIsDecodedInPlaybackOrderAndPreservesFractionalDurations()
    {
        string path = HeifSamples.FilePath(HeifFiles.Sequence);
        DecoderOptions options = HeifSamples.Options;
        ImageInfo info = Image.Identify(options, path);
        using Image<Rgba32> track = Image.Load<Rgba32>(options, path);
        Assert.True(track.GetHeifMetadata().IsSequence);
        Assert.Equal(new Size(640, 480), track.Size);
        Assert.Equal(24, info.FrameMetadataCollection.Count);
        Assert.Equal(24, track.Frames.Count);
        TimeSpan duration = TimeSpan.FromTicks(833333); // 1024 / 12288 seconds.
        for (int i = 0; i < track.Frames.Count; i++)
        {
            Assert.Equal(duration, info.FrameMetadataCollection[i].GetHeifMetadata().Duration);
            Assert.Equal(duration, track.Frames[i].GetHeifFrameMetadata().Duration);
            HeifSamples.AssertPixels($"{HeifFiles.Sequence}@{i}", track.Frames[i]);
        }

        track.Mutate(x => x.Resize(160, 120));
        using MemoryStream stream = new();
        track.SaveAsHeif(stream, new HeifEncoder { Quality = 95, RepeatCount = 3 });
        stream.Position = 0;
        using Image<Rgba32> saved = Image.Load<Rgba32>(options, stream);
        Assert.True(saved.GetHeifMetadata().IsSequence);
        Assert.Equal(3u, saved.GetHeifMetadata().RepeatCount);
        Assert.Equal(24, saved.Frames.Count);
        for (int i = 0; i < saved.Frames.Count; i++)
        {
            Assert.Equal(duration, saved.Frames[i].GetHeifFrameMetadata().Duration);
            HeifSamples.AssertReconstruction(track.Frames[i], saved.Frames[i]);
        }
    }

    [Fact]
    public void SequencePosterAndLimitedPlaybackAreSeparateSelections()
    {
        string path = HeifSamples.FilePath(HeifFiles.Sequence);
        HeifDecoder decoder = HeifDecoder.Instance;
        HeifDecoderOptions posterOptions = new() { Mode = HeifDecodingMode.Collection };
        using Image<Rgba32> poster = decoder.Decode<Rgba32>(posterOptions, path);
        Assert.Single(poster.Frames);
        Assert.False(poster.GetHeifMetadata().IsSequence);
        HeifSamples.AssertPixels(HeifFiles.Sequence, poster.Frames.RootFrame);
        HeifDecoderOptions prefix = new() { GeneralOptions = new DecoderOptions { MaxFrames = 2 } };
        using Image<Rgba32> animation = decoder.Decode<Rgba32>(prefix, path);
        Assert.Equal(2, animation.Frames.Count);
        Assert.Equal(24L, animation.GetHeifMetadata().FrameCount);
        HeifSamples.AssertPixels($"{HeifFiles.Sequence}@1", animation.Frames[1]);
    }

    [Theory]
    [InlineData(true, false, 64, 64)]
    [InlineData(false, false, 96, 80)]
    [InlineData(true, true, 96, 80)]
    public void MixedSizeCollectionTrimsOnlyUntouchedPadding(bool preserve, bool edit, int width, int height)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "mixed-sizes.heic");
        using Image<Rgba32> image = HeifDecoder.Instance.Decode<Rgba32>(path);
        if (edit)
        {
            image[95, 79] = new Rgba32(220, 30, 30);
        }

        using MemoryStream output = new();
        image.SaveAsHeif(output, new HeifEncoder { Mode = HeifEncodingMode.Collection, PreserveFrameSizes = preserve });
        output.Position = 0;
        using Image<Rgba32> saved = HeifDecoder.Instance.Decode<Rgba32>(output);
        Assert.Equal(3, saved.Frames.Count);
        Assert.Equal(new Size(width, height), saved.Frames.RootFrame.GetHeifFrameMetadata().OriginalSize);
        Assert.Equal(preserve ? new Size(96, 64) : saved.Size, saved.Frames[1].GetHeifFrameMetadata().OriginalSize);
        Assert.Equal(preserve ? new Size(64, 80) : saved.Size, saved.Frames[2].GetHeifFrameMetadata().OriginalSize);
        Assert.Equal(edit ? 255 : 0, saved[95, 79].A);
    }

    [Fact]
    public void SequenceModeUsesFallbackForUntimedFramesAndCanLoopForever()
    {
        string path = HeifSamples.FilePath(HeifFiles.Burst);
        using Image<Rgba32> burst = HeifDecoder.Instance.Decode<Rgba32>(path);
        burst.Mutate(x => x.Resize(160, 120));
        burst.Frames[1].GetHeifFrameMetadata().Duration = TimeSpan.FromMilliseconds(250);
        using MemoryStream data = new();
        burst.SaveAsHeif(data, new HeifEncoder
        {
            Mode = HeifEncodingMode.Sequence,
            DefaultFrameDuration = TimeSpan.FromMilliseconds(75),
            RepeatCount = 0
        });

        data.Position = 0;
        using Image saved = HeifDecoder.Instance.Decode(data);
        Assert.True(saved.GetHeifMetadata().IsSequence);
        Assert.Equal(0u, saved.GetHeifMetadata().RepeatCount);
        Assert.Equal(4, saved.Frames.Count);
        for (int i = 0; i < saved.Frames.Count; i++)
        {
            Assert.Equal(TimeSpan.FromMilliseconds(i == 1 ? 250 : 75), saved.Frames[i].GetHeifFrameMetadata().Duration);
        }
    }

    [Theory]
    [InlineData("gif", true)]
    [InlineData("webp", true)]
    [InlineData("apng", true)]
    [InlineData("gif", false)]
    [InlineData("webp", false)]
    [InlineData("apng", false)]
    public void TimedSequenceCanPassThroughImageSharpAnimationFormats(string format, bool registered)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sequence.heics");
        using Image<Rgba32> track = registered
            ? Image.Load<Rgba32>(HeifSamples.Options, path)
            : HeifDecoder.Instance.Decode<Rgba32>(path);
        IImageEncoder encoder = format switch
        {
            "gif" => new GifEncoder(),
            "webp" => new WebpEncoder(),
            "apng" => new PngEncoder(),
            _ => throw new ArgumentOutOfRangeException(nameof(format))
        };

        using MemoryStream data = new();
        track.Save(data, encoder);
        data.Position = 0;
        using Image converted = Image.Load(data);
        using MemoryStream heif = new();
        converted.SaveAsHeif(heif);
        heif.Position = 0;
        using Image saved = HeifDecoder.Instance.Decode(heif);
        Assert.True(saved.GetHeifMetadata().IsSequence);
        Assert.Equal(2u, saved.GetHeifMetadata().RepeatCount);
        Assert.Equal(3, saved.Frames.Count);
        for (int i = 0; i < saved.Frames.Count; i++)
        {
            Assert.Equal(TimeSpan.FromMilliseconds(100 * (i + 1)), saved.Frames[i].GetHeifFrameMetadata().Duration);
        }
    }
}
