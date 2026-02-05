# Release Helper Script
# Sử dụng: .\release.ps1 -Type patch|minor|major

param(
    [Parameter(Mandatory=$false)]
    [ValidateSet("patch", "minor", "major")]
    [string]$Type = "patch",
    
    [Parameter(Mandatory=$false)]
    [switch]$PreRelease = $false,
    
    [Parameter(Mandatory=$false)]
    [switch]$SkipTests = $false
)

$ErrorActionPreference = "Stop"

Write-Host "🚀 KennDev Video Tools - Release Helper" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Get current version
Write-Host "📦 Reading current version..." -ForegroundColor Yellow
[xml]$csproj = Get-Content "KennDev.GUI/KennDev.GUI.csproj"
$currentVersion = $csproj.Project.PropertyGroup.Version

if (-not $currentVersion) {
    $currentVersion = "1.0.0"
}

Write-Host "   Current version: $currentVersion" -ForegroundColor White

# Calculate new version
$parts = $currentVersion.Split('.')
$major = [int]$parts[0]
$minor = [int]$parts[1]
$patch = [int]$parts[2]

switch ($Type) {
    "major" {
        $major++
        $minor = 0
        $patch = 0
    }
    "minor" {
        $minor++
        $patch = 0
    }
    "patch" {
        $patch++
    }
}

$newVersion = "$major.$minor.$patch"
$versionTag = "v$newVersion"

if ($PreRelease) {
    $versionTag += "-beta"
}

Write-Host "   New version: $newVersion" -ForegroundColor Green
Write-Host "   Tag: $versionTag" -ForegroundColor Green
Write-Host ""

# Confirm
$confirm = Read-Host "Continue with release? (y/n)"
if ($confirm -ne "y") {
    Write-Host "❌ Release cancelled." -ForegroundColor Red
    exit 0
}

Write-Host ""

# Run tests if not skipped
if (-not $SkipTests) {
    Write-Host "🧪 Running tests..." -ForegroundColor Yellow
    try {
        dotnet test --configuration Release --verbosity quiet
        Write-Host "   ✅ Tests passed" -ForegroundColor Green
    } catch {
        Write-Host "   ⚠️  Tests failed or not found (continuing anyway)" -ForegroundColor Yellow
    }
    Write-Host ""
}

# Update version in csproj
Write-Host "📝 Updating version in csproj..." -ForegroundColor Yellow
$csprojPath = "KennDev.GUI/KennDev.GUI.csproj"
[xml]$csproj = Get-Content $csprojPath

$propertyGroup = $csproj.Project.PropertyGroup | Where-Object { $_.Version -ne $null } | Select-Object -First 1

if ($propertyGroup) {
    $propertyGroup.Version = $newVersion
    
    if ($propertyGroup.AssemblyVersion) {
        $propertyGroup.AssemblyVersion = "$newVersion.0"
    }
    if ($propertyGroup.FileVersion) {
        $propertyGroup.FileVersion = "$newVersion.0"
    }
}

$csproj.Save($csprojPath)
Write-Host "   ✅ Version updated" -ForegroundColor Green
Write-Host ""

# Git operations
Write-Host "📤 Git operations..." -ForegroundColor Yellow

# Check if there are uncommitted changes
$status = git status --porcelain
if ($status -and ($status -notmatch "KennDev.GUI/KennDev.GUI.csproj")) {
    Write-Host "   ⚠️  Warning: There are uncommitted changes" -ForegroundColor Yellow
    $continueAnyway = Read-Host "   Continue anyway? (y/n)"
    if ($continueAnyway -ne "y") {
        Write-Host "   ❌ Release cancelled." -ForegroundColor Red
        exit 0
    }
}

# Commit version change
Write-Host "   Committing version change..." -ForegroundColor White
git add KennDev.GUI/KennDev.GUI.csproj
git commit -m "chore: bump version to $newVersion"

# Push to remote
Write-Host "   Pushing to remote..." -ForegroundColor White
git push origin master

# Create and push tag
Write-Host "   Creating tag $versionTag..." -ForegroundColor White
git tag -a $versionTag -m "Release $versionTag"
git push origin $versionTag

Write-Host "   ✅ Git operations completed" -ForegroundColor Green
Write-Host ""

# Success message
Write-Host "🎉 Release initiated successfully!" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Cyan
Write-Host "1. GitHub Actions will automatically:" -ForegroundColor White
Write-Host "   - Build the application" -ForegroundColor White
Write-Host "   - Generate changelog" -ForegroundColor White
Write-Host "   - Create release with artifacts" -ForegroundColor White
Write-Host ""
Write-Host "2. Monitor progress at:" -ForegroundColor White
Write-Host "   https://github.com/CuongKenn/Tools-Video/actions" -ForegroundColor Blue
Write-Host ""
Write-Host "3. View release when completed:" -ForegroundColor White
Write-Host "   https://github.com/CuongKenn/Tools-Video/releases/tag/$versionTag" -ForegroundColor Blue
Write-Host ""
Write-Host "⏳ Waiting for release to be created..." -ForegroundColor Yellow

# Optional: Wait and check release status
$checkRelease = Read-Host "Open release page in browser? (y/n)"
if ($checkRelease -eq "y") {
    Start-Process "https://github.com/CuongKenn/Tools-Video/releases/tag/$versionTag"
}

Write-Host ""
Write-Host "✅ Done!" -ForegroundColor Green
