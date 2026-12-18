using System;

namespace WebDatLichKham.Models;

public partial class TblNotification
{
    public int NotificationId { get; set; }
    public int UserId { get; set; }
    public int? AppointmentId { get; set; }
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual TblUser User { get; set; } = null!;
    public virtual TblAppointment? Appointment { get; set; }
}
