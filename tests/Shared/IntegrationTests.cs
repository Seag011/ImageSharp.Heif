using System.Text;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.Metadata.Profiles.Icc;
using SixLabors.ImageSharp.Metadata.Profiles.Xmp;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif.Tests;

[CollectionDefinition("Native", DisableParallelization = true)]
public sealed class NativeCollection : ICollectionFixture<NativeRuntimeFixture>
{
}

[Collection("Native")]
[Trait("Category", "Integration")]
[Trait("Area", "Api")]
public sealed class IntegrationTests(NativeRuntimeFixture runtime)
{
    private static DecoderOptions Options(bool skipMetadata = false, Size? size = null)
    {
        Configuration configuration = new(new HeifConfigurationModule());

        return new DecoderOptions { Configuration = configuration, SkipMetadata = skipMetadata, TargetSize = size };
    }

    private static byte[] Encode(Image image, HeifEncoder? encoder = null)
    {
        using MemoryStream stream = new();
        image.Save(stream, encoder ?? new HeifEncoder { Quality = 100 });
        Assert.True(stream.CanWrite);

        return stream.ToArray();
    }

    [Fact]
    public void NativeLibraryHasBothHevcCodecs()
    {
        if (runtime.LibraryPath is not null)
        {
            Assert.Equal(runtime.LibraryPath, HeifRuntime.LibraryName);
        }

        Assert.True(System.Version.Parse(HeifRuntime.Version) >= new System.Version(1, 23, 7));
        Assert.True(HeifRuntime.CanDecode);
        Assert.True(HeifRuntime.CanEncode);
    }

    [Theory]
    [InlineData(32, 24)]
    [InlineData(33, 25)]
    [InlineData(1, 1)]
    public void RoundTripPreservesDimensionsAndColor(int width, int height)
    {
        using Image<Rgba32> original = new(width, height, new Rgba32(80, 140, 200));
        byte[] data = Encode(original);
        Assert.True(new HeifImageFormatDetector().TryDetectFormat(data, out _));
        using Image<Rgba32> decoded = Image.Load<Rgba32>(Options(), data);
        Assert.Equal(original.Size, decoded.Size);
        Rgba32 pixel = decoded[width / 2, height / 2];
        Assert.InRange(Math.Abs(pixel.R - 80), 0, 8);
        Assert.InRange(Math.Abs(pixel.G - 140), 0, 8);
        Assert.InRange(Math.Abs(pixel.B - 200), 0, 8);
        Assert.Equal(255, pixel.A);
        Assert.Same(HeifFormat.Instance, decoded.Metadata.DecodedImageFormat);
    }

    [Fact]
    public void PreservesTransparency()
    {
        using Image<Rgba32> image = new(32, 32, new Rgba32(80, 140, 200, 80));
        using Image<Rgba32> decoded = Image.Load<Rgba32>(Options(), Encode(image));
        Assert.InRange(decoded[16, 16].A, (byte)76, (byte)84);
    }

    [Fact]
    public void PreservesTransparencyWhenOnlyTheBottomCornerNeedsAlpha()
    {
        using Image<Rgba32> image = new(64, 64, new Rgba32(20, 50, 90));
        for (int y = 48; y < image.Height; y++)
        {
            for (int x = 48; x < image.Width; x++)
            {
                image[x, y] = new Rgba32(20, 50, 90, 50);
            }
        }

        using Image<Rgba32> decoded = Image.Load<Rgba32>(Options(), Encode(image));
        Assert.InRange(decoded[8, 8].A, (byte)251, byte.MaxValue);
        Assert.InRange(decoded[56, 56].A, (byte)46, (byte)54);
    }

    [Fact]
    public void SupportsOtherPixelTypesAndTargetSize()
    {
        using Image<Rgb24> image = new(32, 24, new Rgb24(80, 140, 200));
        byte[] data = Encode(image);
        using Image<Bgra32> decoded = Image.Load<Bgra32>(Options(size: new Size(16, 16)), data);
        Assert.Equal(new Size(16, 12), decoded.Size);
        Assert.InRange(decoded[8, 6].B, (byte)192, (byte)208);
    }

