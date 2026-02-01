using System;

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
    }

    public class BilibiliDownloadOptions
    {
        public string? VideoCodec { get; set; } = "hevc"; // hevc, avc, av1
        public bool DownloadDanmaku { get; set; } = false;
        public bool DownloadSubtitle { get; set; } = false;
        public bool DownloadCover { get; set; } = false;
        public bool SkipMux { get; set; } = false;
    }
}
