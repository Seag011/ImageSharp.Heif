using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using ImageSharp.Heif;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;

// This source is copied into a clean consumer which references only .nupkg files.
if (args.Length == 1 && args[0] == "--expect-missing-runtime")
{
    try
    {
        _ = HeifRuntime.LibraryName;
    }
    catch (DllNotFoundException)
    {
        Console.WriteLine("PASS: missing local libheif stops loading.");
        return;
    }

    throw new Exception($"Unexpected fallback to {HeifRuntime.LibraryName}.");
}

if (args.Length != 3)
{
    throw new ArgumentException("Expected photo manifest, .NET major and ImageSharp major.");
}

Configuration configuration = Configuration.Default;
configuration.Configure(new HeifConfigurationModule(encoder: new HeifEncoder { Quality = 0 }));
DecoderOptions options = new() { Configuration = configuration };
if (Environment.Version.Major.ToString() != args[1] ||
    typeof(HeifEncoder).Assembly.GetName().Version!.Major.ToString() != args[2] ||
    typeof(Image).Assembly.GetName().Version!.Major.ToString() != args[2] ||
    Version.Parse(HeifRuntime.Version) < new Version(1, 23, 7))
{
    throw new Exception($"Unexpected runtime versions {Environment.Version}, {typeof(HeifEncoder).Assembly.FullName}, {typeof(Image).Assembly.FullName}, libheif {HeifRuntime.Version}.");
}

if (!HeifRuntime.CanEncode || !HeifRuntime.CanDecode)
{
    throw new Exception("The external library must include both HEVC codecs.");
}

string? expected = Environment.GetEnvironmentVariable("HEIF_LIBRARY_PATH");
StringComparison pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
if (string.IsNullOrEmpty(expected))
{
    expected = Path.Combine(
        AppContext.BaseDirectory,
        "heif",
        OperatingSystem.IsWindows() ? "win-x64" : "linux-x64",
        OperatingSystem.IsWindows() ? "libheif.dll" : "libheif.so.1");
}

// On Windows the temporary directory in AppContext.BaseDirectory can use its short 8.3 name.
expected = Path.GetFullPath(expected);

bool IsExpectedLibrary(string? path) =>
    path is not null &&
    Path.IsPathFullyQualified(path) &&
    string.Equals(Path.GetFullPath(path), expected, pathComparison);

using Process current = Process.GetCurrentProcess();
if (!IsExpectedLibrary(HeifRuntime.LibraryName) ||
    !current.Modules.Cast<ProcessModule>().Any(module => IsExpectedLibrary(module.FileName)))
{
    throw new Exception($"Expected to load {expected}, selected {HeifRuntime.LibraryName}.");
}

Console.WriteLine($"Loaded libheif: {HeifRuntime.LibraryName}");
using Image<Rgba32> original = new(configuration, 35, 29, new Rgba32(64, 128, 192, 100));
using MemoryStream encoded = new();
await original.SaveAsHeicAsync(encoded, new HeifEncoder { Quality = 100 });
encoded.Position = 0;
ImageInfo info = await Image.IdentifyAsync(options, encoded);
encoded.Position = 0;
using Image<Rgba32> decoded = await Image.LoadAsync<Rgba32>(options, encoded);
if (decoded.Size != original.Size || info.Size != original.Size || info.PixelType.BitsPerPixel != 32)
{
    throw new Exception("Package round trip lost dimensions or pixel information.");
}

Rgba32 pixel = decoded[17, 14];
if (Math.Abs(pixel.R - 64) > 10 || Math.Abs(pixel.G - 128) > 10 || Math.Abs(pixel.B - 192) > 10 || Math.Abs(pixel.A - 100) > 5)
{
    throw new Exception("Package round trip corrupted pixel values.");
}

string fixtures = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(args[0])!, ".."));
string collectionPath = Path.Combine(fixtures, "mixed-sizes.heic");
using (Image<Rgba32> collection = Image.Load<Rgba32>(options, collectionPath))
using (Image<Rgba32> primary = Image.Load<Rgba32>(new DecoderOptions { MaxFrames = 1 }, collectionPath))
{
    if (collection.Frames.Count != 3 || collection.Size != new Size(96, 80) ||
        collection.Frames[1][95, 63].R < 220 || collection.Frames[2][63, 79].B < 220 ||
        collection[64, 0].A != 0 || primary.Frames.Count != 1 ||
        primary.Size != new Size(64, 64) || primary[0, 0].G < 220)
    {
        throw new Exception("HEIF collection lost its primary image, frame order or native bounds.");
    }

    using MemoryStream data = new();
    collection.SaveAsHeic(data);
    byte[] buffer = data.ToArray();
    ImageInfo header = HeifDecoder.Instance.Identify(buffer);
    using Image selected = HeifDecoder.Instance.Decode(new HeifDecoderOptions { ItemId = header.GetHeifMetadata().PrimaryItemId }, buffer);
    if (header.FrameMetadataCollection.Count != 3 || selected.Frames.Count != 1 || selected.Size != primary.Size)
    {
        throw new Exception("Synchronous HEIC encoding or selection of the primary item failed.");
    }
}

