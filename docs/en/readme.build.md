# Installing and building ImageSharp.Heif

**English** · [Русский](../ru/readme.build.md) · [README](../../README.md) · [API](readme.src.md) · [Tests](readme.test.md)

- **Starting with source code?** [Build the packages](#build-from-source).
- **Already have the .nupkg files?** Check the [application dependencies](#application-dependencies), [add the feed](#local-nuget-feed) and [configure the codecs](#native-libraries).
- **Preparing codecs separately?** Use the [heif tool](#heif-tool).
- **Targeting several ImageSharp versions?** [Build by X.Y.Z.N version](#build-for-a-specific-imagesharp-version)

## Application dependencies

| Requirement | ImageSharp 3 | ImageSharp 4 |
| --- | --- | --- |
| Default `Seag011.ImageSharp.Heif` version | `3.2.1` | `4.1.4` |
| Application runtime | .NET 6 or later | .NET 8 or later |
| Default NuGet dependency | `SixLabors.ImageSharp` `[3.2.1, 4.0.0)` | `SixLabors.ImageSharp` `[4.1.4, 5.0.0)` |
| ImageSharp dependencies from NuGet | None | `System.IO.Hashing` 8.0.0 or later |
| ImageSharp version in the test projects | `3.2.1` | `4.1.4` |
| Native library | libheif 1.23.7+ | libheif 1.23.7+ |
| Target platform | `win-x64` or `linux-x64` | `win-x64` or `linux-x64` |

For packages numbered `X.Y.Z.N` the minimum ImageSharp version is `X.Y.Z`. A higher minimum can conflict with a direct dependency in the application. Check the [five dependency ranges](#build-for-a-specific-imagesharp-version). Older versions including [3.1.12](https://www.nuget.org/packages/SixLabors.ImageSharp/3.1.12) and [4.0.0](https://www.nuget.org/packages/SixLabors.ImageSharp/4.0.0) have security advisories. Use patched versions for new applications.

If you want a direct reference, these examples use the same versions as the test projects. Direct references to these versions require a [Six Labors key](#six-labors-build-key) for Release builds.

```shell
# ImageSharp 3
dotnet add package SixLabors.ImageSharp --version 3.2.1

# ImageSharp 4
dotnet add package SixLabors.ImageSharp --version 4.1.4
```

Use an SDK that supports your application's target framework. The SDK 10 and Python requirements below apply to the library's own build. With `HeifAutoInstall=true`, the build machine also needs the .NET 8 runtime or later to run the embedded tool, even for applications targeting .NET 6 or 7.

## Local NuGet feed

1. Build the packages or locate the directory containing the `.nupkg` files.
2. Add this directory to your NuGet sources. Keep nuget.org or a mirror containing `SixLabors.ImageSharp` enabled.
3. In the project that will reference the package, run the [installation command](../../README.md#installation) for the desired version.

To register the feed on Windows, run this command from the solution root.

```powershell
dotnet nuget add source (Resolve-Path .\artifacts\packages\release).Path --name ImageSharp.Heif
```

On Linux, run this command from the same directory.

```bash
dotnet nuget add source "$PWD/artifacts/packages/release" --name ImageSharp.Heif
```

If you use `PackageSourceMapping`, map `Seag011.ImageSharp.Heif` and `Seag011.ImageSharp.Heif.Tools` to the local feed. Map `SixLabors.ImageSharp` and the V4 dependency `System.IO.Hashing` to your usual dependency feed.

## Native libraries

Reading HEIC requires libheif and an HEVC decoder. Writing requires an HEVC encoder. The automatic setup uses **libde265** for decoding and **x265** for encoding. The DLL and SO files are separate from NuGet. Choose one of the following two sources.

| Platform | libheif filename | Other dependencies in this configuration |
| --- | --- | --- |
| Windows x64 | `libheif.dll` or `heif.dll` | DLLs for libde265, x265, libgcc, libstdc++ and libwinpthread |
| Linux x64 | `libheif.so.1` or `libheif.so` | Shared objects for libde265 and x265. The system must provide glibc, libstdc++ and libgcc. |

The Linux archive targets glibc and carries the manylinux 2.27/2.28 tags. There is no musl build. Custom libheif builds may require different companion files depending on linking and codec selection.

### Local libraries

Put the files for one platform in a dedicated directory. In the project referencing the package, set an absolute path or a path relative to its `.csproj`.

```xml
<PropertyGroup>
  <HeifNativeDirectory>native/win-x64</HeifNativeDirectory>
</PropertyGroup>
```

For Linux, use a path such as `native/linux-x64`. MSBuild copies top-level `*.dll` files on Windows or `*.so` and `*.so.*` on Linux, plus `LICENSE*`, `COPYING*` and `NOTICE*`. The source directory stays intact. The build skips the tool and codec download.

### Download during build

Downloads are disabled by default. To enable them, set this property in the project referencing the package.

```xml
<PropertyGroup>
  <HeifAutoInstall>true</HeifAutoInstall>
</PropertyGroup>
```

1. The embedded tool checks the cache in `obj/ImageSharp.Heif/1.9.0/<rid>/`.
2. On a cache miss, the tool reads the specified local archive or downloads [Pillow-HEIF 1.9.0](https://pypi.org/project/pillow-heif/1.9.0/#files) from `files.pythonhosted.org`.
3. The tool checks the SHA-256 hashes of the archive and extracted files against `src/ImageSharp.Heif.Tools/runtimes.json`. The manifest lists the exact URLs and filenames for each platform.
4. MSBuild copies the verified libraries and license notices to the output directory.

This mode requires no Python installation, system package manager or global tool. The download includes GPL-licensed x265. See the [third-party notices](../../THIRD-PARTY-NOTICES.md).

### Offline codec setup

Place the `.whl` file listed in the manifest in a `vendor` directory next to the project file that sets `HeifNativeArchive`. Keep the original filename. You can omit the archive path if the verified cache is already populated.

```xml
<PropertyGroup>
  <HeifAutoInstall>true</HeifAutoInstall>
  <HeifOffline>true</HeifOffline>
  <HeifNativeArchive>vendor</HeifNativeArchive>
</PropertyGroup>
```

`HeifNativeArchive` accepts a file or directory. `HeifNativeCache` overrides the default cache root of `$(BaseIntermediateOutputPath)ImageSharp.Heif`. The verified cache takes priority. `HeifOffline` controls codec downloads only. Configure a separate NuGet source for offline restore.

### Deployment

For `Web → Services → Images`, add the `PackageReference` and one of the two settings above to `Images.csproj`. MSBuild passes the settings through `ProjectReference`. The website and its tests can share that library without any additional settings. Referencing a compiled DLL or repackaging the library in another NuGet package does not propagate its project properties.

`HeifNativeDirectory`, `HeifNativeArchive` and `HeifNativeCache` resolve relative to the project that selects the installation mode. Applications share that project’s cache, with a separate directory per platform. Build and publish include the codecs for the target platform of each application or test project. NuGet restore and application startup do not download codecs.

An explicit choice in the application takes precedence. Multiple reference paths to the same project count once. When several independent libraries select their own sources, choose one in the application.

Without `-r`, the SDK platform is used. To select a target explicitly, run the following command from the application directory.

```shell
dotnet publish -c Release -r win-x64 --self-contained false
```

Keep the `heif/win-x64/` or `heif/linux-x64/` directory alongside the application, including when using `PublishSingleFile=true`. Use a clean output directory when changing the codec set.

## heif tool

Install `Seag011.ImageSharp.Heif.Tools` for manual codec setup and diagnostics. The `HeifAutoInstall` option already uses an embedded copy. The example uses .NET SDK 10 and the local package directory from the solution root.

```shell
dotnet tool install Seag011.ImageSharp.Heif.Tools --version 1.0.0 --tool-path ./artifacts/tools --source ./artifacts/packages/release
./artifacts/tools/heif install --dry-run
./artifacts/tools/heif install --path ./artifacts/codecs
./artifacts/tools/heif doctor --path ./artifacts/codecs
```

Set `HeifNativeDirectory` in the project referencing the package to the absolute path of the prepared `artifacts/codecs` directory. The `doctor` command checks that libheif loads and both HEVC codecs are available.

**Installation and updates.** The `install` command keeps matching files and adds missing ones. A conflicting file listed in the manifest stops installation before any download or extraction. To replace it, use `heif update --path ./artifacts/codecs`. This command uses the installed tool's manifest and leaves unrelated files intact.

`HeifNativeDirectory` is read-only. Automatic build preparation can repair files in its own cache. Use a dedicated directory if you set `HeifNativeCache`.

The `install` and `update` commands manage local files only. Without `--path`, they use `./heif/<rid>` in the current directory. The `doctor` command checks `--path` first, then `HEIF_LIBRARY_PATH`. If neither is set, it checks the same `./heif/<rid>` directory.

| `heif install` option | Purpose |
| --- | --- |
| `--path` | Destination. Defaults to `./heif/<rid>`. |
| `--rid` | Target `win-x64` or `linux-x64`. |
| `--archive` | Local archive or directory of archives. |
| `--offline` | Disable downloads. |
| `--dry-run` | Show the installation plan without writing files. |

## Build from source

### Prerequisites

| Task | Requirements |
| --- | --- |
| Build and pack an individual project | .NET SDK 10 x64. `global.json` selects `10.0.100` with `latestFeature`. A version such as `10.0.405` fits. SDK 11 alone is insufficient. |
| Run `build.ps1` or `build.sh` | Python 3.12+ with its standard library. PowerShell calls `python` and Bash calls `python3`. |
| Restore dependencies | Access to nuget.org, a mirror or a populated NuGet cache. |
| Unit and integration tests | .NET 8, 9 and 10 runtimes for the default run or the selected runtime. NuGet restores the test packages. |
| Package checks on .NET 6–11 | Also install runtimes 6 and 7, plus the .NET 11 SDK and runtime. |
| Integration tests and package checks | Access to the codec archive or a local copy. Building, packing and unit tests need no libheif installation. |

### Six Labors build key

For Release builds that require a key, place `sixlabors.lic` **in the solution root next to `ImageSharp.Heif.slnx`**. `Directory.Build.props` picks it up automatically. Keep the key private.

| Release build | Key required |
| --- | --- |
| V3 adapter alone with ImageSharp 3.0.x or 3.1.x | No |
| V3 adapter alone with ImageSharp 3.2.x | Yes |
| Standalone `heif` tool | No |
| V4 adapter with ImageSharp 4.x | Yes |
| Both adapters via `pack` or the entire solution | Yes |
| V3 and V4 tests | Yes. They reference ImageSharp 3.2.1 and 4.1.4 directly. |

The 3.x branch introduced build key checks for direct references in [ImageSharp 3.2.0](https://github.com/SixLabors/ImageSharp/releases/tag/v3.2.0). The resolved dependency version determines the key requirement. See the [third-party notices](../../THIRD-PARTY-NOTICES.md) for ImageSharp terms.

To keep the file outside the solution, pass its path through `-SixLaborsLicenseFile` in PowerShell or `--license-file` in Bash. In CI, set `SIXLABORS_LICENSE_KEY` to the key value.

If both the root file and a script parameter supply the license path, the solution projects use the root file. To use an external file, keep `sixlabors.lic` outside the solution.

### DLL and NuGet versions

Open `PackageSettings.props` in the solution root. Visual Studio, `dotnet` and both scripts read this file. Git leaves it unchanged when you commit or create a tag.

| Property | Source default | When to change it |
| --- | --- | --- |
| `HeifImageSharp3Target`, `HeifImageSharp4Target` | `3.2.1`, `4.1.4` | Choose the ImageSharp version for compilation, one per major version. |
| `HeifBuildNumber` | `1` | Change the DLL file version. Use an integer from 0 to 65534. |
| `HeifPackageRevision` | Empty | Select a new NuGet release. An empty value omits the fourth number. Start at `1` for `X.Y.Z.N`. |
| `HeifPackageSuffix` | Empty | Leave it empty for a stable release. |
| `HeifToolsVersion` | `1.0.0` | Change the version of the separate `Seag011.ImageSharp.Heif.Tools` package. |

By default, `pack` produces `3.2.1` and `4.1.4`. To create the second stable release for ImageSharp 3.0.0 from build 11 without editing the file, use either command.

```powershell
.\build.ps1 -Target pack -Version 3.0.0.2 -BuildNumber 11
```

```bash
./build.sh --target pack --version 3.0.0.2 --build-number 11
```

| Result | Value |
| --- | --- |
| NuGet package version | `3.0.0.2` |
| DLL file version (`FileVersion`) | `3.0.0.11` |
| .NET assembly identity (`AssemblyVersion`) | `3.0.0.0` for V3, `4.0.0.0` for V4 |
| Product version (`InformationalVersion`) | `3.0.0.2+build.11`. The SDK may append a commit hash in a Git checkout. |

`-BuildNumber` applies to one run and leaves the package name unchanged. A four-part `-Version` selects ImageSharp at compile time and supplies the **entire package version**. The script skips the revision and suffix from the settings file. Use `-ToolVersion` or `--tool-version` to override the tool version separately.

### Git commits and releases

**Regular commit.** Commit your code without changing version numbers. For a local build without running tests, use `.\build.ps1 -Target build -BuildNumber 11`. To derive the build number from Git in a full checkout, run the following commands.

```powershell
$count = git rev-list --count HEAD
if ($LASTEXITCODE -ne 0) { throw 'git rev-list failed' }
.\build.ps1 -Target build -BuildNumber (1 + [int]$count)
```

Ten commits reachable from `HEAD` give build 11. The release commit counts too. Merges, rebases and shallow clones can affect the count. Store the number in `HeifBuildNumber` to reproduce it in Visual Studio and from a ZIP.

**Release.** To release revision 1 from build 11 with the current ImageSharp versions, change only `HeifBuildNumber` and `HeifPackageRevision` in `PackageSettings.props`.

```xml
<HeifImageSharp3Target>3.2.1</HeifImageSharp3Target>
<HeifImageSharp4Target>4.1.4</HeifImageSharp4Target>
<HeifBuildNumber>11</HeifBuildNumber>
<HeifPackageRevision>1</HeifPackageRevision>
<HeifPackageSuffix></HeifPackageSuffix>
```

1. Commit code changes separately. Review `git status --short` and commit the release settings.

   ```powershell
   git add -- PackageSettings.props
   git diff --cached -- PackageSettings.props
   git commit -m "Prepare HEIF release 1, build 11" -- PackageSettings.props
   ```

2. From a clean working tree, run `.\build.ps1 -Target pack` for `3.2.1.1` and `4.1.4.1` or use the [five-version command](#build-for-a-specific-imagesharp-version). Local packaging creates files. Publishing to NuGet is a separate step.
3. After packaging succeeds, tag the same commit with an annotated tag. One tag can cover a whole release. This example includes all five versions. List only the packages you selected.

   ```powershell
   git tag -a heif-r1 -m "Build 11. NuGet 3.0.2.1, 3.1.12.1, 3.2.1.1, 4.0.0.1, 4.1.4.1" HEAD
   ```

The name `heif-r1` is a suggestion. For a fix that only affects ImageSharp 3.1.12, build `-Version 3.1.12.2` and tag it `v3.1.12.2`. Leave the shared revision for the other packages unchanged. Use a new tag and NuGet version for a new release. Packing the same version again replaces the local file. Publish the separate tool only when its version changes.

**Pushing to GitHub triggers CI.** Local `git commit` and `git tag` commands do not start GitHub Actions. Keep the changes local to avoid running tests. When ready to start CI, push the branch and the selected tag, for example `git push origin heif-r1` for the tag. The current [CI workflow](readme.test.md#reports-and-ci) reads two versions from the settings file. It ignores the tag name and does not publish to NuGet.

### Build for a specific ImageSharp version

Pass `X.Y.Z.N` to `-Version` or `--version`. The first three numbers select `SixLabors.ImageSharp`. The fourth number identifies the adapter release for that version. [NuGet drops a zero revision](https://learn.microsoft.com/nuget/concepts/package-versioning#normalized-version-numbers), so the script rejects `3.2.1.0`.

**Five compatibility builds.** Supply the following list explicitly. The script does not update or select it automatically. For a separate build at the V3 minimum, use `-Version 3.0.0.1`.

| ImageSharp | Package at revision 1 | NuGet dependency | Six Labors key for Release `pack` |
| --- | --- | --- | --- |
| 3.0.2 | `3.0.2.1` | `[3.0.2, 4.0.0)` | No |
| 3.1.12 | `3.1.12.1` | `[3.1.12, 4.0.0)` | No |
| 3.2.1 | `3.2.1.1` | `[3.2.1, 4.0.0)` | Yes |
| 4.0.0 | `4.0.0.1` | `[4.0.0, 5.0.0)` | Yes |
| 4.1.4 | `4.1.4.1` | `[4.1.4, 5.0.0)` | Yes |

Install .NET SDK 10 and Python 3.12+, then place `sixlabors.lic` next to `ImageSharp.Heif.slnx`. Separate versions with commas in PowerShell and spaces in Bash. These commands create packages without running tests.

```powershell
$versions = '3.0.2.1', '3.1.12.1', '3.2.1.1', '4.0.0.1', '4.1.4.1'
.\build.ps1 -Target pack -Version $versions
```

```bash
./build.sh --target pack --version 3.0.2.1 3.1.12.1 3.2.1.1 4.0.0.1 4.1.4.1
```

The script reads `HeifBuildNumber` from the settings file. For a one-time override, add `-BuildNumber 11` or `--build-number 11`. For a second joint release, change the last `.1` to `.2` in each entry. Explicit versions already include the revision, so the script leaves `HeifPackageRevision` out.

The script writes five adapter packages, five `.snupkg` symbol packages and one tool package to `artifacts/packages/release/`. It processes the versions sequentially. Each adapter's `bin` directory retains its last DLL. Packages from earlier runs may remain in the output directory.

**Application dependency.** The lower bound in the `.nuspec` is the ImageSharp version used to compile the adapter. The next major version is excluded. Adapter `3.1.12.1` accepts ImageSharp 3.1.12 and 3.2.1. Versions 3.1.11 and 4.0.0 fall outside the range. For a three-part package number, `HeifImageSharp3Target` or `HeifImageSharp4Target` sets the minimum.

**Other options**

- If the list includes a four-part version, the script builds only the listed versions.
- If all versions have three parts, for example `-Version 3.2.1`, the script overrides the package version for the specified branch and builds both branches using the ImageSharp targets in `PackageSettings.props`.
- To check the resulting packages, pass the same version list. The [testing guide](readme.test.md#3-package-checks) covers consumer versions and NuGet warnings for older dependencies.

### Pack individual projects

Run the desired command from the solution root. Each command works independently.

```shell
# ImageSharp 3
dotnet pack src/ImageSharp.Heif.V3/ImageSharp.Heif.V3.csproj -c Release -o artifacts/packages/release

# ImageSharp 4
dotnet pack src/ImageSharp.Heif.V4/ImageSharp.Heif.V4.csproj -c Release -o artifacts/packages/release

# heif
dotnet pack src/ImageSharp.Heif.Tools/ImageSharp.Heif.Tools.csproj -c Release -o artifacts/packages/release
```

### Pack all projects

| Platform | Key in the solution root | External key file |
| --- | --- | --- |
| Windows | `.\build.ps1 -Target pack` | `.\build.ps1 -Target pack -SixLaborsLicenseFile 'C:\private\sixlabors.lic'` |
| Linux | `./build.sh --target pack` | `./build.sh --target pack --license-file "$HOME/.config/sixlabors.lic"` |

The `artifacts/packages/release/` directory will contain two adapter versions, two `.snupkg` symbol packages and `Seag011.ImageSharp.Heif.Tools` version `1.0.0`. Set package names and versions in `PackageSettings.props`.

### NuGet contents

Each package contains an English `README.md`, `LICENSE`, `THIRD-PARTY-NOTICES.md` and `DISCLAIMER.md`. Adapters use the [library overview](../../src/README.nuget.md). Tools uses its [command guide](../../src/ImageSharp.Heif.Tools/README.nuget.md). The full `docs/` directory and `README.ru.md` stay in the repository.

Each adapter includes the assembly and IntelliSense XML under `lib/<tfm>`, MSBuild integration under `buildTransitive/` and a managed helper under `tools/heif/`. Install the separate Tools package for the standalone `heif` command. Native codecs, the Six Labors key and test photos are excluded.

### Script targets

Pass the target through `-Target` in PowerShell or `--target` in Bash. The default is `all` with the `Release` configuration.

To package without running tests, specify `-Target pack` or `--target pack`. In `Debug`, the scripts write to `artifacts/packages/debug/` and append `-debug` to a stable version or `.debug` to a prerelease. This naming rule applies only to the scripts.

| Target | Action |
| --- | --- |
| `build` | Build the solution by default or selected adapters for an explicit list of `X.Y.Z.N` versions. No tests run. |
| `unit` | Run unit tests. |
| `integration` | Run integration tests. |
| `pack` | Build and pack without running tests. |
| `packages` | Check previously built packages in separate applications. |
| `all` | Build, run unit and integration tests, pack the tested DLLs and check the packages in separate applications. |

To defer checks of the packaged artifacts to a separate `packages` step, add `-SkipPackageTests` in PowerShell or `--skip-package-tests` in Bash and Python to the `all` command. All other checks still run.

[Test options and methodology](readme.test.md)

## Diagnostics

| Error | Action |
| --- | --- |
| `HEIF001` | Set `HeifNativeDirectory` or opt in with `HeifAutoInstall=true` in the project referencing the package or in the application. |
| `HEIF002` | Choose only one source of native libraries. |
| `HEIF003` | Check the runtime identifier and process architecture. Supported targets are `win-x64` and `linux-x64`. |
| `HEIF004` | Check the libheif filename and directory for the target platform. |
| `HEIF005` | Several projects configure the codecs. Configure a shared library once or choose the source in the application. |
| `DllNotFoundException` | Inspect `heif/<rid>` and check libheif dependencies with `heif doctor --path <directory>`. |

`HEIF_LIBRARY_PATH` sets an absolute path to the libheif file at runtime. An invalid path stops loading. Without this variable, the adapter looks only in `heif/<rid>` next to the application. A missing file raises `DllNotFoundException`. Use `HEIF_PLUGIN_PATH` for external plugins. Restart the process after changing environment variables.

`HEIF_LIBRARY_PATH` selects a file at runtime. Building a NuGet consumer still requires `HeifNativeDirectory` or `HeifAutoInstall=true` to satisfy `HEIF001`.

`heif doctor --path` and the application use the same search order. Windows checks `libheif.dll` followed by `heif.dll`. Linux checks `libheif.so.1` followed by `libheif.so`. For another name, set `HEIF_LIBRARY_PATH` to the absolute file path and run `heif doctor` without `--path`.
