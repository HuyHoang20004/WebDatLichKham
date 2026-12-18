using WebDatLichKham.Models;

namespace WebDatLichKham.ViewModel;

public class DoctorSearchViewModel
{
    public string? Keyword { get; set; }
    public int? SpecializationId { get; set; }
    public int? HospitalId { get; set; }
    public DateTime? WorkDate { get; set; }

    public List<TblDoctor> Doctors { get; set; } = new();
    public List<TblSpecialization> Specializations { get; set; } = new();
    public List<TblHospital> Hospitals { get; set; } = new();
}
