using System;
using System.Linq;

namespace KennDev;

public enum KennDevDanmakuFormat
{
    Xml,
    Ass,
}

public static class KennDevDanmakuFormatInfo
{
    // Mặc định
    public static KennDevDanmakuFormat[] DefaultFormats = [KennDevDanmakuFormat.Xml, KennDevDanmakuFormat.Ass];
    public static string[] DefaultFormatsNames = DefaultFormats.Select(f => f.ToString().ToLower()).ToArray();
    // Tùy chọn
    public static string[] AllFormatNames = Enum.GetNames(typeof(KennDevDanmakuFormat)).Select(f => f.ToLower()).ToArray();

    public static KennDevDanmakuFormat FromFormatName(string formatName)
    {
        return formatName switch
        {
            "xml" => KennDevDanmakuFormat.Xml,
            "ass" => KennDevDanmakuFormat.Ass,
            _ => KennDevDanmakuFormat.Xml,
        };
    }
}
