using static KennDev.Core.Logger;
using System.Text;
using System.Xml;

namespace KennDev.Core;

public static class DanmakuUtil
{
    private const int MONITOR_WIDTH = 1920;         //Chi?u r?ng vùng render khi render ph? d?
    private const int MONITOR_HEIGHT = 1080;        //Chi?u cao vùng render khi render ph? d?
    private const int FONT_SIZE = 40;               //C? ch?
    private const double MOVE_SPEND_TIME = 8.00;    //Th?i gian t?n t?i c?a m?t danmaku cu?n (di?u khi?n t?c d?)
    private const double TOP_SPEND_TIME = 4.00;     //Th?i gian t?n t?i c?a danmaku ? trên ho?c du?i
    private const int PROTECT_LENGTH = 50;          //Ph?n tram màn hình cho danmaku cu?n
    public static readonly DanmakuComparer comparer = new();

    /*public static async Task DownloadAsync(Page p, string xmlPath, bool aria2c, string aria2cProxy)
    {
        string danmakuUrl = "https://comment.bilibili.com/" + p.cid + ".xml";
        await DownloadFile(danmakuUrl, xmlPath, aria2c, aria2cProxy);
    }*/

    public static DanmakuItem[]? ParseXml(string xmlPath)
    {
        // Phân tích file xml
        XmlDocument xmlFile = new();
        XmlReaderSettings settings = new()
        {
            IgnoreComments = true//B? qua comment trong tài li?u
        };
        var danmakus = new List<DanmakuItem>();
        using (var reader = XmlReader.Create(xmlPath, settings))
        {
            try
            {
                xmlFile.Load(reader);
            }
            catch (Exception ex)
            {
                LogDebug("X?y ra l?i khi phân tích xml ph? d?: {0}", ex.ToString());
                return null;
            }
        }

        XmlNode? rootNode = xmlFile.SelectSingleNode("i");
        if (rootNode != null)
        {
            XmlElement rootElement = (XmlElement)rootNode;
            XmlNodeList? dNodeList = rootElement.SelectNodes("d");
            if (dNodeList != null)
            {
                foreach (XmlNode node in dNodeList)
                {
                    XmlElement dElement = (XmlElement)node;
                    string attr = dElement.GetAttribute("p").ToString();
                    if (attr != null)
                    {
                        string[] vs = attr.Split(',');
                        if (vs.Length >= 8)
                        {
                            DanmakuItem danmaku = new(vs, dElement.InnerText);
                            danmakus.Add(danmaku);
                        }
                    }
                }
            }
        }
        return danmakus.ToArray();
    }

    /// <summary>
    /// Luu thành file ph? d? ASS
    /// </summary>
    /// <param name="danmakus">Danmaku</param>
    /// <param name="outputPath">Ðu?ng d?n luu</param>
    /// <returns></returns>
    public static async Task SaveAsAssAsync(DanmakuItem[] danmakus, string outputPath)
    {
        var sb = new StringBuilder();
        // Header file ph? d? ASS
        sb.AppendLine("[Script Info]");
        sb.AppendLine("Script Updated By: KennDev(https://github.com/nilaoda/KennDev)");
        sb.AppendLine("ScriptType: v4.00+");
        sb.AppendLine($"PlayResX: {MONITOR_WIDTH}");
        sb.AppendLine($"PlayResY: {MONITOR_HEIGHT}");
        sb.AppendLine($"Aspect Ratio: {MONITOR_WIDTH}:{MONITOR_HEIGHT}");
        sb.AppendLine("Collisions: Normal");
        sb.AppendLine("WrapStyle: 2");
        sb.AppendLine("ScaledBorderAndShadow: yes");
        sb.AppendLine("YCbCr Matrix: TV.601");
        sb.AppendLine("[V4+ Styles]");
        sb.AppendLine("Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding");
        sb.AppendLine($"Style: KennDev_Style, SimHei, {FONT_SIZE}, &H00FFFFFF, &H00FFFFFF, &H00000000, &H00000000, 0, 0, 0, 0, 100, 100, 0.00, 0.00, 1, 2, 0, 7, 0, 0, 0, 0");
        sb.AppendLine("[Events]");
        sb.AppendLine("Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text");
            
        PositionController controller = new();   // B? di?u khi?n v? trí danmaku
        Array.Sort(danmakus, comparer);
        foreach (DanmakuItem danmaku in danmakus)
        {
            int height = controller.UpdatePosition(danmaku.DanmakuMode, danmaku.Second, danmaku.Content.Length);
            if (height == -1) continue;
            string effect = "";
            effect += danmaku.DanmakuMode switch
            {
                3 => $"\\an8\\pos({MONITOR_WIDTH / 2}, {MONITOR_HEIGHT - FONT_SIZE - height})",
                2 => $"\\an8\\pos({MONITOR_WIDTH / 2}, {height})",
                _ => $"\\move({MONITOR_WIDTH}, {height}, {-danmaku.Content.Length * FONT_SIZE}, {height})",
            };
            if (danmaku.Color != "FFFFFF")
            {
                effect += $"\\c&{danmaku.Color}&";
            }
            sb.AppendLine($"Dialogue: 2,{danmaku.StartTime},{danmaku.EndTime},KennDev_Style,,0000,0000,0000,,{{{effect}}}{danmaku.Content}");
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString(), Encoding.UTF8);
    }

