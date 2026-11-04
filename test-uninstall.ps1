# test-uninstall.ps1
# Velopack uninstall behavior test
# Uses marker files only (does not touch real database.db)

# Source: https://docs.velopack.io/integrating/uninstalling
# Quote: "Anything stored outside the install directory survives an uninstall"

Write-Host "=== Velopack Uninstall Behavior Test ===" -ForegroundColor Cyan
Write-Host ""

# Test paths (marker files only)
$localAppData = [Environment]::GetFolderPath("LocalApplicationData")
$appData = [Environment]::GetFolderPath("ApplicationData")

$testTripleAApp = Join-Path $localAppData "TripleAApp"
$testTripleAUserData = Join-Path $localAppData "TripleA_UserData"
$testAppDataTripleA = Join-Path $appData "TripleA"

# Temporary marker file paths
$markerFiles = @(
    (Join-Path $testTripleAUserData "TEST_DATABASE_MARKER.db"),
    (Join-Path $testTripleAUserData "ClientFiles\TEST_CLIENTFILES_MARKER.txt"),
    (Join-Path $testTripleAUserData "Backup\TEST_BACKUP_MARKER.db"),
    (Join-Path $testAppDataTripleA "TEST_AI_MODELS_MARKER.json"),
    (Join-Path $testAppDataTripleA "TEST_EXAMPLES_MARKER.json"),
    (Join-Path $testAppDataTripleA "TEST_CHAT_MARKER.json")
)

Write-Host "Test paths (marker files only):" -ForegroundColor Yellow
foreach ($file in $markerFiles) {
    Write-Host "  - $file" -ForegroundColor White
}
Write-Host ""

# Create marker files
Write-Host "Creating marker files..." -ForegroundColor Yellow

foreach ($file in $markerFiles) {
    $dir = Split-Path $file
    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
    }
    New-Item -ItemType File -Force -Path $file | Out-Null
}

Write-Host "Marker files created" -ForegroundColor Green
Write-Host ""

# Verify files exist before uninstall
Write-Host "Verifying files exist before uninstall:" -ForegroundColor Yellow
$allExistBefore = $true
foreach ($file in $markerFiles) {
    if (Test-Path $file) {
        Write-Host "  [OK] Exists: $file" -ForegroundColor Green
    } else {
        Write-Host "  [FAIL] Not found: $file" -ForegroundColor Red
        $allExistBefore = $false
    }
}

if (-not $allExistBefore) {
    Write-Host "ERROR: Some marker files were not created" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "MANUAL STEPS:" -ForegroundColor Yellow
Write-Host "1. Install the program using Setup.exe or MSI" -ForegroundColor White
Write-Host "2. Uninstall from Apps and Features" -ForegroundColor White
Write-Host "3. Press any key to verify data after uninstall..." -ForegroundColor White
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

# Verify files exist after uninstall
Write-Host ""
Write-Host "Verifying files exist after uninstall:" -ForegroundColor Yellow

$allExistAfter = $true
foreach ($file in $markerFiles) {
    if (Test-Path $file) {
        Write-Host "  [OK] Exists: $file" -ForegroundColor Green
    } else {
        Write-Host "  [FAIL] Deleted: $file" -ForegroundColor Red
        $allExistAfter = $false
    }
}

Write-Host ""
if ($allExistAfter) {
    Write-Host "PASS: All data files preserved after uninstall" -ForegroundColor Green
} else {
    Write-Host "FAIL: Some data files were deleted" -ForegroundColor Red
    Write-Host "Deleted files:" -ForegroundColor Red
    $markerFiles | Where-Object { -not (Test-Path $_) } | ForEach-Object { Write-Host "  - $_" }
}

# Cleanup marker files
Write-Host ""
Write-Host "Cleaning up marker files..." -ForegroundColor Yellow
foreach ($file in $markerFiles) {
    if (Test-Path $file) {
        Remove-Item -Force $file
    }
}
Write-Host "Marker files cleaned up" -ForegroundColor Green

Write-Host ""
Write-Host "=== Upgrade Test ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "To test 2.7.0 to 2.7.1:" -ForegroundColor Yellow
Write-Host "1. Change version in csproj to 2.7.1" -ForegroundColor White
Write-Host "2. Create new vpk" -ForegroundColor White
Write-Host "3. Install 2.7.0 then upgrade to 2.7.1" -ForegroundColor White
Write-Host "4. Verify data after upgrade" -ForegroundColor White
Write-Host ""
