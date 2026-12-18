using System;
using System.Collections.Generic;

namespace WebDatLichKham.Models;

public partial class TblSpecialization
{
    public int SpecializationsId { get; set; }
    public string SpecializationName { get; set; } = null!;
    public string? Description { get; set; }
    public string? Image { get; set; }
    public string? Sponsor { get; set; }

    public virtual ICollection<TblDoctor> TblDoctors { get; set; } = new List<TblDoctor>();
    public virtual ICollection<TblAppointment> TblAppointments { get; set; } = new List<TblAppointment>();
    public virtual ICollection<TblHospitalSpecialization> TblHospitalSpecializations { get; set; } = new List<TblHospitalSpecialization>();
}
