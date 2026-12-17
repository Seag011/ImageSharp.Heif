# ImageSharp.Heif

[![Latest stable version on NuGet](https://img.shields.io/nuget/v/Seag011.ImageSharp.Heif?logo=nuget&logoColor=white&label=NuGet&labelColor=24292f&color=0969da)](https://www.nuget.org/packages/Seag011.ImageSharp.Heif)

**English** · [Русский](README.ru.md) · [Installation and build](docs/en/readme.build.md) · [API](docs/en/readme.src.md) · [Tests](docs/en/readme.test.md) · [GitHub](https://github.com/Seag011/ImageSharp.Heif)

Read and write HEIC photos, HEIF image collections and HEICS animations with ImageSharp and HEVC. Supported platforms are Windows x64 and Linux x64.

## Installation

### 1. Choose a package version

Both versions use the package ID `Seag011.ImageSharp.Heif` and the namespace `ImageSharp.Heif`. Match the package to your application's ImageSharp version.

| SixLabors.ImageSharp | Default package version | Minimum .NET version |
| --- | --- | --- |
| `[3.2.1, 4.0.0)` | `3.2.1` | 6 |
| `[4.1.4, 5.0.0)` | `4.1.4` | 8 |

To install from source, [build the package](#build-from-source) and [add the local NuGet feed](docs/en/readme.build.md#local-nuget-feed). Run one command in the project that will reference the package. For a custom build, replace the entire version after `--version` with the one in the `.nupkg` filename.

```shell
# ImageSharp 3
dotnet add package Seag011.ImageSharp.Heif --version 3.2.1

# ImageSharp 4
dotnet add package Seag011.ImageSharp.Heif --version 4.1.4
```

NuGet restores `SixLabors.ImageSharp` automatically. An adapter numbered `X.Y.Z.N` requires ImageSharp `X.Y.Z` or later within that major version. If your application uses an older version, upgrade it or select a [compatible build](docs/en/readme.build.md#build-for-a-specific-imagesharp-version).

### 2. Configure libheif

**The package contains no native binaries. Automatic downloads are off by default.** Add one of the following blocks to the `.csproj` that references this package. This can be a class library.

For example, if a website and a worker use a shared image processing library through `ProjectReference`, configure the codecs once in that library. Both applications receive the files in `heif/<rid>/` during build and publish. Intermediate projects need no configuration.

**Local codec directory.** Supply libheif 1.23.7 or later and its dependencies. The path is relative to the project file. For Linux, change it to `native/linux-x64`.

```xml
<PropertyGroup>
  <HeifNativeDirectory>native/win-x64</HeifNativeDirectory>
</PropertyGroup>
```

**Download during build.** The embedded tool downloads the codecs, verifies SHA-256 hashes and caches the files in the project. The build machine needs the .NET 8 runtime or later.

```xml
<PropertyGroup>
  <HeifAutoInstall>true</HeifAutoInstall>
</PropertyGroup>
```

[Native dependencies, offline setup and diagnostics](docs/en/readme.build.md#native-libraries)

## Usage

Register the format once at application startup. This example reads the primary photo of a collection or the first frame of an animation and saves it as JPEG and HEIC.

```csharp
using ImageSharp.Heif;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

Configuration.Default.Configure(new HeifConfigurationModule());

var options = new DecoderOptions { MaxFrames = 1 };
using Image photo = Image.Load(options, "input.heic");
photo.SaveAsJpeg("photo.jpg");
photo.SaveAsHeic("copy.heic", new HeifEncoder { Quality = 90 });
```

[Examples for streams, metadata, collections and animations](docs/en/readme.src.md)

## Build from source

Run these commands from the repository root with .NET SDK 10. Packaging does not require libheif.

**V3 without a key.** You can pack the adapter for ImageSharp 3.0.x or 3.1.x without Python or a Six Labors key. This example produces `3.1.12`. Use an up-to-date release for new applications.

```shell
dotnet pack src/ImageSharp.Heif.V3/ImageSharp.Heif.V3.csproj -c Release -p:HeifImageSharp3Target=3.1.12 -o artifacts/packages/release
```

**Both versions and the tool.** Install Python 3.12+ and place `sixlabors.lic` next to `ImageSharp.Heif.slnx`. The build picks up the key automatically. Choose the command for your platform.

```powershell
.\build.ps1 -Target pack
```

```bash
./build.sh --target pack
```

Find the packages in `artifacts/packages/release/`. Release builds of V3 with ImageSharp 3.2.0 or later, V4, the solution and the test projects require a [Six Labors key](docs/en/readme.build.md#six-labors-build-key). The V3 tests directly reference ImageSharp 3.2.1.

With no `--version` argument, the script packs two adapter versions from `PackageSettings.props`. Pass an explicit list for the [five compatibility builds](docs/en/readme.build.md#build-for-a-specific-imagesharp-version). The build guide covers [independent DLL and NuGet versions](docs/en/readme.build.md#dll-and-nuget-versions) and [Git commits and releases](docs/en/readme.build.md#git-commits-and-releases).

## Maintenance

- I develop this library primarily for my own needs.
- I share what I already use or think others will find useful.
- I fix bugs as my time and interest allow.
- I do not promise delivery dates for new features.
- If I decide to stop developing the project, I will let users know in advance in this README.

## Resources

The decoder buffers the input and converts pixels to 8-bit RGBA. A single 4032 × 3024 frame uses about 46.5 MiB for pixels alone, excluding codec buffers. Use `Image.Identify` for dimensions and metadata. Set `MaxFrames = 1` to load a single image.

## License

The library, tool, scripts and original documentation use [The Unlicense](LICENSE). ImageSharp, native codecs and sample photos have [their own terms](THIRD-PARTY-NOTICES.md).

## Disclaimer

The library is provided as is, without warranties. Keep the originals and check the converted files. [Full disclaimer](DISCLAIMER.md)
