using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Services;

namespace WebDatLichKham.Areas.Doctor.Controllers;

[Area("Doctor")]
[Authorize(Roles = "3")]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly NotificationService _notificationService;

    public HomeController(ApplicationDbContext context, NotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public IActionResult Index()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var doctor = _context.TblDoctors
            .Include(d => d.Hospital)
            .Include(d => d.Specialization)
            .FirstOrDefault(d => d.UserId == userId);

        if (doctor == null) return NotFound();

        _notificationService.EnsureUpcomingAppointmentReminders(userId);

        var appointments = _context.TblAppointments
            .Include(a => a.Patient)
            .Where(a => a.DoctorId == doctor.DoctorId)
            .OrderByDescending(a => a.AppointmentDate)
            .ThenBy(a => a.AppointmentTime)
            .ToList();

        ViewBag.Doctor = doctor;
        ViewBag.TotalAppointments = appointments.Count;
        ViewBag.PendingCount = appointments.Count(a => a.AppointmentStatus == "Chờ xác nhận");
        ViewBag.ConfirmedCount = appointments.Count(a => a.AppointmentStatus == "Đã xác nhận");
        ViewBag.DoneCount = appointments.Count(a => a.AppointmentStatus == "Đã khám");
        ViewBag.CancelledCount = appointments.Count(a => a.AppointmentStatus == "Đã hủy");
        ViewBag.ActiveScheduleCount = _context.TblSchedules.Count(s => s.DoctorId == doctor.DoctorId && s.IsAvailable);
        ViewBag.UnreadNotifications = _notificationService.GetUnreadCount(userId);

        return View(appointments.Take(10).ToList());
    }
}
