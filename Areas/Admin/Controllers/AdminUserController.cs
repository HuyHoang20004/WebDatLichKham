using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class AdminUserController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminUserController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? search, int? roleId, byte? status)
    {
        var query = _context.TblUsers
            .Include(u => u.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(u => u.UserName.Contains(search) || u.Email.Contains(search));
        }
        if (roleId.HasValue)
        {
            query = query.Where(u => u.RoleId == roleId.Value);
        }
        if (status.HasValue)
        {
            query = query.Where(u => u.Status == status.Value);
        }

        ViewBag.Search = search;
        ViewBag.RoleId = roleId;
        ViewBag.Status = status;
        ViewBag.Roles = _context.TblRoles.ToList();

        return View(query.OrderByDescending(u => u.CreatedAt).ToList());
    }

    [HttpGet]
    public IActionResult Save(int? id)
    {
        ViewBag.Roles = _context.TblRoles.ToList();
        if (id == null || id == 0)
        {
            return View(new TblUser { UserId = 0, Status = 1, RoleId = 2 });
        }

        var user = _context.TblUsers.Find(id);
        if (user == null) return NotFound();
        return View(user);
    }

    [HttpPost]
    public IActionResult Save(TblUser model, string? newPassword)
    {
        if (model.UserId == 0)
        {
            if (_context.TblUsers.Any(u => u.Email == model.Email.Trim()))
            {
                TempData["Error"] = "Email này đã tồn tại trong hệ thống!";
                return RedirectToAction("Save", new { id = 0 });
            }

            model.Email = model.Email.Trim();
            model.CreatedAt = DateTime.Now;
            model.Status = 1;
            model.PasswordHash = string.IsNullOrWhiteSpace(newPassword) ? "123456" : newPassword;

            _context.TblUsers.Add(model);
            _context.SaveChanges();

            if (model.RoleId == 2)
            {
                _context.TblPatients.Add(new TblPatient
                {
                    UserId = model.UserId,
                    PatientName = model.UserName
                });
                _context.SaveChanges();
            }
            else if (model.RoleId == 3)
            {
                _context.TblDoctors.Add(new TblDoctor
                {
                    UserId = model.UserId,
                    DoctorName = model.UserName
                });
                _context.SaveChanges();
            }
        }
        else
        {
            var existing = _context.TblUsers.Find(model.UserId);
            if (existing == null) return NotFound();

            existing.UserName = model.UserName.Trim();
            existing.RoleId = model.RoleId;
            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                existing.PasswordHash = newPassword;
            }

            // Đồng bộ tên sang bảng hồ sơ bác sĩ / bệnh nhân tương ứng
            var linkedDoctor = _context.TblDoctors.FirstOrDefault(d => d.UserId == existing.UserId);
            if (linkedDoctor != null)
            {
                linkedDoctor.DoctorName = existing.UserName;
            }
            var linkedPatient = _context.TblPatients.FirstOrDefault(p => p.UserId == existing.UserId);
            if (linkedPatient != null)
            {
                linkedPatient.PatientName = existing.UserName;
            }

            _context.SaveChanges();
        }

        TempData["Success"] = "Lưu thông tin tài khoản thành công!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult ToggleStatus(int id)
    {
        int currentUserId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        if (id == currentUserId)
        {
            TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập!";
            return RedirectToAction("Index");
        }

        var user = _context.TblUsers.Find(id);
        if (user == null) return NotFound();

        user.Status = (byte)(user.Status == 1 ? 0 : 1);
        _context.SaveChanges();

        TempData["Success"] = user.Status == 1 ? "Đã mở khóa tài khoản!" : "Đã khóa tài khoản!";
        return RedirectToAction("Index");
    }

    public IActionResult AccessLogs()
    {
        var logs = _context.TblAccessLogs
            .Include(l => l.User)
            .OrderByDescending(l => l.CreatedAt)
            .Take(100)
            .ToList();
        return View(logs);
    }
}
