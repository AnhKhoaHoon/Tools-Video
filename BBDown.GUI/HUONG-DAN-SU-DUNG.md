# 🎬 Video Studio Pro - Hướng dẫn sử dụng

## 📋 Giới thiệu

Video Studio Pro là công cụ all-in-one để:
- 📥 **Tải video** từ YouTube, TikTok, Bilibili, Facebook, Instagram...
- ✂️ **Chỉnh sửa video** - cắt, ghép, thêm text, watermark, hiệu ứng
- 🎬 **Auto Review** - tự động tạo video review phim với AI
- 🤖 **AI Tools** - Text-to-Speech, Speech-to-Text, Scene Detection

---

## 🚀 Cài đặt

### Yêu cầu hệ thống:
- Windows 10/11 (64-bit)
- .NET 9.0 Runtime
- Python 3.10+ (cho các tính năng AI)

### Bước 1: Cài đặt .NET Runtime
```powershell
winget install Microsoft.DotNet.DesktopRuntime.9
```

### Bước 2: Cài đặt Python (cho AI features)
```powershell
winget install Python.Python.3.12
```

### Bước 3: Cài đặt AI Dependencies
Chạy file `install-ai-tools.bat` hoặc:
```powershell
pip install edge-tts openai-whisper opencv-python scenedetect[opencv] moviepy numpy
```

---

## 📥 Tab 1: Tải Video

### Các platform hỗ trợ:
| Platform | URL ví dụ |
|----------|-----------|
| YouTube | youtube.com/watch?v=xxx, youtu.be/xxx |
| TikTok | tiktok.com/@user/video/xxx |
| Bilibili | bilibili.com/video/BVxxx |
| Facebook | facebook.com/watch?v=xxx |
| Instagram | instagram.com/p/xxx |
| Twitter/X | twitter.com/user/status/xxx |

### Cách sử dụng:
1. Dán URL vào ô input (hoặc click nút 📋)
2. Chọn chất lượng (Best, 1080p, 720p, 480p, Audio only)
3. Chọn thư mục lưu
4. Click **"⬇️ TẢI NGAY"** hoặc **"📦 Thêm vào Queue"**

### Tải hàng loạt (Batch):
1. Mở phần **"📦 Tải hàng loạt"**
2. Nhập nhiều URL (mỗi URL một dòng)
3. Click **"📦 Thêm vào Queue"**

---

## ✂️ Tab 2: Chỉnh sửa Video

### Các công cụ có sẵn:

#### Chỉnh sửa cơ bản:
- **✂️ Cắt video** - Cắt đoạn từ thời gian A đến B
- **🔗 Ghép video** - Nối nhiều video thành một
- **⏩ Thay đổi tốc độ** - Tăng/giảm tốc độ (0.5x - 4x)
- **📐 Resize** - Thay đổi kích thước video

#### Text & Overlay:
- **📝 Thêm text** - Thêm chữ lên video
- **🏷️ Thêm watermark** - Thêm logo/watermark
- **💬 Burn phụ đề** - Đưa phụ đề vào video

#### Audio:
- **🎵 Thêm nhạc nền** - Mix nhạc nền với video
- **🔊 Trích xuất audio** - Xuất file MP3 từ video
- **🎙️ Thay voice** - Thay thế audio bằng voice mới

#### Hiệu ứng:
- B/W (Đen trắng)
- Sepia
- Vintage
- Dramatic
- Warm / Cool

#### Export Presets:
- YouTube 1080p / 4K
- TikTok (9:16)
- Instagram (1:1)
- Facebook
- Preview nhanh

---

## 🎬 Tab 3: Auto Review

Tự động tạo video review phim từ source video:

### Quy trình:
```
Video nguồn
    ↓
1. Phân tích video (Tìm highlight)
    ↓
2. Cắt ghép các cảnh hay
    ↓
3. Nhận dạng giọng nói (Whisper)
    ↓
4. Tạo voice review (Edge TTS) [optional]
    ↓
5. Thêm phụ đề tự động
    ↓
6. Xuất video final
```