    protected class PositionController
    {
        readonly int maxLine = MONITOR_HEIGHT * PROTECT_LENGTH / FONT_SIZE / 100;    //T?ng s? dòng
        // Hàng d?i danmaku c?a ba v? trí, ghi l?i th?i gian k?t thúc danmaku

        readonly List<double> moveQueue = new();
        readonly List<double> topQueue = new();
        readonly List<double> bottomQueue = new();

        public PositionController()
        {
            for (int i = 0; i < maxLine; i++)
            {
                moveQueue.Add(0.00);
                topQueue.Add(0.00);
                bottomQueue.Add(0.00);
            }
        }

        public int UpdatePosition(int type, double time, int length)
        {
            // L?y v? trí kh? d?ng
            List<double> vs;
            double displayTime = TOP_SPEND_TIME;
            if (type == POS_BOTTOM)
            {
                vs = bottomQueue;
            }
            else if (type == POS_TOP)
            {
                vs = topQueue;
            }
            else
            {
                vs = moveQueue;
                displayTime = MOVE_SPEND_TIME * (length + 5) * FONT_SIZE / (MONITOR_WIDTH + (length * MOVE_SPEND_TIME));
            }
            for (int i = 0; i < maxLine; i++)
            {
                if (time >= vs[i])
                {   // Danmaku này dã k?t thúc, c?p nh?t thông tin v? trí
                    vs[i] = time + displayTime;
                    return i * FONT_SIZE;
                }
            }
            return -1;
        }
    }

    public class DanmakuItem
    {
        public DanmakuItem(string[] attrs, string content)
        {
            DanmakuMode = attrs[1] switch
            {
                "4" => POS_BOTTOM,
                "5" => POS_TOP,
                _ => POS_MOVE,
            };
            try
            {
                double second = double.Parse(attrs[0]);
                Second = second;
                StartTime = ComputeTime(second);
                EndTime = ComputeTime(second + (DanmakuMode == 1 ? MOVE_SPEND_TIME : TOP_SPEND_TIME));
            }
            catch (Exception e)
            {
                Log(e.Message);
            }
            FontSize = attrs[2];
            try
            {
                int colorD = int.Parse(attrs[3]);
                Color = string.Format("{0:X6}", colorD);
            }
            catch (FormatException e)
            {
                Log(e.Message);
            }
            Timestamp = attrs[4];
            Content = content;
        }
        private static string ComputeTime(double second)
        {
            int hour = (int)second / 3600;
            int minute = (int)(second - (hour * 3600)) / 60;
            second -= (hour * 3600) + (minute * 60);
            return hour.ToString() + string.Format(":{0:D2}:", minute) + string.Format("{0:00.00}", second);
        }
        public string Content { get; set; } = "";
        // N?i dung danmaku
        public string StartTime { get; set; } = "";
        // Th?i gian xu?t hi?n
        public double Second { get; set; } = 0.00;
        // Th?i gian xu?t hi?n (tính b?ng giây)
        public string EndTime { get; set; } = "";
        // Th?i gian bi?n m?t
        public int DanmakuMode { get; set; } = POS_MOVE;
        // Lo?i danmaku
        public string FontSize { get; set; } = "";
        // C? ch?
        public string Color { get; set; } = "";
        // Màu s?c
        public string Timestamp { get; set; } = "";
        // D?u th?i gian
    }

    public class DanmakuComparer : IComparer<DanmakuItem>
    {
        public int Compare(DanmakuItem? x, DanmakuItem? y)
        {
            if (x == null) return -1;
            if (y == null) return 1;
            return x.Second.CompareTo(y.Second);
        }
    }

    private const int POS_MOVE = 1;     //Danmaku cu?n
    private const int POS_TOP = 2;      //Danmaku ? trên
    private const int POS_BOTTOM = 3;   //Danmaku ? du?i
}