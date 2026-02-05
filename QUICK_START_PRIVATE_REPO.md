# 🔐 Cấu hình Auto-Update cho Private Repository

## Quick Start (3 bước)

### 1️⃣ Tạo GitHub Token

Truy cập: https://github.com/settings/tokens/new

- **Note**: `KennDev-AutoUpdate`
- **Expiration**: No expiration (hoặc 1 year)
- **Scopes**: ✅ `repo` (Full control of private repositories)
- Click "Generate token" và **copy ngay!**

### 2️⃣ Cấu hình App

Mở file `KennDev.GUI/appsettings.json` và thay token:

```json
{
  "GitHub": {
    "Token": "ghp_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",  // ← Paste token vào đây
    "Owner": "CuongKenn",
    "RepoName": "Tools-Video"
  },
  "Update": {
    "CheckOnStartup": true,
    "DelaySeconds": 3,
    "AutoDownload": false
  }
}
```

### 3️⃣ Build và Test

```powershell
# Build
cd "D:\Coding Space\Project\Tools-Video"
dotnet build

# Run
dotnet run --project KennDev.GUI
```

## Tạo Release

```powershell
# Build release
dotnet publish KennDev.GUI -c Release -r win-x64 --self-contained false -o ./publish

# Upload lên GitHub:
# 1. Vào: https://github.com/CuongKenn/Tools-Video/releases/new
# 2. Tag: v1.0.2
# 3. Upload file .exe từ ./publish/
# 4. Publish release
```

## Kiểm tra

- App sẽ check update sau 3 giây khi khởi động
- Nếu có update mới, hiện dialog thông báo
- Click "Cập nhật ngay" để download và install

## Troubleshooting

**❌ Lỗi 401 Unauthorized**
- Check token có đúng không
- Token cần quyền `repo` 
- Token chưa expire

**❌ Lỗi 404 Not Found**
- Check Owner và RepoName trong config
- Đảm bảo đã tạo release trên GitHub

**❌ Không thấy dialog update**
- Check có release mới trên GitHub
- Version trong release phải cao hơn version hiện tại
- Check console log để debug

## Bảo mật

⚠️ **QUAN TRỌNG:**
- File `appsettings.json` đã được thêm vào `.gitignore`
- Không commit token lên GitHub!
- Nếu token bị lộ, xóa và tạo token mới ngay

## Xem thêm

Chi tiết đầy đủ: [AUTO_UPDATE_GUIDE.md](AUTO_UPDATE_GUIDE.md)
