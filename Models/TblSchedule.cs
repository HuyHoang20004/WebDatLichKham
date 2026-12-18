using System;

namespace WebDatLichKham.Models;

public partial class TblSchedule
{
    public int ScheduleId { get; set; }
    public int? DoctorId { get; set; }
    public DateTime? WorkDate { get; set; }
    public string ScheduleTime { get; set; } = null!;
    public bool IsAvailable { get; set; } = true;

    public virtual TblDoctor? Doctor { get; set; }
}
