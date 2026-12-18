using System;

namespace WebDatLichKham.Models;

public partial class TblAccessLog
{
    public int LogId { get; set; }
    public int? UserId { get; set; }
    public string Action { get; set; } = null!;
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual TblUser? User { get; set; }
}
