using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class AdminPatientController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminPatientController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? search)
    {
        var query = _context.TblPatients
            .Include(p => p.User)
            .Include(p => p.TblHealths)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.PatientName.Contains(search) ||
                                     (p.PhoneNumber != null && p.PhoneNumber.Contains(search)) ||
                                     p.User.Email.Contains(search));
        }

        ViewBag.Search = search;
        return View(query.OrderByDescending(p => p.PatientId).ToList());
    }

    [HttpGet]
    public IActionResult Save(int id)
    {
        var patient = _context.TblPatients.Include(p => p.User).FirstOrDefault(p => p.PatientId == id);
        if (patient == null) return NotFound();
        return View(patient);
    }

    [HttpPost]
    public IActionResult Save(TblPatient model)
    {
        var existing = _context.TblPatients.Include(p => p.User).FirstOrDefault(p => p.PatientId == model.PatientId);
        if (existing == null) return NotFound();

        existing.PatientName = model.PatientName;
        existing.PaAddress = model.PaAddress;
        existing.DateOfBirth = model.DateOfBirth;
        existing.Gender = model.Gender;
        existing.PhoneNumber = model.PhoneNumber;
        if (existing.User != null)
        {
            existing.User.UserName = model.PatientName;
        }

        _context.SaveChanges();
        TempData["Success"] = "Cập nhật thông tin bệnh nhân thành công!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult ToggleStatus(int userId)
    {
        var user = _context.TblUsers.Find(userId);
        if (user == null) return NotFound();

        user.Status = (byte)(user.Status == 1 ? 0 : 1);
        _context.SaveChanges();

        TempData["Success"] = user.Status == 1 ? "Đã mở khóa tài khoản bệnh nhân!" : "Đã khóa tài khoản bệnh nhân!";
        return RedirectToAction("Index");
    }
}
