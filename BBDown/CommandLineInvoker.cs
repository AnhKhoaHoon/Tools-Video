using System;
using System.CommandLine;
using System.CommandLine.Binding;
using System.CommandLine.Parsing;
using System.Threading.Tasks;

namespace BBDown;

internal static class CommandLineInvoker
{
    private static readonly Argument<string> Url = new("url", description: "Địa chỉ video hoặc av|bv|BV|ep|ss");
    private static readonly Option<bool> UseTvApi = new(["--use-tv-api", "-tv"], "Sử dụng chế độ phân tích TV");
    private static readonly Option<bool> UseAppApi = new(["--use-app-api", "-app"], "Sử dụng chế độ phân tích APP");
    private static readonly Option<bool> UseIntlApi = new(["--use-intl-api", "-intl"], "Sử dụng chế độ phân tích quốc tế (video Đông Nam Á)");
    private static readonly Option<bool> UseMP4box = new(["--use-mp4box"], "Sử dụng MP4Box để ghép file");
    private static readonly Option<string> EncodingPriority = new(["--encoding-priority", "-e"], "Ưu tiên mã hóa video và audio, phân cách bằng dấu phẩy. Ví dụ: \"hevc,av1,avc,flac,eac3,m4a\"");
    private static readonly Option<string> DfnPriority = new(["--dfn-priority", "-q"], "Ưu tiên chất lượng, phân cách bằng dấu phẩy. Ví dụ: \"8K Ultra HD, 1080P Cao, HDR, Dolby Vision\"");
    private static readonly Option<bool> OnlyShowInfo = new(["--only-show-info", "-info"], "Chỉ phân tích mà không tải xuống");
    private static readonly Option<bool> HideStreams = new(["--hide-streams", "-hs"], "Không hiển thị tất cả các luồng audio/video có sẵn");
    private static readonly Option<bool> Interactive = new(["--interactive", "-ia"], "Chọn chất lượng tương tác");
    private static readonly Option<bool> ShowAll = new(["--show-all"], "Hiển thị tất cả tiêu đề các phần");
    private static readonly Option<bool> UseAria2c = new(["--use-aria2c", "-aria2"], "Sử dụng aria2c để tải xuống (bạn cần chuẩn bị sẵn file thực thi)");
    private static readonly Option<string> Aria2cArgs = new(["--aria2c-args"], "Tham số bổ sung cho aria2c (mặc định bao gồm \"-x16 -s16 -j16 -k 5M\", lưu ý escape chuỗi khi sử dụng)");
    private static readonly Option<bool> MultiThread = new(["--multi-thread", "-mt"], "Sử dụng tải đa luồng (mặc định bật)");
    private static readonly Option<string> SelectPage = new(["--select-page", "-p"], "Chọn phần hoặc phạm vi phần: (-p 8 hoặc -p 1,2 hoặc -p 3-5 hoặc -p ALL hoặc -p LAST hoặc -p 3,5,LATEST)");
    private static readonly Option<bool> SimplyMux = new(["--simply-mux"], "Ghép đơn giản, không thêm mô tả, tác giả, v.v.");
    private static readonly Option<bool> AudioOnly = new(["--audio-only"], "Chỉ tải audio");
    private static readonly Option<bool> VideoOnly = new(["--video-only"], "Chỉ tải video");
    private static readonly Option<bool> DanmakuOnly = new(["--danmaku-only"], "Chỉ tải danmaku (bình luận trôi)");
    private static readonly Option<bool> CoverOnly = new(["--cover-only"], "Chỉ tải ảnh bìa");
    private static readonly Option<bool> SubOnly = new(["--sub-only"], "Chỉ tải phụ đề");
    private static readonly Option<bool> Debug = new(["--debug"], "Xuất log debug");
    private static readonly Option<bool> SkipMux = new(["--skip-mux"], "Bỏ qua bước ghép file");
    private static readonly Option<bool> SkipSubtitle = new(["--skip-subtitle"], "Bỏ qua tải phụ đề");
    private static readonly Option<bool> SkipCover = new(["--skip-cover"], "Bỏ qua tải ảnh bìa");
    private static readonly Option<bool> ForceHttp = new(["--force-http"], "Ép sử dụng HTTP thay vì HTTPS khi tải (mặc định bật)");
    private static readonly Option<bool> DownloadDanmaku = new(["--download-danmaku", "-dd"], "Tải danmaku (bình luận trôi)");
    private static readonly Option<string> DownloadDanmakuFormats = new(["--download-danmaku-formats", "-ddf"], $"Chỉ định định dạng danmaku cần tải, phân cách bằng dấu phẩy, có thể chọn {string.Join('/', BBDownDanmakuFormatInfo.AllFormatNames)}, mặc định: \"{string.Join(',', BBDownDanmakuFormatInfo.AllFormatNames)}\"");
    private static readonly Option<bool> SkipAi = new(["--skip-ai"], description: "Bỏ qua tải phụ đề AI (mặc định bật)");
    private static readonly Option<bool> VideoAscending = new(["--video-ascending"], "Video tăng dần (ưu tiên dung lượng nhỏ nhất)");
    private static readonly Option<bool> AudioAscending = new(["--audio-ascending"], "Audio tăng dần (ưu tiên dung lượng nhỏ nhất)");
    private static readonly Option<bool> AllowPcdn = new(["--allow-pcdn"], "Không thay thế tên miền PCDN, chỉ sử dụng khi không thể tải với cài đặt thông thường và --upos-host");
    private static readonly Option<string> Language = new(["--language"], "Đặt mã ngôn ngữ audio khi ghép, ví dụ: chi, jpn, v.v.");
    private static readonly Option<string> UserAgent = new(["--user-agent", "-ua"], "Chỉ định user-agent, nếu không sẽ sử dụng user-agent ngẫu nhiên");
    private static readonly Option<string> Cookie = new(["--cookie", "-c"], "Đặt chuỗi cookie để tải nội dung VIP từ giao diện web");
    private static readonly Option<string> AccessToken = new(["--access-token", "-token"], "Đặt access_token để tải nội dung VIP từ giao diện TV/APP");
    private static readonly Option<string> WorkDir = new(["--work-dir"], "Đặt thư mục làm việc của chương trình");
    private static readonly Option<string> FFmpegPath = new(["--ffmpeg-path"], "Đặt đường dẫn ffmpeg");
    private static readonly Option<string> Mp4boxPath = new(["--mp4box-path"], "Đặt đường dẫn mp4box");
    private static readonly Option<string> Aria2cPath = new(["--aria2c-path"], "Đặt đường dẫn aria2c");
    private static readonly Option<string> UposHost = new(["--upos-host"], "Tùy chỉnh máy chủ upos");
    private static readonly Option<bool> ForceReplaceHost = new(["--force-replace-host"], "Ép thay thế host máy chủ tải xuống (mặc định bật)");
    private static readonly Option<bool> SaveArchivesToFile = new(["--save-archives-to-file"], "Lưu video đã tải vào file cục bộ để bỏ qua khi tải lại");
    private static readonly Option<string> DelayPerPage = new(["--delay-per-page"], "Đặt thời gian chờ giữa các phần khi tải (đơn vị: giây, mặc định không chờ)");
    private static readonly Option<string> FilePattern = new(["--file-pattern", "-F"], 
        $"Sử dụng biến nội tại để tùy chỉnh tên file cho video đơn:\r\n\r\n" + 
        $"<videoTitle>: Tiêu đề chính của video\r\n" + 
        $"<pageNumber>: Số thứ tự phần\r\n" + 
        $"<pageNumberWithZero>: Số thứ tự phần (có số 0 đằng trước)\r\n" + 
        $"<pageTitle>: Tiêu đề phần\r\n" + 
        $"<bvid>: Mã BV của video\r\n" + 
        $"<aid>: aid của video\r\n" + 
        $"<cid>: cid của video\r\n" + 
        $"<dfn>: Chất lượng video\r\n" + 
        $"<res>: Độ phân giải video\r\n" + 
        $"<fps>: Tốc độ khung hình\r\n" + 
        $"<videoCodecs>: Mã hóa video\r\n" + 
        $"<videoBandwidth>: Bitrate video\r\n" + 
        $"<audioCodecs>: Mã hóa audio\r\n" + 
        $"<audioBandwidth>: Bitrate audio\r\n" + 
        $"<ownerName>: Tên người đăng\r\n" + 
        $"<ownerMid>: Mid của người đăng\r\n" + 
        $"<publishDate>: Ngày phát hành bộ sưu tập/anime/series\r\n" + 
        $"<videoDate>: Ngày phát hành video (phần của video có cùng ngày với <publishDate>)\r\n" + 
        $"<apiType>: Loại API (TV/APP/INTL/WEB)\r\n\r\n" + 
        $"Mặc định: {Program.SinglePageDefaultSavePath}\r\n");
    private static readonly Option<string> MultiFilePattern = new(["--multi-file-pattern", "-M"], $"Sử dụng biến nội tại để tùy chỉnh tên file cho video nhiều phần:\r\n\r\nMặc định: {Program.MultiPageDefaultSavePath}\r\n");
    private static readonly Option<string> Host = new(["--host"], "Chỉ định BiliPlus host (sử dụng BiliPlus cần access_token, không cần cookie, máy chủ phân tích có thể truy cập hầu hết quyền của tài khoản bạn!)");
    private static readonly Option<string> EpHost = new(["--ep-host"], "Chỉ định BiliPlus EP host (để proxy api.bilibili.com/pgc/view/web/season, hầu hết máy chủ phân tích không hỗ trợ proxy giao diện này)");
    private static readonly Option<string> TvHost = new(["--tv-host"], "Tùy chỉnh Host yêu cầu giao diện TV (để proxy api.snm0516.aisee.tv)");
    private static readonly Option<string> Area = new(["--area"], "(hk|tw|th) Bắt buộc khi sử dụng BiliPlus, chỉ định vùng BiliPlus");
    private static readonly Option<string> ConfigFile = new(["--config-file"], "Đọc file cấu hình BBDown cục bộ được chỉ định (mặc định: BBDown.config)");
    private static readonly Option<string> Aria2cProxy = new(["--aria2c-proxy"], "Cấu hình địa chỉ proxy khi sử dụng aria2c để tải") { IsHidden = true };
    private static readonly Option<bool> OnlyHevc = new(["--only-hevc", "-hevc"], "Chỉ tải mã hóa hevc") { IsHidden = true };
    private static readonly Option<bool> OnlyAvc = new(["--only-avc", "-avc"], "Chỉ tải mã hóa avc") { IsHidden = true };
    private static readonly Option<bool> OnlyAv1 = new(["--only-av1", "-av1"], "Chỉ tải mã hóa av1") { IsHidden = true };
    private static readonly Option<bool> AddDfnSubfix = new(["--add-dfn-subfix"], "Thêm hậu tố chất lượng vào file, ví dụ: XXX[1080P Cao]") { IsHidden = true };
    private static readonly Option<bool> NoPaddingPageNum = new(["--no-padding-page-num"], "Không thêm số 0 vào số thứ tự phần") { IsHidden = true };
    private static readonly Option<bool> BandwithAscending = new(["--bandwith-ascending"], "Bitrate tăng dần (ưu tiên dung lượng nhỏ nhất)") { IsHidden = true };


