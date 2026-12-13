# HEIF and HEIC with ImageSharp

**English** · [Русский](../ru/readme.src.md)  |  [ImageSharp.Heif](../../README.md) · [Build](readme.build.md) · [Tests](readme.test.md)

## Register the format

[Install the package](../../README.md#installation) and [configure libheif](readme.build.md#native-libraries) in the project that references it. Both versions use the `ImageSharp.Heif` namespace.

Add the imports below. Call `Configure` once at startup. Each subsequent example can run independently after registration.

```csharp
using System;
using System.IO;
using System.Threading;
using ImageSharp.Heif;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

Configuration.Default.Configure(new HeifConfigurationModule());
```

The module registers `HeifFormat.Instance`, `HeifImageFormatDetector`, `HeifDecoder` and `HeifEncoder`. It recognizes HEVC brands from the file header, including compatible brands in a generic HEIF container. The registered extensions are `.heic`, `.heif`, `.hif`, `.heics` and `.heifs`. AVIF is excluded. File extensions select an encoder when saving.

The detector expects an initial `ftyp` box. It looks for `heic`, `heix`, `hevc` or `hevx` and excludes `avif` and `avis`. Header detection runs without loading libheif. Identifying metadata, decoding pixels and encoding require libheif.

## Choose an entry point

| Task | API |
| --- | --- |
| Detect by content | `Image.DetectFormat` or `Image.DetectFormatAsync` |
| Inspect dimensions and metadata without decoding pixels | `Image.Identify` or `Image.IdentifyAsync` |
| Read pixels and frames | `Image.Load`, `Image.Load<TPixel>` and their async counterparts |
| Write through ImageSharp | `image.Save` or `image.SaveAsync` with an extension, format or encoder |
| Write HEVC explicitly | `image.SaveAsHeif`, `image.SaveAsHeic`, `image.SaveAsHeifAsync` or `image.SaveAsHeicAsync` with a path or stream |
| Select HEIF content by item ID or track | `HeifDecoder.Instance.Identify` and `Decode<TPixel>` with `HeifDecoderOptions` |

## Resize and convert a photo

Load one frame without the EXIF, XMP and ICC profiles. With `SkipMetadata = true`, the adapter still records HEIF information such as the source dimensions and item ID. Using `Rgba32` lets the PNG retain transparency.

```csharp
var options = new DecoderOptions
{
    MaxFrames = 1,
    TargetSize = new Size(1600, 1600),
    SkipMetadata = true
};

using Image<Rgba32> photo = Image.Load<Rgba32>(options, "photo.heic");
photo.Save("resized.heif");
photo.SaveAsHeic("preview.heic", new HeifEncoder { Quality = 85 });
photo.SaveAsPng("preview.png");
```

`SaveAsHeif` and `SaveAsHeic` use the same encoder. An explicit encoder takes priority, followed by the encoder registered in the image's configuration, then a default `HeifEncoder`. Use `SaveAsHeifAsync` or `SaveAsHeicAsync` with a file path or a stream, an optional encoder and a cancellation token.

## Use a local configuration

For a service or library, you can configure HEIF without changing `Configuration.Default`. This block works independently of the global registration above.

```csharp
var decoder = new HeifDecoder(new HeifDecoderOptions
{
    MaxInputBytes = 64 * 1024 * 1024,
    MaxPixels = 40_000_000,
    MaxFrameCount = 100
});
var encoder = new HeifEncoder { Quality = 92 };
var config = new Configuration(new HeifConfigurationModule(decoder, encoder));
var options = new DecoderOptions { Configuration = config, MaxFrames = 1 };

using Image photo = Image.Load(options, "photo.heic");
photo.SaveAsHeif("local.heif");
```

This configuration contains only HEIF. Add the relevant ImageSharp modules when working with other formats. Create a new `Configuration` for isolation because `Configuration.Default.Clone()` shares the format manager. With a registered decoder, the `DecoderOptions` supplied to `Image.Load` or `Image.Identify` provide the general options.

## Buffers and streams

The direct decoder does not require registration. Synchronous `Identify`, `Decode` and `Decode<TPixel>` accept a path, stream or `ReadOnlySpan<byte>`. Pass `HeifDecoderOptions` first to override the instance defaults for one call. Untyped decoding produces `Image<Rgba32>`.

```csharp
byte[] bytes = File.ReadAllBytes("photo.heic");
HeifDecoder decoder = HeifDecoder.Instance;
ImageInfo header = decoder.Identify(bytes);
using Image<Rgb24> photo = decoder.Decode<Rgb24>(bytes.AsSpan());

using var buffer = new MemoryStream();
photo.SaveAsHeif(buffer, new HeifEncoder { Quality = 90 });
buffer.Position = 0;
using Image copy = decoder.Decode(buffer);
Console.WriteLine($"{header.Size} -> {copy.Size}");
```

The decoder checks `MaxInputBytes` before copying a span. It also accepts non-seekable input. Caller-owned streams stay open. Rewind a seekable stream before reading it again. Register the module when code depends on ImageSharp populating `Metadata.DecodedImageFormat`.

For stream input the adapter pins the buffer while libheif uses it. When the length is known, it allocates space for the remaining bytes up front. It avoids copying the whole file after reading. Budget separately for decoded pixels and ImageSharp buffers.

### Asynchronous I/O

```csharp
using var cancellation = new CancellationTokenSource();
CancellationToken token = cancellation.Token;
await using var input = File.OpenRead("photo.heic");
await using var output = File.Create("async.heic");

using Image photo = await Image.LoadAsync(input, token);
await photo.SaveAsHeicAsync(output, new HeifEncoder { Quality = 90 }, token);
await photo.SaveAsHeifAsync("copy.heif", token);
```

For direct async reads, use `IdentifyAsync` or `DecodeAsync<TPixel>` with options and a stream. Pass the caller's cancellation token in a service. Cancellation is checked between native calls, while copying pixel rows and during output. An HEVC operation already running inside the native library must finish.

## Read metadata and select frames

```csharp
ImageInfo info = Image.Identify("collection.heic");
HeifMetadata source = info.GetHeifMetadata();
Console.WriteLine($"{source.FrameCount} pictures, primary ID {source.PrimaryItemId}");

foreach (var entry in info.FrameMetadataCollection)
{
    HeifFrameMetadata frame = entry.GetHeifFrameMetadata();
    Console.WriteLine($"{frame.ItemId}  {frame.OriginalSize}  {frame.BitDepth}  {frame.ChromaSubsampling}");
}
```

### Image metadata

Call `GetHeifMetadata()` on `ImageInfo`, `Image` or `ImageMetadata` to access `HeifMetadata` for the entire image.

| Property | Meaning |
| --- | --- |
| `FrameCount` | Pictures in the source before applying `MaxFrames` or `ItemId`. Use `info.FrameMetadataCollection.Count` or `image.Frames.Count` for the selected count. |
| `PrimaryItemId`, `RootItemId` | Primary photo in the container and first selected photo. A track frame has no still image ID. |
| `IsSequence`, `RepeatCount` | Whether a timed track was selected and how many times to play it. Zero means infinite playback. |
| `BitDepth`, `HasAlpha` | Source luma precision of the first selection, when known, and whether any selected image has alpha. |

### Frame metadata

Call `image.Frames[i].GetHeifFrameMetadata()` for a decoded frame. The same method is available on `ImageFrameMetadata` from `Identify`. Both return `HeifFrameMetadata`.

| Property | Meaning |
| --- | --- |
| `BitDepth`, `HasAlpha` | Source luma bit depth and alpha presence for this frame. |
| `ItemId`, `OriginalSize`, `Duration` | Per-frame item ID, visible dimensions before padding or resizing, and display time. Stills have zero duration. |
| `ChromaBitDepth`, `ChromaSubsampling` | Per-frame source chroma precision and layout, including monochrome, 4:2:0, 4:2:2 and 4:4:4. |
| `ThumbnailCount`, `DepthImageCount`, `AuxiliaryImageCount` | Related images on a frame. The auxiliary count excludes depth and alpha. |
| `HasContainerOrientation`, `AppliedExifOrientation` | Whether the container specifies orientation and which EXIF operation the adapter applied. A value of 1 means no extra transform. |

### Select a still by ID

A collection loads the primary image first, then the remaining top-level items in libheif order. This example selects the last item reported by `Identify`. IDs belong to the file and may change after encoding.

```csharp
var decoder = HeifDecoder.Instance;
var options = new HeifDecoderOptions { Mode = HeifDecodingMode.Collection };
ImageInfo info = decoder.Identify(options, "collection.heic");
var last = info.FrameMetadataCollection[^1].GetHeifFrameMetadata();

using Image photo = decoder.Decode(options with { ItemId = last.ItemId }, "collection.heic");
photo.SaveAsHeic("selected.heic");
```

`ItemId` must be a nonzero top-level ID. It selects a single still in `Auto` or `Collection` mode. For the primary photo alone, use `MaxFrames = 1` in collection mode.

### Select the poster instead of the first timed frame

`HeifDecodingMode.Auto` prefers the first picture track (`pict`) when present. In that case `MaxFrames = 1` reads its first timed frame. Use `Collection` to read a still poster if the file has one. `Sequence` requires a picture track.

```csharp
var options = new HeifDecoderOptions
{
    Mode = HeifDecodingMode.Collection,
    GeneralOptions = new DecoderOptions { MaxFrames = 1 }
};
await using var stream = File.OpenRead("sequence.heics");
using var poster = await HeifDecoder.Instance.DecodeAsync<Rgba32>(options, stream);
poster.SaveAsHeic("poster.heic");
```

The decoder reads one playback cycle using the track's `stts` timing table. It supports ordinary picture tracks. Fragmented tracks, video tracks (`vide`), edit operations and synchronization of multiple tracks are outside the supported set.

## Save a collection or animation

### Change the primary picture

Use a collection with at least two images. `PrimaryFrameIndex` is a zero-based ImageSharp index. The selected primary picture will be first the next time the collection is read.

```csharp
using var photos = Image.Load<Rgba32>("collection.heic");
photos.SaveAsHeif("reordered.heic", new HeifEncoder
{
    Mode = HeifEncodingMode.Collection,
    PrimaryFrameIndex = 1,
    PreserveFrameSizes = true
});
```

ImageSharp frames share one canvas. Each item starts at the top left. The decoder pads to the largest selected width and height, with transparency in RGBA or black in RGB. On save, `PreserveFrameSizes` trims untouched padding when the original canvas is intact. Set it to `false` to write the full canvas for every item.

### Create an animation

Set per-frame durations, then encode one picture track. This example alternates red and blue indefinitely.

```csharp
using var animation = new Image<Rgba32>(320, 240, new Rgba32(220, 30, 30));
animation.Frames.CreateFrame(new Rgba32(30, 30, 220));
animation.Frames[0].GetHeifFrameMetadata().Duration = TimeSpan.FromMilliseconds(100);
animation.Frames[1].GetHeifFrameMetadata().Duration = TimeSpan.FromMilliseconds(250);

animation.SaveAsHeif("animation.heics", new HeifEncoder
{
    Mode = HeifEncodingMode.Sequence,
    RepeatCount = 0
});

using Image decoded = Image.Load("animation.heics");
Console.WriteLine(decoded.Frames[1].GetHeifFrameMetadata().Duration);
```

A sequence can have an associated alpha track. The encoder does not carry over audio, a poster or separate EXIF, XMP and ICC profiles into the track. Some encoders pad coded dimensions to multiples of eight. This decoder returns the visible area. Choose dimensions divisible by eight for readers that expose the entire coded surface.

Conversions through animated GIF, WebP and PNG preserve playback counts and durations within the target format's precision. GIF uses 10 ms units. The WebP and APNG timing bridge requires ImageSharp 3.1+ or 4.x. On 3.0.x use the HEIF timing properties or GIF metadata.

### Encoder options

| `HeifEncoder` option | Default | Effect |
| --- | --- | --- |
| `Quality` | `90` | Lossy HEVC quality from 0 to 100. Even 100 can change RGB values. An opaque image omits the alpha channel. Encoded transparency may also change slightly. |
| `Mode` | `Auto` | A single frame becomes a still. Multiple frames with timing, an explicit repeat count or an animation source become a sequence. An untimed HEIF collection stays a collection. Choose `Collection` or `Sequence` explicitly for new untimed frames. |
| `PrimaryFrameIndex` | `0` | Index of the primary still. A nonzero value is invalid for a sequence. |
| `PreserveFrameSizes` | `true` | Restore the original item dimensions when possible. |
| `DefaultFrameDuration` | `100 ms` | Positive fallback for a sequence frame with zero duration. Negative frame durations are invalid. |
| `RepeatCount` | `null` | Inherit the source count. Use 1 for one playback or 0 for an infinite loop. Sequences reject `uint.MaxValue`. |
| `SkipMetadata` | `false` | Omit still image profiles on write. |
| `MaxFrameCount`, `MaxPixels` | `4096`, `100,000,000` | Bound the frame count and total canvas pixels before trimming. |

The extension alone does not choose between a collection and a sequence. Specify the mode when the distinction matters.

For new frames without timing or a source format, `Auto` can throw `NotSupportedException`. Use `Mode = HeifEncodingMode.Collection` for photos or `Mode = HeifEncodingMode.Sequence` for timed frames.

The sequence encoder skips the transparency check for pixel types without alpha, such as `Rgb24`. With `Rgba32` it reads alpha directly until it finds a non-opaque pixel. Since libheif decides whether to add an alpha track on the first frame, this check also covers later frames.

## Color and orientation

- libheif applies container rotation and mirroring. When both `irot` and `imir` are absent, `UseExifOrientation` defaults to `true` and handles all eight EXIF orientations. This still applies with `SkipMetadata = true`. Set `UseExifOrientation = false` for container transforms only. The orientation tag is removed on read to prevent a second rotation. The encoder orients a copy.
- Stills support EXIF, XMP and ICC. Use `image.Metadata` for the root and individual frame metadata for other items. On ImageSharp 4, profile handling supports `Preserve` and `Compact`. `Convert` throws `NotSupportedException`.
- All pixel data passes through 8-bit RGBA, including 10-bit and HDR sources. A higher-precision `TPixel` cannot restore the lost precision. Thumbnails, depth images and gain maps do not become regular frames and are not copied on save.

## Decoder limits

| `HeifDecoderOptions` limit | Default | What it bounds |
| --- | --- | --- |
| `MaxInputBytes` | 256 MiB | Buffered encoded input. Minimum 16 bytes. |
| `MaxPixels` | 100,000,000 | All selected, padded canvases before `TargetSize` resizing. |
| `MaxFrameCount` | 4,096 | Selected frames. Exceeding it fails the operation. Use `GeneralOptions.MaxFrames` to select a prefix. |
| `MaxMetadataBytes` | 16 MiB | Total bytes of metadata read across selected items. |
| `MaxNativeMemoryBytes` | 1 GiB | Native allocation limits for the read context. Other libheif limits remain in effect. |

For uploads, also limit the request size. ImageSharp may buffer a non-seekable stream before the adapter sees it. Dispose images when finished.

## Diagnostics

```csharp
Console.WriteLine(HeifRuntime.LibraryName);
Console.WriteLine(HeifRuntime.Version);
Console.WriteLine($"HEVC decode {HeifRuntime.CanDecode}, encode {HeifRuntime.CanEncode}");
```

`HeifCodecException` exposes libheif's `ErrorCode` and `SuberrorCode`. Invalid dimensions or selection limits can raise `InvalidImageContentException`. When format detection fails, ImageSharp reports `UnknownImageFormatException`.

In ImageSharp 3.2.1 and 4.1.4, assigning an empty or invalid EXIF, ICC or XMP profile can throw `ArgumentException`. For pixels only, set `DecoderOptions.SkipMetadata = true`. The adapter may still read EXIF for orientation. To skip that read as well, set `HeifDecoderOptions.UseExifOrientation = false`. Photos with only an EXIF orientation tag may then appear rotated.

For `DllNotFoundException`, check `heif/<rid>` next to the executable and run the standalone `heif doctor --path <directory>` as the application user. For a custom build set `HEIF_LIBRARY_PATH` to the absolute libheif 1.23.7+ file path before the first call and restart the process. Check `CanDecode` for reading and `CanEncode` for writing. See [library discovery and plugins](readme.build.md#diagnostics).
