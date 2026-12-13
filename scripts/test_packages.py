#!/usr/bin/env python3
"""Validate package contents, then restore and publish clean consumers."""
import argparse
import hashlib
import json
import os
import pathlib
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET
import zipfile
from package_settings import image_sharp_target, load_settings, write_restore_config

ROOT = pathlib.Path(__file__).resolve().parents[1]
SETTINGS = load_settings()
RUNTIMES = json.loads((ROOT / "src/ImageSharp.Heif.Tools/runtimes.json").read_text(encoding="utf-8"))
ADAPTER_TFM = {3: "net6.0", 4: "net8.0"}
CURRENT = {3: "3.2.1", 4: "4.1.4"}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def check_files(archive, paths):
    for path in paths:
        require(path in archive.namelist() and archive.getinfo(path).file_size > 0,
                f"{archive.filename} is missing {path} or it is empty")
    for name in archive.namelist():
        parts = pathlib.PurePosixPath(name.lower()).parts
        require(not {"runtimes", "native", "sources"}.intersection(parts) and
                not name.lower().endswith((".so", ".dylib", ".exe", ".nupkg", ".tar.gz", ".zip")) and
                ".so." not in name.lower(), f"Unexpected native or archived payload: {name}")
        require(not name.lower().endswith((".lic", ".heic", ".heif", ".heics", ".heifs", ".hif", ".avif", ".jpg")) and
                not {"obj", "bin", "tests", "heif.testdata.sources", "samples"}.intersection(parts), f"Unexpected file {name} in {archive.filename}")


def check_identity(archive, package_id, version):
    nuspec = ET.fromstring(archive.read(f"{package_id}.nuspec"))
    metadata = nuspec.find("{*}metadata")
    require(metadata is not None and metadata.findtext("{*}id") == package_id
            and metadata.findtext("{*}version") == version,
            f"Expected {package_id} {version} in {archive.filename}")
    return metadata


def check_text(archive, name, source):
    # Linux CI packages are also verified against a Windows checkout.
    actual = archive.read(name).decode("utf-8").replace("\r\n", "\n")
    require(actual == (ROOT / source).read_text(encoding="utf-8"), f"{name} differs from {source} in {archive.filename}")


def check_documentation(archive, metadata, readme):
    node = metadata.find("{*}license")
    require(node is not None and node.get("type") == "expression" and node.text == "Unlicense",
            f"Expected SPDX Unlicense in {archive.filename}")
    notices = ["LICENSE", "DISCLAIMER.md", "THIRD-PARTY-NOTICES.md"]
    check_files(archive, ["README.md", *notices])
    require(metadata.findtext("{*}readme") == "README.md", f"Missing README metadata in {archive.filename}")
    check_text(archive, "README.md", readme)
    for name in notices:
        check_text(archive, name, name)
    for name in archive.namelist():
        require(not name.lower().startswith("docs/") and name.lower() != "readme.ru.md",
                f"Repository documentation in {archive.filename}: {name}")


