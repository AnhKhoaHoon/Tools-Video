using static KennDev.Core.Entity.Entity;

namespace KennDev.Core.Entity;

public class VInfo
{
    /// <summary>
    /// Tiêu d? video
    /// </summary>
    public required string Title { get; set; }

    /// <summary>
    /// Mô t? video
    /// </summary>
    public required string Desc { get; set; }

    /// <summary>
    /// ?nh bìa video
    /// </summary>
    public required string Pic { get; set; }

    /// <summary>
    /// Th?i gian dang video
    /// </summary>
    public required long PubTime { get; set; }
    public bool IsBangumi { get; set; }
    public bool IsCheese { get; set; }

    /// <summary>
    /// Bangumi dã hoàn thành chua
    /// </summary>
    public bool IsBangumiEnd { get; set; }

    /// <summary>
    /// Index video dùng d? xác d?nh t?p hi?n t?i cho bangumi ho?c khóa h?c
    /// </summary>
    public string? Index { get; set; }

    /// <summary>
    /// Thông tin ph?n video
    /// </summary>
    public required List<Page> PagesInfo { get; set; }

    /// <summary>
    /// Có ph?i video tuong tác không
    /// </summary>
    public bool IsSteinGate { get; set; }
}