using static BBDown.Core.Logger;
using System.Text;
using System.Xml;

namespace BBDown.Core;

public static class DanmakuUtil
{
    private const int MONITOR_WIDTH = 1920;         //Chiều rộng vùng render khi render phụ đề
    private const int MONITOR_HEIGHT = 1080;        //Chiều cao vùng render khi render phụ đề
    private const int FONT_SIZE = 40;               //Cỡ chữ
    private const double MOVE_SPEND_TIME = 8.00;    //Thời gian tồn tại của một danmaku cuộn (điều khiển tốc độ)
    private const double TOP_SPEND_TIME = 4.00;     //Thời gian tồn tại của danmaku ở trên hoặc dưới
    private const int PROTECT_LENGTH = 50;          //Phần trăm màn hình cho danmaku cuộn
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
            IgnoreComments = true//Bỏ qua comment trong tài liệu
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
                LogDebug("Xảy ra lỗi khi phân tích xml phụ đề: {0}", ex.ToString());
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
    /// Lưu thành file phụ đề ASS
    /// </summary>
    /// <param name="danmakus">Danmaku</param>
    /// <param name="outputPath">Đường dẫn lưu</param>
    /// <returns></returns>
    public static async Task SaveAsAssAsync(DanmakuItem[] danmakus, string outputPath)
    {
        var sb = new StringBuilder();
        // Header file phụ đề ASS
        sb.AppendLine("[Script Info]");
        sb.AppendLine("Script Updated By: BBDown(https://github.com/nilaoda/BBDown)");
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
        sb.AppendLine($"Style: BBDOWN_Style, SimHei, {FONT_SIZE}, &H00FFFFFF, &H00FFFFFF, &H00000000, &H00000000, 0, 0, 0, 0, 100, 100, 0.00, 0.00, 1, 2, 0, 7, 0, 0, 0, 0");
        sb.AppendLine("[Events]");
        sb.AppendLine("Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text");
            
        PositionController controller = new();   // Bộ điều khiển vị trí danmaku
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
            sb.AppendLine($"Dialogue: 2,{danmaku.StartTime},{danmaku.EndTime},BBDOWN_Style,,0000,0000,0000,,{{{effect}}}{danmaku.Content}");
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString(), Encoding.UTF8);
    }

    protected class PositionController
    {
        readonly int maxLine = MONITOR_HEIGHT * PROTECT_LENGTH / FONT_SIZE / 100;    //Tổng số dòng
        // Hàng đợi danmaku của ba vị trí, ghi lại thời gian kết thúc danmaku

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
            // Lấy vị trí khả dụng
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
                {   // Danmaku này đã kết thúc, cập nhật thông tin vị trí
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
        // Nội dung danmaku
        public string StartTime { get; set; } = "";
        // Thời gian xuất hiện
        public double Second { get; set; } = 0.00;
        // Thời gian xuất hiện (tính bằng giây)
        public string EndTime { get; set; } = "";
        // Thời gian biến mất
        public int DanmakuMode { get; set; } = POS_MOVE;
        // Loại danmaku
        public string FontSize { get; set; } = "";
        // Cỡ chữ
        public string Color { get; set; } = "";
        // Màu sắc
        public string Timestamp { get; set; } = "";
        // Dấu thời gian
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

    private const int POS_MOVE = 1;     //Danmaku cuộn
    private const int POS_TOP = 2;      //Danmaku ở trên
    private const int POS_BOTTOM = 3;   //Danmaku ở dưới
}