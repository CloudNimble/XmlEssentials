#Requires -Version 7
<#
.SYNOPSIS
    Runs each test library per TFM with SDK-level coverage into a named Cobertura file.

.DESCRIPTION
    `dotnet test --coverage` must be passed on the CLI so the MTP handshake completes.
    Do not put --coverage in TestingPlatformCommandLineArguments. A single --coverage-output
    on a solution-wide test is last-writer-wins, so each project is invoked separately.
#>
[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [switch] $NoBuild
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path $PSScriptRoot -Parent
$src = Join-Path $repoRoot 'src'
$coverageDirectory = Join-Path $repoRoot 'artifacts/coverage'
$solution = Join-Path $src 'CloudNimble.XmlEssentials.slnx'

$runs = @(
    @{ Project = 'CloudNimble.XmlEssentials.Tests'; Framework = 'net10.0' }
    @{ Project = 'CloudNimble.XmlEssentials.Tests'; Framework = 'net11.0' }
    @{ Project = 'CloudNimble.XmlEssentials.Tests.SourceGeneration'; Framework = 'net10.0' }
    @{ Project = 'CloudNimble.XmlEssentials.Tests.SourceGeneration'; Framework = 'net11.0' }
    @{ Project = 'CloudNimble.XmlEssentials.Tests.Samples'; Framework = 'net10.0' }
    @{ Project = 'CloudNimble.XmlEssentials.Tests.Samples'; Framework = 'net11.0' }
)

if (Test-Path -LiteralPath $coverageDirectory)
{
    Remove-Item -LiteralPath $coverageDirectory -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $coverageDirectory | Out-Null

Push-Location $src
try
{
    if (-not $NoBuild)
    {
        dotnet build $solution --configuration $Configuration
        if ($LASTEXITCODE -ne 0)
        {
            exit $LASTEXITCODE
        }
    }

    foreach ($run in $runs)
    {
        $projectFile = Join-Path $run.Project "$($run.Project).csproj"
        $output = Join-Path $coverageDirectory "$($run.Project)-$($run.Framework).cobertura.xml"
        $settings = Join-Path $run.Project 'coverage.settings.xml'

        Write-Host "dotnet test $($run.Project) -f $($run.Framework) --coverage-output $output"
        $testArgs = @(
            'test', $projectFile,
            '--configuration', $Configuration,
            '--no-build',
            '-f', $run.Framework,
            '--coverage',
            '--coverage-output-format', 'cobertura',
            '--coverage-output', $output
        )
        if (Test-Path -LiteralPath $settings)
        {
            $testArgs += '--coverage-settings'
            $testArgs += (Resolve-Path -LiteralPath $settings).Path
        }

        & dotnet @testArgs
        if ($LASTEXITCODE -ne 0)
        {
            exit $LASTEXITCODE
        }
        if (-not (Test-Path -LiteralPath $output))
        {
            throw "Cobertura file was not written: $output"
        }
    }
}
finally
{
    Pop-Location
}
