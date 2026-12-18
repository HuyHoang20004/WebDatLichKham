using System;
using System.Collections.Generic;

namespace WebDatLichKham.Models;

public partial class TblPatient
{
    public int PatientId { get; set; }
    public string PatientName { get; set; } = null!;
    public string? PaAddress { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public int UserId { get; set; }
    public string? PaImg { get; set; }
    public int LateCancelCount { get; set; }

    public virtual TblUser User { get; set; } = null!;
    public virtual ICollection<TblHealth> TblHealths { get; set; } = new List<TblHealth>();
    public virtual ICollection<TblAppointment> TblAppointments { get; set; } = new List<TblAppointment>();
    public virtual ICollection<TblMedicalRecord> TblMedicalRecords { get; set; } = new List<TblMedicalRecord>();
}
