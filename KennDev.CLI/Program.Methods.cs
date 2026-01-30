using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static KennDev.Core.Entity.Entity;
using static KennDev.KennDevUtil;
using static KennDev.Core.Logger;
using System.Linq;
using System.Text.RegularExpressions;
using KennDev.Core;
using KennDev.Core.Entity;
using static KennDev.KennDevDownloadUtil;

namespace KennDev;

internal partial class Program
{

    /// <summary>
    /// Tuong thích v?i tham s? dòng l?nh phiên b?n cu và dua ra c?nh báo
    /// </summary>
    /// <param name="myOption"></param>
    private static void HandleDeprecatedOptions(MyOption myOption)
    {
        if (myOption.AddDfnSubfix)
        {
            LogWarn("--add-dfn-subfix dã b? lo?i b?, khuyên dùng --file-pattern/-F ho?c --multi-file-pattern/-M d? tùy ch?nh d?nh d?ng tên file");
            if (string.IsNullOrEmpty(myOption.FilePattern) && string.IsNullOrEmpty(myOption.MultiFilePattern))
            {
                SinglePageDefaultSavePath += "[<dfn>]";
                MultiPageDefaultSavePath += "[<dfn>]";
                LogWarn($"Ðã chuy?n sang -F \"{SinglePageDefaultSavePath}\" -M \"{MultiPageDefaultSavePath}\"");
            }
        }
        if (myOption.Aria2cProxy != "")
        {
            LogWarn("--aria2c-proxy dã b? lo?i b?, vui lòng dùng --aria2c-args d? cài proxy aria2c, l?n ch?y này dã thêm proxy");
            myOption.Aria2cArgs += $" --all-proxy=\"{myOption.Aria2cProxy}\"";
        }
        if (myOption.OnlyHevc)
        {
            LogWarn("--only-hevc/-hevc dã b? lo?i b?, vui lòng dùng --encoding-priority d? cài uu tiên mã hóa, l?n ch?y này hevc dã du?c d?t uu tiên cao nh?t");
            myOption.EncodingPriority = "hevc";
        }
        if (myOption.OnlyAvc)
        {
            LogWarn("--only-avc/-avc dã b? lo?i b?, vui lòng dùng --encoding-priority d? cài uu tiên mã hóa, l?n ch?y này avc dã du?c d?t uu tiên cao nh?t");
            myOption.EncodingPriority = "avc";
        }
        if (myOption.OnlyAv1)
        {
            LogWarn("--only-av1/-av1 dã b? lo?i b?, vui lòng dùng --encoding-priority d? cài uu tiên mã hóa, l?n ch?y này av1 dã du?c d?t uu tiên cao nh?t");
            myOption.EncodingPriority = "av1";
        }
        if (myOption.NoPaddingPageNum)
        {
            LogWarn("--no-padding-page-num dã b? lo?i b?, khuyên dùng --file-pattern/-F ho?c --multi-file-pattern/-M d? tùy ch?nh d?nh d?ng tên file");
            if (string.IsNullOrEmpty(myOption.FilePattern) && string.IsNullOrEmpty(myOption.MultiFilePattern))
            {
                MultiPageDefaultSavePath = MultiPageDefaultSavePath.Replace("<pageNumberWithZero>", "<pageNumber>");
                LogWarn($"Ðã chuy?n sang -M \"{MultiPageDefaultSavePath}\"");
            }
        }
        if (myOption.BandwithAscending)
        {
            LogWarn("--bandwith-ascending dã b? lo?i b?, khuyên dùng --video-ascending và --audio-ascending d? ch? d?nh th? t? video ho?c audio, l?n ch?y này video và audio d?u du?c d?t tang d?n");
            myOption.VideoAscending = true;
            myOption.AudioAscending = true;
        }
    }

