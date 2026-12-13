using System.Security.Cryptography;
using System.Text.Json;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Metadata;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif.Tests;

[Collection("Native")]
[Trait("Category", "Integration")]
[Trait("Area", "Camera")]
public sealed class RealPhotoTests
{
    private static readonly string FixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "RealPhotos");
    private static readonly PhotoManifest Manifest = JsonSerializer.Deserialize<PhotoManifest>(
        File.ReadAllText(Path.Combine(FixtureDirectory, "manifest.json")),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

    public static TheoryData<string> Photos => new(Manifest.Fixtures.Select(photo => photo.FileName));

    [Theory]
    [MemberData(nameof(Photos), DisableDiscoveryEnumeration = true)]
    public void FixtureChecksumAndFormatMatchManifest(string fileName)
    {
        PhotoFixture fixture = Find(fileName);
        byte[] bytes = File.ReadAllBytes(Path.Combine(FixtureDirectory, fileName));
        Assert.Equal(fixture.Sha256, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
        HeifImageFormatDetector detector = new();
        bool detected = detector.TryDetectFormat(bytes.AsSpan(0, Math.Min(bytes.Length, detector.HeaderSize)), out IImageFormat? format);
        Assert.True(detected);
        Assert.Same(HeifFormat.Instance, format);

        Assert.False(string.IsNullOrWhiteSpace(fixture.License));
        Assert.True(Uri.TryCreate(fixture.SourceUrl, UriKind.Absolute, out _));
        Assert.True(Uri.TryCreate(fixture.LicenseUrl, UriKind.Absolute, out _));
    }

    [Theory]
    [MemberData(nameof(Photos), DisableDiscoveryEnumeration = true)]
    public void DecodesRealHeifPhotoWithExpectedPixelsAndMetadata(string fileName)
    {
        PhotoFixture fixture = Find(fileName);
        string path = Path.Combine(FixtureDirectory, fileName);
        ImageInfo info = Image.Identify(Options(), path);
        Assert.Equal(new Size(fixture.Width, fixture.Height), info.Size);
        Assert.Equal(32, info.PixelType.BitsPerPixel);
        Assert.Same(HeifFormat.Instance, info.Metadata.DecodedImageFormat);
        AssertMetadata(fixture, info.Metadata);

        using Image<Rgba32> image = Image.Load<Rgba32>(Options(), path);
        Assert.Equal(info.Size, image.Size);
        Assert.Equal(1, image.Frames.Count);
        Assert.Same(HeifFormat.Instance, image.Metadata.DecodedImageFormat);
        AssertMetadata(fixture, image.Metadata);
        Assert.NotEmpty(fixture.Pixels);
        foreach (ReferencePixel reference in fixture.Pixels)
        {
            Rgba32 actual = image[reference.X, reference.Y];
            Assert.InRange(Math.Abs(actual.R - reference.R), 0, Manifest.PixelTolerance);
            Assert.InRange(Math.Abs(actual.G - reference.G), 0, Manifest.PixelTolerance);
            Assert.InRange(Math.Abs(actual.B - reference.B), 0, Manifest.PixelTolerance);
            Assert.Equal(reference.A, actual.A);
        }
    }

    [Theory]
    [MemberData(nameof(Photos), DisableDiscoveryEnumeration = true)]
    public async Task EncodesRealPhotoWithBoundedErrorAndPreservedMetadata(string fileName)
    {
        PhotoFixture fixture = Find(fileName);
        using Image<Rgba32> source = await Image.LoadAsync<Rgba32>(
            Options(new Size(512, 512)),
            Path.Combine(FixtureDirectory, fileName),
            TestContext.Current.CancellationToken);
        Assert.InRange(source.Width, 1, 512);
        Assert.InRange(source.Height, 1, 512);
        Assert.Equal(512, Math.Max(source.Width, source.Height));
        Assert.InRange(Math.Abs(source.Width * (double)fixture.Height / fixture.Width - source.Height), 0, 1);
        byte[]? icc = source.Metadata.IccProfile?.ToByteArray();
        using MemoryStream encoded = new();
        await source.SaveAsync(encoded, new HeifEncoder { Quality = 95 }, TestContext.Current.CancellationToken);
        Assert.True(encoded.CanWrite);
        encoded.Position = 0;
        using Image<Rgba32> decoded = await Image.LoadAsync<Rgba32>(Options(), encoded, TestContext.Current.CancellationToken);
        Assert.Equal(source.Size, decoded.Size);
        AssertMetadata(fixture, decoded.Metadata);
        Assert.Equal(icc, decoded.Metadata.IccProfile?.ToByteArray());

        double meanError = TotalRgbError(source, decoded) / (3.0 * source.Width * source.Height);
        Assert.True(meanError <= 6, $"{fileName}: RGB mean absolute error {meanError:F3} exceeds 6 at Quality=95.");
    }

    private static long TotalRgbError(Image<Rgba32> source, Image<Rgba32> decoded)
    {
        long error = 0;
        source.ProcessPixelRows(decoded, (left, right) =>
        {
            for (int y = 0; y < left.Height; y++)
            {
                Span<Rgba32> expectedRow = left.GetRowSpan(y);
                Span<Rgba32> actualRow = right.GetRowSpan(y);
                for (int x = 0; x < expectedRow.Length; x++)
                {
                    Rgba32 expected = expectedRow[x];
                    Rgba32 actual = actualRow[x];
                    error += Math.Abs(expected.R - actual.R) + Math.Abs(expected.G - actual.G) + Math.Abs(expected.B - actual.B);
                    Assert.Equal(expected.A, actual.A);
                }
            }
        });

        return error;
    }

    [Fact]
    public void EncoderQualityChangesPhotoSizeAndReconstructionError()
    {
        string path = Path.Combine(FixtureDirectory, "iphone-se-2020-ios26.heic");
        using Image<Rgba32> source = Image.Load<Rgba32>(Options(new Size(256, 256)), path);

        (long bytes, long error) RoundTrip(int quality)
        {
            using MemoryStream stream = new();
            source.Save(stream, new HeifEncoder { Quality = quality, SkipMetadata = true });
            stream.Position = 0;
            using Image<Rgba32> decoded = Image.Load<Rgba32>(Options(), stream);
            Assert.Equal(source.Size, decoded.Size);

            return (stream.Length, TotalRgbError(source, decoded));
        }

        var low = RoundTrip(0);
        var high = RoundTrip(100);
        Assert.True(low.bytes < high.bytes, $"Encoded lengths at 0 and 100 were {low.bytes} and {high.bytes}.");
        Assert.True(low.error > high.error, $"RGB errors at 0 and 100 were {low.error} and {high.error}.");
    }

    [Fact]
    public void OriginalIphoneMetadataCanBeSkippedWithoutChangingPixels()
    {
        string path = Path.Combine(FixtureDirectory, "iphone-se-2020-ios26.heic");
        using Image<Rgba32> preserved = Image.Load<Rgba32>(Options(new Size(256, 256)), path);
        using Image<Rgba32> skipped = Image.Load<Rgba32>(Options(new Size(256, 256), skipMetadata: true), path);
        Assert.NotNull(preserved.Metadata.ExifProfile);
        Assert.NotNull(preserved.Metadata.IccProfile);
        Assert.Null(skipped.Metadata.ExifProfile);
        Assert.Null(skipped.Metadata.IccProfile);
        Assert.Null(skipped.Metadata.XmpProfile);
        Assert.Equal(preserved.Size, skipped.Size);
        preserved.ProcessPixelRows(skipped, (left, right) =>
        {
            for (int y = 0; y < left.Height; y++)
            {
                Assert.True(left.GetRowSpan(y).SequenceEqual(right.GetRowSpan(y)), $"Pixels changed in row {y} when skipping metadata.");
            }
        });
    }

    private static PhotoFixture Find(string fileName) => Manifest.Fixtures.Single(photo => photo.FileName == fileName);

    private static DecoderOptions Options(Size? targetSize = null, bool skipMetadata = false)
        => new()
        {
            Configuration = new Configuration(new HeifConfigurationModule()),
            TargetSize = targetSize,
            SkipMetadata = skipMetadata
        };

    private static void AssertMetadata(PhotoFixture fixture, ImageMetadata metadata)
    {
        Assert.Equal(fixture.HasExif, metadata.ExifProfile is not null);
        Assert.Equal(fixture.HasIcc, metadata.IccProfile is not null);
        AssertExif(metadata.ExifProfile, ExifTag.Make, fixture.Make);
        AssertExif(metadata.ExifProfile, ExifTag.Model, fixture.Model);
        AssertExif(metadata.ExifProfile, ExifTag.Software, fixture.Software);
        Assert.False(metadata.ExifProfile?.TryGetValue(ExifTag.Orientation, out _) ?? false);
    }

    private static void AssertExif(ExifProfile? profile, ExifTag<string> tag, string? expected)
    {
        if (expected is not null)
        {
            Assert.NotNull(profile);
            Assert.True(profile.TryGetValue(tag, out IExifValue<string>? actual));
            Assert.Equal(expected, actual!.Value);
        }
    }

    private sealed class PhotoManifest
    {
        public int PixelTolerance { get; set; }
        public PhotoFixture[] Fixtures { get; set; } = [];
    }

    private sealed class PhotoFixture
    {
        public string FileName { get; set; } = "";
        public string Sha256 { get; set; } = "";
        public int Width { get; set; }
        public int Height { get; set; }
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? Software { get; set; }
        public bool HasExif { get; set; }
        public bool HasIcc { get; set; }
        public string License { get; set; } = "";
        public string SourceUrl { get; set; } = "";
        public string LicenseUrl { get; set; } = "";
        public ReferencePixel[] Pixels { get; set; } = [];
    }

    private sealed class ReferencePixel
    {
        public int X { get; set; }
        public int Y { get; set; }
        public byte R { get; set; }
        public byte G { get; set; }
        public byte B { get; set; }
        public byte A { get; set; }
    }
}
