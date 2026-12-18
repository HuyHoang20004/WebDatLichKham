using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Areas.Doctor.Controllers;

[Area("Doctor")]
[Authorize(Roles = "3")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProfileController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Index()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var doctor = _context.TblDoctors
            .Include(d => d.User)
            .Include(d => d.Hospital)
            .Include(d => d.Specialization)
            .FirstOrDefault(d => d.UserId == userId);

        if (doctor == null) return NotFound();
        ViewBag.Hospitals = _context.TblHospitals.ToList();
        ViewBag.Specializations = _context.TblSpecializations.ToList();
        return View(doctor);
    }

    [HttpPost]
    public async Task<IActionResult> Index(TblDoctor model, IFormFile? imageFile)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var doctor = _context.TblDoctors.Include(d => d.User).FirstOrDefault(d => d.UserId == userId);
        if (doctor == null) return NotFound();

        if (imageFile != null && imageFile.Length > 0)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "doctors");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(imageFile.FileName);
            using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            imageFile.CopyTo(stream);
            doctor.Image = "/uploads/doctors/" + fileName;
        }

        doctor.DoctorName = model.DoctorName.Trim();
        doctor.Department = model.Department?.Trim();
        doctor.ProfileDescription = model.ProfileDescription?.Trim();
        doctor.Experience = model.Experience?.Trim();
        doctor.Degree = model.Degree?.Trim();
        doctor.AwardsCertifications = model.AwardsCertifications?.Trim();
        doctor.HospitalId = model.HospitalId;
        doctor.SpecializationsId = model.SpecializationsId;

        if (doctor.User != null)
        {
            doctor.User.UserName = doctor.DoctorName;
        }

        _context.SaveChanges();

        if (doctor.User != null)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, doctor.User.UserId.ToString()),
                new Claim(ClaimTypes.Name, doctor.User.UserName),
                new Claim(ClaimTypes.Email, doctor.User.Email),
                new Claim(ClaimTypes.Role, doctor.User.RoleId.ToString())
            };
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        }

        TempData["Success"] = "Cập nhật hồ sơ bác sĩ thành công!";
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
            ViewBag.Error = "Mật khẩu mới phải từ 6 ký tự trở lên!";
            return View();
        }
        if (newPassword != confirmPassword)
        {
            ViewBag.Error = "Xác nhận mật khẩu không khớp!";
            return View();
        }

        user.PasswordHash = newPassword;
        _context.SaveChanges();
        TempData["Success"] = "Đổi mật khẩu thành công!";
        return RedirectToAction("Index");
    }
}
