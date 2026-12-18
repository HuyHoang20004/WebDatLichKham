using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Services;

public class NotificationService
{
    private readonly ApplicationDbContext _context;

    public NotificationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public void CreateNotification(int userId, string title, string message, int? appointmentId = null)
    {
        _context.TblNotifications.Add(new TblNotification
        {
            UserId = userId,
            AppointmentId = appointmentId,
            Title = title,
            Message = message,
            IsRead = false,
            CreatedAt = DateTime.Now
        });
        _context.SaveChanges();
    }

    public int GetUnreadCount(int userId)
    {
        return _context.TblNotifications.Count(n => n.UserId == userId && !n.IsRead);
    }

    public void EnsureUpcomingAppointmentReminders(int userId)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var upcoming = _context.TblAppointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Where(a => a.AppointmentStatus == "Đã xác nhận" &&
                        a.AppointmentDate >= today &&
                        a.AppointmentDate <= tomorrow &&
                        (a.Patient.UserId == userId || a.Doctor.UserId == userId))
            .ToList();

        foreach (var app in upcoming)
        {
            const string reminderTitle = "Nhắc nhở lịch hẹn sắp tới";
            bool alreadyReminded = _context.TblNotifications.Any(n =>
                n.UserId == userId &&
                n.AppointmentId == app.AppointmentId &&
                n.Title == reminderTitle);

            if (!alreadyReminded)
            {
                string msg = app.Patient.UserId == userId
                    ? $"Bạn có lịch khám đã xác nhận với {app.Doctor.DoctorName} vào ngày {app.AppointmentDate:dd/MM/yyyy} lúc {app.AppointmentTime}."
                    : $"Bạn có lịch khám với bệnh nhân {app.Patient.PatientName} vào ngày {app.AppointmentDate:dd/MM/yyyy} lúc {app.AppointmentTime}.";

                _context.TblNotifications.Add(new TblNotification
                {
                    UserId = userId,
                    AppointmentId = app.AppointmentId,
                    Title = reminderTitle,
                    Message = msg,
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });
            }
        }

        _context.SaveChanges();
    }

    public void LogAccess(int? userId, string action, string? ipAddress)
    {
        _context.TblAccessLogs.Add(new TblAccessLog
        {
            UserId = userId,
            Action = action,
            IpAddress = ipAddress,
            CreatedAt = DateTime.Now
        });
        _context.SaveChanges();
    }
}
