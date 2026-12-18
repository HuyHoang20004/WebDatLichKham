using System;
using System.Collections.Generic;

namespace WebDatLichKham.Models;

public partial class TblUser
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public string UserName { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Email { get; set; } = null!;
    public byte Status { get; set; } = 1;
    public string? ResetToken { get; set; }
    public DateTime? ResetTokenExpiry { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual TblRole Role { get; set; } = null!;
    public virtual ICollection<TblDoctor> TblDoctors { get; set; } = new List<TblDoctor>();
    public virtual ICollection<TblPatient> TblPatients { get; set; } = new List<TblPatient>();
    public virtual ICollection<TblNotification> TblNotifications { get; set; } = new List<TblNotification>();
    public virtual ICollection<TblAccessLog> TblAccessLogs { get; set; } = new List<TblAccessLog>();
}
