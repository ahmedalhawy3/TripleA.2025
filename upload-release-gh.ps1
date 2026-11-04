param(
    [Parameter(Mandatory=$true)]
    [string]$Version,
    
    [string]$RepoOwner = "ahmedalhawy3",
    [string]$RepoName = "TripleA-Releases",
    [string]$ReleaseDir = "E:\014\edit\SimpleAccountingAppNew\Releases"
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = "Stop"

# Add GitHub CLI to PATH
$env:Path = [System.Environment]::GetEnvironmentVariable("Path","User") + ";" + [System.Environment]::GetEnvironmentVariable("Path","Machine")

# Release notes
$releaseNotes = @"
# TRIPLE.A v$Version - Integrated Engineering Accounting System

## Changes:
- Update and improvements

## Includes:
- TripleAApp-win-Setup.exe - Installation program
- TripleAApp-$Version-full.nupkg - Full release package
- TripleAApp-$Version-delta.nupkg - Update package
- RELEASES - Release metadata file
- releases.win.json - Windows metadata
- assets.win.json - Windows assets

## Automatic Updates:
The program will automatically detect updates from GitHub.
"@

Write-Host "=== Uploading Release v$Version to GitHub using CLI ===" -ForegroundColor Cyan

# Check if release exists and delete it
Write-Host "1. Checking if release exists..." -ForegroundColor Yellow
$existingRelease = gh release view v$Version --repo $RepoOwner/$RepoName 2>$null
if ($LASTEXITCODE -eq 0) {
    Write-Host "   Release exists, deleting..." -ForegroundColor Yellow
    gh release delete v$Version --repo $RepoOwner/$RepoName --yes
    Write-Host "   OK Deleted old release" -ForegroundColor Green
} else {
    Write-Host "   Release does not exist, creating new..." -ForegroundColor Green
}

# Create Release
Write-Host "2. Creating Release..." -ForegroundColor Yellow
cd $ReleaseDir
gh release create v$Version --repo $RepoOwner/$RepoName --title "TRIPLE.A v$Version" --notes $releaseNotes TripleAApp-win-Setup.exe TripleAApp-$Version-full.nupkg TripleAApp-$Version-delta.nupkg RELEASES releases.win.json assets.win.json

Write-Host ""
Write-Host "=== Upload completed successfully! ===" -ForegroundColor Green
Write-Host "Release URL: https://github.com/$RepoOwner/$RepoName/releases/tag/v$Version" -ForegroundColor Cyan
