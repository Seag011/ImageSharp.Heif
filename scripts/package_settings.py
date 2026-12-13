"""Use MSBuild to evaluate the same version properties as Visual Studio."""
import json
import os
import pathlib
import re
import subprocess
import xml.etree.ElementTree as ET


def load_settings():
    root = pathlib.Path(__file__).resolve().parents[1]
    keys = ("HeifImageSharpPackageId", "HeifToolsPackageId", "HeifToolsVersion",
            "HeifImageSharp3Target", "HeifImageSharp4Target", "HeifImageSharp3Version", "HeifImageSharp4Version",
            "HeifBuildNumber")
    output = subprocess.check_output(
        ["dotnet", "msbuild", "PackageSettings.props", "-nologo", "-getProperty:" + ",".join(keys)],
        cwd=root, env={**os.environ, "DOTNET_NOLOGO": "1", "DOTNET_CLI_TELEMETRY_OPTOUT": "1"})
    settings = json.loads(output)["Properties"]
    for key in ("HeifImageSharpPackageId", "HeifToolsPackageId"):
        value = settings[key]
        if not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_.-]{0,99}", value):
            raise ValueError(f"Invalid NuGet package ID in {key}: {value}")
    if settings["HeifImageSharpPackageId"].lower() == settings["HeifToolsPackageId"].lower():
        raise ValueError("The ImageSharp and tool NuGet package IDs must be distinct.")

    return settings


def image_sharp_version(version):
    """The fourth number is the adapter revision, optionally followed by a prerelease label."""
    core = version.partition("-")[0]
    return core.rsplit(".", 1)[0] if core.count(".") == 3 else None


def image_sharp_target(settings, version):
    """The compile target is also the minimum ImageSharp version in the nuspec."""
    return image_sharp_version(version) or settings[f"HeifImageSharp{version[0]}Target"]


def managed_versions(settings, overrides):
    """An explicit revision selects its build. Three-part overrides retain both default lines."""
    defaults = [settings[f"HeifImageSharp{major}Version"] for major in (3, 4)]
    for major, version in enumerate(defaults, start=3):
        if not version.startswith(f"{major}."):
            raise ValueError(f"HeifImageSharp{major}Version must start with {major}.")
    for version in overrides:
        if not version.startswith(("3.", "4.")):
            raise ValueError(f"Expected a 3.x or 4.x package version, got {version}.")
    if len(set(overrides)) != len(overrides):
        raise ValueError("Specify each package version only once.")
    if any(image_sharp_version(version) for version in overrides):
        return overrides

    replacements = {version[0]: version for version in overrides}
    if len(replacements) != len(overrides):
        raise ValueError("Use X.Y.Z.N to select multiple builds of the same major version.")
    return [replacements.get(version[0], version) for version in defaults]


def write_restore_config(path, source, *package_ids):
    """Route only the current build's package IDs to its local NuGet feed."""
    config = ET.Element("configuration")
    sources = ET.SubElement(config, "packageSources")
    ET.SubElement(sources, "clear")
    ET.SubElement(sources, "add", key="local", value=str(source))
    ET.SubElement(sources, "add", key="nuget.org", value="https://api.nuget.org/v3/index.json")
    mapping = ET.SubElement(config, "packageSourceMapping")
    ET.SubElement(mapping, "clear")
    local = ET.SubElement(mapping, "packageSource", key="local")
    for package_id in package_ids:
        ET.SubElement(local, "package", pattern=package_id)
    ET.SubElement(ET.SubElement(mapping, "packageSource", key="nuget.org"), "package", pattern="*")
    ET.indent(config)
    path.parent.mkdir(parents=True, exist_ok=True)
    ET.ElementTree(config).write(path, encoding="utf-8", xml_declaration=True)
