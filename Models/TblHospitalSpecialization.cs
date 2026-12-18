namespace WebDatLichKham.Models;

public partial class TblHospitalSpecialization
{
    public int Id { get; set; }
    public int HospitalId { get; set; }
    public int SpecializationsId { get; set; }

    public virtual TblHospital Hospital { get; set; } = null!;
    public virtual TblSpecialization Specialization { get; set; } = null!;
}