def inspect_packages(folder, versions, tool_version):
    require(not list(folder.glob("Heif.Native.*.nupkg")), "Obsolete native package in release feed")
    package_id = SETTINGS["HeifImageSharpPackageId"]
    helpers = []
    for version in versions:
        major = int(version[0])
        tfm = ADAPTER_TFM[major]
        minimum = image_sharp_target(SETTINGS, version)
        maximum = f"{major + 1}.0.0"
        package = folder / f"{package_id}.{version}.nupkg"
        with zipfile.ZipFile(package.with_suffix(".snupkg")) as symbols:
            check_identity(symbols, package_id, version)
            check_files(symbols, [f"lib/{tfm}/ImageSharp.Heif.V{major}.pdb"])
        with zipfile.ZipFile(package) as archive:
            metadata = check_identity(archive, package_id, version)
            check_documentation(archive, metadata, "src/README.nuget.md")
            dll = f"lib/{tfm}/ImageSharp.Heif.V{major}.dll"
            xml = f"lib/{tfm}/ImageSharp.Heif.V{major}.xml"
            helper = "tools/heif/ImageSharp.Heif.Tools"
            target = f"buildTransitive/{package_id}.targets"
            check_files(archive, [dll, xml, target, helper + ".dll", helper + ".runtimeconfig.json", helper + ".deps.json"])
            check_text(archive, target, "src/ImageSharp.Heif.targets")
            require({name for name in archive.namelist() if name.lower().endswith(".dll")} == {dll, helper + ".dll"},
                    f"Unexpected DLLs in {package}")
            helpers.append(archive.read(helper + ".dll"))
            dependencies = metadata.findall(".//{*}dependency")
            bounds = {x.attrib["id"]: x.attrib["version"].replace(" ", "") for x in dependencies}
            require(len(dependencies) == 1 and bounds == {"SixLabors.ImageSharp": f"[{minimum},{maximum})"},
                    f"Unexpected dependencies in {package}: {bounds}")
            require(all("runtime" not in x.get("exclude", "").lower() for x in dependencies),
                    f"Runtime assets excluded from {package}")
            print(f"PASS: {package_id} {version} -> ImageSharp [{minimum}, {maximum}), {tfm}", flush=True)
    tool = SETTINGS["HeifToolsPackageId"]
    with zipfile.ZipFile(folder / f"{tool}.{tool_version}.nupkg") as archive:
        metadata = check_identity(archive, tool, tool_version)
        check_documentation(archive, metadata, "src/ImageSharp.Heif.Tools/README.nuget.md")
        require(not metadata.findall(".//{*}dependency"), "Tool must have no NuGet dependencies")
        require(metadata.find(".//{*}packageType[@name='DotnetTool']") is not None, "Expected a .NET tool")
        prefix = "tools/net8.0/any/"
        dll = prefix + "ImageSharp.Heif.Tools.dll"
        check_files(archive, [dll, prefix + "DotnetToolSettings.xml"])
        require([name for name in archive.namelist() if name.lower().endswith(".dll")] == [dll],
                "Unexpected assembly in the tool package")
        require(all(helper == archive.read(dll) for helper in helpers), "Embedded tool differs from standalone tool")
        commands = ET.fromstring(archive.read(prefix + "DotnetToolSettings.xml"))
        require(commands.find(".//Command[@Name='heif']") is not None, "Expected the heif command")
    print("PASS: managed-only packages, Unlicense, symbols and .NET tool metadata", flush=True)


def test_tool(folder, version, work, env, rid):
    config = work / "tool.config"
    sources = ET.Element("configuration")
    feeds = ET.SubElement(sources, "packageSources")
    ET.SubElement(feeds, "clear")
    ET.SubElement(feeds, "add", key="local", value=str(folder.resolve()))
    ET.ElementTree(sources).write(config, encoding="utf-8", xml_declaration=True)
    target = work / "tools"
    subprocess.run(["dotnet", "tool", "install", SETTINGS["HeifToolsPackageId"], "--version", version,
                    "--tool-path", str(target), "--configfile", str(config)], check=True, env=env, cwd=ROOT)
    exe = str(target / ("heif.exe" if os.name == "nt" else "heif"))
    for args in (["version"], ["install", "--dry-run"], ["update", "--dry-run"]):
        subprocess.run([exe, *args], env=env, check=True, cwd=work)
    for verb in ("install", "update"):
        for flags in (["--system"], ["--brew"], ["--msys-root", str(work)]):
            result = subprocess.run([exe, verb, "--dry-run", *flags], env=env, cwd=work,
                                    capture_output=True, text=True)
            require(result.returncode == 2, f"{verb} accepted obsolete options: {flags}")
    command = [exe, "install"]
    if env.get("HeifNativeArchive"):
        command.extend(["--archive", env["HeifNativeArchive"]])
    if env.get("HeifOffline", "").lower() == "true":
        command.append("--offline")
    subprocess.run(command, env=env, check=True, cwd=work)
    subprocess.run([exe, "doctor"], env=env, check=True, cwd=work)
    local = work / "standalone runtime"
    (work / "heif" / rid).rename(local)
    result = subprocess.run([exe, "doctor"], env=env, cwd=work, capture_output=True, text=True)
    require(result.returncode == 1 and rid in result.stderr, "doctor ignored the missing local directory")
    subprocess.run([exe, "install", "--path", str(local), "--offline"], env=env, check=True, cwd=work)
    subprocess.run([exe, "update", "--path", str(local), "--offline"], env=env, check=True, cwd=work)
    subprocess.run([exe, "doctor", "--path", str(local)], check=True, cwd=work,
                   env={**env, "HEIF_LIBRARY_PATH": "invalid"})
    primary, alternate = ("libheif.dll", "heif.dll") if os.name == "nt" else ("libheif.so.1", "libheif.so")
    subprocess.run([exe, "doctor"], check=True, cwd=work, env={**env, "HEIF_LIBRARY_PATH": str(local / primary)})
    (local / primary).rename(local / alternate)
    try:
        subprocess.run([exe, "doctor", "--path", str(local)], env=env, check=True, cwd=work)
    finally:
        (local / alternate).rename(local / primary)
    for path in ("relative.so", str(work / "missing-libheif.so")):
        result = subprocess.run([exe, "doctor"], env={**env, "HEIF_LIBRARY_PATH": path},
                                capture_output=True, text=True, cwd=work)
        require(result.returncode == 1 and "HEIF_LIBRARY_PATH" in result.stderr, f"Bad override ignored: {path}")
    print("PASS: installed tool, version, install/update dry runs, external codecs and invalid overrides", flush=True)
    return local


