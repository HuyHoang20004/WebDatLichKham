using WebDatLichKham.Models;

namespace WebDatLichKham.ViewModel;

public class AdminDashboardViewModel
{
    public int TotalDoctors { get; set; }
    public int TotalPatients { get; set; }
    public int TotalHospitals { get; set; }
    public int TotalSpecializations { get; set; }
    public int TotalAppointments { get; set; }
    public int PendingAppointments { get; set; }
    public int ConfirmedAppointments { get; set; }
    public int DoneAppointments { get; set; }
    public int CancelledAppointments { get; set; }
    public double CancelRatePercent { get; set; }
    public int UnrepliedContacts { get; set; }
    public int TotalArticles { get; set; }

    public string StatusChartJson { get; set; } = "[]";
    public string AppointmentTrendJson { get; set; } = "[]";
    public string DoctorPerformanceJson { get; set; } = "[]";

    public List<DoctorPerformanceItem> DoctorPerformances { get; set; } = new();
    public List<TblAccessLog> RecentLogs { get; set; } = new();
}

public class DoctorPerformanceItem
{
    public string DoctorName { get; set; } = null!;
    public string SpecializationName { get; set; } = "-";
    public string HospitalName { get; set; } = "-";
    public int TotalAppointments { get; set; }
    public int DoneAppointments { get; set; }
    public int CancelledAppointments { get; set; }
    public double CompletionRate { get; set; }
}
