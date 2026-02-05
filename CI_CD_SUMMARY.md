# 📦 CI/CD Auto Release - Summary

## ✅ Đã triển khai thành công

### 🎯 Features

1. **Auto Build & Release**
   - ✅ Build tự động khi push tag
   - ✅ Tạo bản self-contained (không cần .NET Runtime)
   - ✅ Auto generate changelog từ git commits
   - ✅ Tự động tạo GitHub Release với artifacts

2. **Version Management**
   - ✅ Auto bump version (patch/minor/major)
   - ✅ Update version trong csproj
   - ✅ Commit và push tự động

3. **Configuration**
   - ✅ Tự động tạo appsettings.json trong build
   - ✅ Hỗ trợ private repository
   - ✅ GitHub token integration

### 📁 Files đã tạo

#### Workflows (.github/workflows/)
- ✅ `release.yml` - Auto build & release khi push tag
- ✅ `create-release.yml` - Manual workflow để bump version
- ✅ `ci.yml` - CI build cho branches (đã có)

#### Scripts
- ✅ `release.ps1` - Script local để release nhanh

#### Documentation
- ✅ `CI_CD_GUIDE.md` - Hướng dẫn chi tiết CI/CD
- ✅ `QUICK_RELEASE.md` - Quick reference
- ✅ `AUTO_UPDATE_GUIDE.md` - Auto-update feature guide
- ✅ `QUICK_START_PRIVATE_REPO.md` - Private repo setup

#### Code
- ✅ `UpdateService.cs` - Service kiểm tra và download updates
- ✅ `AppConfigService.cs` - Service quản lý cấu hình
- ✅ `UpdateWindow.xaml/cs` - UI cho update dialog
- ✅ `appsettings.json` - Config file với GitHub token

## 🚀 Cách sử dụng

### Option 1: Script Local (Khuyến nghị) ⭐

```powershell
# Patch release (bug fixes)
.\release.ps1 -Type patch

# Minor release (new features)
.\release.ps1 -Type minor

# Major release (breaking changes)
.\release.ps1 -Type major
```

### Option 2: GitHub Actions UI

1. Vào: https://github.com/CuongKenn/Tools-Video/actions
2. Click "Create Release" workflow
3. Run workflow với parameters

### Option 3: Manual

```powershell
# Update version, commit, tag, push
git tag -a v1.0.2 -m "Release v1.0.2"
git push origin v1.0.2
```

## 📊 Workflow

```
Developer
    ↓
Run release.ps1 (local)
    ↓
Auto bump version
    ↓
Commit & push
    ↓
Create & push tag
    ↓
GitHub Actions triggered
    ↓
┌─────────────────────────────┐
│ Build Self-Contained        │
│ Build Framework-Dependent   │
│ Generate Changelog          │
│ Create Release              │
│ Upload Artifacts            │
└─────────────────────────────┘
    ↓
Release published!
    ↓
Users auto-update
```

## 🎁 Release Outputs

Mỗi release tạo ra:

**Self-Contained** (~150-200 MB)
- ✅ Không cần .NET Runtime
- ✅ Single file executable
- ✅ Portable - chạy ngay
- ✅ Auto-update capability
- ✅ Full features
- ✅ Optimized for Windows x64

## 📝 Changelog Format

Auto-generated từ commit messages:

```markdown
## ✨ Features
- feat: add TikTok download
- feature: implement AI editor

## 🐛 Bug Fixes
- fix: resolve timeout issue
- bug: fix memory leak

## 🔧 Improvements
- improve: optimize encoding
- refactor: clean code
```

## 🔧 Configuration

### GitHub Permissions

Repository Settings → Actions → General:
- ✅ Read and write permissions
- ✅ Allow GitHub Actions to create PRs

### Secrets (Optional)

Không cần cho repo private. Workflow dùng `${{ secrets.GITHUB_TOKEN }}` auto.

### Private Repo Users

Users cần tạo `appsettings.json`:

```json
{
  "GitHub": {
    "Token": "ghp_xxxx",
    "Owner": "CuongKenn",
    "RepoName": "Tools-Video"
  }
}
```

## 🎯 Best Practices

1. **Commit Messages**: Dùng conventional commits
   ```
   feat: new feature
   fix: bug fix
   improve: improvement
   ```

2. **Testing**: Test trước khi release
   ```powershell
   dotnet test --configuration Release
   ```

3. **Versioning**: Follow Semantic Versioning
   - Patch: Bug fixes (1.0.0 → 1.0.1)
   - Minor: New features (1.0.0 → 1.1.0)
   - Major: Breaking changes (1.0.0 → 2.0.0)

4. **Pre-releases**: Use for beta testing
   ```powershell
   .\release.ps1 -Type patch -PreRelease
   ```

## 🐛 Troubleshooting

### Release workflow không chạy?

**Check:**
- Tag format: `v1.0.0` (có 'v' prefix)
- Workflow permissions enabled
- View logs tại Actions tab

**Fix:**
```powershell
git tag -d v1.0.2
git push origin :refs/tags/v1.0.2
git tag -a v1.0.2 -m "Release v1.0.2"
git push origin v1.0.2
```

### Build failed?

```powershell
dotnet clean
dotnet restore
dotnet build --configuration Release
```

### Changelog trống?

- Cần có commits từ tag trước
- Hoặc viết release notes thủ công

## 📚 Documentation

| File | Description |
|------|-------------|
| [CI_CD_GUIDE.md](CI_CD_GUIDE.md) | Complete CI/CD documentation |
| [QUICK_RELEASE.md](QUICK_RELEASE.md) | Quick reference guide |
| [AUTO_UPDATE_GUIDE.md](AUTO_UPDATE_GUIDE.md) | Auto-update implementation |
| [QUICK_START_PRIVATE_REPO.md](QUICK_START_PRIVATE_REPO.md) | Private repo setup |

## 🔗 Links

- **Repository**: https://github.com/CuongKenn/Tools-Video
- **Actions**: https://github.com/CuongKenn/Tools-Video/actions
- **Releases**: https://github.com/CuongKenn/Tools-Video/releases
- **Issues**: https://github.com/CuongKenn/Tools-Video/issues

## ✨ What's Next?

Để test system:

```powershell
# 1. Run release script
.\release.ps1 -Type patch

# 2. Check Actions tab
# https://github.com/CuongKenn/Tools-Video/actions

# 3. Wait for build to complete

# 4. Check release
# https://github.com/CuongKenn/Tools-Video/releases

# 5. Download and test
```

---

**Status**: ✅ **READY TO USE**

System đã sẵn sàng! Chỉ cần chạy `.\release.ps1` để bắt đầu release tự động.

---

**Last Updated**: 2026-02-05  
**Version**: 1.0.1  
**Maintainer**: CuongKenn
