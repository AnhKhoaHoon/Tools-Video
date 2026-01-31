using System;
using System.CommandLine;
using System.CommandLine.Binding;
using System.CommandLine.Parsing;
using System.Threading.Tasks;

namespace KennDev;

internal static class CommandLineInvoker
{
    private static readonly Argument<string> Url = new("url", description: "Ð?a ch? video ho?c av|bv|BV|ep|ss");
    private static readonly Option<bool> UseTvApi = new(["--use-tv-api", "-tv"], "S? d?ng ch? d? phân tích TV");
    private static readonly Option<bool> UseAppApi = new(["--use-app-api", "-app"], "S? d?ng ch? d? phân tích APP");
    private static readonly Option<bool> UseIntlApi = new(["--use-intl-api", "-intl"], "S? d?ng ch? d? phân tích qu?c t? (video Ðông Nam Á)");
    private static readonly Option<bool> UseMP4box = new(["--use-mp4box"], "S? d?ng MP4Box d? ghép file");
    private static readonly Option<string> EncodingPriority = new(["--encoding-priority", "-e"], "Uu tiên mã hóa video và audio, phân cách b?ng d?u ph?y. Ví d?: \"hevc,av1,avc,flac,eac3,m4a\"");
    private static readonly Option<string> DfnPriority = new(["--dfn-priority", "-q"], "Uu tiên ch?t lu?ng, phân cách b?ng d?u ph?y. Ví d?: \"8K Ultra HD, 1080P Cao, HDR, Dolby Vision\"");
    private static readonly Option<bool> OnlyShowInfo = new(["--only-show-info", "-info"], "Ch? phân tích mà không t?i xu?ng");
    private static readonly Option<bool> HideStreams = new(["--hide-streams", "-hs"], "Không hi?n th? t?t c? các lu?ng audio/video có s?n");
    private static readonly Option<bool> Interactive = new(["--interactive", "-ia"], "Ch?n ch?t lu?ng tuong tác");
    private static readonly Option<bool> ShowAll = new(["--show-all"], "Hi?n th? t?t c? tiêu d? các ph?n");
    private static readonly Option<bool> UseAria2c = new(["--use-aria2c", "-aria2"], "S? d?ng aria2c d? t?i xu?ng (b?n c?n chu?n b? s?n file th?c thi)");
    private static readonly Option<string> Aria2cArgs = new(["--aria2c-args"], "Tham s? b? sung cho aria2c (m?c d?nh bao g?m \"-x16 -s16 -j16 -k 5M\", luu ý escape chu?i khi s? d?ng)");
    private static readonly Option<bool> MultiThread = new(["--multi-thread", "-mt"], "S? d?ng t?i da lu?ng (m?c d?nh b?t)");
    private static readonly Option<string> SelectPage = new(["--select-page", "-p"], "Ch?n ph?n ho?c ph?m vi ph?n: (-p 8 ho?c -p 1,2 ho?c -p 3-5 ho?c -p ALL ho?c -p LAST ho?c -p 3,5,LATEST)");
    private static readonly Option<bool> SimplyMux = new(["--simply-mux"], "Ghép don gi?n, không thêm mô t?, tác gi?, v.v.");
    private static readonly Option<bool> AudioOnly = new(["--audio-only"], "Ch? t?i audio");
    private static readonly Option<bool> VideoOnly = new(["--video-only"], "Ch? t?i video");
    private static readonly Option<bool> DanmakuOnly = new(["--danmaku-only"], "Ch? t?i danmaku (bình lu?n trôi)");
    private static readonly Option<bool> CoverOnly = new(["--cover-only"], "Ch? t?i ?nh bìa");
    private static readonly Option<bool> SubOnly = new(["--sub-only"], "Ch? t?i ph? d?");
    private static readonly Option<bool> Debug = new(["--debug"], "Xu?t log debug");
    private static readonly Option<bool> SkipMux = new(["--skip-mux"], "B? qua bu?c ghép file");
    private static readonly Option<bool> SkipSubtitle = new(["--skip-subtitle"], "B? qua t?i ph? d?");
    private static readonly Option<bool> SkipCover = new(["--skip-cover"], "B? qua t?i ?nh bìa");
    private static readonly Option<bool> ForceHttp = new(["--force-http"], "Ép s? d?ng HTTP thay vì HTTPS khi t?i (m?c d?nh b?t)");
    private static readonly Option<bool> DownloadDanmaku = new(["--download-danmaku", "-dd"], "T?i danmaku (bình lu?n trôi)");
    private static readonly Option<string> DownloadDanmakuFormats = new(["--download-danmaku-formats", "-ddf"], $"Ch? d?nh d?nh d?ng danmaku c?n t?i, phân cách b?ng d?u ph?y, có th? ch?n {string.Join('/', KennDevDanmakuFormatInfo.AllFormatNames)}, m?c d?nh: \"{string.Join(',', KennDevDanmakuFormatInfo.AllFormatNames)}\"");
    private static readonly Option<bool> SkipAi = new(["--skip-ai"], description: "B? qua t?i ph? d? AI (m?c d?nh b?t)");
    private static readonly Option<bool> VideoAscending = new(["--video-ascending"], "Video tang d?n (uu tiên dung lu?ng nh? nh?t)");
    private static readonly Option<bool> AudioAscending = new(["--audio-ascending"], "Audio tang d?n (uu tiên dung lu?ng nh? nh?t)");
    private static readonly Option<bool> AllowPcdn = new(["--allow-pcdn"], "Không thay th? tên mi?n PCDN, ch? s? d?ng khi không th? t?i v?i cài d?t thông thu?ng và --upos-host");
    private static readonly Option<string> Language = new(["--language"], "Ð?t mã ngôn ng? audio khi ghép, ví d?: chi, jpn, v.v.");
    private static readonly Option<string> UserAgent = new(["--user-agent", "-ua"], "Ch? d?nh user-agent, n?u không s? s? d?ng user-agent ng?u nhiên");
    private static readonly Option<string> Cookie = new(["--cookie", "-c"], "Ð?t chu?i cookie d? t?i n?i dung VIP t? giao di?n web");
    private static readonly Option<string> AccessToken = new(["--access-token", "-token"], "Ð?t access_token d? t?i n?i dung VIP t? giao di?n TV/APP");
    private static readonly Option<string> WorkDir = new(["--work-dir"], "Ð?t thu m?c làm vi?c c?a chuong trình");
    private static readonly Option<string> FFmpegPath = new(["--ffmpeg-path"], "Ð?t du?ng d?n ffmpeg");
    private static readonly Option<string> Mp4boxPath = new(["--mp4box-path"], "Ð?t du?ng d?n mp4box");
    private static readonly Option<string> Aria2cPath = new(["--aria2c-path"], "Ð?t du?ng d?n aria2c");
    private static readonly Option<string> UposHost = new(["--upos-host"], "Tùy ch?nh máy ch? upos");
    private static readonly Option<bool> ForceReplaceHost = new(["--force-replace-host"], "Ép thay th? host máy ch? t?i xu?ng (m?c d?nh b?t)");
    private static readonly Option<bool> SaveArchivesToFile = new(["--save-archives-to-file"], "Luu video dã t?i vào file c?c b? d? b? qua khi t?i l?i");
    private static readonly Option<string> DelayPerPage = new(["--delay-per-page"], "Ð?t th?i gian ch? gi?a các ph?n khi t?i (don v?: giây, m?c d?nh không ch?)");
    private static readonly Option<string> FilePattern = new(["--file-pattern", "-F"], 
        $"S? d?ng bi?n n?i t?i d? tùy ch?nh tên file cho video don:\r\n\r\n" + 
        $"<videoTitle>: Tiêu d? chính c?a video\r\n" + 
        $"<pageNumber>: S? th? t? ph?n\r\n" + 
        $"<pageNumberWithZero>: S? th? t? ph?n (có s? 0 d?ng tru?c)\r\n" + 
        $"<pageTitle>: Tiêu d? ph?n\r\n" + 
        $"<bvid>: Mã BV c?a video\r\n" + 
        $"<aid>: aid c?a video\r\n" + 
        $"<cid>: cid c?a video\r\n" + 
        $"<dfn>: Ch?t lu?ng video\r\n" + 
        $"<res>: Ð? phân gi?i video\r\n" + 
        $"<fps>: T?c d? khung hình\r\n" + 
        $"<videoCodecs>: Mã hóa video\r\n" + 
        $"<videoBandwidth>: Bitrate video\r\n" + 
        $"<audioCodecs>: Mã hóa audio\r\n" + 
        $"<audioBandwidth>: Bitrate audio\r\n" + 
        $"<ownerName>: Tên ngu?i dang\r\n" + 
        $"<ownerMid>: Mid c?a ngu?i dang\r\n" + 
        $"<publishDate>: Ngày phát hành b? suu t?p/anime/series\r\n" + 
        $"<videoDate>: Ngày phát hành video (ph?n c?a video có cùng ngày v?i <publishDate>)\r\n" + 
        $"<apiType>: Lo?i API (TV/APP/INTL/WEB)\r\n\r\n" + 
        $"M?c d?nh: {Program.SinglePageDefaultSavePath}\r\n");
    private static readonly Option<string> MultiFilePattern = new(["--multi-file-pattern", "-M"], $"S? d?ng bi?n n?i t?i d? tùy ch?nh tên file cho video nhi?u ph?n:\r\n\r\nM?c d?nh: {Program.MultiPageDefaultSavePath}\r\n");
    private static readonly Option<string> Host = new(["--host"], "Ch? d?nh BiliPlus host (s? d?ng BiliPlus c?n access_token, không c?n cookie, máy ch? phân tích có th? truy c?p h?u h?t quy?n c?a tài kho?n b?n!)");
    private static readonly Option<string> EpHost = new(["--ep-host"], "Ch? d?nh BiliPlus EP host (d? proxy api.bilibili.com/pgc/view/web/season, h?u h?t máy ch? phân tích không h? tr? proxy giao di?n này)");
    private static readonly Option<string> TvHost = new(["--tv-host"], "Tùy ch?nh Host yêu c?u giao di?n TV (d? proxy api.snm0516.aisee.tv)");
    private static readonly Option<string> Area = new(["--area"], "(hk|tw|th) B?t bu?c khi s? d?ng BiliPlus, ch? d?nh vùng BiliPlus");
    private static readonly Option<string> ConfigFile = new(["--config-file"], "Ð?c file c?u hình KennDev c?c b? du?c ch? d?nh (m?c d?nh: KennDev.config)");
    private static readonly Option<string> Aria2cProxy = new(["--aria2c-proxy"], "C?u hình d?a ch? proxy khi s? d?ng aria2c d? t?i") { IsHidden = true };
    private static readonly Option<bool> OnlyHevc = new(["--only-hevc", "-hevc"], "Ch? t?i mã hóa hevc") { IsHidden = true };
    private static readonly Option<bool> OnlyAvc = new(["--only-avc", "-avc"], "Ch? t?i mã hóa avc") { IsHidden = true };
    private static readonly Option<bool> OnlyAv1 = new(["--only-av1", "-av1"], "Ch? t?i mã hóa av1") { IsHidden = true };
    private static readonly Option<bool> AddDfnSubfix = new(["--add-dfn-subfix"], "Thêm h?u t? ch?t lu?ng vào file, ví d?: XXX[1080P Cao]") { IsHidden = true };
    private static readonly Option<bool> NoPaddingPageNum = new(["--no-padding-page-num"], "Không thêm s? 0 vào s? th? t? ph?n") { IsHidden = true };
    private static readonly Option<bool> BandwithAscending = new(["--bandwith-ascending"], "Bitrate tang d?n (uu tiên dung lu?ng nh? nh?t)") { IsHidden = true };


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
