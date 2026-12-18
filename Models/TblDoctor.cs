using System;
using System.Collections.Generic;

namespace WebDatLichKham.Models;

public partial class TblDoctor
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = null!;
    public string? Image { get; set; }
    public string? Department { get; set; }
    public string? ProfileDescription { get; set; }
    public string? Experience { get; set; }
    public string? Degree { get; set; }
    public string? AwardsCertifications { get; set; }
    public int UserId { get; set; }
    public int? SpecializationsId { get; set; }
    public int? HospitalId { get; set; }

    public virtual TblUser User { get; set; } = null!;
    public virtual TblSpecialization? Specialization { get; set; }
    public virtual TblHospital? Hospital { get; set; }
    public virtual ICollection<TblSchedule> TblSchedules { get; set; } = new List<TblSchedule>();
    public virtual ICollection<TblAppointment> TblAppointments { get; set; } = new List<TblAppointment>();
    public virtual ICollection<TblArticle> TblArticles { get; set; } = new List<TblArticle>();
    public virtual ICollection<TblMedicalRecord> TblMedicalRecords { get; set; } = new List<TblMedicalRecord>();
}
