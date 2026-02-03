using System;
using System.Collections.Generic;

namespace KennDev.VideoTools.Models
{
    public class BilibiliVideoInfo
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Author { get; set; } = "";
        public DateTime PublishDate { get; set; }
        public TimeSpan Duration { get; set; }
        public string ThumbnailUrl { get; set; } = "";
        public int PageCount { get; set; }
        public List<BilibiliPageInfo> Pages { get; set; } = new();
    }

    public class BilibiliPageInfo
    {
        public int Index { get; set; }
        public string Title { get; set; } = "";
        public int Duration { get; set; }
        public string Cid { get; set; } = "";
    }

    public class BilibiliDownloadOptions
    {
        public string? VideoCodec { get; set; } = "hevc"; // hevc, avc, av1
        public int Quality { get; set; } = 0; // 0 = best, 120 = 4K, 116 = 1080p60, 80 = 1080p, 74 = 720p60, 64 = 720p, 32 = 480p, 16 = 360p
        public bool DownloadDanmaku { get; set; } = false;
        public bool DownloadCover { get; set; } = false;
        public bool SkipMux { get; set; } = false;
        public bool SkipSubtitle { get; set; } = false; // CLI-style: default downloads subtitle

        // Custom filename
        public string? CustomFileName { get; set; } = null;
        public int VideoIndex { get; set; } = 1; // Current video index (for multiple URLs)
        public int TotalVideos { get; set; } = 1; // Total number of videos

        // Phase 1: Download Modes
        public bool VideoOnly { get; set; } = false;
        public bool AudioOnly { get; set; } = false;
        public bool SubtitleOnly { get; set; } = false;
        public bool CoverOnly { get; set; } = false;
        public bool DanmakuOnly { get; set; } = false;

        // Phase 1: Page Selection
        public string? SelectPage { get; set; } = null; // "1,2,3" or "3-5" or "ALL"

        // Phase 1: Info Mode
        public bool OnlyShowInfo { get; set; } = false;

        // Phase 1: Authentication
        public string? Cookie { get; set; } = null;
        public string? AccessToken { get; set; } = null;

        // Phase 1: API Mode
        public bool UseIntlApi { get; set; } = false;
    }
}