    class MyOptionBinder : BinderBase<MyOption>
    {
        protected override MyOption GetBoundValue(BindingContext bindingContext)
        {
            var option = new MyOption
            {
                Url = bindingContext.ParseResult.GetValueForArgument(Url)
            };

            if (bindingContext.ParseResult.HasOption(UseTvApi)) option.UseTvApi = bindingContext.ParseResult.GetValueForOption(UseTvApi)!;
            if (bindingContext.ParseResult.HasOption(UseAppApi)) option.UseAppApi = bindingContext.ParseResult.GetValueForOption(UseAppApi)!;
            if (bindingContext.ParseResult.HasOption(UseIntlApi)) option.UseIntlApi = bindingContext.ParseResult.GetValueForOption(UseIntlApi)!;
            if (bindingContext.ParseResult.HasOption(UseMP4box)) option.UseMP4box = bindingContext.ParseResult.GetValueForOption(UseMP4box)!;
            if (bindingContext.ParseResult.HasOption(EncodingPriority)) option.EncodingPriority = bindingContext.ParseResult.GetValueForOption(EncodingPriority)!;
            if (bindingContext.ParseResult.HasOption(DfnPriority)) option.DfnPriority = bindingContext.ParseResult.GetValueForOption(DfnPriority)!;
            if (bindingContext.ParseResult.HasOption(OnlyShowInfo)) option.OnlyShowInfo = bindingContext.ParseResult.GetValueForOption(OnlyShowInfo)!;
            if (bindingContext.ParseResult.HasOption(ShowAll)) option.ShowAll = bindingContext.ParseResult.GetValueForOption(ShowAll)!;
            if (bindingContext.ParseResult.HasOption(UseAria2c)) option.UseAria2c = bindingContext.ParseResult.GetValueForOption(UseAria2c)!;
            if (bindingContext.ParseResult.HasOption(Interactive)) option.Interactive = bindingContext.ParseResult.GetValueForOption(Interactive)!;
            if (bindingContext.ParseResult.HasOption(HideStreams)) option.HideStreams = bindingContext.ParseResult.GetValueForOption(HideStreams)!;
            if (bindingContext.ParseResult.HasOption(MultiThread)) option.MultiThread = bindingContext.ParseResult.GetValueForOption(MultiThread)!;
            if (bindingContext.ParseResult.HasOption(SimplyMux)) option.SimplyMux = bindingContext.ParseResult.GetValueForOption(SimplyMux)!;
            if (bindingContext.ParseResult.HasOption(VideoOnly)) option.VideoOnly = bindingContext.ParseResult.GetValueForOption(VideoOnly)!;
            if (bindingContext.ParseResult.HasOption(AudioOnly)) option.AudioOnly = bindingContext.ParseResult.GetValueForOption(AudioOnly)!;
            if (bindingContext.ParseResult.HasOption(DanmakuOnly)) option.DanmakuOnly = bindingContext.ParseResult.GetValueForOption(DanmakuOnly)!;
            if (bindingContext.ParseResult.HasOption(CoverOnly)) option.CoverOnly = bindingContext.ParseResult.GetValueForOption(CoverOnly)!;
            if (bindingContext.ParseResult.HasOption(SubOnly)) option.SubOnly = bindingContext.ParseResult.GetValueForOption(SubOnly)!;
            if (bindingContext.ParseResult.HasOption(Debug)) option.Debug = bindingContext.ParseResult.GetValueForOption(Debug)!;
            if (bindingContext.ParseResult.HasOption(SkipMux)) option.SkipMux = bindingContext.ParseResult.GetValueForOption(SkipMux)!;
            if (bindingContext.ParseResult.HasOption(SkipSubtitle)) option.SkipSubtitle = bindingContext.ParseResult.GetValueForOption(SkipSubtitle)!;
            if (bindingContext.ParseResult.HasOption(SkipCover)) option.SkipCover = bindingContext.ParseResult.GetValueForOption(SkipCover)!;
            if (bindingContext.ParseResult.HasOption(ForceHttp)) option.ForceHttp = bindingContext.ParseResult.GetValueForOption(ForceHttp)!;
            if (bindingContext.ParseResult.HasOption(DownloadDanmaku)) option.DownloadDanmaku = bindingContext.ParseResult.GetValueForOption(DownloadDanmaku)!;
            if (bindingContext.ParseResult.HasOption(DownloadDanmakuFormats)) option.DownloadDanmakuFormats = bindingContext.ParseResult.GetValueForOption(DownloadDanmakuFormats)!;
            if (bindingContext.ParseResult.HasOption(SkipAi)) option.SkipAi = bindingContext.ParseResult.GetValueForOption(SkipAi)!;
            if (bindingContext.ParseResult.HasOption(VideoAscending)) option.VideoAscending = bindingContext.ParseResult.GetValueForOption(VideoAscending)!;
            if (bindingContext.ParseResult.HasOption(AudioAscending)) option.AudioAscending = bindingContext.ParseResult.GetValueForOption(AudioAscending)!;
            if (bindingContext.ParseResult.HasOption(AllowPcdn)) option.AllowPcdn = bindingContext.ParseResult.GetValueForOption(AllowPcdn)!;
            if (bindingContext.ParseResult.HasOption(FilePattern)) option.FilePattern = bindingContext.ParseResult.GetValueForOption(FilePattern)!;
            if (bindingContext.ParseResult.HasOption(MultiFilePattern)) option.MultiFilePattern = bindingContext.ParseResult.GetValueForOption(MultiFilePattern)!;
            if (bindingContext.ParseResult.HasOption(SelectPage)) option.SelectPage = bindingContext.ParseResult.GetValueForOption(SelectPage)!;
            if (bindingContext.ParseResult.HasOption(Language)) option.Language = bindingContext.ParseResult.GetValueForOption(Language)!;
            if (bindingContext.ParseResult.HasOption(UserAgent)) option.UserAgent = bindingContext.ParseResult.GetValueForOption(UserAgent)!;
            if (bindingContext.ParseResult.HasOption(Cookie)) option.Cookie = bindingContext.ParseResult.GetValueForOption(Cookie)!;
            if (bindingContext.ParseResult.HasOption(AccessToken)) option.AccessToken = bindingContext.ParseResult.GetValueForOption(AccessToken)!;
            if (bindingContext.ParseResult.HasOption(Aria2cArgs)) option.Aria2cArgs = bindingContext.ParseResult.GetValueForOption(Aria2cArgs)!;
            if (bindingContext.ParseResult.HasOption(WorkDir)) option.WorkDir = bindingContext.ParseResult.GetValueForOption(WorkDir)!;
            if (bindingContext.ParseResult.HasOption(FFmpegPath)) option.FFmpegPath = bindingContext.ParseResult.GetValueForOption(FFmpegPath)!;
            if (bindingContext.ParseResult.HasOption(Mp4boxPath)) option.Mp4boxPath = bindingContext.ParseResult.GetValueForOption(Mp4boxPath)!;
            if (bindingContext.ParseResult.HasOption(Aria2cPath)) option.Aria2cPath = bindingContext.ParseResult.GetValueForOption(Aria2cPath)!;
            if (bindingContext.ParseResult.HasOption(UposHost)) option.UposHost = bindingContext.ParseResult.GetValueForOption(UposHost)!;
            if (bindingContext.ParseResult.HasOption(ForceReplaceHost)) option.ForceReplaceHost = bindingContext.ParseResult.GetValueForOption(ForceReplaceHost)!;
            if (bindingContext.ParseResult.HasOption(SaveArchivesToFile)) option.SaveArchivesToFile = bindingContext.ParseResult.GetValueForOption(SaveArchivesToFile)!;
            if (bindingContext.ParseResult.HasOption(DelayPerPage)) option.DelayPerPage = bindingContext.ParseResult.GetValueForOption(DelayPerPage)!;
            if (bindingContext.ParseResult.HasOption(Host)) option.Host = bindingContext.ParseResult.GetValueForOption(Host)!;
            if (bindingContext.ParseResult.HasOption(EpHost)) option.EpHost = bindingContext.ParseResult.GetValueForOption(EpHost)!;
            if (bindingContext.ParseResult.HasOption(TvHost)) option.TvHost = bindingContext.ParseResult.GetValueForOption(TvHost)!;
            if (bindingContext.ParseResult.HasOption(Area)) option.Area = bindingContext.ParseResult.GetValueForOption(Area)!;
            if (bindingContext.ParseResult.HasOption(ConfigFile)) option.ConfigFile = bindingContext.ParseResult.GetValueForOption(ConfigFile)!;
            if (bindingContext.ParseResult.HasOption(Aria2cProxy)) option.Aria2cProxy = bindingContext.ParseResult.GetValueForOption(Aria2cProxy)!;
            if (bindingContext.ParseResult.HasOption(OnlyHevc)) option.OnlyHevc = bindingContext.ParseResult.GetValueForOption(OnlyHevc)!;
            if (bindingContext.ParseResult.HasOption(OnlyAvc)) option.OnlyAvc = bindingContext.ParseResult.GetValueForOption(OnlyAvc)!;
            if (bindingContext.ParseResult.HasOption(OnlyAv1)) option.OnlyAv1 = bindingContext.ParseResult.GetValueForOption(OnlyAv1)!;
            if (bindingContext.ParseResult.HasOption(AddDfnSubfix)) option.AddDfnSubfix = bindingContext.ParseResult.GetValueForOption(AddDfnSubfix)!;
            if (bindingContext.ParseResult.HasOption(NoPaddingPageNum)) option.NoPaddingPageNum = bindingContext.ParseResult.GetValueForOption(NoPaddingPageNum)!;
            if (bindingContext.ParseResult.HasOption(BandwithAscending)) option.BandwithAscending = bindingContext.ParseResult.GetValueForOption(BandwithAscending)!;
            return option;
        }
    }

