namespace BBDown.Core;

public static class Config
{
    //For WEB
    public static string COOKIE { get; set; } = "";
    //For APP/TV
    public static string TOKEN { get; set; } = "";
    //Cấp độ log
    public static bool DEBUG_LOG { get; set; } = false;
    //BiliPlus Host
    public static string HOST { get; set; } = "api.bilibili.com";
    //BiliPlus EP Host
    public static string EPHOST { get; set; } = "api.bilibili.com";
    //Bili Tv Api Host
    public static string TVHOST { get; set; } = "api.snm0516.aisee.tv";
    //BiliPlus Area
    public static string AREA { get; set; } = "";

    public static string WBI { get; set; } = "";

    public static readonly Dictionary<string, string> qualitys = new() {
        {"127","8K Siêu sắc nét" }, {"126","Dolby Vision" }, {"125","HDR" }, {"120","4K Siêu nét" }, {"116","1080P Tốc độ khung cao" },
        {"112","1080P Bitrate cao" }, {"100","Sửa chữa thông minh" }, {"80","1080P HD" }, {"74","720P Tốc độ khung cao" },
        {"64","720P HD" }, {"48","720P HD" }, {"32","480P Sắc nét" }, {"16","360P Mượt" },
        {"5","144P Mượt" }, {"6","240P Mượt" }
    };
}