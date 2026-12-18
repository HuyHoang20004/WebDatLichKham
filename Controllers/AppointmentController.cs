using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Helpers;
using WebDatLichKham.Models;
using WebDatLichKham.Services;
using WebDatLichKham.ViewModel;

namespace WebDatLichKham.Controllers;

[Authorize(Roles = "2")]
public class AppointmentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly NotificationService _notificationService;
    private readonly EmailService _emailService;

    public AppointmentController(
        ApplicationDbContext context,
        NotificationService notificationService,
        EmailService emailService)
    {
        _context = context;
        _notificationService = notificationService;
        _emailService = emailService;
    }

    private (TblUser? user, TblPatient? patient) GetCurrentPatient()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = _context.TblUsers.Find(userId);
        var patient = _context.TblPatients.FirstOrDefault(p => p.UserId == userId);

        if (patient == null && user != null)
        {
            patient = new TblPatient { UserId = user.UserId, PatientName = user.UserName };
            _context.TblPatients.Add(patient);
            _context.SaveChanges();
        }
        return (user, patient);
    }

    private List<string> ComputeAvailableSlots(int doctorId, DateTime date, int? excludeAppointmentId = null)
    {
        var targetDate = date.Date;

        var doctorSchedules = _context.TblSchedules
            .Where(s => s.DoctorId == doctorId && s.IsAvailable && (s.WorkDate == null || s.WorkDate == targetDate))
            .Select(s => s.ScheduleTime)
            .Distinct()
            .OrderBy(t => t)
            .ToList();

        if (doctorSchedules.Count == 0)
        {
            return new List<string>();
        }

        var bookedTimes = _context.TblAppointments
            .Where(a => a.DoctorId == doctorId &&
                        a.AppointmentDate == targetDate &&
                        a.AppointmentStatus != "Đã hủy" &&
                        (!excludeAppointmentId.HasValue || a.AppointmentId != excludeAppointmentId.Value))
            .Select(a => a.AppointmentTime)
            .ToHashSet();

        return doctorSchedules.Where(t => !bookedTimes.Contains(t)).ToList();
    }

    [HttpGet]
    public IActionResult Create(int? doctorId, int? hospitalId, int? specializationId)
    {
        var (user, patient) = GetCurrentPatient();
        if (user == null || patient == null) return RedirectToAction("Login", "Account");

        if (doctorId.HasValue)
        {
            var selectedDoc = _context.TblDoctors.Find(doctorId.Value);
            if (selectedDoc != null)
            {
                hospitalId ??= selectedDoc.HospitalId;
                specializationId ??= selectedDoc.SpecializationsId;
            }
        }

        var vm = new BookingViewModel
        {
            HospitalId = hospitalId,
            SpecializationsId = specializationId,
            DoctorId = doctorId ?? 0,
            AppointmentDate = DateTime.Today.AddDays(1),
            PatientName = patient.PatientName,
            PatientPhone = patient.PhoneNumber,
            PatientEmail = user.Email,
            Hospitals = _context.TblHospitals.OrderBy(h => h.HospitalName).ToList(),
            Specializations = _context.TblSpecializations.OrderBy(s => s.SpecializationName).ToList(),
            Doctors = _context.TblDoctors
                .Include(d => d.Hospital)
                .Include(d => d.Specialization)
                .Where(d => d.User.Status == 1)
                .OrderBy(d => d.DoctorName)
                .ToList()
        };

        if (vm.DoctorId > 0)
        {
            vm.AvailableSlots = ComputeAvailableSlots(vm.DoctorId, vm.AppointmentDate);
        }

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(BookingViewModel model)
    {
        var (user, patient) = GetCurrentPatient();
        if (user == null || patient == null) return RedirectToAction("Login", "Account");

        void ReloadLookups()
        {
            model.PatientName = patient.PatientName;
            model.PatientPhone = patient.PhoneNumber;
            model.PatientEmail = user.Email;
            model.Hospitals = _context.TblHospitals.OrderBy(h => h.HospitalName).ToList();
            model.Specializations = _context.TblSpecializations.OrderBy(s => s.SpecializationName).ToList();
            model.Doctors = _context.TblDoctors.Where(d => d.User.Status == 1).OrderBy(d => d.DoctorName).ToList();
            if (model.DoctorId > 0)
            {
                model.AvailableSlots = ComputeAvailableSlots(model.DoctorId, model.AppointmentDate);
            }
        }

        if (!ModelState.IsValid)
        {
            ReloadLookups();
            return View(model);
        }

        if (model.AppointmentDate.Date < DateTime.Today)
        {
            ModelState.AddModelError("AppointmentDate", "Ngày khám phải từ hôm nay trở đi.");
            ReloadLookups();
            return View(model);
        }

        var doctor = _context.TblDoctors.Find(model.DoctorId);
        if (doctor == null)
        {
            ModelState.AddModelError("DoctorId", "Bác sĩ được chọn không tồn tại.");
            ReloadLookups();
            return View(model);
        }

        var availableSlots = ComputeAvailableSlots(model.DoctorId, model.AppointmentDate);
        if (!availableSlots.Contains(model.AppointmentTime))
        {
            ModelState.AddModelError("AppointmentTime", "Khung giờ này đã được đặt hoặc bác sĩ không còn trống lịch. Vui lòng chọn giờ khác!");
            ReloadLookups();
            return View(model);
        }

        var appointment = new TblAppointment
        {
            PatientId = patient.PatientId,
            DoctorId = doctor.DoctorId,
            HospitalId = model.HospitalId ?? doctor.HospitalId,
            SpecializationsId = model.SpecializationsId ?? doctor.SpecializationsId,
            AppointmentDate = model.AppointmentDate.Date,
            AppointmentTime = model.AppointmentTime,
            AppointmentStatus = "Chờ xác nhận",
            AppDescribe = model.AppDescribe,
            CreatedAt = DateTime.Now
        };

        _context.TblAppointments.Add(appointment);
        _context.SaveChanges();

        _notificationService.CreateNotification(
            user.UserId,
            "Đặt lịch khám thành công",
            $"Lịch hẹn với {doctor.DoctorName} vào ngày {appointment.AppointmentDate:dd/MM/yyyy} ({appointment.AppointmentTime}) đang chờ xác nhận.",
            appointment.AppointmentId);

        _notificationService.CreateNotification(
            doctor.UserId,
            "Có lịch hẹn mới cần duyệt",
            $"Bệnh nhân {patient.PatientName} vừa đặt lịch khám ngày {appointment.AppointmentDate:dd/MM/yyyy} khung giờ {appointment.AppointmentTime}.",
            appointment.AppointmentId);

        await _emailService.SendEmailAsync(
            user.Email,
            "Xác nhận đặt lịch khám - Klinik Vinh",
            $"<p>Lịch hẹn #{appointment.AppointmentId} với <strong>{doctor.DoctorName}</strong> ngày {appointment.AppointmentDate:dd/MM/yyyy} ({appointment.AppointmentTime}) đã được ghi nhận.</p>");

        TempData["Success"] = "Đặt lịch khám thành công! Bạn có thể theo dõi trạng thái lịch hẹn bên dưới.";
        return RedirectToAction("MyHistory");
    }

    [HttpGet]
    public IActionResult GetDoctors(int? hospitalId, int? specializationId)
    {
        var query = _context.TblDoctors
            .Where(d => d.User.Status == 1)
            .AsQueryable();

        if (hospitalId.HasValue)
        {
            query = query.Where(d => d.HospitalId == hospitalId.Value);
        }
        if (specializationId.HasValue)
        {
            query = query.Where(d => d.SpecializationsId == specializationId.Value);
        }

        var doctors = query
            .OrderBy(d => d.DoctorName)
            .Select(d => new
            {
                d.DoctorId,
                d.DoctorName,
                d.HospitalId,
                d.SpecializationsId
            })
            .ToList();

        return Json(doctors);
    }

    [HttpGet]
    public IActionResult GetAvailableSlots(int doctorId, DateTime date, int? excludeAppointmentId = null)
    {
        var slots = ComputeAvailableSlots(doctorId, date, excludeAppointmentId);
        return Json(slots);
    }

    public IActionResult MyHistory(string? status)
    {
        var (_, patient) = GetCurrentPatient();
        if (patient == null) return RedirectToAction("Login", "Account");

        var query = _context.TblAppointments
            .Include(a => a.Doctor)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .Include(a => a.MedicalRecord)
            .Where(a => a.PatientId == patient.PatientId)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(a => a.AppointmentStatus == status);
        }

        ViewBag.Status = status;
        ViewBag.LateCancelCount = patient.LateCancelCount;
        return View(query.OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentId).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? cancelReason)
    {
        var (user, patient) = GetCurrentPatient();
        if (user == null || patient == null) return RedirectToAction("Login", "Account");

        var appointment = _context.TblAppointments
            .Include(a => a.Doctor)
            .FirstOrDefault(a => a.AppointmentId == id && a.PatientId == patient.PatientId);

        if (appointment == null) return NotFound();

        if (appointment.AppointmentStatus == "Đã khám" || appointment.AppointmentStatus == "Đã hủy")
        {
            TempData["Error"] = "Không thể hủy lịch hẹn đã hoàn thành hoặc đã hủy trước đó!";
            return RedirectToAction("MyHistory");
        }

        bool isLateCancel = AppointmentWorkflowHelper.IsLateCancellation(appointment, DateTime.Now);
        appointment.AppointmentStatus = "Đã hủy";
        appointment.CancelReason = string.IsNullOrWhiteSpace(cancelReason) ? "Bệnh nhân chủ động hủy lịch hẹn" : cancelReason.Trim();
        appointment.IsLateCancel = isLateCancel;

        if (isLateCancel)
        {
            patient.LateCancelCount += 1;
        }

        bool accountLocked = isLateCancel && patient.LateCancelCount > AppointmentWorkflowHelper.MaxAllowedLateCancels;
        if (accountLocked)
        {
            user.LockedUntil = DateTime.Now.AddDays(AppointmentWorkflowHelper.LockoutDays);
        }

        _context.SaveChanges();

        if (appointment.Doctor != null)
        {
            _notificationService.CreateNotification(
                appointment.Doctor.UserId,
                "Bệnh nhân đã hủy lịch hẹn",
                $"Bệnh nhân {patient.PatientName} đã hủy lịch hẹn #{appointment.AppointmentId} ngày {appointment.AppointmentDate:dd/MM/yyyy} ({appointment.AppointmentTime}).",
                appointment.AppointmentId);
        }

        if (accountLocked && user.LockedUntil.HasValue)
        {
            string lockMsg = $"Bạn đã hủy lịch hẹn sát giờ lần thứ {patient.LateCancelCount} (vượt quá 3 lần cho phép). Tài khoản của bạn đã bị khóa {AppointmentWorkflowHelper.LockoutDays} ngày đến {user.LockedUntil.Value:dd/MM/yyyy HH:mm}.";
            _notificationService.CreateNotification(user.UserId, "Tài khoản bị khóa 7 ngày do hủy lịch sát giờ", lockMsg, appointment.AppointmentId);
            _notificationService.LogAccess(user.UserId, $"Khóa tài khoản 7 ngày đến {user.LockedUntil.Value:dd/MM/yyyy HH:mm} do hủy lịch sát giờ lần {patient.LateCancelCount}", HttpContext.Connection.RemoteIpAddress?.ToString());

            await _emailService.SendEmailAsync(user.Email, "Thông báo khóa tài khoản 7 ngày - Klinik Vinh", $"<p>{lockMsg}</p>");
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            TempData["Error"] = lockMsg;
            return RedirectToAction("Login", "Account");
        }

        if (isLateCancel)
        {
            string warnMsg = $"CẢNH BÁO HỦY SÁT GIỜ (Lần {patient.LateCancelCount}/{AppointmentWorkflowHelper.MaxAllowedLateCancels}): Bạn vừa hủy lịch #{appointment.AppointmentId} quá sát giờ khám (dưới 24 giờ). Nếu hủy lịch sát giờ quá 3 lần, tài khoản của bạn sẽ bị khóa 7 ngày!";
            _notificationService.CreateNotification(user.UserId, $"Cảnh báo hủy lịch sát giờ (Lần {patient.LateCancelCount}/3)", warnMsg, appointment.AppointmentId);
            await _emailService.SendEmailAsync(user.Email, "Cảnh báo hủy lịch sát giờ - Klinik Vinh", $"<p>{warnMsg}</p>");

            TempData["Warning"] = warnMsg;
            return RedirectToAction("MyHistory");
        }

        _notificationService.CreateNotification(
            user.UserId,
            "Đã hủy lịch hẹn",
            $"Bạn đã hủy lịch hẹn #{appointment.AppointmentId} ngày {appointment.AppointmentDate:dd/MM/yyyy}.",
            appointment.AppointmentId);

        TempData["Success"] = "Đã hủy lịch hẹn thành công!";
        return RedirectToAction("MyHistory");
    }

    [HttpGet]
    public IActionResult Reschedule(int id)
    {
        var (_, patient) = GetCurrentPatient();
        if (patient == null) return RedirectToAction("Login", "Account");

        var appointment = _context.TblAppointments
            .Include(a => a.Doctor)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .FirstOrDefault(a => a.AppointmentId == id && a.PatientId == patient.PatientId);

        if (appointment == null) return NotFound();

        if (appointment.AppointmentStatus == "Đã khám" || appointment.AppointmentStatus == "Đã hủy")
        {
            TempData["Error"] = "Chỉ có thể thay đổi thời gian với lịch hẹn đang chờ hoặc đã xác nhận!";
            return RedirectToAction("MyHistory");
        }

        ViewBag.AvailableSlots = ComputeAvailableSlots(appointment.DoctorId, appointment.AppointmentDate, appointment.AppointmentId);
        return View(appointment);
    }

    [HttpPost]
    public IActionResult Reschedule(int id, DateTime newDate, string newTime)
    {
        var (user, patient) = GetCurrentPatient();
        if (user == null || patient == null) return RedirectToAction("Login", "Account");

        var appointment = _context.TblAppointments
            .Include(a => a.Doctor)
            .FirstOrDefault(a => a.AppointmentId == id && a.PatientId == patient.PatientId);

        if (appointment == null) return NotFound();

        if (newDate.Date < DateTime.Today)
        {
            TempData["Error"] = "Ngày hẹn mới không hợp lệ!";
            return RedirectToAction("Reschedule", new { id });
        }

        var availableSlots = ComputeAvailableSlots(appointment.DoctorId, newDate.Date, appointment.AppointmentId);
        if (!availableSlots.Contains(newTime))
        {
            TempData["Error"] = "Khung giờ mới đã có người đặt hoặc bác sĩ không làm việc!";
            return RedirectToAction("Reschedule", new { id });
        }

        appointment.AppointmentDate = newDate.Date;
        appointment.AppointmentTime = newTime;
        appointment.AppointmentStatus = "Chờ xác nhận";
        appointment.CheckinCode = null;
        appointment.RoomInfo = null;
        _context.SaveChanges();

        _notificationService.CreateNotification(
            user.UserId,
            "Thay đổi lịch hẹn thành công",
            $"Lịch hẹn #{appointment.AppointmentId} đã được dời sang ngày {newDate:dd/MM/yyyy} lúc {newTime}.",
            appointment.AppointmentId);

        if (appointment.Doctor != null)
        {
            _notificationService.CreateNotification(
                appointment.Doctor.UserId,
                "Bệnh nhân đổi giờ khám",
                $"Bệnh nhân {patient.PatientName} đã đổi lịch hẹn #{appointment.AppointmentId} sang ngày {newDate:dd/MM/yyyy} ({newTime}).",
                appointment.AppointmentId);
        }

        TempData["Success"] = "Đã cập nhật thời gian lịch hẹn mới!";
        return RedirectToAction("MyHistory");
    }
}