    public static RootCommand GetRootCommand(Func<MyOption, Task> action)
    {
        var rootCommand = new RootCommand
        {
            Url,
            UseTvApi,
            UseAppApi,
            UseIntlApi,
            UseMP4box,
            EncodingPriority,
            DfnPriority,
            OnlyShowInfo,
            ShowAll,
            UseAria2c,
            Interactive,
            HideStreams,
            MultiThread,
            VideoOnly,
            AudioOnly,
            DanmakuOnly,
            SubOnly,
            CoverOnly,
            Debug,
            SkipMux,
            SkipSubtitle,
            SkipCover,
            ForceHttp,
            DownloadDanmaku,
            DownloadDanmakuFormats,
            SkipAi,
            VideoAscending,
            AudioAscending,
            AllowPcdn,
            FilePattern,
            MultiFilePattern,
            SelectPage,
            Language,
            UserAgent,
            Cookie,
            AccessToken,
            Aria2cArgs,
            WorkDir,
            FFmpegPath,
            Mp4boxPath,
            Aria2cPath,
            UposHost,
            ForceReplaceHost,
            SaveArchivesToFile,
            DelayPerPage,
            Host,
            EpHost,
            TvHost,
            Area,
            ConfigFile,
            Aria2cProxy,
            OnlyHevc,
            OnlyAvc,
            OnlyAv1,
            AddDfnSubfix,
            NoPaddingPageNum,
            BandwithAscending
        };

        rootCommand.SetHandler(async (myOption) => await action(myOption), new MyOptionBinder());

        return rootCommand;
    }
}
