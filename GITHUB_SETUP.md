# ⚙️ GitHub Configuration - Setup Guide

## 🎯 Cấu hình cần thiết

### 1. GitHub Actions Permissions (BẮT BUỘC) ⭐

Đây là bước **QUAN TRỌNG NHẤT** để workflows có thể tạo releases.

#### Cách cấu hình:

1. Vào repository: https://github.com/CuongKenn/Tools-Video
2. Click **Settings** (tab bên phải)
3. Trong menu bên trái, click **Actions** → **General**
4. Scroll xuống phần **"Workflow permissions"**
5. Chọn: ✅ **"Read and write permissions"**
6. Chọn: ✅ **"Allow GitHub Actions to create and approve pull requests"**
7. Click **Save**

**Screenshot hướng dẫn:**
```
Settings → Actions → General
    ↓
Workflow permissions
    ⚪ Read repository contents and packages permissions
    ⦿ Read and write permissions  ← Chọn cái này
    
    ☑ Allow GitHub Actions to create and approve pull requests
    
    [Save] ← Click Save
```

### 2. Verify Workflows Are Enabled

1. Vào **Settings** → **Actions** → **General**
2. Phần **"Actions permissions"**:
   - Chọn: ✅ **"Allow all actions and reusable workflows"**
   - Hoặc: **"Allow [owner] actions and reusable workflows"**
3. Click **Save**

### 3. Check Branch Protection (Optional nhưng khuyến nghị)

Nếu muốn bảo vệ branch master:

1. Vào **Settings** → **Branches**
2. Click **Add rule** hoặc edit rule có sẵn
3. Branch name pattern: `master`
4. Cấu hình (tùy chọn):
   - ☑ Require pull request reviews before merging
   - ☑ Require status checks to pass before merging
   - ☐ **KHÔNG** check "Include administrators" (để bạn vẫn push được trực tiếp)

## 🔐 Secrets (Không bắt buộc với private repo)

Với **private repository**, GitHub tự động cung cấp `GITHUB_TOKEN` nên **KHÔNG CẦN** thêm secrets.

Nếu muốn dùng custom token:

1. Tạo Personal Access Token:
   - Vào: https://github.com/settings/tokens
   - Click **Generate new token (classic)**
   - Scopes: ✅ `repo` (full control)
   - Generate và copy token

2. Add vào repository:
   - Vào **Settings** → **Secrets and variables** → **Actions**
   - Click **New repository secret**
   - Name: `GH_TOKEN`
   - Value: paste token
   - Click **Add secret**

3. Update workflow (nếu dùng custom token):
   ```yaml
   env:
     GITHUB_TOKEN: ${{ secrets.GH_TOKEN }}  # Thay vì secrets.GITHUB_TOKEN
   ```

## ✅ Kiểm tra cấu hình

### Test 1: Check Permissions

```powershell
# Push một tag test
git tag -a v0.0.1-test -m "Test release"
git push origin v0.0.1-test
```

Vào https://github.com/CuongKenn/Tools-Video/actions để xem workflow có chạy không.

### Test 2: Check Release Creation

Sau khi workflow chạy xong, check:
- https://github.com/CuongKenn/Tools-Video/releases

Nếu có release mới → ✅ Success!

### Test 3: Delete Test Tag

```powershell
# Xóa tag test
git tag -d v0.0.1-test
git push origin :refs/tags/v0.0.1-test

# Xóa release test trên GitHub (manual)
```

## 🔍 Troubleshooting

### ❌ Error: "Resource not accessible by integration"

**Nguyên nhân**: Workflow không có quyền write

**Fix**: 
1. Vào Settings → Actions → General
2. Chọn "Read and write permissions"
3. Save và re-run workflow

### ❌ Error: "refusing to allow a GitHub App to create or update workflow"

**Nguyên nhân**: GitHub App restrictions

**Fix**:
1. Settings → Actions → General
2. Actions permissions → "Allow all actions"
3. Save

### ❌ Workflow không chạy khi push tag

**Kiểm tra**:
1. File workflow có đúng path: `.github/workflows/release.yml`?
2. Workflow có được commit và push?
3. Tag format đúng: `v1.0.0` (có 'v' prefix)?

**Fix**:
```powershell
# Verify workflow exists
ls .github/workflows/

# Push workflow nếu chưa
git add .github/workflows/
git commit -m "Add release workflow"
git push
```

### ❌ Release created nhưng không có assets

**Nguyên nhân**: Build failed hoặc file không tìm thấy

**Fix**:
1. Check logs tại Actions tab
2. Verify file paths trong workflow
3. Test build locally:
   ```powershell
   dotnet publish KennDev.GUI/KennDev.GUI.csproj `
     --configuration Release `
     --runtime win-x64 `
     --self-contained true
   ```

## 📋 Checklist

Copy checklist này để đảm bảo đã setup đúng:

- [ ] ✅ Actions permissions: "Read and write permissions"
- [ ] ✅ Allow Actions to create PRs: enabled
- [ ] ✅ Actions permissions: "Allow all actions"
- [ ] ✅ Workflows committed và pushed
- [ ] ✅ Test với tag: `v0.0.1-test`
- [ ] ✅ Workflow chạy thành công
- [ ] ✅ Release được tạo với assets
- [ ] ✅ Xóa test tag/release

## 🎯 Ready to Release!

Sau khi hoàn thành checklist:

```powershell
# Release thật
.\release.ps1 -Type patch
```

Hoặc thủ công:

```powershell
# Bump version trong csproj thành 1.0.2
git add KennDev.GUI/KennDev.GUI.csproj
git commit -m "chore: bump version to 1.0.2"
git push

# Create tag
git tag -a v1.0.2 -m "Release v1.0.2"
git push origin v1.0.2
```

## 📞 Cần hỗ trợ?

Nếu gặp vấn đề:

1. **Check workflow logs**: 
   - https://github.com/CuongKenn/Tools-Video/actions
   - Click vào workflow run → Click job → Xem log chi tiết

2. **Common issues**: Xem phần Troubleshooting ở trên

3. **Create issue**: 
   - https://github.com/CuongKenn/Tools-Video/issues/new
   - Attach workflow logs

## 🔗 Quick Links

- **Repository Settings**: https://github.com/CuongKenn/Tools-Video/settings
- **Actions Settings**: https://github.com/CuongKenn/Tools-Video/settings/actions
- **Actions Tab**: https://github.com/CuongKenn/Tools-Video/actions
- **Releases**: https://github.com/CuongKenn/Tools-Video/releases
- **Create Token**: https://github.com/settings/tokens

---

**Status**: Ready to configure ✨

Follow các bước trên để setup GitHub repository cho CI/CD!
