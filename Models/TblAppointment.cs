using System;
using System.Collections.Generic;

namespace WebDatLichKham.Models;

public partial class TblAppointment
{
    public int AppointmentId { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public int? HospitalId { get; set; }
    public int? SpecializationsId { get; set; }
    public DateTime AppointmentDate { get; set; }
    public string AppointmentTime { get; set; } = null!;
    public string AppointmentStatus { get; set; } = "Chờ xác nhận";
    public DateTime CreatedAt { get; set; }
    public string? AppDescribe { get; set; }
    public string? DoctorNote { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public string? CheckinCode { get; set; }
    public string? RoomInfo { get; set; }
    public bool IsLateCancel { get; set; }

    public virtual TblPatient Patient { get; set; } = null!;
    public virtual TblDoctor Doctor { get; set; } = null!;
    public virtual TblHospital? Hospital { get; set; }
    public virtual TblSpecialization? Specialization { get; set; }
    public virtual ICollection<TblNotification> TblNotifications { get; set; } = new List<TblNotification>();
    public virtual TblMedicalRecord? MedicalRecord { get; set; }
}
