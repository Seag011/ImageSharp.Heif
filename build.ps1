[CmdletBinding()]
param(
    [ValidateSet('all', 'build', 'unit', 'integration', 'pack', 'packages')]
    [string]$Target = 'all',
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string[]]$Version,
    [string]$ToolVersion,
    [string]$SixLaborsLicenseFile,
    [string[]]$Frameworks,
    [ValidateSet('Api', 'Features', 'Camera')]
    [string]$Area,
    [string]$BuildNumber,
    [switch]$SkipPackageTests
)
$ErrorActionPreference = 'Stop'
$buildArguments = @("$PSScriptRoot/build.py", '--target', $Target, '--configuration', $Configuration)
if ($Version) {
    $buildArguments += '--version'
    $buildArguments += $Version
}
if ($BuildNumber) { $buildArguments += @('--build-number', $BuildNumber) }
if ($ToolVersion) { $buildArguments += @('--tool-version', $ToolVersion) }
if ($SixLaborsLicenseFile) { $buildArguments += @('--license-file', $SixLaborsLicenseFile) }
if ($Frameworks) {
    $buildArguments += '--frameworks'
    $buildArguments += $Frameworks
}
if ($Area) { $buildArguments += @('--area', $Area) }
if ($SkipPackageTests) { $buildArguments += '--skip-package-tests' }
& python @buildArguments
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
