using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Models;
using WebDatLichKham.Services;
using WebDatLichKham.ViewModel;

namespace WebDatLichKham.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly EmailService _emailService;
    private readonly NotificationService _notificationService;

    public AccountController(
        ApplicationDbContext context,
        EmailService emailService,
        NotificationService notificationService)
    {
        _context = context;
        _emailService = emailService;
        _notificationService = notificationService;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ViewBag.Error = "Vui lòng nhập đầy đủ Email và Mật khẩu!";
            return View();
        }

        var user = _context.TblUsers.FirstOrDefault(u => u.Email == email.Trim() && u.PasswordHash == password);
        if (user == null)
        {
            ViewBag.Error = "Email hoặc mật khẩu không chính xác!";
            return View();
        }

        if (user.Status == 0)
        {
            ViewBag.Error = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên!";
            return View();
        }

        if (user.LockedUntil.HasValue)
        {
            if (user.LockedUntil.Value > DateTime.Now)
            {
                ViewBag.Error = $"Tài khoản của bạn đang bị tạm khóa 7 ngày (đến {user.LockedUntil.Value:dd/MM/yyyy HH:mm}) do hủy lịch hẹn sát giờ quá 3 lần!";
                return View();
            }

            user.LockedUntil = null;
            var unlockedPatient = _context.TblPatients.FirstOrDefault(p => p.UserId == user.UserId);
            if (unlockedPatient != null && unlockedPatient.LateCancelCount > 3)
            {
                unlockedPatient.LateCancelCount = 0;
            }
            _context.SaveChanges();
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.RoleId.ToString())
        };

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity));

        _notificationService.LogAccess(
            user.UserId,
            $"Đăng nhập hệ thống (RoleId={user.RoleId})",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        if (user.RoleId == 1) return RedirectToAction("Index", "Home", new { area = "Admin" });
        if (user.RoleId == 3) return RedirectToAction("Index", "Home", new { area = "Doctor" });
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var cleanEmail = model.Email.Trim().ToLowerInvariant();
        if (_context.TblUsers.Any(u => u.Email.ToLower() == cleanEmail))
        {
            ViewBag.Error = "Địa chỉ Email này đã được đăng ký trước đó!";
            return View(model);
        }

        try
        {
            var user = new TblUser
            {
                RoleId = 2, // Patient
                UserName = model.FullName.Trim(),
                Email = cleanEmail,
                PasswordHash = model.Password,
                Status = 1,
                CreatedAt = DateTime.Now
            };

            _context.TblUsers.Add(user);
            _context.SaveChanges();

            var patient = new TblPatient
            {
                UserId = user.UserId,
                PatientName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                PaAddress = model.Address?.Trim(),
                DateOfBirth = model.DateOfBirth,
                Gender = string.IsNullOrWhiteSpace(model.Gender) ? "Khác" : model.Gender
            };

            _context.TblPatients.Add(patient);
            _context.SaveChanges();

            _notificationService.CreateNotification(
                user.UserId,
                "Chào mừng đến với Klinik Vinh",
                $"Xin chào {user.UserName}, tài khoản bệnh nhân của bạn đã được kích hoạt thành công.");

            _notificationService.LogAccess(
                user.UserId,
                "Đăng ký tài khoản bệnh nhân mới",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            await _emailService.SendEmailAsync(
                user.Email,
                "Xác nhận đăng ký tài khoản Klinik Vinh",
                $"<p>Xin chào <strong>{user.UserName}</strong>, tài khoản của bạn đã được tạo thành công.</p>");

            TempData["Success"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập để đặt lịch khám.";
            return RedirectToAction("Login");
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Không thể lưu đăng ký vào cơ sở dữ liệu: " + ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ForgotPassword(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            ViewBag.Error = "Vui lòng nhập địa chỉ Email đã đăng ký!";
            return View();
        }

        var user = _context.TblUsers.FirstOrDefault(u => u.Email == email.Trim());
        if (user == null)
        {
            ViewBag.Error = "Không tìm thấy tài khoản nào ứng với Email này!";
            return View();
        }

        var token = Guid.NewGuid().ToString("N")[..12].ToUpper();
        user.ResetToken = token;
        user.ResetTokenExpiry = DateTime.Now.AddMinutes(30);
        _context.SaveChanges();

        var resetUrl = Url.Action("ResetPassword", "Account", new { email = user.Email, token }, Request.Scheme);
        var sent = await _emailService.SendEmailAsync(
            user.Email,
            "Đặt lại mật khẩu - Klinik Vinh",
            $"<p>Nhấn vào liên kết sau để đặt lại mật khẩu (hiệu lực 30 phút): <a href='{resetUrl}'>{resetUrl}</a></p>");

        ViewBag.Message = sent
            ? "Liên kết đặt lại mật khẩu đã được gửi về Email của bạn."
            : "Hệ thống đã tạo mã đặt lại mật khẩu thành công (chưa cấu hình SMTP thực tế, bạn có thể nhấn liên kết trực tiếp bên dưới để kiểm thử):";
        ViewBag.ResetLink = resetUrl;
        return View();
    }

    [HttpGet]
    public IActionResult ResetPassword(string email, string token)
    {
        ViewBag.Email = email;
        ViewBag.Token = token;
        return View();
    }

    [HttpPost]
    public IActionResult ResetPassword(string email, string token, string newPassword, string confirmPassword)
    {
        ViewBag.Email = email;
        ViewBag.Token = token;

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            ViewBag.Error = "Mật khẩu mới phải có tối thiểu 6 ký tự!";
            return View();
        }
        if (newPassword != confirmPassword)
        {
            ViewBag.Error = "Mật khẩu xác nhận không khớp!";
            return View();
        }

        var user = _context.TblUsers.FirstOrDefault(u =>
            u.Email == email &&
            u.ResetToken == token &&
            u.ResetTokenExpiry > DateTime.Now);

        if (user == null)
        {
            ViewBag.Error = "Liên kết hoặc mã đặt lại mật khẩu không hợp lệ hoặc đã hết hạn!";
            return View();
        }

        user.PasswordHash = newPassword;
        user.ResetToken = null;
        user.ResetTokenExpiry = null;
        _context.SaveChanges();

        _notificationService.LogAccess(user.UserId, "Đặt lại mật khẩu qua Email", HttpContext.Connection.RemoteIpAddress?.ToString());
        TempData["Success"] = "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập ngay.";
        return RedirectToAction("Login");
    }

    public async Task<IActionResult> Logout()
    {
        if (User.Identity?.IsAuthenticated == true && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
        {
            _notificationService.LogAccess(uid, "Đăng xuất hệ thống", HttpContext.Connection.RemoteIpAddress?.ToString());
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