### Cài đặt:
- **Số highlight tối đa**: 5/10/15/20 cảnh
- **Độ dài mỗi cảnh**: 3-15s / 5-30s / 10-60s
- **Tạo Voice Review**: Bật/tắt
- **Giọng đọc**: VN, EN, CN, JP, KR
- **Tự động tạo phụ đề**: Bật/tắt
- **Thêm Watermark**: Chọn file logo

---

## 🤖 Tab 4: AI Tools

### 1. Text-to-Speech (TTS)
Tạo giọng đọc từ văn bản.

**Giọng hỗ trợ:**
- 🇻🇳 Tiếng Việt: Hoài My (Nữ), Nam Minh (Nam)
- 🇺🇸 English: Jenny, Guy
- 🇨🇳 中文: Xiaoxiao, Yunxi
- 🇯🇵 日本語: Nanami, Keita
- 🇰🇷 한국어: SunHi, InJoon

**Cách dùng:**
1. Nhập văn bản
2. Chọn giọng đọc
3. Click **"🔊 TẠO VOICE"**
4. Chọn nơi lưu file MP3

### 2. Speech-to-Text (STT)
Nhận dạng giọng nói, tạo phụ đề.

**Model Whisper:**
| Model | Tốc độ | Chính xác |
|-------|--------|-----------|
| tiny | ⚡⚡⚡⚡⚡ | ⭐⭐ |
| base | ⚡⚡⚡⚡ | ⭐⭐⭐ |
| small | ⚡⚡⚡ | ⭐⭐⭐⭐ |
| medium | ⚡⚡ | ⭐⭐⭐⭐⭐ |
| large | ⚡ | ⭐⭐⭐⭐⭐ |

**Cách dùng:**
1. Chọn file audio/video
2. Chọn model
3. Tick "Xuất file .SRT" nếu cần
4. Click **"📝 NHẬN DẠNG"**

### 3. Scene Detection
Phát hiện các cảnh và highlight trong video.

**Cách dùng:**
1. Chọn file video
2. Click **"🔍 Phát hiện cảnh"** hoặc **"⭐ Tìm highlight"**
3. Xem danh sách cảnh/highlight
4. Click **"✂️ Cắt tất cả highlight"** để xuất riêng từng đoạn

---

## ⚙️ Cấu hình nâng cao

### Thư mục mặc định:
```
Videos/VideoStudioPro/
├── downloads/      # Video đã tải
├── exports/        # Video đã export
├── temp/           # File tạm
└── tools/          # yt-dlp, ffmpeg...
```

### Cài đặt AI dependencies thủ công:
```bash
# Text-to-Speech
pip install edge-tts

# Speech-to-Text  
pip install openai-whisper

# Video Processing
pip install opencv-python moviepy

# Scene Detection
pip install scenedetect[opencv]
```

---

## 🐛 Troubleshooting

### Lỗi "yt-dlp not found":
- Chờ app tự tải yt-dlp lần đầu
- Hoặc tải thủ công: https://github.com/yt-dlp/yt-dlp/releases

### Lỗi "ffmpeg not found":
- Đảm bảo thư mục `ffmpeg/` có file ffmpeg.exe
- Tải từ: https://ffmpeg.org/download.html

### Lỗi AI không hoạt động:
```bash
# Kiểm tra Python
python --version

# Cài lại dependencies
pip install --upgrade edge-tts openai-whisper opencv-python
```

### Lỗi "Could not find CUDA":
- Whisper có thể chạy trên CPU (chậm hơn)
- Hoặc cài CUDA toolkit cho GPU acceleration

---

## 📞 Hỗ trợ

- GitHub Issues: [Link to repo]
- Email: support@videostudiopro.vn
- Discord: [Link to server]

---

**Video Studio Pro v2.0.0**  
© 2024 Video Studio Pro Team
