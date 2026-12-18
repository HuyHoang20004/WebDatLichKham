using System;

namespace WebDatLichKham.Models;

/// <summary>
/// Hồ sơ bệnh án điện tử do bác sĩ đẩy lên hệ thống sau khi hoàn tất khám.
/// </summary>
public partial class TblMedicalRecord
{
    public int RecordId { get; set; }
    public int AppointmentId { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public string? RecordCode { get; set; }
    public string Diagnosis { get; set; } = null!;
    public string? Symptoms { get; set; }
    public string? ClinicalExamination { get; set; }
    public string? TestResults { get; set; }
    public string? Prescription { get; set; }
    public string? DoctorAdvice { get; set; }
    public string? AttachmentUrl { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public virtual TblAppointment Appointment { get; set; } = null!;
    public virtual TblPatient Patient { get; set; } = null!;
    public virtual TblDoctor Doctor { get; set; } = null!;
}
