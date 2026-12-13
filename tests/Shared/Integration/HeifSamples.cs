using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif.Tests;

internal sealed record SourceSample(
    string Path, string Sha256, int? Width, int? Height, int? Bits, int? Chroma,
    string? Make, string? Model, string? Software, string[] Features, Dictionary<string, int[]>? Aux);

internal static class HeifSamples
{
    private static readonly string Root = FindRoot();
    private static readonly Dictionary<string, string> ReferenceHashes = File
        .ReadLines(Path.Combine(Root, "..", "ReferenceRgba32.sha256"))
        .ToDictionary(line => line[66..], line => line[..64], StringComparer.Ordinal);

    internal static readonly Dictionary<string, SourceSample> Manifest = JsonSerializer
        .Deserialize<SourceSample[]>(File.ReadAllText(Path.Combine(Root, "manifest.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!
        .ToDictionary(sample => sample.Path, StringComparer.Ordinal);

    internal static DecoderOptions Options => new() { Configuration = new Configuration(new HeifConfigurationModule()) };

    // The test projects share one checkout of the corpus across all target frameworks.
    private static string FindRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string root = Path.Combine(directory.FullName, "Heif.TestData.Sources");
            if (File.Exists(Path.Combine(root, "manifest.json")))
            {
                return root;
            }
        }

        throw new DirectoryNotFoundException("Missing tests/Heif.TestData.Sources/manifest.json in the source checkout.");
    }

    internal static string FilePath(string relative) => Path.Combine(Root, relative);

    internal static void AssertPixels(string relative, ImageFrame<Rgba32> frame)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        frame.ProcessPixelRows(rows =>
        {
            for (int y = 0; y < rows.Height; y++)
            {
                hash.AppendData(MemoryMarshal.AsBytes(rows.GetRowSpan(y)));
            }
        });

        string actual = Convert.ToHexString(hash.GetHashAndReset());
        Assert.True(string.Equals(ReferenceHashes[relative], actual, StringComparison.OrdinalIgnoreCase),
            $"RGBA32 checksum mismatch for {relative}. Expected {ReferenceHashes[relative]}, got {actual}.");
    }

    internal static void AssertReconstruction(ImageFrame<Rgba32> original, ImageFrame<Rgba32> decoded)
    {
        Assert.Equal((original.Width, original.Height), (decoded.Width, decoded.Height));
        long rgbError = 0;
        long alphaError = 0;
        long weight = 0;
        original.ProcessPixelRows(decoded, (left, right) =>
        {
            for (int y = 0; y < left.Height; y++)
            {
                Span<Rgba32> source = left.GetRowSpan(y);
                Span<Rgba32> output = right.GetRowSpan(y);
                for (int x = 0; x < source.Length; x++)
                {
                    Rgba32 a = source[x];
                    Rgba32 b = output[x];
                    weight += a.A;
                    alphaError += Math.Abs(a.A - b.A);
                    rgbError += a.A * (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B));
                }
            }
        });

        // Fully transparent pixels have no visible RGB contribution.
        double meanRgb = weight == 0 ? 0 : rgbError / (3.0 * weight);
        double meanAlpha = alphaError / (double)(original.Width * original.Height);
        Assert.InRange(meanRgb, 0, 6);
        Assert.InRange(meanAlpha, 0, 1);
    }
}
