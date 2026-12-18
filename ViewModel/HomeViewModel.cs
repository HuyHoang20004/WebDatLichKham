using WebDatLichKham.Models;

namespace WebDatLichKham.ViewModel;

public class HomeViewModel
{
    public int TotalDoctors { get; set; }
    public int TotalHospitals { get; set; }
    public int TotalPatients { get; set; }
    public int TotalAppointments { get; set; }

    public List<TblSpecialization> Specializations { get; set; } = new();
    public List<TblDoctor> FeaturedDoctors { get; set; } = new();
    public List<TblArticle> LatestArticles { get; set; } = new();
    public List<TblHospital> Hospitals { get; set; } = new();
}