    [Fact]
    public void IdentifyReturnsPrimarySizeAndPixelType()
    {
        using Image<Rgba32> image = new(32, 24);
        ImageInfo info = Image.Identify(Options(), Encode(image));
        Assert.Equal(image.Size, info.Size);
        Assert.Equal(32, info.PixelType.BitsPerPixel);
        Assert.Same(HeifFormat.Instance, info.Metadata.DecodedImageFormat);
    }

    [Fact]
    public void ExifAndXmpRoundTripAndCanBeSkipped()
    {
        using Image<Rgba32> image = new(32, 24);
        ExifProfile exif = new();
        exif.SetValue(ExifTag.Software, "ImageSharp.Heif test");
        image.Metadata.ExifProfile = exif;
        image.Metadata.XmpProfile = new XmpProfile(Encoding.UTF8.GetBytes("<x:xmpmeta xmlns:x='adobe:ns:meta/'><test>hello</test></x:xmpmeta>"));
        byte[] bytes = Encode(image);
        using Image loaded = Image.Load(Options(), bytes);
        Assert.True(loaded.Metadata.ExifProfile!.TryGetValue(ExifTag.Software, out IExifValue<string>? software));
        Assert.Equal("ImageSharp.Heif test", software!.Value);
        Assert.Equal(image.Metadata.XmpProfile.ToByteArray(), loaded.Metadata.XmpProfile!.ToByteArray());
        using Image skipped = Image.Load(Options(skipMetadata: true), bytes);
        Assert.Null(skipped.Metadata.ExifProfile);
        Assert.Null(skipped.Metadata.XmpProfile);
        using Image omitted = Image.Load(Options(), Encode(image, new HeifEncoder { SkipMetadata = true }));
        Assert.Null(omitted.Metadata.ExifProfile);
        Assert.Null(omitted.Metadata.XmpProfile);
    }

    [Fact]
    public void IccProfileRoundTripsAndCanBeSkipped()
    {
        using Image<Rgba32> image = new(32, 24, new Rgba32(80, 140, 200));
        byte[] profile = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "srgb.icc"));
        image.Metadata.IccProfile = new IccProfile(profile);
        byte[] data = Encode(image);
        using Image decoded = Image.Load(Options(), data);
        Assert.Equal(image.Metadata.IccProfile.ToByteArray(), decoded.Metadata.IccProfile!.ToByteArray());
        using Image omitted = Image.Load(Options(), Encode(image, new HeifEncoder { SkipMetadata = true }));
        Assert.Null(omitted.Metadata.IccProfile);
    }

    [Fact]
    public void EncoderOrientsACopyAndDoesNotMutateSource()
    {
        using Image<Rgba32> image = new(32, 24, new Rgba32(220, 10, 10));
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = image.Width / 2; x < image.Width; x++)
            {
                image[x, y] = new Rgba32(10, 10, 220);
            }
        }

        ExifProfile exif = new();
        exif.SetValue(ExifTag.Orientation, (ushort)6);
        image.Metadata.ExifProfile = exif;
        using Image<Rgba32> decoded = Image.Load<Rgba32>(Options(), Encode(image));
        Assert.Equal(new Size(24, 32), decoded.Size);
        Assert.True(decoded[12, 6].R > 180 && decoded[12, 6].B < 50);
        Assert.True(decoded[12, 25].B > 180 && decoded[12, 25].R < 50);
        Assert.False(decoded.Metadata.ExifProfile?.TryGetValue(ExifTag.Orientation, out _) ?? false);
        Assert.Equal(new Size(32, 24), image.Size);
        Assert.True(image.Metadata.ExifProfile.TryGetValue(ExifTag.Orientation, out IExifValue<ushort>? orientation));
        Assert.Equal((ushort)6, orientation!.Value);
    }

