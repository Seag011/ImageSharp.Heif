# ImageSharp.Heif Tools

The `heif` .NET tool prepares and checks libheif and HEVC codecs on Windows x64 and Linux x64. It works independently of ImageSharp. Applications that enable `HeifAutoInstall` already have a build helper and can skip this tool.

## Install the tool locally

Use the .NET 8 SDK or later. Replace `<version>` with the version shown on this package page.

```shell
dotnet tool install Seag011.ImageSharp.Heif.Tools --tool-path ./.tools --version "<version>"
./.tools/heif version
./.tools/heif install --path ./native --dry-run
./.tools/heif install --path ./native
./.tools/heif doctor --path ./native
```

The NuGet package contains no native binaries. Local installation downloads a pinned Pillow-HEIF archive from PyPI, checks SHA-256 hashes and extracts the selected codecs and notices. No Python installation is required.

## Use the codecs

To use the prepared directory in an application with `Seag011.ImageSharp.Heif`, add this property to the project referencing the package. The path is relative to the project file.

```xml
<PropertyGroup>
  <HeifNativeDirectory>native</HeifNativeDirectory>
</PropertyGroup>
```

| Command | Behavior |
| --- | --- |
| `heif install --path ./native` | Reuses matching files. Stops before installing if a file with the same name differs. |
| `heif update --path ./native` | Replaces differing files from this tool version's manifest. Leaves unrelated files intact. |
| `heif doctor --path ./native` | Checks libheif 1.23.7+, HEVC decoding and HEVC encoding in the specified directory. |
| `heif install --path ./native --archive ./vendor --offline` | Uses the matching local archive or existing files without network access. |

Use `--rid win-x64` or `--rid linux-x64` to prepare a bundle for a different platform. Run `doctor` on the target host. Without `--path`, `install` and `update` use `./heif/<rid>` in the current directory. `doctor` uses the same location unless you set `HEIF_LIBRARY_PATH` to an absolute library file. An explicit `doctor --path` takes priority. The tool does not install system packages or search system directories.

[Setup guide](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/docs/en/readme.build.md) · [Русский](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/docs/ru/readme.build.md) · [Issues](https://github.com/Seag011/ImageSharp.Heif/issues)

## License

The tool uses [The Unlicense](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/LICENSE). Downloaded codecs include GPL x265. Review the [third-party notices](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/THIRD-PARTY-NOTICES.md) and [disclaimer](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/DISCLAIMER.md) before distributing them.
