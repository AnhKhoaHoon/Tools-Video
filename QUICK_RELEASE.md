# 🎯 Quick Reference - Auto Release System

## Cách release nhanh nhất:

```powershell
.\release.ps1 -Type patch
```

That's it! Script sẽ:
1. ✅ Bump version
2. ✅ Update csproj
3. ✅ Commit & Push
4. ✅ Create tag
5. ✅ Trigger CI/CD
6. ✅ Auto build & release

## Release Types:

| Command | From | To | Use When |
|---------|------|-----|----------|
| `.\release.ps1 -Type patch` | 1.0.0 | 1.0.1 | Bug fixes |
| `.\release.ps1 -Type minor` | 1.0.0 | 1.1.0 | New features |
| `.\release.ps1 -Type major` | 1.0.0 | 2.0.0 | Breaking changes |
| `.\release.ps1 -Type patch -PreRelease` | 1.0.0 | 1.0.1-beta | Beta version |

## Commit Messages (for better changelog):

```bash
feat: add new feature
fix: resolve bug
improve: optimize performance
docs: update documentation
```

## What happens automatically:

1. **Local Script** (release.ps1):
   - Bump version in csproj
   - Commit changes
   - Create and push git tag

2. **GitHub Actions** (auto triggered):
   - Checkout code
   - Configure appsettings.json
   - Build self-contained version
   - Generate changelog from git commits
   - Create release with artifacts
   - Upload zip file

## Files created in release:

- `KennDev-VideoTools-vX.X.X-win-x64.zip` (~150-200 MB)
  - ✅ No .NET Runtime needed
  - ✅ Single file executable
  - ✅ Portable - works out of the box

## Check progress:

- **Actions**: https://github.com/CuongKenn/Tools-Video/actions
- **Releases**: https://github.com/CuongKenn/Tools-Video/releases

## Troubleshooting:

### Workflow không chạy?
```powershell
# Delete and recreate tag
git tag -d v1.0.2
git push origin :refs/tags/v1.0.2
git tag -a v1.0.2 -m "Release v1.0.2"
git push origin v1.0.2
```

### Build failed locally?
```powershell
dotnet clean
dotnet restore
dotnet build --configuration Release
```

## Full Docs:

- 📖 [Complete CI/CD Guide](CI_CD_GUIDE.md)
- 🔐 [Private Repo Setup](QUICK_START_PRIVATE_REPO.md)
- 🔄 [Auto Update Guide](AUTO_UPDATE_GUIDE.md)

---

**TL;DR**: Run `.\release.ps1` → Everything else is automatic! 🚀
