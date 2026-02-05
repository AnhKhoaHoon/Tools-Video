# 🚀 CI/CD Auto Release Guide

## Tổng quan

Hệ thống CI/CD tự động đã được cấu hình để:
- ✅ Auto build khi push tag
- ✅ Auto generate changelog từ commits
- ✅ Auto create GitHub Release với artifacts
- ✅ Tự động tạo 2 versions: Self-contained và Framework-dependent
- ✅ Auto bump version với workflow hoặc script

## 📋 Workflows

### 1. Auto Release (release.yml)
**Trigger**: Khi push tag (vd: `v1.0.2`)

**Chức năng**:
- Build ứng dụng (self-contained và framework-dependent)
- Tự động tạo appsettings.json với GitHub token
- Generate changelog từ git commits
- Tạo release với artifacts
- Upload 2 file zip

### 2. Create Release (create-release.yml)
**Trigger**: Manual (từ GitHub Actions UI)

**Chức năng**:
- Tự động bump version (patch/minor/major)
- Update version trong csproj
- Commit và push
- Tạo tag và trigger auto release

### 3. CI Build (ci.yml)
**Trigger**: Push vào main/develop branches

**Chức năng**:
- Build và test
- Upload artifacts (7 days retention)

## 🎯 Cách sử dụng

### Cách 1: Sử dụng Script Local (Khuyến nghị) ⭐

```powershell
# Patch release (1.0.0 -> 1.0.1)
.\release.ps1 -Type patch

# Minor release (1.0.0 -> 1.1.0)
.\release.ps1 -Type minor

# Major release (1.0.0 -> 2.0.0)
.\release.ps1 -Type major

# Pre-release (beta)
.\release.ps1 -Type patch -PreRelease

# Skip tests
.\release.ps1 -Type patch -SkipTests
```

Script sẽ:
1. ✅ Đọc version hiện tại
2. ✅ Tính version mới
3. ✅ Confirm với bạn
4. ✅ Run tests (nếu có)
5. ✅ Update csproj
6. ✅ Commit và push
7. ✅ Tạo tag và push
8. ✅ Trigger GitHub Actions

### Cách 2: Sử dụng GitHub Actions UI

1. Vào: https://github.com/CuongKenn/Tools-Video/actions
2. Click workflow "Create Release"
3. Click "Run workflow"
4. Chọn:
   - Branch: `master`
   - Version type: `patch`/`minor`/`major`
   - Pre-release: Yes/No
5. Click "Run workflow"

### Cách 3: Thủ công (Manual)

```powershell
# 1. Update version trong KennDev.GUI.csproj
# 2. Commit
git add .
git commit -m "chore: bump version to 1.0.2"
git push

# 3. Tạo tag
git tag -a v1.0.2 -m "Release v1.0.2"
git push origin v1.0.2

# 4. GitHub Actions sẽ tự động build và release
```

## 📝 Commit Convention (cho changelog tốt hơn)

Sử dụng conventional commits để changelog được generate đúng category:

```bash
# Features
git commit -m "feat: add video download from TikTok"
git commit -m "feature: implement AI video editor"

# Bug Fixes
git commit -m "fix: resolve download timeout issue"
git commit -m "bug: fix memory leak in video player"

# Improvements
git commit -m "improve: optimize video encoding speed"
git commit -m "refactor: clean up video service code"
git commit -m "perf: improve loading time"

# Others
git commit -m "docs: update README"
git commit -m "chore: bump version to 1.0.2"
```

## 🔧 Cấu hình

### GitHub Secrets (không cần thiết với repo private)

Workflow sử dụng `${{ secrets.GITHUB_TOKEN }}` - được tự động cung cấp bởi GitHub.

Nếu cần custom token:
1. Tạo Personal Access Token
2. Vào: Settings → Secrets → Actions
3. Thêm secret: `GH_TOKEN`
4. Update workflow: `${{ secrets.GH_TOKEN }}`

### Permissions

Repo settings → Actions → General → Workflow permissions:
- ✅ Read and write permissions
- ✅ Allow GitHub Actions to create pull requests

## 📦 Outputs

Mỗi release tạo ra 1 file:

### Self-Contained (All-in-One)
- **File**: `KennDev-VideoTools-v{version}-win-x64.zip`
- **Size**: ~150-200 MB
- **Advantages**: 
  - ✅ Không cần cài .NET Runtime
  - ✅ Single EXE file
  - ✅ Standalone, portable
  - ✅ Chạy được ngay - không cần setup gì thêm
- **Install**:
  1. Tải file zip
  2. Giải nén
  3. Chạy `KennDev.VideoTools.exe`

## 📊 Release Notes Format

Auto-generated changelog includes:

```markdown
# 🎉 KennDev Video Tools v1.0.2

## 🚀 What's New

### ✨ Features
- feat: add TikTok download (abc123)
- feature: implement AI editor (def456)

### 🐛 Bug Fixes
- fix: resolve timeout issue (ghi789)

### 🔧 Improvements
- improve: optimize encoding (jkl012)

### 📝 Other Changes
- docs: update README (mno345)

---

## 📦 Download & Installation
[Instructions...]

## ⚙️ System Requirements
[Requirements...]

## 🎬 Features
[Feature list...]
```

## 🎯 Best Practices

### 1. Version Management
- **Patch** (1.0.0 → 1.0.1): Bug fixes, small improvements
- **Minor** (1.0.0 → 1.1.0): New features, backwards compatible
- **Major** (1.0.0 → 2.0.0): Breaking changes

### 2. Testing
- Always test before release
- Script runs tests automatically (use `-SkipTests` to skip)

### 3. Commit Messages
- Use conventional commits
- Clear and descriptive
- Reference issues: `fix: resolve #123`

### 4. Pre-releases
- Use for beta versions
- Test with users before stable release
- Tag format: `v1.0.0-beta`, `v1.0.0-alpha`, `v1.0.0-rc1`

## 🐛 Troubleshooting

### Release workflow không chạy?

**Kiểm tra:**
1. Tag format đúng chưa? (`v1.0.0`)
2. Workflow permissions đã enable?
3. Check Actions tab để xem logs

**Fix:**
```powershell
# Delete tag và push lại
git tag -d v1.0.2
git push origin :refs/tags/v1.0.2

# Recreate and push
git tag -a v1.0.2 -m "Release v1.0.2"
git push origin v1.0.2
```

### Build failed?

**Kiểm tra:**
1. Code build được locally?
2. Dependencies đã restore?
3. Check workflow logs trên GitHub

**Fix:**
```powershell
# Test local
dotnet clean
dotnet restore
dotnet build --configuration Release
```

### Changelog empty?

**Nguyên nhân**: Không có commits từ tag trước

**Fix**: Viết release notes thủ công hoặc đảm bảo có commits

## 📝 Quick Reference

| Command | Action |
|---------|--------|
| `.\release.ps1` | Patch release (1.0.0 → 1.0.1) |
| `.\release.ps1 -Type minor` | Minor release (1.0.0 → 1.1.0) |
| `.\release.ps1 -Type major` | Major release (1.0.0 → 2.0.0) |
| `.\release.ps1 -PreRelease` | Beta release (1.0.0 → 1.0.1-beta) |
| `git tag -a v1.0.2 -m "msg"` | Manual tag |
| `git push origin v1.0.2` | Trigger release |

## 🔗 Links

- **Actions**: https://github.com/CuongKenn/Tools-Video/actions
- **Releases**: https://github.com/CuongKenn/Tools-Video/releases
- **Issues**: https://github.com/CuongKenn/Tools-Video/issues

## 🎓 Examples

### Example 1: Patch Release (Bug Fix)

```powershell
# Fix bug
git add .
git commit -m "fix: resolve video encoding crash"
git push

# Release
.\release.ps1 -Type patch
# This creates v1.0.1
```

### Example 2: Minor Release (New Feature)

```powershell
# Add feature
git add .
git commit -m "feat: add Instagram download support"
git push

# Release
.\release.ps1 -Type minor
# This creates v1.1.0
```

### Example 3: Major Release (Breaking Change)

```powershell
# Major changes
git add .
git commit -m "feat!: redesign entire UI"
git push

# Release
.\release.ps1 -Type major
# This creates v2.0.0
```

---

**Happy Releasing! 🚀**
