using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;
using WebDatLichKham.Models;
using WebDatLichKham.Services;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class AdminDoctorController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly EmailService _emailService;

    public AdminDoctorController(ApplicationDbContext context, EmailService emailService)
    {
        _context = context;
        _emailService = emailService;
    }

    public IActionResult Index(string? search, int? specializationId, int? hospitalId)
    {
        var query = _context.TblDoctors
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .Include(d => d.Hospital)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(d => d.DoctorName.Contains(search) || (d.Department != null && d.Department.Contains(search)));
        }
        if (specializationId.HasValue)
        {
            query = query.Where(d => d.SpecializationsId == specializationId.Value);
        }
        if (hospitalId.HasValue)
        {
            query = query.Where(d => d.HospitalId == hospitalId.Value);
        }

        ViewBag.Search = search;
        ViewBag.SpecializationId = specializationId;
        ViewBag.HospitalId = hospitalId;
        ViewBag.Specializations = _context.TblSpecializations.ToList();
        ViewBag.Hospitals = _context.TblHospitals.ToList();

        return View(query.OrderByDescending(d => d.DoctorId).ToList());
    }

    [HttpGet]
    public IActionResult Save(int? id)
    {
        ViewBag.Specializations = _context.TblSpecializations.ToList();
        ViewBag.Hospitals = _context.TblHospitals.ToList();

        if (id == null || id == 0)
        {
            ViewBag.DoctorEmail = "";
            return View(new TblDoctor());
        }

        var doctor = _context.TblDoctors.Include(d => d.User).FirstOrDefault(d => d.DoctorId == id);
        if (doctor == null) return NotFound();

        ViewBag.DoctorEmail = doctor.User?.Email ?? "";
        return View(doctor);
    }

    [HttpPost]
    public async Task<IActionResult> Save(TblDoctor model, string email, string? password, IFormFile? imageFile)
    {
        string? uploadedPath = null;
        if (imageFile != null && imageFile.Length > 0)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "doctors");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(imageFile.FileName);
            using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            imageFile.CopyTo(stream);
            uploadedPath = "/uploads/doctors/" + fileName;
        }

        if (model.DoctorId == 0)
        {
            var cleanEmail = email?.Trim() ?? "";
            if (string.IsNullOrEmpty(cleanEmail) || _context.TblUsers.Any(u => u.Email == cleanEmail))
            {
                TempData["Error"] = "Email không hợp lệ hoặc đã tồn tại trong hệ thống!";
                return RedirectToAction("Save", new { id = 0 });
            }

            var pwd = string.IsNullOrWhiteSpace(password) ? "123456" : password;
            var user = new TblUser
            {
                RoleId = 3, // Doctor
                UserName = model.DoctorName,
                Email = cleanEmail,
                PasswordHash = pwd,
                Status = 1,
                CreatedAt = DateTime.Now
            };
            _context.TblUsers.Add(user);
            _context.SaveChanges();

            model.UserId = user.UserId;
            if (uploadedPath != null) model.Image = uploadedPath;
            _context.TblDoctors.Add(model);
            _context.SaveChanges();

            // Tạo khung giờ mặc định cho bác sĩ mới
            _context.TblSchedules.AddRange(
                new TblSchedule { DoctorId = model.DoctorId, ScheduleTime = "08:00 - 09:00", IsAvailable = true },
                new TblSchedule { DoctorId = model.DoctorId, ScheduleTime = "09:00 - 10:00", IsAvailable = true },
                new TblSchedule { DoctorId = model.DoctorId, ScheduleTime = "14:00 - 15:00", IsAvailable = true }
            );
            _context.SaveChanges();

            await _emailService.SendEmailAsync(
                cleanEmail,
                "Thông tin tài khoản Bác sĩ - Klinik Vinh",
                $"<p>Tài khoản bác sĩ <strong>{model.DoctorName}</strong> đã được tạo. Email: {cleanEmail} | Mật khẩu: {pwd}</p>");
        }
        else
        {
            var existing = _context.TblDoctors.Include(d => d.User).FirstOrDefault(d => d.DoctorId == model.DoctorId);
            if (existing == null) return NotFound();

            existing.DoctorName = model.DoctorName;
            existing.Department = model.Department;
            existing.ProfileDescription = model.ProfileDescription;
            existing.Experience = model.Experience;
            existing.Degree = model.Degree;
            existing.AwardsCertifications = model.AwardsCertifications;
            existing.SpecializationsId = model.SpecializationsId;
            existing.HospitalId = model.HospitalId;
            if (uploadedPath != null) existing.Image = uploadedPath;

            if (existing.User != null)
            {
                existing.User.UserName = model.DoctorName;
                if (!string.IsNullOrWhiteSpace(password))
                {
                    existing.User.PasswordHash = password;
                }
            }
            _context.SaveChanges();
        }

        TempData["Success"] = "Lưu thông tin bác sĩ thành công!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var doctor = _context.TblDoctors.Include(d => d.User).FirstOrDefault(d => d.DoctorId == id);
        if (doctor == null) return NotFound();

        if (_context.TblAppointments.Any(a => a.DoctorId == id) || _context.TblArticles.Any(a => a.DoctorId == id))
        {
            if (doctor.User != null)
            {
                doctor.User.Status = 0;
                _context.SaveChanges();
            }
            TempData["Success"] = "Bác sĩ đã có dữ liệu lịch hẹn hoặc bài viết nên hệ thống đã khóa tài khoản thay vì xóa cứng!";
            return RedirectToAction("Index");
        }

        var logs = _context.TblAccessLogs.Where(l => l.UserId == doctor.UserId).ToList();
        foreach (var l in logs)
        {
            l.UserId = null;
        }

        var user = doctor.User;
        _context.TblDoctors.Remove(doctor);
        if (user != null) _context.TblUsers.Remove(user);
        _context.SaveChanges();
        TempData["Success"] = "Đã xóa hồ sơ bác sĩ!";
        return RedirectToAction("Index");
    }
}
