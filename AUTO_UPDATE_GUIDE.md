# Auto Update Feature - Hướng dẫn sử dụng

## Tổng quan

Chức năng auto-update đã được triển khai sử dụng GitHub Releases. App sẽ tự động kiểm tra phiên bản mới khi khởi động và thông báo cho người dùng.

**✅ Hỗ trợ cả Public và Private Repository**

## Cấu hình cho Private Repository

### Bước 1: Tạo GitHub Personal Access Token

1. Truy cập: https://github.com/settings/tokens
2. Click "Generate new token" → "Generate new token (classic)"
3. Đặt tên token: `KennDev-AutoUpdate`
4. Chọn quyền:
   - ✅ `repo` (Full control of private repositories)
   - Hoặc chỉ `repo:read` nếu chỉ cần đọc
5. Click "Generate token"
6. **Copy token ngay** (chỉ hiển thị 1 lần!)

### Bước 2: Cấu hình appsettings.json

Mở file [appsettings.json](KennDev.GUI/appsettings.json) và điền token:

```json
{
  "GitHub": {
    "Token": "ghp_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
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

**⚠️ BẢO MẬT:**
- Không commit token lên GitHub!
- Thêm `appsettings.json` vào `.gitignore` nếu chứa token
- Hoặc tạo file `appsettings.Development.json` riêng (được ignore mặc định)

### Bước 3: Bảo vệ token

Tạo file `.gitignore` (nếu chưa có) và thêm:

```gitignore
# Protect sensitive config
appsettings.json
appsettings.*.json
!appsettings.Example.json
```

Tạo file mẫu `appsettings.Example.json`:
```json
{
  "GitHub": {
    "Token": "YOUR_GITHUB_TOKEN_HERE",
    "Owner": "YourUsername",
    "RepoName": "YourRepo"
  }
}
```

## Cấu trúc

### 1. UpdateService.cs
Service chính xử lý:
- ✅ Kiểm tra version mới từ GitHub API
- ✅ So sánh với version hiện tại
- ✅ Download file update (.exe hoặc .zip)
- ✅ Cài đặt update và restart app

### 2. UpdateWindow.xaml/cs
UI hiển thị thông tin update:
- Phiên bản hiện tại vs phiên bản mới
- Ghi chú phát hành (Release Notes)
- Progress bar khi download
- Nút "Cập nhật ngay" và "Bỏ qua"

### 3. UpdateWindow.xaml/cs
UI hiển thị thông tin update:
- Phiên bản hiện tại vs phiên bản mới
- Ghi chú phát hành (Release Notes)
- Progress bar khi download
- Nút "Cập nhật ngay" và "Bỏ qua"
 (Private Repo)
### 4. AppConfigService.cs
Service quản lý cấu hình:
- Load settings từ appsettings.json
- GitHub token cho private repo
- Update preferences

### 5. App.xaml.cs
Tích hợp vào app startup:
- Check update sau vài giây khi app khởi động
- Không blocking UI
- Không crash app nếu có lỗi

## Cách tạo Release trên GitHub

### Bước 1: Build ứng dụng
```powershell
cd "D:\Coding Space\Project\Tools-Video"
dotnet publish KennDev.GUI -c Release -r win-x64 --self-contained false -o ./publish
```

### Bước 2: Đóng gói (optional - nếu muốn dùng .zip)
```powershell
# Nén thành file zip
Compress-Archive -Path ./publish/* -DestinationPath ./KennDev.VideoTools-v1.0.1.zip
```

### Bước 3: Tạo Release trên GitHub

1. Vào repository: https://github.com/CuongKenn/Tools-Video
2. Click "Releases" → "Create a new release"
3. Điền thông tin:
   - **Tag version**: `v1.0.1` (phải bắt đầu bằng 'v')
   - **Release title**: `KennDev Video Tools v1.0.1`
   - **Description**: Ghi chú phát hành (markdown supported)
   
   Ví dụ:
   ```markdown
   ## ✨ Tính năng mới
   - ✅ Auto-update từ GitHub
   - ✅ Cải thiện performance
   
   ## 🐛 Bug Fixes
   - Fixed download issue
   - Fixed UI freeze
   
   ## 📝 Changes
   - Updated dependencies
   ```

4. Upload file:
   - Upload file `KennDev.VideoTools.exe` hoặc
   - Upload file `KennDev.VideoTools-v1.0.1.zip`

5. Click "Publish release"

**⚠️ Lưu ý với Private Repo:**
- Release vẫn là private, chỉ có người có quyền truy cập repo mới download được
- User cần có GitHub token hợp lệ trong appsettings.json
- Token cần quyền `repo` hoặc `repo:read`

## Cách hoạt động

1. **Khi app khởi động:**
   - Sau 3 giây, app gọi API: `https://api.github.com/repos/CuongKenn/Tools-Video/releases/latest`
   - Parse version từ `tag_name` (ví dụ: "v1.0.1" → Version(1, 0, 1))
   - So sánh với version hiện tại

2. **Nếu có update:**
   - Hiển thị UpdateWindow với thông tin
   - Người dùng click "Cập nhật ngay"
   - Download file từ GitHub Releases
   - Hiển thị progress bar

3. **Cài đặt:**
   - Nếu file .exe: Chạy trực tiếp và thoát app hiện tại
   - Nếu file .zip: Tạo batch script để:
     - Kill process hiện tại
     - Extract zip vào thư mục app
     - Restart app
     - Cleanup

## Cấu hình

Trong [UpdateService.cs](KennDev.GUI/Services/UpdateService.cs):

```csharp
private const string GITHUB_REPO_OWNER = "CuongKenn";
private const string GITHUB_REPO_NAME = "Tools-Video";
```

Đổi nếu bạn muốn dùng repo khác.

## Version Management

Version được định nghĩa trong [KennDev.GUI.csproj](KennDev.GUI/KennDev.GUI.csproj):

```xml
<Version>1.0.1</Version>
<AssemblyVersion>1.0.1.0</AssemblyVersion>
<FileVersion>1.0.1.0</FileVersion>
```

**Lưu ý:** 
- Tăng version mỗi khi release
- Version format: `Major.Minor.Patch[.Build]`
- Tag trên GitHub phải match: `vMajor.Minor.Patch`

## Testing

### Test local (không cần push lên GitHub):
```csharp
// Trong UpdateService.cs, thêm method test:
public async Task TestUpdateCheck()
{
    var updateInfo = await CheckForUpdatesAsync();
    if (updateInfo != null)
    {
        MessageBox.Show($"Found update: {updateInfo.LatestVersion}");
    }
}
```

### Test với GitHub Release:
1. Tạo release với version cao hơn (ví dụ: v1.0.2)
2. Chạy app với version thấp hơn (v1.0.1)
3. App sẽ tự động phát hiện update

## Troubleshooting

### App không check update?
- Kiểm tra internet connection
- Kiểm tra GitHub API không bị rate limit
- Check console output/debug log

### Download failed?
- Kiểm tra file có tồn tại trong Release Assets
- Kiểm tra quyền write vào `%TEMP%\KennDevUpdates`

### Update không install?
- Kiểm tra file extension (.exe hoặc .zip)
- Đảm bảo có quyền admin nếu cần
- Check antivirus không block

## Best Practices

1. **Semantic Versioning**: Follow [semver.org](https://semver.org/)
   - `1.0.0` → `1.0.1`: Patch (bug fixes)
   - `1.0.0` → `1.1.0`: Minor (new features)
   - `1.0.0` → `2.0.0`: Major (breaking changes)

2. **Release Notes**: Viết rõ ràng changelog

3. **Testing**: Test kỹ trước khi release

4. **Backup**: Backup version cũ trước khi release

5. **Gradual Rollout**: Có thể add logic để chỉ notify 50% users trước

## Advanced Features (Future)

- [ ] Delta updates (chỉ download phần thay đổi)
- [ ] Rollback nếu update fail
- [ ] Update channel (stable/beta/dev)
- [ ] Silent auto-update (không cần user confirm)
- [ ] Update scheduler (check định kỳ)

## Liên hệ

Nếu có vấn đề, tạo issue tại: https://github.com/CuongKenn/Tools-Video/issues
