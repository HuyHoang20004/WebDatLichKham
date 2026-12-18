using System;

namespace WebDatLichKham.Models;

public partial class TblHealth
{
    public int HealthId { get; set; }
    public int PatientId { get; set; }
    public int? Age { get; set; }
    public decimal? Weight { get; set; }
    public decimal? Height { get; set; }
    public string? ExaminationHistory { get; set; }
    public DateTime UpdatedAt { get; set; }

    public virtual TblPatient Patient { get; set; } = null!;
}
