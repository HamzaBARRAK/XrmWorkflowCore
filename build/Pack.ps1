<#
.SYNOPSIS
    Builds, tests and packs the library (NuGet package HamzaBarrak.Xrm.Workflow.Core) in artifacts\.

.DESCRIPTION
    The version is <Version> in src\Xrm.Workflow.Core\Xrm.Workflow.Core.csproj (semantic versioning). The package comes with
    its symbol package (.snupkg); Source Link points to the current commit, which must be pushed to GitHub before the package
    is published. Publishing is a separate, manual step:
        dotnet nuget push artifacts\HamzaBarrak.Xrm.Workflow.Core.<version>.nupkg --api-key <key> --source https://api.nuget.org/v3/index.json
    (the .snupkg next to it is pushed by the same command).
#>
param([switch]$SkipTests)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\Xrm.Workflow.Core\Xrm.Workflow.Core.csproj'
$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Version not found in Xrm.Workflow.Core.csproj.' }

if (-not $SkipTests) {
    dotnet test --solution (Join-Path $root 'Xrm.Workflow.Core.sln') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
}

$output = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force $output | Out-Null
# ContinuousIntegrationBuild: deterministic paths in the PDB, required by Source Link.
dotnet pack $project -c Release --nologo -o $output -p:ContinuousIntegrationBuild=true
if ($LASTEXITCODE -ne 0) { throw 'Pack failed.' }

Write-Host "Package: $(Join-Path $output "HamzaBarrak.Xrm.Workflow.Core.$version.nupkg") (and .snupkg)"
