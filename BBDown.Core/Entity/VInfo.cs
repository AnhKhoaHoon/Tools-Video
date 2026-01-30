using static BBDown.Core.Entity.Entity;

namespace BBDown.Core.Entity;

public class VInfo
{
    /// <summary>
    /// Tiêu đề video
    /// </summary>
    public required string Title { get; set; }

    /// <summary>
    /// Mô tả video
    /// </summary>
    public required string Desc { get; set; }

    /// <summary>
    /// Ảnh bìa video
    /// </summary>
    public required string Pic { get; set; }

    /// <summary>
    /// Thời gian đăng video
    /// </summary>
    public required long PubTime { get; set; }
    public bool IsBangumi { get; set; }
    public bool IsCheese { get; set; }

    /// <summary>
    /// Bangumi đã hoàn thành chưa
    /// </summary>
    public bool IsBangumiEnd { get; set; }

    /// <summary>
    /// Index video dùng để xác định tập hiện tại cho bangumi hoặc khóa học
    /// </summary>
    public string? Index { get; set; }

    /// <summary>
    /// Thông tin phần video
    /// </summary>
    public required List<Page> PagesInfo { get; set; }

    /// <summary>
    /// Có phải video tương tác không
    /// </summary>
    public bool IsSteinGate { get; set; }
}