using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;
using WebDatLichKham.Helpers;
using WebDatLichKham.Models;
using WebDatLichKham.Services;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class AdminAppointmentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly NotificationService _notificationService;
    private readonly EmailService _emailService;

    public AdminAppointmentController(
        ApplicationDbContext context,
        NotificationService notificationService,
        EmailService emailService)
    {
        _context = context;
        _notificationService = notificationService;
        _emailService = emailService;
    }

    public IActionResult Index(string? search, string? status, int? hospitalId, DateTime? date)
    {
        var query = _context.TblAppointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim();
            query = query.Where(a =>
                a.Patient.PatientName.Contains(kw) ||
                a.Doctor.DoctorName.Contains(kw) ||
                a.AppointmentId.ToString() == kw);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(a => a.AppointmentStatus == status);
        }
        if (hospitalId.HasValue)
        {
            query = query.Where(a => a.HospitalId == hospitalId.Value);
        }
        if (date.HasValue)
        {
            var target = date.Value.Date;
            query = query.Where(a => a.AppointmentDate == target);
        }

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.HospitalId = hospitalId;
        ViewBag.Date = date?.ToString("yyyy-MM-dd");
        ViewBag.Hospitals = _context.TblHospitals.OrderBy(h => h.HospitalName).ToList();

        return View(query.OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentId).ToList());
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Patients = _context.TblPatients.OrderBy(p => p.PatientName).ToList();
        ViewBag.Doctors = _context.TblDoctors.Include(d => d.Hospital).Include(d => d.Specialization).OrderBy(d => d.DoctorName).ToList();
        ViewBag.Schedules = _context.TblSchedules.Where(s => s.IsAvailable).Select(s => s.ScheduleTime).Distinct().OrderBy(t => t).ToList();
        return View(new TblAppointment { AppointmentDate = DateTime.Today.AddDays(1), AppointmentStatus = "Chờ xác nhận" });
    }

    [HttpPost]
    public async Task<IActionResult> Create(TblAppointment model)
    {
        if (model.PatientId <= 0 || model.DoctorId <= 0 || string.IsNullOrWhiteSpace(model.AppointmentTime))
        {
            TempData["Error"] = "Vui lòng chọn đầy đủ bệnh nhân, bác sĩ và khung giờ hẹn!";
            return RedirectToAction("Create");
        }

        bool conflict = _context.TblAppointments.Any(a =>
            a.DoctorId == model.DoctorId &&
            a.AppointmentDate == model.AppointmentDate.Date &&
            a.AppointmentTime == model.AppointmentTime &&
            a.AppointmentStatus != "Đã hủy");

        if (conflict)
        {
            TempData["Error"] = "Bác sĩ đã có lịch hẹn khác trong khung giờ này!";
            return RedirectToAction("Create");
        }

        var doctor = _context.TblDoctors.Find(model.DoctorId);
        var patient = _context.TblPatients.Include(p => p.User).FirstOrDefault(p => p.PatientId == model.PatientId);
        if (doctor == null || patient == null) return NotFound();

        model.HospitalId = doctor.HospitalId;
        model.SpecializationsId = doctor.SpecializationsId;
        model.AppointmentDate = model.AppointmentDate.Date;
        model.AppointmentStatus = string.IsNullOrWhiteSpace(model.AppointmentStatus) ? "Chờ xác nhận" : model.AppointmentStatus;
        model.CreatedAt = DateTime.Now;

        _context.TblAppointments.Add(model);
        _context.SaveChanges();

        _notificationService.CreateNotification(
            patient.UserId,
            "Lịch hẹn mới được tạo bởi Quản trị viên",
            $"Lịch hẹn #{model.AppointmentId} với {doctor.DoctorName} vào ngày {model.AppointmentDate:dd/MM/yyyy} ({model.AppointmentTime}) - Trạng thái: {model.AppointmentStatus}.",
            model.AppointmentId);

        _notificationService.CreateNotification(
            doctor.UserId,
            "Lịch hẹn mới từ Quản trị viên",
            $"Quản trị viên vừa tạo lịch hẹn #{model.AppointmentId} cho bệnh nhân {patient.PatientName} vào ngày {model.AppointmentDate:dd/MM/yyyy} ({model.AppointmentTime}).",
            model.AppointmentId);

        if (patient.User != null)
        {
            await _emailService.SendEmailAsync(
                patient.User.Email,
                "Thông báo lịch hẹn mới - Klinik Vinh",
                $"<p>Lịch hẹn #{model.AppointmentId} với <strong>{doctor.DoctorName}</strong> ngày {model.AppointmentDate:dd/MM/yyyy} ({model.AppointmentTime}) đã được tạo.</p>");
        }

        TempData["Success"] = $"Đã tạo lịch hẹn #{model.AppointmentId} thành công!";
        return RedirectToAction("Index");
    }

    public IActionResult Details(int id)
    {
        var appointment = _context.TblAppointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .FirstOrDefault(a => a.AppointmentId == id);

        if (appointment == null) return NotFound();
        ViewBag.Doctors = _context.TblDoctors.OrderBy(d => d.DoctorName).ToList();
        return View(appointment);
    }

    [HttpPost]
    public async Task<IActionResult> Update(int id, int doctorId, DateTime appointmentDate, string appointmentTime, string appointmentStatus, string? cancelReason)
    {
        var appointment = _context.TblAppointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .FirstOrDefault(a => a.AppointmentId == id);

        if (appointment == null) return NotFound();

        if (appointmentStatus == "Đã hủy" && string.IsNullOrWhiteSpace(cancelReason))
        {
            TempData["Error"] = "Vui lòng nhập lý do khi hủy lịch hẹn!";
            return RedirectToAction("Details", new { id });
        }

        if (appointmentStatus != "Đã hủy")
        {
            bool conflict = _context.TblAppointments.Any(a =>
                a.AppointmentId != id &&
                a.DoctorId == doctorId &&
                a.AppointmentDate == appointmentDate.Date &&
                a.AppointmentTime == appointmentTime &&
                a.AppointmentStatus != "Đã hủy");

            if (conflict)
            {
                TempData["Error"] = "Khung giờ điều chỉnh đã bị trùng với lịch hẹn khác của bác sĩ!";
                return RedirectToAction("Details", new { id });
            }
        }

        var doctor = _context.TblDoctors.Include(d => d.Hospital).Include(d => d.Specialization).FirstOrDefault(d => d.DoctorId == doctorId);
        if (doctor == null) return NotFound();

        appointment.DoctorId = doctorId;
        appointment.HospitalId = doctor.HospitalId;
        appointment.SpecializationsId = doctor.SpecializationsId;
        appointment.Hospital = doctor.Hospital;
        appointment.Specialization = doctor.Specialization;
        appointment.AppointmentDate = appointmentDate.Date;
        appointment.AppointmentTime = appointmentTime;
        appointment.AppointmentStatus = appointmentStatus;
        appointment.CancelReason = appointmentStatus == "Đã hủy" ? cancelReason?.Trim() : null;

        if (appointmentStatus == "Đã xác nhận" || appointmentStatus == "Đã khám")
        {
            if (string.IsNullOrWhiteSpace(appointment.CheckinCode))
            {
                appointment.CheckinCode = AppointmentWorkflowHelper.GenerateCheckinCode(appointment.AppointmentId, appointment.AppointmentDate);
            }
            if (string.IsNullOrWhiteSpace(appointment.RoomInfo))
            {
                appointment.RoomInfo = AppointmentWorkflowHelper.BuildDefaultRoomInfo(appointment, doctor);
            }
        }

        _context.SaveChanges();

        if (appointment.Patient?.User != null)
        {
            if (appointmentStatus == "Đã xác nhận")
            {
                string msg = AppointmentWorkflowHelper.BuildConfirmationNotificationMessage(appointment, doctor.DoctorName);
                string html = AppointmentWorkflowHelper.BuildConfirmationInstructionHtml(appointment, doctor.DoctorName);
                _notificationService.CreateNotification(appointment.Patient.UserId, $"Lịch hẹn #{appointment.AppointmentId} đã xác nhận — Mã khám {appointment.CheckinCode}", msg, appointment.AppointmentId);
                await _emailService.SendEmailAsync(appointment.Patient.User.Email, $"Lịch hẹn #{appointment.AppointmentId} đã xác nhận - Klinik Vinh", html);
            }
            else
            {
                string msg = $"Quản trị viên đã cập nhật lịch hẹn #{appointment.AppointmentId} ({appointment.AppointmentDate:dd/MM/yyyy} - {appointment.AppointmentTime}) sang trạng thái: {appointment.AppointmentStatus}.";
                _notificationService.CreateNotification(appointment.Patient.UserId, "Cập nhật lịch hẹn từ Quản trị viên", msg, appointment.AppointmentId);
                await _emailService.SendEmailAsync(appointment.Patient.User.Email, "Cập nhật lịch hẹn - Klinik Vinh", $"<p>{msg}</p>");
            }
        }

        _notificationService.CreateNotification(
            doctor.UserId,
            "Điều chỉnh lịch hẹn từ Quản trị viên",
            $"Lịch hẹn #{appointment.AppointmentId} ngày {appointment.AppointmentDate:dd/MM/yyyy} ({appointment.AppointmentTime}) hiện ở trạng thái: {appointment.AppointmentStatus}.",
            appointment.AppointmentId);

        TempData["Success"] = $"Đã cập nhật lịch hẹn #{id} thành công!";
        return RedirectToAction("Details", new { id });
    }
}
