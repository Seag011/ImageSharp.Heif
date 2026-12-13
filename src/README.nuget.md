# ImageSharp.Heif

Read and write HEIC photos, HEIF collections and HEICS animations using SixLabors.ImageSharp and libheif. Supports Windows x64 and Linux x64. The adapter works with 8-bit RGBA pixels and uses lossy HEVC encoding.

## Install

Select the package version for your ImageSharp major version. Use the install command on this NuGet page or replace `<version>` with that version.

```shell
dotnet add package Seag011.ImageSharp.Heif --version "<version>"
```

| Adapter | Runtime | ImageSharp range for a package numbered `X.Y.Z.N` |
| --- | --- | --- |
| 3.x | .NET 6+ | `[X.Y.Z, 4.0.0)` |
| 4.x | .NET 8+ | `[X.Y.Z, 5.0.0)` |

For a package numbered `X.Y.Z.N`, the minimum ImageSharp version is `X.Y.Z`. For example, `3.1.12.1` accepts ImageSharp `[3.1.12, 4.0.0)`. Check the **Dependencies** tab for this release. Use a patched version of ImageSharp in your application.

## Configure native codecs

**No native binaries are bundled. Downloads are off by default.** Choose one option in the `.csproj` that references this package. This can be a class library.

Applications and tests that reference the library through `ProjectReference` inherit its settings, even through intermediate projects. Relative paths and the default cache belong to the declaring project. Each application gets the codecs for its own target platform in `heif/<rid>/` during build and publish. An explicit setting in the application takes precedence.

If you already have libheif 1.23.7+ and its HEVC codecs, point to their directory. Use `native/linux-x64` for the corresponding Linux example.

```xml
<PropertyGroup>
  <HeifNativeDirectory>native/win-x64</HeifNativeDirectory>
</PropertyGroup>
```

To download the pinned codec bundle during the build, use this option instead. The build machine needs the .NET 8 runtime or later. The embedded tool verifies SHA-256 hashes and copies codecs, including GPL x265, to build and publish outputs. No global tool installation is required.

```xml
<PropertyGroup>
  <HeifAutoInstall>true</HeifAutoInstall>
</PropertyGroup>
```

## Read and save a photo

Register the format once at startup. This example reads the primary photo or first animation frame.

```csharp
using ImageSharp.Heif;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

Configuration.Default.Configure(new HeifConfigurationModule());

using Image photo = Image.Load(new DecoderOptions { MaxFrames = 1 }, "input.heic");
photo.SaveAsJpeg("photo.jpg");
await photo.SaveAsHeicAsync("copy.heic", new HeifEncoder { Quality = 90 });
```

[API and examples](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/docs/en/readme.src.md) · [Native setup and troubleshooting](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/docs/en/readme.build.md) · [Русский](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/README.ru.md) · [Issues](https://github.com/Seag011/ImageSharp.Heif/issues)

## License

The adapter uses [The Unlicense](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/LICENSE). Review the [third-party notices](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/THIRD-PARTY-NOTICES.md) and [disclaimer](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/DISCLAIMER.md) before distributing an application with codecs.