def check_consumer(folder, dependencies, rid):
    require(not any(name.lower().startswith("heif.native/") for name in dependencies),
            "Native package found in consumer dependency graph")
    require(not list(folder.rglob("ImageSharp.Heif.Tools.dll")), "Build helper leaked into application")
    runtime = folder / "heif" / rid
    files = {f["file"]: f["sha256"] for f in RUNTIMES[rid]["files"]}
    require(runtime.is_dir() and {p.name for p in runtime.iterdir()} == set(files), f"Invalid runtime in {runtime}")
    for name, digest in files.items():
        require(hashlib.sha256((runtime / name).read_bytes()).hexdigest() == digest, f"Bad SHA-256 for {name}")


def consumer_frameworks(version, frameworks):
    major = int(version[0])
    targets = [tfm for tfm in frameworks if major == 3 or tfm not in ("net6.0", "net7.0")]
    require(targets, f"Package {version} requires {ADAPTER_TFM[major]} or later. "
                     f"No compatible framework in {', '.join(frameworks)}.")
    return targets


def run_consumers(folder, targets_by_version, tool_version, rid, configuration):
    env = os.environ.copy()
    for key in ("HEIF_LIBRARY_PATH", "HEIF_PLUGIN_PATH", "HeifAutoInstall", "HeifNativeDirectory", "HeifNativeCache"):
        env.pop(key, None)
    if (ROOT / "sixlabors.lic").is_file() and not env.get("SixLaborsLicenseFile"):
        env["SixLaborsLicenseFile"] = str(ROOT / "sixlabors.lic")
    if env.get("SIXLABORS_LICENSE_KEY") and not env.get("SixLaborsLicenseKey"):
        env["SixLaborsLicenseKey"] = env["SIXLABORS_LICENSE_KEY"]
    if env.get("HeifNativeArchive"):
        env["HeifNativeArchive"] = str(pathlib.Path(env["HeifNativeArchive"]).resolve())
    # Use isolated package extraction and a new consumer directory, outside the repository props.
    with tempfile.TemporaryDirectory(prefix="heif-package-test-") as temporary:
        work = pathlib.Path(temporary)
        env["NUGET_PACKAGES"] = str(work / "packages")
        local = test_tool(folder, tool_version, work, env, rid)
        (local / "unrelated.txt").write_text("keep", encoding="utf-8")
        before = hashes(local)
        for version, targets in targets_by_version.items():
            major = int(version[0])
            minimum = image_sharp_target(SETTINGS, version)
            direct_version = max(minimum, CURRENT[major], key=lambda v: tuple(map(int, v.split("."))))
            # Test the transitive minimum and a compatible direct reference separately.
            for manual in (True, False):
                mode = "manual" if manual else "auto"
                consumer = work / f"{mode}{version}"
                consumer.mkdir()
                adapter = SETTINGS["HeifImageSharpPackageId"]
                image_version = minimum if manual else direct_version
                project = consumer / "Consumer.csproj"
                direct = "" if manual else f'<PackageReference Include="SixLabors.ImageSharp" Version="[{image_version}]" />'
                # Keep the advisories visible in the isolated minimum-version compatibility test.
                settings = ("<WarningsNotAsErrors>NU1902;NU1903</WarningsNotAsErrors>" if manual
                            else "<HeifAutoInstall>true</HeifAutoInstall>")
                project.write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>{';'.join(targets)}</TargetFrameworks>
    <CheckEolTargetFramework>false</CheckEolTargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    {settings}
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="{adapter}" Version="[{version}]" />
    {direct}
  </ItemGroup>
