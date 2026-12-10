#Requires -Version 7
<#
.SYNOPSIS
    Gates each named Cobertura report at its line and branch floor.

.DESCRIPTION
    Restores the repo-local DotCov.Tool and runs `dotnet dotcov check` on each
    file produced by scripts/collect-coverage.ps1. Tests and Tests.SourceGeneration
    are 100/100. Samples is 99.5 line / 97.5 branch. A missing file or a NoData/FAIL
    verdict fails the script. Never pass a directory to `dotcov check`.
#>
[CmdletBinding()]
param(
    [string] $CoverageDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path $PSScriptRoot -Parent
if ([string]::IsNullOrWhiteSpace($CoverageDirectory))
{
    $CoverageDirectory = Join-Path $repoRoot 'artifacts/coverage'
}

$reports = @(
    @{ Name = 'CloudNimble.XmlEssentials.Tests-net10.0.cobertura.xml'; MinLine = '100'; MinBranch = '100' }
    @{ Name = 'CloudNimble.XmlEssentials.Tests-net11.0.cobertura.xml'; MinLine = '100'; MinBranch = '100' }
    @{ Name = 'CloudNimble.XmlEssentials.Tests.SourceGeneration-net10.0.cobertura.xml'; MinLine = '100'; MinBranch = '100' }
    @{ Name = 'CloudNimble.XmlEssentials.Tests.SourceGeneration-net11.0.cobertura.xml'; MinLine = '100'; MinBranch = '100' }
    @{ Name = 'CloudNimble.XmlEssentials.Tests.Samples-net10.0.cobertura.xml'; MinLine = '99.5'; MinBranch = '97.5' }
    @{ Name = 'CloudNimble.XmlEssentials.Tests.Samples-net11.0.cobertura.xml'; MinLine = '99.5'; MinBranch = '97.5' }
)

Push-Location $repoRoot
try
{
    dotnet tool restore
    if ($LASTEXITCODE -ne 0)
    {
        throw "dotnet tool restore failed with exit code $LASTEXITCODE."
    }

    foreach ($report in $reports)
    {
        $path = Join-Path $CoverageDirectory $report.Name
        if (-not (Test-Path -LiteralPath $path))
        {
            throw "Cobertura file not found: $path"
        }

        Write-Host "dotcov check $($report.Name) --min-line $($report.MinLine) --min-branch $($report.MinBranch)"
        $dotcovArgs = @(
            'dotcov', 'check', $path,
            '--min-line', $report.MinLine,
            '--min-branch', $report.MinBranch,
            '--exclude-test-code',
            '--exclude-generated',
            '--no-color'
        )
        if (-not [string]::IsNullOrWhiteSpace($env:GITHUB_STEP_SUMMARY))
        {
            $dotcovArgs += '--github-summary'
        }

        & dotnet @dotcovArgs
        if ($LASTEXITCODE -ne 0)
        {
            exit $LASTEXITCODE
        }
    }
}
finally
{
    Pop-Location
}
