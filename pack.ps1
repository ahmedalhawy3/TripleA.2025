# Velopack Pack Script for TRIPLE.A
$ErrorActionPreference = "Stop"

# Configuration
$PackId = "TripleAApp"
$Version = "2.7.0"
$ReleaseDir = "bin\Release\net8.0-windows\win-x64\publish"
$OutputDir = "Releases"

# Clean previous builds
Write-Host "Cleaning previous builds..."
if (Test-Path $OutputDir) {
    Remove-Item -Path $OutputDir -Recurse -Force
}
New-Item -ItemType Directory -Path $OutputDir | Out-Null

# Publish the application
Write-Host "Publishing application..."
dotnet publish SimpleAccountingAppNew.csproj --configuration Release --runtime win-x64 --self-contained false

# Create Velopack package
Write-Host "Creating Velopack package..."
vpk pack `
    --packId $PackId `
    --packVersion $Version `
    --releaseDir $ReleaseDir `
    --outputDir $OutputDir

Write-Host "Package created successfully in $OutputDir"
