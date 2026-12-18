using System;

namespace WebDatLichKham.Models;

public partial class TblContact
{
    public int ContactId { get; set; }
    public string ContactName { get; set; } = null!;
    public string ContactEmail { get; set; } = null!;
    public string Subject { get; set; } = null!;
    public string Message { get; set; } = null!;
    public bool Replied { get; set; }
    public string? ReplyContent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RepliedAt { get; set; }
}
