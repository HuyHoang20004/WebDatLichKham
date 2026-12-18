using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using WebDatLichKham.Data;
using WebDatLichKham.ViewModel;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        var appointments = _context.TblAppointments.ToList();
        int totalApp = appointments.Count;
        int cancelledApp = appointments.Count(a => a.AppointmentStatus == "Đã hủy");

        var statusData = new[]
        {
            new { Status = "Chờ xác nhận", Count = appointments.Count(a => a.AppointmentStatus == "Chờ xác nhận") },
            new { Status = "Đã xác nhận", Count = appointments.Count(a => a.AppointmentStatus == "Đã xác nhận") },
            new { Status = "Đã khám", Count = appointments.Count(a => a.AppointmentStatus == "Đã khám") },
            new { Status = "Đã hủy", Count = cancelledApp }
        };

        var trendData = appointments
            .GroupBy(a => a.AppointmentDate.Date)
            .OrderBy(g => g.Key)
            .Select(g => new { Date = g.Key.ToString("dd/MM/yyyy"), Count = g.Count() })
            .ToList();

        var doctors = _context.TblDoctors
            .Include(d => d.Specialization)
            .Include(d => d.Hospital)
            .Include(d => d.TblAppointments)
            .OrderBy(d => d.DoctorId)
            .ToList();

        var perfList = doctors.Select(d =>
        {
            int docTotal = d.TblAppointments.Count;
            int docDone = d.TblAppointments.Count(a => a.AppointmentStatus == "Đã khám");
            int docCancel = d.TblAppointments.Count(a => a.AppointmentStatus == "Đã hủy");
            return new DoctorPerformanceItem
            {
                DoctorName = d.DoctorName,
                SpecializationName = d.Specialization?.SpecializationName ?? "-",
                HospitalName = d.Hospital?.HospitalName ?? "-",
                TotalAppointments = docTotal,
                DoneAppointments = docDone,
                CancelledAppointments = docCancel,
                CompletionRate = docTotal > 0 ? Math.Round(docDone * 100.0 / docTotal, 1) : 0
            };
        }).ToList();

        var vm = new AdminDashboardViewModel
        {
            TotalDoctors = doctors.Count,
            TotalPatients = _context.TblPatients.Count(),
            TotalHospitals = _context.TblHospitals.Count(),
            TotalSpecializations = _context.TblSpecializations.Count(),
            TotalAppointments = totalApp,
            PendingAppointments = statusData[0].Count,
            ConfirmedAppointments = statusData[1].Count,
            DoneAppointments = statusData[2].Count,
            CancelledAppointments = cancelledApp,
            CancelRatePercent = totalApp > 0 ? Math.Round(cancelledApp * 100.0 / totalApp, 1) : 0,
            UnrepliedContacts = _context.TblContacts.Count(c => !c.Replied),
            TotalArticles = _context.TblArticles.Count(),
            StatusChartJson = JsonSerializer.Serialize(statusData),
            AppointmentTrendJson = JsonSerializer.Serialize(trendData),
            DoctorPerformanceJson = JsonSerializer.Serialize(perfList.Select(p => new { p.DoctorName, p.TotalAppointments, p.DoneAppointments })),
            DoctorPerformances = perfList,
            RecentLogs = _context.TblAccessLogs.OrderByDescending(l => l.CreatedAt).Take(8).ToList()
        };

        return View(vm);
    }
}
