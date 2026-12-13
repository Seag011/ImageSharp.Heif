# Testing ImageSharp.Heif

**English** · [Русский](../ru/readme.test.md) · [README](../../README.md) · [Build](readme.build.md) · [API](readme.src.md)

| Stage | Coverage | Requires libheif |
| --- | --- | --- |
| `unit` | Adapter and tool functions using in-memory data | No |
| `integration` | API, HEIF features and photos from different cameras | Yes |
| `packages` | NuGet installation and a separate consumer application | Yes |

## Running the tests

### Prerequisites

Install the [build prerequisites](readme.build.md#prerequisites). The default run targets .NET 8, 9 and 10. For Release builds, place `sixlabors.lic` next to `ImageSharp.Heif.slnx`. The test projects reference ImageSharp 3.2.1 and 4.1.4 directly.

The archive without photos supports builds and `unit`. Use the complete source tree with photos for `integration`, `packages` and `all`. To create packages without running tests, choose [`pack`](readme.build.md#script-targets).

### Command line

Run commands from the solution root. The examples for individual groups target .NET 10 and both ImageSharp versions.

| Task | PowerShell | Bash |
| --- | --- | --- |
| All stages including packaging | `.\build.ps1 -Target all` | `./build.sh --target all` |
| Unit tests | `.\build.ps1 -Target unit -Frameworks net10.0` | `./build.sh --target unit --frameworks net10.0` |
| API | `.\build.ps1 -Target integration -Area Api -Frameworks net10.0` | `./build.sh --target integration --area Api --frameworks net10.0` |
| HEIF features | `.\build.ps1 -Target integration -Area Features -Frameworks net10.0` | `./build.sh --target integration --area Features --frameworks net10.0` |
| Camera photos | `.\build.ps1 -Target integration -Area Camera -Frameworks net10.0` | `./build.sh --target integration --area Camera --frameworks net10.0` |
| Existing packages | `.\build.ps1 -Target packages` | `./build.sh --target packages` |

Omit `-Area` or `--area` to run all integration groups. Omit `-Frameworks` or `--frameworks` to use the three default runtimes.

### Visual Studio

Visual Studio reads `HeifImageSharp3Target` and `HeifImageSharp4Target` from [`PackageSettings.props`](readme.build.md#dll-and-nuget-versions). A previous `build.ps1` invocation leaves this file unchanged. Test Explorer runs xUnit with the test projects’ direct references. Run [NuGet checks](#3-package-checks) separately.

1. Open `ImageSharp.Heif.slnx` in Visual Studio 2026 on Windows x64.
2. Select **Build → Build Solution**, then **Test → Test Explorer**.
3. Find and run `NativeLibraryHasBothHevcCodecs` to check codec availability. Select **Run All** for the full xUnit suite.
4. Use **Group By** to group tests by project, framework or trait. Run the package checks separately from the command line.

### Codecs in tests

`tests/Directory.Build.targets` enables automatic setup for test projects. It is off by default in consumer applications. Test discovery and the `Unit` group do not download codecs.

The first test in the `Native` collection creates `NativeRuntimeFixture`. The fixture checks the following sources in order.

1. `HEIF_LIBRARY_PATH` specifies an absolute path to the libheif file.
2. `HeifNativeDirectory` selects a prepared codec directory.
3. In automatic mode, the fixture uses the shared `artifacts/test-codecs/<rid>/` cache or [extracts the codec archive](readme.build.md#native-libraries).

To run offline, set `HeifOffline=true` and specify the absolute path to the archive or archive directory in `HeifNativeArchive`. Restart Visual Studio after changing environment variables.

## 1. Unit tests

Both projects use `tests/Shared/`, xUnit v3 and Microsoft.Testing.Platform. The script runs the assemblies with the `Category=Unit` filter and sets `HEIF_LIBRARY_PATH` to a nonexistent file to catch unintended native calls.

| Area | Checks |
| --- | --- |
| Format | Signatures, box lengths, EXIF offsets and malformed headers |
| Images | Dimensions, memory limits, frame selection, durations and padding |
| Encoding | Option validation before the first byte is written |
| Tool | Manifests, paths, SHA-256, empty cache, unsupported platforms, file conflicts and dry runs |

## 2. Integration tests

Within `Category=Integration`, the `Area` trait selects a group. Tests in the `Native` collection run sequentially within each assembly to limit memory use.

| Group | Checks |
| --- | --- |
| `Api` | Registration, content detection, paths, streams, buffers, synchronous and asynchronous calls, cancellation and write failures |
| `Features` | Chroma, monochrome, 10-bit images, 12 and 48 MP grids, orientation, alpha, EXIF, GPS, XMP, ICC, thumbnails, depth maps, collections and animation |
| `Camera` | Dimensions, EXIF camera and software fields, profiles, reference pixels and re-encoding quality |

### Test files

Keep `tests/Heif.TestData.Sources/` intact. It contains 89 samples from 47 source collections. The test runner finds this directory by walking up from the test assembly. One copy serves both projects and all target frameworks. No images are downloaded during a run.

`tests/Shared/Integration/HeifFiles.cs` groups **relative paths** by feature and device. An individual sample can participate in several scenarios. `HeifFiles.All` lists each original path once and is checked against `manifest.json`, including the SHA-256 of every source file. Missing or altered files cause a failure.

The expected result is successful decoding for 84 of the 89 samples. The other five check the expected rejection of AVIF, a broken `ftyp` box, a JPEG named HEIC, a truncated payload and an image with 1,026 items. The truncated file has a readable header, so `Identify` succeeds while `Load` fails.

The camera group uses 57 photos with 34 distinct EXIF models. These include 49 photos from 26 iPhone models, two photos from iPads, five from Samsung devices and one edited Sony DSLR-A550 photo. EXIF describes the recorded camera and software. It cannot establish that the camera wrote the final container. The additional `tests/Fixtures/RealPhotos/` set includes Nikon Z8 photos, an original iPhone SE HEIC and two conversions from iPhone DNG files.

The source collection contains 43 CC0 and 46 CC BY 4.0 samples. Keep `LICENSE.md`, `ATTRIBUTION.md` and the per-source notices with the images. The fixture folders document their own sources. Test images are excluded from NuGet packages.

### Comparison criteria

1. **Decode.** Compare dimensions and metadata from `Identify` and `Load`. Hash the visible RGBA8 rows from top to bottom without row padding. `tests/ReferenceRgba32.sha256` contains 111 hashes from direct libheif 1.23.7 calls. A suffix such as `#3` selects an item ID and `@0` selects a zero-based track frame. The bare sequence path refers to its poster. These comparisons catch adapter regressions while using the same native decoder.
2. **Orientation.** Check pixel order after container transforms and again after `AutoOrient`. The iPhone 8 Plus sample with only EXIF orientation 6 also has a raw comparison with `UseExifOrientation = false`.
3. **Collections and tracks.** The four-image burst must load in ID order `3, 1, 2, 4`. Test selecting an item, changing the primary photo and trimming untouched padding. The HEICS example has 24 frames at 12 fps and a separate poster. Check each frame and its duration of 833,333 .NET ticks. Additional fixtures check timing and repetition through GIF, WebP and APNG.
4. **Lossy encoding.** Resize the 57 camera photos to fit within 384 × 384, encode at `Quality = 95`, decode and compare with the resized image. The test weights each absolute RGB channel difference by the original alpha, sums the results and divides by three times the sum of alpha. The maximum mean error is 6 on a 0–255 scale. Fully transparent pixels contribute no RGB error. Mean absolute alpha error must be at most 1.

The five additional photos use sampled RGB values with a tolerance of 4 and exact alpha. Their re-encoding check uses a 512-pixel long side, quality 95, mean absolute RGB error at most 6 and exact alpha. Tests on HDR sources check source precision and the decoded RGBA8 output. They do not measure display HDR accuracy.

### Adding coverage

For an existing file, reuse its relative path in the relevant scenario. For a new source, keep its original directory structure and provenance, add its manifest entry, include the path once in the inventory and create a positive or negative case. Generate reference pixels through a direct native decode. Investigate differences before replacing a reference after a codec upgrade.

## 3. Package checks

The `packages` stage needs existing `.nupkg` files, `.snupkg` symbols and the matching tool package. Repeat any `-Version`, `-ToolVersion` and `-Configuration` overrides used for packing. The script does not scan for the latest file. With no overrides it expects the two versions from `PackageSettings.props` in `artifacts/packages/release/`. The DLL build number does not affect file selection.

### ImageSharp versions at runtime

For the [five compatibility builds](readme.build.md#build-for-a-specific-imagesharp-version), the first three numbers select ImageSharp at compile time. Running xUnit with each adapter DLL keeps the test projects’ direct references. The `packages` stage creates separate applications for the two native deployment modes.

| Package version | Adapter compilation | xUnit | Local directory | Automatic install |
| --- | --- | --- | --- | --- |
| `3.0.2.1` | 3.0.2 | 3.2.1 | 3.0.2 | 3.2.1 |
| `3.1.12.1` | 3.1.12 | 3.2.1 | 3.1.12 | 3.2.1 |
| `3.2.1.1` | 3.2.1 | 3.2.1 | 3.2.1 | 3.2.1 |
| `4.0.0.1` | 4.0.0 | 4.1.4 | 4.0.0 | 4.1.4 |
| `4.1.4.1` | 4.1.4 | 4.1.4 | 4.1.4 | 4.1.4 |

With a local codec directory the application references only the adapter. NuGet resolves the minimum ImageSharp version declared in its dependency range, which equals the compile target. With automatic codec installation the application references ImageSharp 3.2.1 or 4.1.4 directly. If the minimum is higher, the script references that minimum. Both `project.assets.json` and `Consumer.deps.json` are checked.

**Older ImageSharp versions.** [NU1902 and NU1903](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1901-nu1904) remain warnings for the adapter and the minimum-version application. The application with a direct dependency treats warnings as errors. Passing a compatibility check does not address known vulnerabilities in older releases.

### Commands

Use either command to check five existing packages on .NET 10.

```powershell
$versions = '3.0.2.1', '3.1.12.1', '3.2.1.1', '4.0.0.1', '4.1.4.1'
.\build.ps1 -Target packages -Version $versions -Frameworks net10.0
```

```bash
./build.sh --target packages --version 3.0.2.1 3.1.12.1 3.2.1.1 4.0.0.1 4.1.4.1 --frameworks net10.0
```

The commands below check the **two default packages** on .NET 6–11. Add the version list to check another set. V4 only uses .NET 8–11. If any selected package has no compatible framework, the script fails before tool installation. To check only .NET 6 and 7, select one or more V3 builds explicitly with `-Version` in `X.Y.Z.N` format.

```powershell
.\build.ps1 -Target packages -Frameworks net6.0,net7.0,net8.0,net9.0,net10.0,net11.0
```

```bash
./build.sh --target packages --frameworks net6.0 net7.0 net8.0 net9.0 net10.0 net11.0
```

| Scenario | Expected behavior |
| --- | --- |
| NuGet contents | Check the version, dependency range, symbols, IntelliSense XML, package-specific README, license, notices and helper. Packages exclude `docs/`, `README.ru.md`, native binaries and photos. |
| Tool installation | Check `version`, dry runs, the default directory, repeated offline `install` and `update`, both filenames and path precedence in `doctor`. Removed system options must fail. |
| Configuration errors | Missing settings, conflicting settings, unsupported architecture and invalid paths produce the [expected error codes](readme.build.md#diagnostics). |
| Local directory | The minimum ImageSharp version is used. The input folder stays intact and unrelated files are excluded. |
| Automatic installation | Direct ImageSharp reference as listed above. An offline run reuses the cache. |
| `ProjectReference` | An application reaches one configured library through two other projects. Check build and publish with both sources, a conflict between projects and an explicit override. |
| Application | SHA-256 and the loaded libheif path match expectations. The application reads photos, writes HEIC and checks transparency, collections and animation. |
| Missing libheif | Removing the local copy and adding a library directory to the OS search path must produce `DllNotFoundException` in the application. |

With one package per branch, extended checks use .NET 6–11 for ImageSharp 3 and .NET 8–11 for ImageSharp 4. Two setup modes and launches from both `build` and `publish` output directories give 40 application runs for direct references. The shared library scenario adds four runs per package.

## Reports and CI

The runner writes `.trx` files to `artifacts/test-results/`. Names include the ImageSharp version, target framework and group, for example `ImageSharp4-net10.0-integration-camera.trx`. For `X.Y.Z.N` builds, report names include the full package version. Package checks write results to the console.

On `push`, `pull_request` and manual dispatch, GitHub Actions runs `all --skip-package-tests` on Windows and Linux without a version list. Release builds use the `SIXLABORS_LICENSE_KEY` secret. After the Visual Studio adapter check and a restore with an empty cache, `verify-final-packages` tests the same packages produced on Linux once on each OS. The final artifact is `nuget-verified`. The workflow in `.github/workflows/ci.yml` does not create GitHub releases or publish to NuGet.