    /// <summary>
    /// Phân tích uu tiên mã hóa do ngu?i dùng ch? d?nh
    /// </summary>
    /// <param name="myOption"></param>
    /// <returns></returns>
    private static Dictionary<string, byte> ParseEncodingPriority(MyOption myOption, out string firstEncoding)
    {
        var encodingPriority = new Dictionary<string, byte>();
        firstEncoding = "";
        if (myOption.EncodingPriority != null)
        {
            var encodingPriorityTemp = myOption.EncodingPriority
                .ToUpper()
                .Replace(',', ',')
                .Replace("-", string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(s => !string.IsNullOrEmpty(s)).ToList();
            byte index = 0;
            firstEncoding = encodingPriorityTemp.First();
            foreach (string encoding in encodingPriorityTemp)
            {
                if (encodingPriority.ContainsKey(encoding))
                    continue;
                encodingPriority[encoding] = index;
                index++;
            }
        }
        return encodingPriority;
    }

    private static KennDevDanmakuFormat[] ParseDownloadDanmakuFormats(MyOption myOption)
    {
        if (string.IsNullOrEmpty(myOption.DownloadDanmakuFormats)) return KennDevDanmakuFormatInfo.DefaultFormats;

        var formats = myOption.DownloadDanmakuFormats.Replace(",", ",").ToLower().Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (formats.Any(format => !KennDevDanmakuFormatInfo.AllFormatNames.Contains(format)))
        {
            LogError($"Ch?a d?nh d?ng t?i danmaku không du?c h? tr?: {myOption.DownloadDanmakuFormats}");
            return KennDevDanmakuFormatInfo.DefaultFormats;
        }
        
        return formats.Select(KennDevDanmakuFormatInfo.FromFormatName).ToArray();
    }

    /// <summary>
    /// Phân tích uu tiên thông s? d? phân gi?i do ngu?i dùng nh?p
    /// </summary>
    /// <param name="myOption"></param>
    /// <returns></returns>
    private static Dictionary<string, int> ParseDfnPriority(MyOption myOption)
    {
        var dfnPriority = new Dictionary<string, int>();
        if (myOption.DfnPriority != null)
        {
            var dfnPriorityTemp = myOption.DfnPriority.Replace(",", ",").Split(',').Select(s => s.ToUpper().Trim()).Where(s => !string.IsNullOrEmpty(s));
            int index = 0;
            foreach (string dfn in dfnPriorityTemp)
            {
                if (dfnPriority.ContainsKey(dfn)) { continue; }
                dfnPriority[dfn] = index;
                index++;
            }
        }
        return dfnPriority;
    }

    /// <summary>
    /// Tìm và thi?t l?p các file binary c?n thi?t
    /// </summary>
    /// <param name="myOption"></param>
    /// <exception cref="Exception"></exception>
    private static void FindBinaries(MyOption myOption)
    {
        if (!string.IsNullOrEmpty(myOption.FFmpegPath) && File.Exists(myOption.FFmpegPath))
        {
            KennDevMuxer.FFMPEG = myOption.FFmpegPath;
        }

        if (!string.IsNullOrEmpty(myOption.Mp4boxPath) && File.Exists(myOption.Mp4boxPath))
        {
            KennDevMuxer.MP4BOX = myOption.Mp4boxPath;
        }

        if (!string.IsNullOrEmpty(myOption.Aria2cPath) && File.Exists(myOption.Aria2cPath))
        {
            KennDevAria2c.ARIA2C = myOption.Aria2cPath;
        }
        //Tìm ffmpeg ho?c mp4box
        if (!myOption.SkipMux)
        {
            if (myOption.UseMP4box)
            {
                if (string.IsNullOrEmpty(KennDevMuxer.MP4BOX) || !File.Exists(KennDevMuxer.MP4BOX))
                {
                    var binPath = FindExecutable("mp4box") ?? FindExecutable("MP4box");
                    if (string.IsNullOrEmpty(binPath))
                        throw new Exception("Không tìm th?y file mp4box có th? th?c thi");
                    KennDevMuxer.MP4BOX = binPath;
                }
            }
            else if (string.IsNullOrEmpty(KennDevMuxer.FFMPEG) || !File.Exists(KennDevMuxer.FFMPEG))
            {
                var binPath = FindExecutable("ffmpeg");
                if (string.IsNullOrEmpty(binPath))
                    throw new Exception("Không tìm th?y file ffmpeg có th? th?c thi");
                KennDevMuxer.FFMPEG = binPath;
            }
        }

        //Tìm aria2c
        if (myOption.UseAria2c)
        {
            if (string.IsNullOrEmpty(KennDevAria2c.ARIA2C) || !File.Exists(KennDevAria2c.ARIA2C))
            {
                var binPath = FindExecutable("aria2c");
                if (string.IsNullOrEmpty(binPath))
                    throw new Exception("Không tìm th?y file aria2c có th? th?c thi");
                KennDevAria2c.ARIA2C = binPath;
            }

        }
    }

    /// <summary>
    /// X? lý các tùy ch?n xung d?t
    /// </summary>
    /// <param name="myOption"></param>
    private static void HandleConflictingOptions(MyOption myOption)
    {
        //Khi ch?n th? công không th? ?n lu?ng
        if (myOption.Interactive)
        {
            myOption.HideStreams = false;
        }
        //N?u audioOnly và videoOnly cùng b?t thì b? qua c? hai
        if (myOption.AudioOnly && myOption.VideoOnly)
        {
            myOption.AudioOnly = false;
            myOption.VideoOnly = false;
        }
        if (myOption.SkipSubtitle)
        {
            myOption.SubOnly = false;
        }
    }

    /// <summary>
    /// Thi?t l?p thu m?c làm vi?c tùy ch?nh do ngu?i dùng nh?p
    /// </summary>
    /// <param name="myOption"></param>
    private static void ChangeWorkingDir(MyOption myOption)
    {
        if (!string.IsNullOrEmpty(myOption.WorkDir))
        {
            //Gi?i thích bi?n môi tru?ng
            myOption.WorkDir = Environment.ExpandEnvironmentVariables(myOption.WorkDir);
            var dir = Path.GetFullPath(myOption.WorkDir);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            //Thi?t l?p thu m?c làm vi?c
            Environment.CurrentDirectory = dir;
            LogDebug("Chuy?n thu m?c làm vi?c d?n: {0}", dir);
        }
    }

    /// <summary>
    /// T?i thông tin xác th?c c?a ngu?i dùng (cookie ho?c token)
    /// </summary>
    /// <param name="myOption"></param>
    private static void LoadCredentials(MyOption myOption)
    {
        if (string.IsNullOrEmpty(Config.COOKIE) && File.Exists(Path.Combine(APP_DIR, "KennDev.data")))
        {
            Log("T?i cookie c?c b?...");
            LogDebug("Ðu?ng d?n file: {0}", Path.Combine(APP_DIR, "KennDev.data"));
            Config.COOKIE = File.ReadAllText(Path.Combine(APP_DIR, "KennDev.data"));
        }
        if (string.IsNullOrEmpty(Config.TOKEN) && File.Exists(Path.Combine(APP_DIR, "KennDevTV.data")) && myOption.UseTvApi)
        {
            Log("T?i token c?c b?...");
            LogDebug("Ðu?ng d?n file: {0}", Path.Combine(APP_DIR, "KennDevTV.data"));
            Config.TOKEN = File.ReadAllText(Path.Combine(APP_DIR, "KennDevTV.data"));
            Config.TOKEN = Config.TOKEN.Replace("access_token=", "");
        }
        if (string.IsNullOrEmpty(Config.TOKEN) && File.Exists(Path.Combine(APP_DIR, "KennDevApp.data")) && myOption.UseAppApi)
        {
            Log("T?i token c?c b?...");
            LogDebug("Ðu?ng d?n file: {0}", Path.Combine(APP_DIR, "KennDevApp.data"));
            Config.TOKEN = File.ReadAllText(Path.Combine(APP_DIR, "KennDevApp.data"));
            Config.TOKEN = Config.TOKEN.Replace("access_token=", "");
        }
    }

    private static object fileLock = new object();
    public static void SaveAidToFile(string aid)
    {
        lock (fileLock)
        {
            string filePath = Path.Combine(APP_DIR, "KennDev.archives");
            LogDebug("Ðu?ng d?n file: {0}", filePath);
            File.AppendAllText(filePath, $"{aid}|");
        }
    }

    public static bool CheckAidFromFile(string aid)
    {
        lock (fileLock)
        {
            string filePath = Path.Combine(APP_DIR, "KennDev.archives");
            if (!File.Exists(filePath)) return false;
            LogDebug("Ðu?ng d?n file: {0}", filePath);
            var text = File.ReadAllText(filePath);
            return text.Split('|').Any(item => item == aid);
        }
    }

    /// <summary>
    /// L?y danh sách ph?n dã ch?n
    /// </summary>
    /// <param name="myOption"></param>
    /// <param name="vInfo"></param>
    /// <param name="input"></param>
    /// <returns></returns>
    private static List<string>? GetSelectedPages(MyOption myOption, VInfo vInfo, string input)
    {
        List<string>? selectedPages = null;
        List<Page> pagesInfo = vInfo.PagesInfo;
        string selectPage = myOption.SelectPage.ToUpper().Trim().Trim(',');

        if (string.IsNullOrEmpty(selectPage))
        {
            //N?u ngu?i dùng không ch?n ph?n, xác d?nh t?p d?a trên epid ho?c query param
            if (!string.IsNullOrEmpty(vInfo.Index))
            {
                selectedPages = [vInfo.Index];
                Log("Chuong trình dã t? d?ng ch?n t?p b?n nh?p, n?u mu?n t?i t?p khác vui lòng ch? d?nh ph?n (có th? dùng -p ALL d? t?i t?t c?)");
            }
            else if (!string.IsNullOrEmpty(GetQueryString("p", input)))
            {
                selectedPages = [GetQueryString("p", input)];
                Log("Chuong trình dã t? d?ng ch?n t?p b?n nh?p, n?u mu?n t?i t?p khác vui lòng ch? d?nh ph?n (có th? dùng -p ALL d? t?i t?t c?)");
            }
        }
        else if (selectPage != "ALL")
        {
            selectedPages = new List<string>();

            //Ch?n ph?n m?i nh?t
            string lastPage = pagesInfo.Count.ToString();
            foreach (string key in new[] { "LAST", "NEW", "LATEST" })
            {
                selectPage = selectPage.Replace(key, lastPage);
            }

            try
            {
                if (selectPage.Contains('-'))
                {
                    string[] tmp = selectPage.Split('-');
                    int start = int.Parse(tmp[0]);
                    int end = int.Parse(tmp[1]);
                    for (int i = start; i <= end; i++)
                    {
                        selectedPages.Add(i.ToString());
                    }
                }
                else
                {
                    foreach (var s in selectPage.Split(','))
                    {
                        selectedPages.Add(s);
                    }
                }
            }
            catch { LogError("Phân tích tham s? ph?n th?t b?i~"); selectedPages = null; };
        }

        return selectedPages;
    }

    /// <summary>
    /// X? lý tên mi?n CDN
    /// </summary>
    /// <param name="myOption"></param>
    /// <param name="video"></param>
    /// <param name="audio"></param>
    private static void HandlePcdn(MyOption myOption, Video? selectedVideo, Audio? selectedAudio)
    {
        if (myOption.UposHost == "")
        {
            //X? lý PCDN
            if (!myOption.AllowPcdn)
            {
                var pcdnReg = PcdnRegex();
                if (selectedVideo != null && pcdnReg.IsMatch(selectedVideo.baseUrl))
                {
                    LogWarn($"Phát hi?n lu?ng video là PCDN, th? thay th? b?ng {BACKUP_HOST}…");
                    selectedVideo.baseUrl = pcdnReg.Replace(selectedVideo.baseUrl, $"://{BACKUP_HOST}/");
                }
                if (selectedAudio != null && pcdnReg.IsMatch(selectedAudio.baseUrl))
                {
                    LogWarn($"Phát hi?n lu?ng audio là PCDN, th? thay th? b?ng {BACKUP_HOST}…");
                    selectedAudio.baseUrl = pcdnReg.Replace(selectedAudio.baseUrl, $"://{BACKUP_HOST}/");
                }
            }

            var akamReg = AkamRegex();
            if (selectedVideo != null && Config.AREA != "" && selectedVideo.baseUrl.Contains("akamaized.net"))
            {
                LogWarn($"Phát hi?n lu?ng video là ngu?n nu?c ngoài, th? thay th? b?ng {BACKUP_HOST}…");
                selectedVideo.baseUrl = akamReg.Replace(selectedVideo.baseUrl, $"://{BACKUP_HOST}/");
            }
            if (selectedAudio != null && Config.AREA != "" && selectedAudio.baseUrl.Contains("akamaized.net"))
            {
                LogWarn($"Phát hi?n lu?ng audio là ngu?n nu?c ngoài, th? thay th? b?ng {BACKUP_HOST}…");
                selectedAudio.baseUrl = akamReg.Replace(selectedAudio.baseUrl, $"://{BACKUP_HOST}/");
            }
        }
        else
        {
            if (selectedVideo != null)
            {
                LogWarn($"Th? thay th? lu?ng video b?ng {myOption.UposHost}…");
                selectedVideo.baseUrl = UposRegex().Replace(selectedVideo.baseUrl, $"://{myOption.UposHost}/");
            }
            if (selectedAudio != null)
            {
                LogWarn($"Th? thay th? lu?ng audio b?ng {myOption.UposHost}…");
                selectedAudio.baseUrl = UposRegex().Replace(selectedAudio.baseUrl, $"://{myOption.UposHost}/");
            }
        }
    }

    /// <summary>
    /// In thông tin các track dã phân tích
    /// </summary>
    /// <param name="parsedResult"></param>
    /// <param name="pageDur"></param>
    private static void PrintAllTracksInfo(ParsedResult parsedResult, int pageDur, bool onlyShowInfo)
    {
        if (parsedResult.BackgroundAudioTracks.Any() && parsedResult.RoleAudioList.Any())
        {
            Log($"T?ng c?ng {parsedResult.BackgroundAudioTracks.Count} lu?ng audio n?n.");
            int index = 0;
            foreach (var a in parsedResult.BackgroundAudioTracks)
            {
                int pDur = pageDur == 0 ? a.dur : pageDur;
                LogColor($"{index++}. [{a.codecs}] [{a.bandwith} kbps] [~{FormatFileSize(pDur * a.bandwith * 1024 / 8)}]", false);
            }
            Log($"T?ng c?ng {parsedResult.RoleAudioList.Count} l?ng ti?ng, m?i l?ng ti?ng ch?a {parsedResult.RoleAudioList[0].audio.Count} lu?ng audio.");
            index = 0;
            foreach (var a in parsedResult.RoleAudioList[0].audio)
            {
                int pDur = pageDur == 0 ? a.dur : pageDur;
                LogColor($"{index++}. [{a.codecs}] [{a.bandwith} kbps] [~{FormatFileSize(pDur * a.bandwith * 1024 / 8)}]", false);
            }
        }
        //Hi?n th? thông tin t?t c? lu?ng video và audio
        if (parsedResult.VideoTracks.Any())
        {
            Log($"T?ng c?ng {parsedResult.VideoTracks.Count} lu?ng video.");
            int index = 0;
            foreach (var v in parsedResult.VideoTracks)
            {
                int pDur = pageDur == 0 ? v.dur : pageDur;
                var size = v.size > 0 ? v.size : pDur * v.bandwith * 1024 / 8;
                LogColor($"{index++}. [{v.dfn}] [{v.res}] [{v.codecs}] [{v.fps}] [{v.bandwith} kbps] [~{FormatFileSize(size)}]".Replace("[] ", ""), false);
                if (onlyShowInfo) Console.WriteLine(v.baseUrl);
            }
        }
        if (parsedResult.AudioTracks.Any())
        {
            Log($"T?ng c?ng {parsedResult.AudioTracks.Count} lu?ng audio.");
            int index = 0;
            foreach (var a in parsedResult.AudioTracks)
            {
                int pDur = pageDur == 0 ? a.dur : pageDur;
                LogColor($"{index++}. [{a.codecs}] [{a.bandwith} kbps] [~{FormatFileSize(pDur * a.bandwith * 1024 / 8)}]", false);
                if (onlyShowInfo) Console.WriteLine(a.baseUrl);
            }
        }
    }

    private static void PrintSelectedTrackInfo(Video? selectedVideo, Audio? selectedAudio, int pageDur)
    {
        if (selectedVideo != null)
        {
            int pDur = pageDur == 0 ? selectedVideo.dur : pageDur;
            var size = selectedVideo.size > 0 ? selectedVideo.size : pDur * selectedVideo.bandwith * 1024 / 8;
            LogColor($"[Video] [{selectedVideo.dfn}] [{selectedVideo.res}] [{selectedVideo.codecs}] [{selectedVideo.fps}] [{selectedVideo.bandwith} kbps] [~{FormatFileSize(size)}]".Replace("[] ", ""), false);
        }
        if (selectedAudio != null)
        {
            int pDur = pageDur == 0 ? selectedAudio.dur : pageDur;
            LogColor($"[Audio] [{selectedAudio.codecs}] [{selectedAudio.bandwith} kbps] [~{FormatFileSize(pDur * selectedAudio.bandwith * 1024 / 8)}]", false);
        }
    }

    /// <summary>
    /// Hu?ng d?n ngu?i dùng ch?n track th? công
    /// </summary>
    /// <param name="parsedResult"></param>
    /// <param name="vIndex"></param>
    /// <param name="aIndex"></param>
    private static void SelectTrackManually(ParsedResult parsedResult, ref int vIndex, ref int aIndex)
    {
        if (parsedResult.VideoTracks.Any())
        {
            Log("Vui lòng ch?n m?t lu?ng video (nh?p s? th? t?): ", false);
            Console.ForegroundColor = ConsoleColor.Cyan;
            vIndex = Convert.ToInt32(Console.ReadLine());
            if (vIndex > parsedResult.VideoTracks.Count || vIndex < 0) vIndex = 0;
            Console.ResetColor();
        }
        if (parsedResult.AudioTracks.Any())
        {
            Log("Vui lòng ch?n m?t lu?ng audio (nh?p s? th? t?): ", false);
            Console.ForegroundColor = ConsoleColor.Cyan;
            aIndex = Convert.ToInt32(Console.ReadLine());
            if (aIndex > parsedResult.AudioTracks.Count || aIndex < 0) aIndex = 0;
            Console.ResetColor();
        }
    }

    /// <summary>
    /// T?i track
    /// </summary>
    /// <returns></returns>
    private static async Task DownloadTrackAsync(string url, string destPath, DownloadConfig downloadConfig, bool video)
    {
        if (downloadConfig.MultiThread && !url.Contains("-cmcc-"))
        {
            await MultiThreadDownloadFileAsync(url, destPath, downloadConfig);
            Log($"Ghép {(video ? "video" : "audio")} phân do?n...");
            CombineMultipleFilesIntoSingleFile(GetFiles(Path.GetDirectoryName(destPath)!, $".{(video ? "v" : "a")}clip"), destPath);
            Log("D?n phân do?n...");
            foreach (var file in new DirectoryInfo(Path.GetDirectoryName(destPath)!).EnumerateFiles("*.?clip")) file.Delete();
        }
        else
        {
            if (downloadConfig.MultiThread && url.Contains("-cmcc-"))
            {
                LogWarn("Phát hi?n tên mi?n CDN cmcc, dã t?t da lu?ng");
                downloadConfig.ForceHttp = false;
            }
            await DownloadFileAsync(url, destPath, downloadConfig);
        }
    }

    [GeneratedRegex("://.*:\\d+/")]
    private static partial Regex PcdnRegex();
    [GeneratedRegex("://.*akamaized\\.net/")]
    private static partial Regex AkamRegex();
    [GeneratedRegex("://[^/]+/")]
    private static partial Regex UposRegex();
}