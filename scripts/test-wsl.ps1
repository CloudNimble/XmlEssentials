#Requires -Version 7
<#
.SYNOPSIS
    Syncs this tree onto a Linux-filesystem WSL clone and runs the tests there.

.DESCRIPTION
    Native AOT and coverage need a clone that is not on /mnt/d. This script
    clones once to ~/src/XmlEssentials inside WSL, rsyncs the working tree
    (including uncommitted files) excluding bin, obj, artifacts, and .git,
    then runs scripts/test-wsl.sh.

.EXAMPLE
    pwsh scripts/test-wsl.ps1
.EXAMPLE
    pwsh scripts/test-wsl.ps1 -Coverage
.EXAMPLE
    pwsh scripts/test-wsl.ps1 -Filter FullyQualifiedName~XmlAotPublishTests
#>
[CmdletBinding()]
param(
    [string] $LinuxRepo = '~/src/XmlEssentials',
    [string] $Configuration = 'Release',
    [string] $Filter,
    [switch] $Coverage,
    [switch] $NoSync
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Get-Command wsl -ErrorAction SilentlyContinue))
{
    throw 'WSL is not installed (wsl.exe not on PATH).'
}

wsl -e true
if ($LASTEXITCODE -ne 0)
{
    throw 'WSL did not start. Install a distro and run wsl --install if needed.'
}

$repoRoot = Split-Path $PSScriptRoot -Parent
$windowsWslPath = (wsl -e wslpath -a ($repoRoot.Replace('\', '/'))).Trim()
if ([string]::IsNullOrWhiteSpace($windowsWslPath))
{
    throw "wslpath failed for $repoRoot"
}

$linuxRepo = (wsl -e bash -lc "eval echo $LinuxRepo").Trim()
if ([string]::IsNullOrWhiteSpace($linuxRepo))
{
    throw "Could not expand Linux repo path $LinuxRepo"
}

if ($linuxRepo.StartsWith('/mnt/'))
{
    throw "LinuxRepo must be on the Linux filesystem, not drvfs ($linuxRepo)."
}

if (-not $NoSync)
{
    Write-Host "Ensuring WSL clone at $linuxRepo"
    $clone = @"
set -euo pipefail
if [ ! -d '$linuxRepo/.git' ]
then
	mkdir -p "`$(dirname '$linuxRepo')"
	git clone -- '$windowsWslPath' '$linuxRepo'
fi
"@
    wsl -e bash -lc $clone
    if ($LASTEXITCODE -ne 0)
    {
        throw "git clone into $linuxRepo failed."
    }

    Write-Host "Syncing working tree -> $linuxRepo"
    $sync = @"
set -euo pipefail
rsync -a --delete \
	--exclude .git \
	--exclude bin \
	--exclude obj \
	--exclude /artifacts \
	--exclude /src/artifacts \
	--exclude TestResults \
	--exclude .vs \
	'$windowsWslPath/' '$linuxRepo/'
"@
    wsl -e bash -lc $sync
    if ($LASTEXITCODE -ne 0)
    {
        throw 'rsync to the WSL clone failed.'
    }
}

$bashArgs = @('-c', $Configuration)
if ($Coverage)
{
    $bashArgs += '--coverage'
}
if (-not [string]::IsNullOrWhiteSpace($Filter))
{
    $bashArgs += '--filter'
    $bashArgs += $Filter
}

Write-Host "Ensuring clang and zlib1g-dev for Native AOT"
$probe = wsl -e bash -lc 'if ! command -v clang >/dev/null || ! dpkg -s zlib1g-dev >/dev/null 2>&1; then echo missing; fi'
$missing = "$probe".Trim()
if ($missing -eq 'missing')
{
    wsl -u root -- apt-get update
    if ($LASTEXITCODE -ne 0)
    {
        throw 'apt-get update as root failed. Install clang and zlib1g-dev in the WSL distro.'
    }
    wsl -u root -- apt-get install -y clang zlib1g-dev
    if ($LASTEXITCODE -ne 0)
    {
        throw 'apt-get install clang zlib1g-dev failed.'
    }
}

Write-Host "wsl bash $linuxRepo/scripts/test-wsl.sh $($bashArgs -join ' ')"
& wsl -e bash "$linuxRepo/scripts/test-wsl.sh" @bashArgs
exit $LASTEXITCODE
