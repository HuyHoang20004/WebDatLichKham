using System;
using System.Collections.Generic;

namespace WebDatLichKham.Models;

public partial class TblHospital
{
    public int HospitalId { get; set; }
    public string HospitalName { get; set; } = null!;
    public string HospitalAddress { get; set; } = null!;
    public string City { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public string? HospitalEmail { get; set; }
    public string? Specializations { get; set; }
    public string? Clinic { get; set; }

    public virtual ICollection<TblDoctor> TblDoctors { get; set; } = new List<TblDoctor>();
    public virtual ICollection<TblAppointment> TblAppointments { get; set; } = new List<TblAppointment>();
    public virtual ICollection<TblHospitalSpecialization> TblHospitalSpecializations { get; set; } = new List<TblHospitalSpecialization>();
}
