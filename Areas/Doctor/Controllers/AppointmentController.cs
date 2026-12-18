using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Helpers;
using WebDatLichKham.Models;
using WebDatLichKham.Services;

namespace WebDatLichKham.Areas.Doctor.Controllers;

[Area("Doctor")]
[Authorize(Roles = "3")]
public class AppointmentController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly NotificationService _notificationService;
    private readonly EmailService _emailService;
    private readonly IWebHostEnvironment _env;

    public AppointmentController(
        ApplicationDbContext context,
        NotificationService notificationService,
        EmailService emailService,
        IWebHostEnvironment env)
    {
        _context = context;
        _notificationService = notificationService;
        _emailService = emailService;
        _env = env;
    }

    private TblDoctor? GetCurrentDoctor()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return _context.TblDoctors.FirstOrDefault(d => d.UserId == userId);
    }

    public IActionResult Index(string? filterType, string? status, DateTime? date, string? search)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        _notificationService.EnsureUpcomingAppointmentReminders(doctor.UserId);

        var query = _context.TblAppointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .Include(a => a.MedicalRecord)
            .Where(a => a.DoctorId == doctor.DoctorId)
            .AsQueryable();

        var baseDate = (date ?? DateTime.Today).Date;
        if (filterType == "day")
        {
            query = query.Where(a => a.AppointmentDate == baseDate);
        }
        else if (filterType == "week")
        {
            int diff = (7 + (baseDate.DayOfWeek - DayOfWeek.Monday)) % 7;
            var weekStart = baseDate.AddDays(-diff);
            var weekEnd = weekStart.AddDays(6);
            query = query.Where(a => a.AppointmentDate >= weekStart && a.AppointmentDate <= weekEnd);
        }
        else if (filterType == "month")
        {
            query = query.Where(a => a.AppointmentDate.Year == baseDate.Year && a.AppointmentDate.Month == baseDate.Month);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(a => a.AppointmentStatus == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim();
            query = query.Where(a =>
                a.Patient.PatientName.Contains(kw) ||
                (a.Patient.PhoneNumber != null && a.Patient.PhoneNumber.Contains(kw)) ||
                a.AppointmentId.ToString() == kw);
        }

        ViewBag.FilterType = filterType ?? "all";
        ViewBag.Status = status;
        ViewBag.Date = baseDate.ToString("yyyy-MM-dd");
        ViewBag.Search = search;

        var list = query.OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).ToList();
        return View(list);
    }

    public IActionResult Details(int id)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        var appointment = _context.TblAppointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Patient).ThenInclude(p => p.TblHealths)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .Include(a => a.MedicalRecord)
            .FirstOrDefault(a => a.AppointmentId == id && a.DoctorId == doctor.DoctorId);

        if (appointment == null) return NotFound();
        ViewBag.SuggestedRoomInfo = appointment.RoomInfo ?? AppointmentWorkflowHelper.BuildDefaultRoomInfo(appointment, doctor);
        return View(appointment);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, string status, string? cancelReason, string? roomInfo)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        var allowed = new[] { "Chờ xác nhận", "Đã xác nhận", "Đã khám", "Đã hủy" };
        if (!allowed.Contains(status))
        {
            TempData["Error"] = "Trạng thái cập nhật không hợp lệ!";
            return RedirectToAction("Details", new { id });
        }

        var appointment = _context.TblAppointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .FirstOrDefault(a => a.AppointmentId == id && a.DoctorId == doctor.DoctorId);

        if (appointment == null) return NotFound();

        if (status == "Đã hủy" && string.IsNullOrWhiteSpace(cancelReason))
        {
            TempData["Error"] = "Khi từ chối hoặc hủy lịch hẹn, bác sĩ bắt buộc phải nhập lý do để thông báo cho bệnh nhân!";
            return RedirectToAction("Details", new { id });
        }

        appointment.AppointmentStatus = status;
        if (status == "Đã hủy")
        {
            appointment.CancelReason = cancelReason!.Trim();
        }
        else
        {
            appointment.CancelReason = null;
        }

        if (status == "Đã xác nhận" || status == "Đã khám")
        {
            if (string.IsNullOrWhiteSpace(appointment.CheckinCode))
            {
                appointment.CheckinCode = AppointmentWorkflowHelper.GenerateCheckinCode(appointment.AppointmentId, appointment.AppointmentDate);
            }
            appointment.RoomInfo = !string.IsNullOrWhiteSpace(roomInfo)
                ? roomInfo.Trim()
                : (string.IsNullOrWhiteSpace(appointment.RoomInfo)
                    ? AppointmentWorkflowHelper.BuildDefaultRoomInfo(appointment, doctor)
                    : appointment.RoomInfo);
        }

        _context.SaveChanges();

        if (appointment.Patient?.User != null)
        {
            string title = status switch
            {
                "Đã xác nhận" => $"Lịch hẹn #{appointment.AppointmentId} đã được xác nhận — Mã khám {appointment.CheckinCode}",
                "Đã khám" => "Buổi khám đã hoàn tất",
                "Đã hủy" => "Lịch hẹn bị từ chối / hủy",
                _ => "Cập nhật trạng thái lịch hẹn"
            };

            string msg;
            string emailBody;

            if (status == "Đã xác nhận")
            {
                msg = AppointmentWorkflowHelper.BuildConfirmationNotificationMessage(appointment, doctor.DoctorName);
                emailBody = AppointmentWorkflowHelper.BuildConfirmationInstructionHtml(appointment, doctor.DoctorName);
            }
            else if (status == "Đã hủy")
            {
                msg = $"Bác sĩ {doctor.DoctorName} đã hủy lịch hẹn #{appointment.AppointmentId} ngày {appointment.AppointmentDate:dd/MM/yyyy}. Lý do: {appointment.CancelReason}";
                emailBody = $"<p>{msg}</p>";
            }
            else if (status == "Đã khám")
            {
                msg = $"Bác sĩ {doctor.DoctorName} đã cập nhật lịch hẹn #{appointment.AppointmentId} sang trạng thái Đã khám. Vui lòng kiểm tra hồ sơ bệnh án trong mục Hồ sơ cá nhân khi bác sĩ hoàn tất đẩy bệnh án.";
                emailBody = $"<p>{msg}</p>";
            }
            else
            {
                msg = $"Bác sĩ {doctor.DoctorName} đã cập nhật lịch hẹn #{appointment.AppointmentId} ngày {appointment.AppointmentDate:dd/MM/yyyy} ({appointment.AppointmentTime}) sang trạng thái: {status}.";
                emailBody = $"<p>{msg}</p>";
            }

            _notificationService.CreateNotification(appointment.Patient.UserId, title, msg, appointment.AppointmentId);

            await _emailService.SendEmailAsync(
                appointment.Patient.User.Email,
                $"{title} - Klinik Vinh",
                emailBody);
        }

        TempData["Success"] = status == "Đã xác nhận"
            ? $"Đã xác nhận lịch hẹn #{id}! Mã số khám {appointment.CheckinCode} và hướng dẫn phòng khám đã được gửi cho bệnh nhân."
            : $"Đã cập nhật trạng thái lịch hẹn #{id} thành '{status}'!";
        return RedirectToAction("Details", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> PushMedicalRecord(
        int id,
        string diagnosis,
        string? symptoms,
        string? clinicalExamination,
        string? testResults,
        string? prescription,
        string? doctorAdvice,
        DateTime? followUpDate,
        IFormFile? attachmentFile)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        if (string.IsNullOrWhiteSpace(diagnosis))
        {
            TempData["Error"] = "Vui lòng nhập chẩn đoán bệnh trước khi đẩy hồ sơ bệnh án lên hệ thống!";
            return RedirectToAction("Details", new { id });
        }

        var appointment = _context.TblAppointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Patient).ThenInclude(p => p.TblHealths)
            .Include(a => a.MedicalRecord)
            .Include(a => a.Hospital)
            .Include(a => a.Specialization)
            .FirstOrDefault(a => a.AppointmentId == id && a.DoctorId == doctor.DoctorId);

        if (appointment == null) return NotFound();

        string? uploadedUrl = appointment.MedicalRecord?.AttachmentUrl;
        if (attachmentFile != null && attachmentFile.Length > 0)
        {
            var ext = Path.GetExtension(attachmentFile.FileName).ToLowerInvariant();
            var allowedExts = new[] { ".pdf", ".jpg", ".jpeg", ".png", ".doc", ".docx" };
            if (!allowedExts.Contains(ext))
            {
                TempData["Error"] = "Định dạng file bệnh án không hợp lệ (chỉ hỗ trợ PDF, JPG, PNG, DOC, DOCX)!";
                return RedirectToAction("Details", new { id });
            }

            var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "medical_records");
            Directory.CreateDirectory(uploadDir);
            var fileName = $"record_{appointment.AppointmentId}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
            var fullPath = Path.Combine(uploadDir, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await attachmentFile.CopyToAsync(stream);
            }
            uploadedUrl = $"/uploads/medical_records/{fileName}";
        }

        var record = appointment.MedicalRecord;
        bool isNewRecord = record == null;
        if (record == null)
        {
            record = new TblMedicalRecord
            {
                AppointmentId = appointment.AppointmentId,
                PatientId = appointment.PatientId,
                DoctorId = doctor.DoctorId,
                RecordCode = AppointmentWorkflowHelper.GenerateRecordCode(appointment.AppointmentId, appointment.AppointmentDate),
                CreatedAt = DateTime.Now
            };
            _context.TblMedicalRecords.Add(record);
        }

        record.Diagnosis = diagnosis.Trim();
        record.Symptoms = string.IsNullOrWhiteSpace(symptoms) ? appointment.AppDescribe : symptoms.Trim();
        record.ClinicalExamination = clinicalExamination?.Trim();
        record.TestResults = testResults?.Trim();
        record.Prescription = prescription?.Trim();
        record.DoctorAdvice = doctorAdvice?.Trim();
        record.AttachmentUrl = uploadedUrl;
        record.FollowUpDate = followUpDate?.Date;
        record.UpdatedAt = DateTime.Now;

        // Cập nhật trạng thái Đã khám & đồng bộ ghi chú/tiền sử khám
        appointment.AppointmentStatus = "Đã khám";
        appointment.CancelReason = null;
        if (string.IsNullOrWhiteSpace(appointment.CheckinCode))
        {
            appointment.CheckinCode = AppointmentWorkflowHelper.GenerateCheckinCode(appointment.AppointmentId, appointment.AppointmentDate);
        }
        if (string.IsNullOrWhiteSpace(appointment.RoomInfo))
        {
            appointment.RoomInfo = AppointmentWorkflowHelper.BuildDefaultRoomInfo(appointment, doctor);
        }
        appointment.DoctorNote = string.IsNullOrWhiteSpace(doctorAdvice)
            ? $"Chẩn đoán: {record.Diagnosis}"
            : $"Chẩn đoán: {record.Diagnosis} | Lời dặn: {doctorAdvice.Trim()}";
        appointment.FollowUpDate = followUpDate?.Date;

        if (appointment.Patient != null)
        {
            var health = appointment.Patient.TblHealths.OrderByDescending(h => h.UpdatedAt).FirstOrDefault();
            if (health == null)
            {
                health = new TblHealth { PatientId = appointment.PatientId };
                _context.TblHealths.Add(health);
            }
            string entry = $"[{appointment.AppointmentDate:dd/MM/yyyy} - {doctor.DoctorName} - {record.RecordCode}]: {record.Diagnosis}";
            if (string.IsNullOrWhiteSpace(health.ExaminationHistory))
                health.ExaminationHistory = entry;
            else if (!health.ExaminationHistory.Contains(entry))
                health.ExaminationHistory = entry + "\n" + health.ExaminationHistory;
            health.UpdatedAt = DateTime.Now;
        }

        _context.SaveChanges();

        if (appointment.Patient?.User != null)
        {
            string followText = followUpDate.HasValue ? $" Hẹn tái khám: {followUpDate.Value:dd/MM/yyyy}." : "";
            string msg = $"Bác sĩ {doctor.DoctorName} đã hoàn tất khám và đẩy Hồ sơ bệnh án ({record.RecordCode}) cho lịch hẹn #{appointment.AppointmentId}. Chẩn đoán: {record.Diagnosis}.{followText} Vui lòng truy cập Hồ sơ cá nhân -> Hồ sơ bệnh án để xem chi tiết.";
            _notificationService.CreateNotification(
                appointment.Patient.UserId,
                $"Hồ sơ bệnh án {record.RecordCode} đã sẵn sàng",
                msg,
                appointment.AppointmentId);

            await _emailService.SendEmailAsync(
                appointment.Patient.User.Email,
                $"Hồ sơ bệnh án {record.RecordCode} - Klinik Vinh",
                $"<p>{msg}</p>");
        }

        TempData["Success"] = isNewRecord
            ? $"Đã chuyển trạng thái lịch #{id} sang 'Đã khám' và đẩy Hồ sơ bệnh án {record.RecordCode} lên hệ thống!"
            : $"Đã cập nhật Hồ sơ bệnh án {record.RecordCode} cho lịch hẹn #{id}!";
        return RedirectToAction("Details", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> SaveNote(int id, string doctorNote, DateTime? followUpDate)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        if (string.IsNullOrWhiteSpace(doctorNote))
        {
            TempData["Error"] = "Nội dung ghi chú không được để trống!";
            return RedirectToAction("Details", new { id });
        }

        var appointment = _context.TblAppointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Patient).ThenInclude(p => p.TblHealths)
            .FirstOrDefault(a => a.AppointmentId == id && a.DoctorId == doctor.DoctorId);

        if (appointment == null) return NotFound();

        appointment.DoctorNote = doctorNote.Trim();
        appointment.FollowUpDate = followUpDate?.Date;

        // Cập nhật tóm tắt vào hồ sơ sức khỏe bệnh nhân (tblHealths)
        if (appointment.Patient != null)
        {
            var health = appointment.Patient.TblHealths.OrderByDescending(h => h.UpdatedAt).FirstOrDefault();
            if (health == null)
            {
                health = new TblHealth { PatientId = appointment.PatientId };
                _context.TblHealths.Add(health);
            }
            string entry = $"[{appointment.AppointmentDate:dd/MM/yyyy} - {doctor.DoctorName}]: {appointment.DoctorNote}";
            if (string.IsNullOrWhiteSpace(health.ExaminationHistory))
                health.ExaminationHistory = entry;
            else if (!health.ExaminationHistory.Contains(entry))
                health.ExaminationHistory = entry + "\n" + health.ExaminationHistory;
            health.UpdatedAt = DateTime.Now;
        }

        _context.SaveChanges();

        if (appointment.Patient?.User != null)
        {
            string followText = followUpDate.HasValue ? $" Hẹn tái khám ngày {followUpDate.Value:dd/MM/yyyy}." : "";
            string msg = $"Bác sĩ {doctor.DoctorName} đã cập nhật ghi chú y khoa cho lịch hẹn #{appointment.AppointmentId}.{followText}";
            _notificationService.CreateNotification(appointment.Patient.UserId, "Cập nhật ghi chú cuộc hẹn", msg, appointment.AppointmentId);

            await _emailService.SendEmailAsync(
                appointment.Patient.User.Email,
                "Thông báo ghi chú khám bệnh - Klinik Vinh",
                $"<p>{msg}</p><p><strong>Ghi chú:</strong> {appointment.DoctorNote}</p>");
        }

        TempData["Success"] = "Đã lưu ghi chú cuộc hẹn và cập nhật hồ sơ sức khỏe bệnh nhân!";
        return RedirectToAction("Details", new { id });
    }

    [HttpPost]
    public IActionResult DeleteNote(int id)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        var appointment = _context.TblAppointments.FirstOrDefault(a => a.AppointmentId == id && a.DoctorId == doctor.DoctorId);
        if (appointment == null) return NotFound();

        appointment.DoctorNote = null;
        appointment.FollowUpDate = null;
        _context.SaveChanges();

        TempData["Success"] = "Đã xóa ghi chú cuộc hẹn!";
        return RedirectToAction("Details", new { id });
    }
}
