#!/usr/bin/env python3
"""Build, test and package the managed adapters and the separate heif tool."""
import argparse
import json
import os
import pathlib
import platform
import re
import subprocess
import sys
import zipfile
from scripts.package_settings import image_sharp_target, image_sharp_version, load_settings, managed_versions

ROOT = pathlib.Path(__file__).resolve().parent


def run(*args, env=None):
    print("+ " + " ".join(str(x) for x in args), flush=True)
    subprocess.run([str(x) for x in args], cwd=ROOT, env=env, check=True)


def build_version(version, debug):
    if not re.fullmatch(r"(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2}(?:\.[1-9][0-9]*)?"
                        r"(?:-[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*)?", version):
        raise ValueError(f"Expected X.Y.Z or X.Y.Z.N with N >= 1 and an optional prerelease suffix, got {version}.")
    if debug:
        version += ("." if "-" in version else "-") + "debug"
    return version


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--target", choices=["all", "build", "unit", "integration", "pack", "packages"], default="all")
    parser.add_argument("--skip-package-tests", action="store_true",
                        help="With --target all, defer clean consumer checks to a separate --target packages run.")
    parser.add_argument("--configuration", choices=["Debug", "Release"], default="Release")
    parser.add_argument("--version", nargs="+", default=[],
                        help="Select builds X.Y.Z.N (ImageSharp X.Y.Z, revision N), e.g. --version 3.0.0.1 3.2.1.1 4.0.0.1 4.1.4.1")
    parser.add_argument("--build-number", help="Override the DLL build number without changing the NuGet version.")
    parser.add_argument("--tool-version")
    parser.add_argument("--license-file", type=pathlib.Path)
    test_frameworks = ["net8.0", "net9.0", "net10.0"]
    parser.add_argument("--frameworks", nargs="+", default=test_frameworks,
                        choices=["net6.0", "net7.0", *test_frameworks, "net11.0"],
                        help="Test runtimes. Extra consumer targets 6, 7 and 11 are available with --target packages.")
    parser.add_argument("--area", type=str.title, choices=["Api", "Features", "Camera"],
                        help="Run just this group with --target integration.")
    args = parser.parse_args()
    settings = load_settings()
    number = args.build_number or settings["HeifBuildNumber"]
    if not re.fullmatch(r"0|[1-9][0-9]{0,4}", number) or int(number) > 65534:
        parser.error("Build number must be an integer from 0 to 65534.")
    if args.skip_package_tests and args.target != "all":
        parser.error("--skip-package-tests is only valid for --target all.")
    if args.area and args.target != "integration":
        parser.error("--area is only valid for --target integration.")
    if args.target != "packages" and set(args.frameworks) - set(test_frameworks):
        parser.error("Use --target packages to run consumers on .NET 6, 7 or 11.")
    if platform.machine().lower() not in ("x86_64", "amd64") or platform.system() not in ("Windows", "Linux"):
        raise SystemExit("Supported native targets: Windows x64 and Linux x64.")
    rid = "win-x64" if platform.system() == "Windows" else "linux-x64"
    debug = args.configuration == "Debug"
    try:
        versions = [build_version(version, debug) for version in managed_versions(settings, args.version)]
        tool_version = build_version(args.tool_version or settings["HeifToolsVersion"], debug)
    except ValueError as error:
        parser.error(str(error))
    env = os.environ.copy()
    env["TESTINGPLATFORM_TELEMETRY_OPTOUT"] = "1"
    env["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
    if args.license_file:
        file = args.license_file.resolve(strict=True)
        env["SixLaborsLicenseFile"] = str(file)
    packages = ROOT / "artifacts/packages" / ("debug" if debug else "release")
    common = ["-m:1", "--disable-build-servers", "-p:UseSharedCompilation=false",
              f"-p:HeifToolsVersion={tool_version}", f"-p:HeifBuildNumber={number}"]
    if args.target in ("pack", "all"):
        packages.mkdir(parents=True, exist_ok=True)
        if any(packages.glob("Heif.Native.*.nupkg")):
            raise SystemExit("Move obsolete Heif.Native packages out of the output directory.")
    if args.target != "packages":
        # Revisions of the same major share bin/obj. Finish each build before starting the next.
        groups = [[v] for v in versions] if any(map(image_sharp_version, args.version)) else [versions]
        for group in groups:
            build_adapters(args, group, packages, common, env, settings)
        if args.target in ("pack", "all"):
            run("dotnet", "pack", "src/ImageSharp.Heif.Tools/ImageSharp.Heif.Tools.csproj", "--no-build",
                "-c", args.configuration, "-o", packages, *common, env=env)
    if args.target in ("packages", "all") and not args.skip_package_tests:
        run(sys.executable, ROOT / "scripts/test_packages.py", "--packages", packages,
            "--version", *versions, "--tool-version", tool_version,
            "--frameworks", *args.frameworks,
            "--host-rid", rid, "--configuration", args.configuration, env=env)
    print(f"Completed: {args.target}. Package output: {packages}", flush=True)


def build_adapters(args, versions, packages, common, env, settings):
    package_id = settings["HeifImageSharpPackageId"]
    targets = {v[0]: image_sharp_target(settings, v) for v in versions}
    common = common + [f"-p:HeifImageSharp{v[0]}Version={v}" for v in versions]
    common += [f"-p:HeifImageSharp{major}Target={target}" for major, target in targets.items()]
    build = [*common, "-c", args.configuration]
    if args.target in ("build", "all"):
        project = "ImageSharp.Heif.slnx"
        if len(versions) == 1:
            name = f"ImageSharp.Heif.V{versions[0][0]}"
            project = f"src/{name}/{name}.csproj"
            if args.target == "all":
                project = f"tests/{name}.Tests/{name}.Tests.csproj"
        run("dotnet", "build", project, *build, env=env)

    for stage in ("unit", "integration"):
        if args.target in (stage, "all"):
            run_tests(args, stage, versions, build, env)

    for version in versions:
        major = version[0]
        name = f"ImageSharp.Heif.V{major}"
        project = f"src/{name}/{name}.csproj"
        tfm = "net6.0" if major == "3" else "net8.0"
        output = ROOT / f"src/{name}/bin/{args.configuration}/{tfm}"
        selected = targets[major]
        if args.target == "pack":
            run("dotnet", "build", project, *build, env=env)
        deps = json.loads((output / f"{name}.deps.json").read_bytes())
        if f"SixLabors.ImageSharp/{selected}" not in deps["libraries"]:
            raise SystemExit(f"{name} did not resolve ImageSharp {selected}.")
        print(f"{package_id} {version} compiled with ImageSharp {selected}", flush=True)

        if args.target not in ("pack", "all"):
            continue
        run("dotnet", "pack", project, "--no-build", "-c", args.configuration, "-o", packages, *common, env=env)

        with zipfile.ZipFile(packages / f"{package_id}.{version}.nupkg") as archive:
            packed = archive.read(f"lib/{tfm}/{name}.dll")
        if packed != (output / f"{name}.dll").read_bytes():
            raise SystemExit(f"Packed assembly differs from {name} {version}.")
        if args.target == "all":
            for framework in args.frameworks:
                tested = ROOT / f"tests/{name}.Tests/bin/{args.configuration}/{framework}/{name}.dll"
                if tested.read_bytes() != packed:
                    raise SystemExit(f"Packed assembly differs from the one tested: {tested}")


def run_tests(args, stage, versions, build, env):
    test_env = env.copy()
    test_env["VSTEST_ARTIFACTS_DIRECTORY"] = str(ROOT / "artifacts/test-results")
    if stage == "unit":
        # Unit tests must not depend on finding a native libheif installation.
        test_env["HEIF_LIBRARY_PATH"] = str(ROOT / "artifacts/does-not-exist/libheif")
    for version in versions:
        major = version[0]
        name = f"ImageSharp.Heif.V{major}.Tests"
        for tfm in args.frameworks:
            if args.target != "all":
                run("dotnet", "build", f"tests/{name}/{name}.csproj", "-f", tfm, *build, env=env)
            assembly = ROOT / f"tests/{name}/bin/{args.configuration}/{tfm}/{name}.dll"
            trait = f"Area={args.area}" if args.area else f"Category={stage.title()}"
            report = f"{stage}-{args.area.lower()}" if args.area else stage
            label = version if image_sharp_version(version) else major
            run("dotnet", assembly, "--filter-trait", trait,
                "--report-xunit-trx", "--report-xunit-trx-filename", f"ImageSharp{label}-{tfm}-{report}.trx",
                "--results-directory", ROOT / "artifacts/test-results", env=test_env)


if __name__ == "__main__":
    main()