</Project>
""", encoding="utf-8")
                shutil.copyfile(ROOT / "tests/PackageSmoke/Program.cs", consumer / "Program.cs")
                write_restore_config(consumer / "NuGet.Config", folder.resolve(), adapter)
                build_dir = consumer if "net11.0" in targets else ROOT
                common = [str(project), "-c", configuration, "-m:1", "--disable-build-servers", "-p:UseSharedCompilation=false"]
                offline = {**env, "HeifOffline": "true", "HeifNativeArchive": str(work / "absent.whl")}
                if manual:
                    directory = "-p:HeifNativeDirectory=../standalone runtime"
                    verify_errors(common, targets[0], directory, offline, build_dir)
                    common.append(directory)
                expected = {f"{adapter}/{version}", f"SixLabors.ImageSharp/{image_version}"}
                references = {adapter} if manual else {adapter, "SixLabors.ImageSharp"}
                for tfm in targets:
                    subprocess.run(["dotnet", "build", *common, "-f", tfm],
                                   check=True, env=offline if manual else env, cwd=build_dir)
                    assets = json.loads((consumer / "obj/project.assets.json").read_bytes())
                    refs = assets["project"]["frameworks"][tfm]["dependencies"]
                    require(set(refs) == references, f"Unexpected direct references: {refs}")
                    require(expected <= assets["targets"][tfm].keys(), f"Missing dependencies for {tfm}: {expected}")
                    output = consumer / "bin" / configuration / tfm
                    run_app(output, expected, rid, tfm, major, offline)
                    publish = work / f"published-{mode}{major}" / tfm
                    subprocess.run(["dotnet", "publish", *common, "-f", tfm, "-r", rid,
                                    "--self-contained", "false", "-o", str(publish)], check=True, env=offline, cwd=build_dir)
                    run_app(publish, expected, rid, tfm, major, offline)
                    if manual and tfm == targets[0]:
                        # Make libheif visible to the OS loader but remove the application's local copy.
                        shutil.rmtree(publish / "heif")
                        probe = {**offline, "PATH": str(local) + os.pathsep + offline["PATH"], "LD_LIBRARY_PATH": str(local)}
                        subprocess.run(["dotnet", str(publish / "Consumer.dll"), "--expect-missing-runtime"],
                                       check=True, cwd=publish, env=probe)
                    shutil.rmtree(publish)
                    shutil.rmtree(output)
                if manual:
                    require(not (consumer / "obj/ImageSharp.Heif").exists(), "Manual mode ran the installer")
                require(hashes(local) == before, "A build changed the supplied native directory")
                print(f"PASS: {mode}, ImageSharp {image_version}, build and publish, {targets}", flush=True)
            test_project_references(folder, work, version, targets[-1], rid, configuration, local, offline)


def test_project_references(folder, work, version, tfm, rid, configuration, local, env):
    """Two paths to the same configured library must produce one runtime per application."""
    root = work / f"references-{version}"
    adapter = SETTINGS["HeifImageSharpPackageId"]
    write_restore_config(root / "NuGet.Config", folder.resolve(), adapter)
    major = int(version[0])
    expected = {f"{adapter}/{version}", f"SixLabors.ImageSharp/{image_sharp_target(SETTINGS, version)}"}

    def project(name, references, settings=""):
        path = root / name / f"{name}.csproj"
        path.parent.mkdir(exist_ok=True)
        path.write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>{tfm}</TargetFramework>
    <CheckEolTargetFramework>false</CheckEolTargetFramework>
    {settings}
  </PropertyGroup>

  <ItemGroup>
    {references}
  </ItemGroup>
</Project>
""", encoding="utf-8")
        return path

    package = f'<PackageReference Include="{adapter}" Version="[{version}]" />'
    base = '<ProjectReference Include="../Base/Base.csproj" />'
    project("Left", base)
    project("Right", base)
    app = project("Consumer", """<ProjectReference Include="../Left/Left.csproj" />
    <ProjectReference Include="../Right/Right.csproj" />""", """<OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <DisableTransitiveProjectReferences>true</DisableTransitiveProjectReferences>""")
    shutil.copyfile(ROOT / "tests/PackageSmoke/Program.cs", app.parent / "Program.cs")
    command = [str(app), "-c", configuration, "-m:1", "--disable-build-servers", "-p:UseSharedCompilation=false"]
    cwd = root if tfm == "net11.0" else ROOT
    owner = root / "Base"
    shutil.copytree(local, owner / "local codecs")
    # Reuse the verified download, without network access or an archive in this test.
    shutil.copytree(work / f"auto{version}/obj/ImageSharp.Heif", owner / "obj/ImageSharp.Heif")
    for mode, settings in (("manual", "<HeifNativeDirectory>local codecs</HeifNativeDirectory>"),
                           ("auto", "<HeifAutoInstall>true</HeifAutoInstall>")):
        project("Base", package, settings)
        publish = root / f"published-{mode}"
        subprocess.run(["dotnet", "publish", *command, "-o", str(publish)], check=True, env=env, cwd=cwd)
        output = app.parent / "bin" / configuration / tfm
        run_app(output, expected, rid, tfm, major, env)
        run_app(publish, expected, rid, tfm, major, env)
        shutil.rmtree(output)
        require(not (app.parent / "obj/ImageSharp.Heif").exists(), "Application created its own cache")

    project("Right", base, "<HeifNativeDirectory>../Base/local codecs</HeifNativeDirectory>")
    conflict = subprocess.run(["dotnet", "build", *command], cwd=cwd, env=env, stdout=subprocess.PIPE,
                              stderr=subprocess.STDOUT, text=True, errors="replace")
    require(conflict.returncode != 0 and "HEIF005" in conflict.stdout, f"Expected HEIF005: {conflict.stdout}")
    subprocess.run(["dotnet", "build", *command, "-p:HeifNativeDirectory=../Base/local codecs"],
                   check=True, env=env, cwd=cwd)
    check_consumer(output, expected, rid)
    print(f"PASS: {version}, ProjectReference, shared owner, manual and offline auto, conflict and override", flush=True)


