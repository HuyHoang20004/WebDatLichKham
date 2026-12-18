using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Models;
using WebDatLichKham.ViewModel;

namespace WebDatLichKham.Controllers;

[Authorize(Roles = "2")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class PatientProfileController : Controller
{
    private readonly ApplicationDbContext _context;

    public PatientProfileController(ApplicationDbContext context)
    {
        _context = context;
    }

    private (TblUser? user, TblPatient? patient, TblHealth? health) GetCurrentPatientData()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = _context.TblUsers.Find(userId);
        var patient = _context.TblPatients
            .Include(p => p.TblHealths)
            .FirstOrDefault(p => p.UserId == userId);

        if (patient == null && user != null)
        {
            patient = new TblPatient { UserId = user.UserId, PatientName = user.UserName };
            _context.TblPatients.Add(patient);
            _context.SaveChanges();
        }

        var health = patient?.TblHealths.OrderByDescending(h => h.UpdatedAt).FirstOrDefault();
        return (user, patient, health);
    }

    private PatientProfileViewModel BuildProfileViewModel(TblUser user, TblPatient patient, TblHealth? health, bool includeRecords)
    {
        var vm = new PatientProfileViewModel
        {
            PatientId = patient.PatientId,
            UserId = user.UserId,
            PatientName = patient.PatientName,
            Email = user.Email,
            PaAddress = patient.PaAddress,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender,
            PhoneNumber = patient.PhoneNumber,
            PaImg = patient.PaImg,
            LateCancelCount = patient.LateCancelCount,
            Age = health?.Age,
            Weight = health?.Weight,
            Height = health?.Height,
            ExaminationHistory = health?.ExaminationHistory
        };

        if (includeRecords)
        {
            vm.MedicalRecords = _context.TblMedicalRecords
                .Include(r => r.Doctor)
                .Include(r => r.Appointment).ThenInclude(a => a.Hospital)
                .Include(r => r.Appointment).ThenInclude(a => a.Specialization)
                .Where(r => r.PatientId == patient.PatientId)
                .OrderByDescending(r => r.CreatedAt)
                .ToList();
        }

        return vm;
    }

    public IActionResult Index()
    {
        var (user, patient, health) = GetCurrentPatientData();
        if (user == null || patient == null) return RedirectToAction("Login", "Account");

        return View(BuildProfileViewModel(user, patient, health, includeRecords: true));
    }

    public IActionResult MedicalRecordDetails(int id)
    {
        var (user, patient, _) = GetCurrentPatientData();
        if (user == null || patient == null) return RedirectToAction("Login", "Account");

        var record = _context.TblMedicalRecords
            .Include(r => r.Doctor)
            .Include(r => r.Patient)
            .Include(r => r.Appointment).ThenInclude(a => a.Hospital)
            .Include(r => r.Appointment).ThenInclude(a => a.Specialization)
            .FirstOrDefault(r => r.RecordId == id && r.PatientId == patient.PatientId);

        if (record == null) return NotFound();
        return View(record);
    }

    [HttpGet]
    public IActionResult Edit()
    {
        var (user, patient, health) = GetCurrentPatientData();
        if (user == null || patient == null) return RedirectToAction("Login", "Account");

        return View(BuildProfileViewModel(user, patient, health, includeRecords: false));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(PatientProfileViewModel model, IFormFile? avatarFile)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = _context.TblUsers.Find(userId);
        var patient = _context.TblPatients.Include(p => p.TblHealths).FirstOrDefault(p => p.UserId == userId);

        if (user == null || patient == null) return NotFound();

        if (avatarFile != null && avatarFile.Length > 0)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "patients");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(avatarFile.FileName);
            using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            avatarFile.CopyTo(stream);
            patient.PaImg = "/uploads/patients/" + fileName;
        }

        patient.PatientName = model.PatientName.Trim();
        patient.PaAddress = model.PaAddress?.Trim();
        patient.DateOfBirth = model.DateOfBirth;
        patient.Gender = model.Gender;
        patient.PhoneNumber = model.PhoneNumber?.Trim();
        user.UserName = patient.PatientName;

        var health = patient.TblHealths.OrderByDescending(h => h.UpdatedAt).FirstOrDefault();
        if (health == null)
        {
            health = new TblHealth { PatientId = patient.PatientId };
            _context.TblHealths.Add(health);
        }

        health.Age = model.Age;
        health.Weight = model.Weight;
        health.Height = model.Height;
        health.ExaminationHistory = model.ExaminationHistory;
        health.UpdatedAt = DateTime.Now;

        _context.SaveChanges();

        // Cập nhật lại Claim Name trong Cookie để thanh điều hướng khớp ngay với DB
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.RoleId.ToString())
        };
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        TempData["Success"] = "Cập nhật hồ sơ cá nhân và chỉ số sức khỏe thành công!";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View();
    }

    [HttpPost]
    public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = _context.TblUsers.Find(userId);
        if (user == null) return NotFound();

        if (user.PasswordHash != currentPassword)
        {
            ViewBag.Error = "Mật khẩu hiện tại không chính xác!";
            return View();
        }
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            ViewBag.Error = "Mật khẩu mới phải có ít nhất 6 ký tự!";
            return View();
        }
        if (newPassword != confirmPassword)
        {
            ViewBag.Error = "Xác nhận mật khẩu mới không khớp!";
            return View();
        }

        user.PasswordHash = newPassword;
        _context.SaveChanges();

        TempData["Success"] = "Đổi mật khẩu thành công!";
        return RedirectToAction("Index");
    }
}
