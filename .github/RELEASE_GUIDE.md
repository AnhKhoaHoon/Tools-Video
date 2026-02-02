# Hướng dẫn tạo Release tự động

## 📦 Cách tạo release mới

### 1. Cập nhật version trong project
Sửa version trong file `KennDev.GUI/KennDev.GUI.csproj`:
```xml
<Version>1.0.0</Version>
```

### 2. Commit và push changes
```bash
git add .
git commit -m "chore: Bump version to 1.0.0"
git push
```

### 3. Tạo và push tag
```bash
# Tạo tag với version mới
git tag -a v1.0.0 -m "Release version 1.0.0"

# Push tag lên GitHub
git push origin v1.0.0
```

### 4. Workflow tự động chạy
GitHub Actions sẽ tự động:
- ✅ Build project
- ✅ Tạo file EXE độc lập (self-contained)
- ✅ Đóng gói thành ZIP
- ✅ Tạo GitHub Release
- ✅ Upload file ZIP vào release
- ✅ (Tuỳ chọn) Build MSI installer

## 📥 Kết quả

Sau khi workflow chạy xong (khoảng 5-10 phút), bạn sẽ có:
- **Release page** trên GitHub với:
  - File `KennDev-VideoTools-{version}-win-x64.zip`
  - File `KennDev-VideoTools-{version}-Setup.msi` (nếu bật workflow MSI)
  - Release notes tự động

## 🔧 Workflows có sẵn

### 1. `.github/workflows/release.yml`
- Build và tạo file EXE
- Đóng gói thành ZIP
- Tự động release

### 2. `.github/workflows/build-msi.yml`
- Build MSI installer (cần cấu hình thêm)
- Upload vào release

## ⚙️ Cấu hình nâng cao

### Thêm icon cho MSI
1. Tạo file `.ico`
2. Thêm vào project
3. Cập nhật trong `build-msi.yml`

### Thay đổi release notes
Sửa phần `Get Release Notes` trong `release.yml`

### Build cho nhiều platform
Thêm matrix build trong workflow:
```yaml
strategy:
  matrix:
    runtime: [win-x64, win-arm64]
```

## 🐛 Troubleshooting

### Lỗi: "Resource not accessible by integration"
- Vào Settings → Actions → General
- Enable "Read and write permissions" cho GITHUB_TOKEN

### MSI không build được
- Cần cài WiX Toolset v4
- Hoặc disable workflow `build-msi.yml` nếu không cần

### File quá lớn
- Giảm kích thước bằng cách trim dependencies:
  ```xml
  <PublishTrimmed>true</PublishTrimmed>
  <TrimMode>link</TrimMode>
  ```

## 📝 Notes

- Tag phải bắt đầu bằng `v` (vd: `v1.0.0`)
- Mỗi tag chỉ nên tạo 1 lần
- Để xoá tag: `git tag -d v1.0.0` (local) và `git push --delete origin v1.0.0` (remote)
