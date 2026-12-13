using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif.Tests;

[Trait("Category", "Unit")]
public sealed class AnimationTests
{
    [Theory]
    [InlineData(300000, 1000u, 30u)]
    [InlineData(12500, 4000u, 5u)]
    [InlineData(833333, 10000000u, 833333u)]
    public void SharedClockPreservesFractionalDurationsAndUsesFallback(int ticks, uint clock, uint duration)
    {
        HeifFrameMetadata[] frames = [new() { Duration = TimeSpan.FromTicks(ticks) }, new()];
        uint[] values = HeifAnimation.GetDurations(frames, TimeSpan.FromMilliseconds(100), 0, out uint timescale);
        Assert.Equal(clock, timescale);
        Assert.Equal(new[] { duration, clock / 10 }, values);
        Assert.Equal(TimeSpan.Zero, frames[1].Duration);
    }

    [Fact]
    public void InvalidTimingCannotWrapOrProduceAnUnintendedLoop()
    {
        TimeSpan fallback = TimeSpan.FromMilliseconds(100);
        HeifFrameMetadata[] frames = [new()];
        Assert.Throws<ArgumentOutOfRangeException>(() => HeifAnimation.GetDurations(frames, TimeSpan.Zero, 1, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => HeifAnimation.GetDurations(frames, fallback, uint.MaxValue, out _));
        frames[0].Duration = TimeSpan.FromTicks(-1);
        Assert.Throws<ArgumentOutOfRangeException>(() => HeifAnimation.GetDurations(frames, fallback, 1, out _));
        frames[0].Duration = TimeSpan.MaxValue;
        Assert.Throws<ArgumentOutOfRangeException>(() => HeifAnimation.GetDurations(frames, fallback, 1, out _));
    }

    [Fact]
    public void CloningImageKeepsIndependentPlaybackMetadata()
    {
        using Image<Rgba32> image = new(2, 2);
        TimeSpan duration = TimeSpan.FromMilliseconds(120);
        HeifAnimation.SetRepeatCount(image.Metadata, 2);
        HeifAnimation.SetDuration(image.Frames.RootFrame.Metadata, duration);
        using Image<Rgba32> clone = image.Clone();
        Assert.Equal(2u, clone.GetHeifMetadata().RepeatCount);
        Assert.Equal(duration, clone.Frames.RootFrame.GetHeifFrameMetadata().Duration);
        clone.GetHeifMetadata().RepeatCount = 0;
        clone.Frames.RootFrame.GetHeifFrameMetadata().Duration = TimeSpan.Zero;
        Assert.Equal(2u, HeifAnimation.ReadImage(image.Metadata).RepeatCount);
        Assert.Equal(duration, HeifAnimation.ReadFrame(image.Frames.RootFrame.Metadata).Duration);
    }
}