string sequencePath = Path.Combine(fixtures, "sequence.heics");
ImageInfo sequenceInfo = await Image.IdentifyAsync(options, sequencePath);
using (Image<Rgba32> sequence = await Image.LoadAsync<Rgba32>(options, sequencePath))
{
    if (sequenceInfo.FrameMetadataCollection.Count != 3 || sequence.Frames.Count != 3 ||
        sequence.Metadata.GetFormatMetadata(HeifFormat.Instance).RepeatCount != 2 ||
        sequence.Frames[1].Metadata.GetFormatMetadata(HeifFormat.Instance).Duration != TimeSpan.FromMilliseconds(200) ||
        sequence.Frames[2][0, 0].B < 220)
    {
        throw new Exception("HEIF sequence lost its frame count, timing or color.");
    }

    using MemoryStream data = new();
    sequence.SaveAsHeif(data);
    data.Position = 0;
    using Image<Rgba32> saved = HeifDecoder.Instance.Decode<Rgba32>(data);
    if (HeifDecoder.Instance.Identify(sequencePath).GetHeifMetadata().FrameCount != 3 ||
        !saved.GetHeifMetadata().IsSequence || saved.GetHeifMetadata().RepeatCount != 2 ||
        saved.Frames.Count != 3 || saved.Frames[2].GetHeifFrameMetadata().Duration != TimeSpan.FromMilliseconds(300))
    {
        throw new Exception("Synchronous HEICS encoding failed to preserve the track.");
    }
}

Console.WriteLine("PASS: HEIF collection, MaxFrames and timed picture sequence.");
using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(args[0]));
int tolerance = manifest.RootElement.GetProperty("pixelTolerance").GetInt32();
int photoCount = 0;
bool testedOpaquePhoto = false;
foreach (JsonElement fixture in manifest.RootElement.GetProperty("fixtures").EnumerateArray())
{
    if (!fixture.GetProperty("packageSmoke").GetBoolean())
    {
        continue;
    }

    string fileName = fixture.GetProperty("fileName").GetString()!;
    byte[] data = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0]))!, fileName));
    if (Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant() != fixture.GetProperty("sha256").GetString())
    {
        throw new Exception($"Fixture checksum mismatch: {fileName}.");
    }

    ImageInfo photoInfo = Image.Identify(options, data);
    using Image<Rgba32> photo = Image.Load<Rgba32>(options, data);
    Size expectedSize = new(fixture.GetProperty("width").GetInt32(), fixture.GetProperty("height").GetInt32());
    if (photo.Size != expectedSize || photoInfo.Size != expectedSize || photo.Frames.Count != 1)
    {
        throw new Exception($"Package failed to decode real photo dimensions: {fileName}.");
    }

    if (photo.Metadata.ExifProfile is null ||
        !photo.Metadata.ExifProfile.TryGetValue(ExifTag.Model, out IExifValue<string>? model) ||
        model.Value != fixture.GetProperty("model").GetString() ||
        photo.Metadata.ExifProfile.TryGetValue(ExifTag.Orientation, out _) || photo.Metadata.IccProfile is null)
    {
        throw new Exception($"Package lost camera metadata or ICC: {fileName}.");
    }

    foreach (JsonElement reference in fixture.GetProperty("pixels").EnumerateArray())
    {
        Rgba32 actual = photo[reference.GetProperty("x").GetInt32(), reference.GetProperty("y").GetInt32()];
        if (Math.Abs(actual.R - reference.GetProperty("r").GetInt32()) > tolerance ||
            Math.Abs(actual.G - reference.GetProperty("g").GetInt32()) > tolerance ||
            Math.Abs(actual.B - reference.GetProperty("b").GetInt32()) > tolerance ||
            actual.A != reference.GetProperty("a").GetByte())
        {
            throw new Exception($"Package corrupted reference pixels: {fileName}.");
        }
    }

    if (fixture.GetProperty("cameraOriginal").GetBoolean())
    {
        DecoderOptions resize = new() { TargetSize = new Size(256, 256) };
        using Image<Rgba32> thumbnail = Image.Load<Rgba32>(resize, data);
        using MemoryStream output = new();
        thumbnail.Save(output, HeifFormat.Instance);
        output.Position = 0;
        using Image<Rgba32> result = Image.Load<Rgba32>(output);
        if (result.Size != thumbnail.Size || Math.Max(result.Width, result.Height) != 256 ||
            result.Metadata.DecodedImageFormat != HeifFormat.Instance || result.Metadata.IccProfile is null ||
            result.Metadata.ExifProfile is null ||
            !result.Metadata.ExifProfile.TryGetValue(ExifTag.Model, out IExifValue<string>? savedModel) ||
            savedModel.Value != model.Value)
        {
            throw new Exception($"Registered encoder or decoder lost real photo data for {fileName}.");
        }

        result.ProcessPixelRows(rows =>
        {
            for (int y = 0; y < rows.Height; y++)
            {
                foreach (Rgba32 value in rows.GetRowSpan(y))
                {
                    if (value.A != byte.MaxValue)
                    {
                        throw new Exception($"An opaque photo acquired transparency at Quality=0 in row {y}.");
                    }
                }
            }
        });
        testedOpaquePhoto = true;
    }

    photoCount++;
    Console.WriteLine($"PASS: real photo {fileName} ({photo.Width}x{photo.Height}).");
}

if (!testedOpaquePhoto)
{
    throw new Exception("The package smoke test needs an original opaque camera photo.");
}

string? imageVersion = typeof(Image).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0];
Console.WriteLine($"PASS: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}; ImageSharp {imageVersion}; libheif {HeifRuntime.Version}; RGBA HEIC round trip and {photoCount} real photos.");