def hashes(directory):
    return {p.name: hashlib.sha256(p.read_bytes()).digest() for p in directory.iterdir() if p.is_file()}


def verify_errors(common, tfm, directory, env, cwd):
    command = ["dotnet", "build", *common, "-f", tfm]
    for flags, code in (([], "HEIF001"), (["-p:HeifAutoInstall=false"], "HEIF001"),
                        ([directory, "-p:HeifAutoInstall=true"], "HEIF002"),
                        ([directory, "-p:PlatformTarget=x86"], "HEIF003"),
                        (["-p:HeifNativeDirectory=missing"], "HEIF004")):
        result = subprocess.run([*command, *flags], env=env, cwd=cwd,
                                stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace")
        require(result.returncode != 0 and code in result.stdout, f"Expected {code}: {result.stdout}")
    print("PASS: missing settings, disabled downloads, conflicting settings, unsupported architecture and invalid path", flush=True)


def run_app(folder, expected, rid, tfm, major, env):
    dependencies = json.loads((folder / "Consumer.deps.json").read_bytes())["libraries"]
    require(expected <= dependencies.keys(), f"Missing dependencies for {tfm}: {expected}")
    check_consumer(folder, dependencies, rid)
    subprocess.run(["dotnet", str(folder / "Consumer.dll"), str(ROOT / "tests/Fixtures/RealPhotos/manifest.json"),
                    tfm[3:].split(".")[0], str(major)], check=True, env=env, cwd=folder)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--packages", required=True, type=pathlib.Path)
    parser.add_argument("--version", nargs="+", required=True)
    parser.add_argument("--tool-version", required=True)
    parser.add_argument("--frameworks", nargs="+", choices=[f"net{n}.0" for n in range(6, 12)],
                        default=["net8.0", "net9.0", "net10.0"])
    parser.add_argument("--host-rid", required=True)
    parser.add_argument("--configuration", default="Release")
    args = parser.parse_args()
    versions = args.version
    targets = {version: consumer_frameworks(version, args.frameworks) for version in versions}
    inspect_packages(args.packages, versions, args.tool_version)
    run_consumers(args.packages, targets, args.tool_version, args.host_rid, args.configuration)


if __name__ == "__main__":
    main()