#if IMAGESHARP4
    [Fact]
    public void CompactRemovesStandardSrgbAndKeepsDisplayP3()
    {
        DecoderOptions compact = new()
        {
            Configuration = new Configuration(new HeifConfigurationModule()),
            ColorProfileHandling = ColorProfileHandling.Compact
        };
        string directory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "RealPhotos");
        using Image srgb = Image.Load(compact, Path.Combine(directory, "iphone8-cc0-derived.heic"));
        Assert.Null(srgb.Metadata.IccProfile);
        using Image p3 = Image.Load(compact, Path.Combine(directory, "iphone-se-2020-ios26.heic"));
        Assert.NotNull(p3.Metadata.IccProfile);
    }
#endif

    [Theory]
    [InlineData(".heic")]
    [InlineData(".heif")]
    [InlineData(".hif")]
    public void FileExtensionSelectsRegisteredEncoder(string extension)
    {
        Configuration configuration = new(new HeifConfigurationModule());
        using Image<Rgb24> image = new(configuration, 37, 25, new Rgb24(24, 135, 205));
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + extension);
        try
        {
            image.Save(path);
            using Image<Rgb24> decoded = Image.Load<Rgb24>(new DecoderOptions { Configuration = configuration }, path);
            Assert.Same(HeifFormat.Instance, decoded.Metadata.DecodedImageFormat);
            Assert.Equal(image.Size, decoded.Size);
            Assert.InRange(Math.Abs(decoded[18, 12].R - 24), 0, 10);
            Assert.InRange(Math.Abs(decoded[18, 12].B - 205), 0, 10);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void MetadataLimitRejectsOversizedXmpUnlessSkipped()
    {
        using Image<Rgba32> image = new(32, 24, new Rgba32(70, 120, 10));
        image.Metadata.XmpProfile = new XmpProfile(Encoding.UTF8.GetBytes($"<test>{new string('x', 1024)}</test>"));
        byte[] data = Encode(image);
        HeifDecoder decoder = new(new HeifDecoderOptions { MaxMetadataBytes = 512 });
        Configuration configuration = new(new HeifConfigurationModule(decoder));
        DecoderOptions read = new() { Configuration = configuration };
        Assert.Throws<InvalidImageContentException>(() => Image.Identify(read, data));
        Assert.Throws<InvalidImageContentException>(() => Image.Load(read, data));

        DecoderOptions skip = new() { Configuration = configuration, SkipMetadata = true };
        Assert.Null(Image.Identify(skip, data).Metadata.XmpProfile);
        using Image decoded = Image.Load(skip, data);
        Assert.Null(decoded.Metadata.XmpProfile);
        Assert.Equal(image.Size, decoded.Size);
    }

    [Fact]
    public void NativeMemoryBudgetIsEnforcedForAValidImage()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "rainbow-451x461.heic");
        HeifDecoder decoder = new(new HeifDecoderOptions { MaxNativeMemoryBytes = 4096 });
        DecoderOptions limited = new() { Configuration = new Configuration(new HeifConfigurationModule(decoder)) };
        HeifCodecException error = Assert.Throws<HeifCodecException>(() => Image.Load(limited, path));
        Assert.NotEqual(0, error.ErrorCode);
        using Image decoded = Image.Load(Options(), path);
        Assert.Equal(new Size(451, 461), decoded.Size);
    }

    [Fact]
    public async Task AsyncAndNonSeekableStreamsWorkAndRemainOpen()
    {
        using Image<Rgba32> source = new(32, 24);
        using MemoryStream output = new();
        using NonSeekableStream nonSeekOutput = new(output);
        await source.SaveAsync(nonSeekOutput, new HeifEncoder(), TestContext.Current.CancellationToken);
        Assert.True(nonSeekOutput.CanWrite);
        using MemoryStream input = new(output.ToArray());
        using NonSeekableStream nonSeekInput = new(input);
        using Image decoded = await Image.LoadAsync(Options(), nonSeekInput, TestContext.Current.CancellationToken);
        Assert.Equal(source.Size, decoded.Size);
        Assert.True(nonSeekInput.CanRead);
    }

    [Fact]
    public async Task AsyncHeicHelpersUseTheSelectedEncoderForFilesAndStreams()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        Configuration configuration = new(new HeifConfigurationModule(encoder: new HeifEncoder { MaxPixels = 1 }));
        using Image<Rgba32> source = new(configuration, 32, 24, new Rgba32(12, 34, 56));
        using MemoryStream output = new();
        await Assert.ThrowsAsync<InvalidImageContentException>(() => source.SaveAsHeicAsync(output, token));
        Assert.Equal(0, output.Length);
        await source.SaveAsHeicAsync(output, new HeifEncoder(), token);
        Assert.True(output.CanWrite);
        output.Position = 0;
        Assert.Equal(source.Size, HeifDecoder.Instance.Identify(output).Size);

        DirectoryInfo temp = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(temp.FullName, "photo.heic");
            await Assert.ThrowsAsync<InvalidImageContentException>(() => source.SaveAsHeicAsync(path, token));
            await source.SaveAsHeicAsync(path, new HeifEncoder(), token);
            Assert.Equal(source.Size, HeifDecoder.Instance.Identify(path).Size);
        }
        finally
        {
            temp.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task PreCanceledOperationsStopWithoutWriting()
    {
        using Image<Rgba32> source = new(32, 24);
        using MemoryStream output = new();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.SaveAsync(output, new HeifEncoder(), new CancellationToken(true)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.SaveAsHeicAsync(output, new CancellationToken(true)));
        Assert.Equal(0, output.Length);
        using MemoryStream input = new(Encode(source));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Image.LoadAsync(Options(), input, new CancellationToken(true)));
    }

    [Fact]
    public void ManagedWriteFailureSurvivesNativeCallback()
    {
        using Image<Rgba32> image = new(32, 24);
        using FailingWriteStream stream = new();
        IOException error = Assert.Throws<IOException>(() => image.Save(stream, new HeifEncoder()));
        Assert.Same(stream.Failure, error);
    }

    [Fact]
    public void TruncatedInputIsRejectedWithoutNativeCrash()
    {
        using Image<Rgba32> image = new(32, 24);
        byte[] bytes = Encode(image);
        using MemoryStream stream = new(bytes[..Math.Min(bytes.Length / 2, 60)]);
        Assert.Throws<HeifCodecException>(() => new HeifDecoder().Decode(Options(), stream));
    }

    [Fact]
    public void NativePixelLimitRejectsOversizedInputBeforeDecode()
    {
        using Image<Rgba32> image = new(32, 24);
        using MemoryStream stream = new(Encode(image));
        HeifDecoder decoder = new(new HeifDecoderOptions { MaxPixels = 100 });
        Assert.Throws<InvalidImageContentException>(() => decoder.Decode(Options(), stream));
    }

    [Theory]
    [InlineData("rainbow-451x461.heic", 451, 461)]
    [InlineData("clap_cropped.heic", 64, 64)]
    [InlineData("with-alpha-512x512.heic", 512, 512)]
    public void DecodesIndependentUpstreamFixtures(string name, int width, int height)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        using Image<Rgba32> image = Image.Load<Rgba32>(Options(), path);
        Assert.Equal(new Size(width, height), image.Size);
        if (name.StartsWith("with-alpha", StringComparison.Ordinal))
        {
            bool transparent = false;
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < accessor.Height; y++)
                {
                    foreach (Rgba32 pixel in accessor.GetRowSpan(y))
                    {
                        transparent |= pixel.A < 250;
                    }
                }
            });
            Assert.True(transparent);
        }
    }

    [Fact]
    public async Task ConcurrentOperationsUseIndependentNativeContexts()
    {
        Task[] operations = Enumerable.Range(0, 3).Select(index => Task.Run(() =>
        {
            using Image<Rgba32> image = new(32 + index, 24 + index, new Rgba32(80, 140, 200));
            using Image decoded = Image.Load(Options(), Encode(image));
            Assert.Equal(image.Size, decoded.Size);
        })).ToArray();
        await Task.WhenAll(operations);
    }
}
