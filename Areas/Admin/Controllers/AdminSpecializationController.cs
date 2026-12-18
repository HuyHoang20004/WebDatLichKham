using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class AdminSpecializationController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminSpecializationController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? search)
    {
        var query = _context.TblSpecializations
            .Include(s => s.TblDoctors)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(s => s.SpecializationName.Contains(search) || (s.Description != null && s.Description.Contains(search)));
        }

        ViewBag.Search = search;
        return View(query.OrderBy(s => s.SpecializationsId).ToList());
    }

    [HttpGet]
    public IActionResult Save(int? id)
    {
        if (id == null || id == 0) return View(new TblSpecialization());

        var spec = _context.TblSpecializations.Find(id);
        if (spec == null) return NotFound();
        return View(spec);
    }

    [HttpPost]
    public IActionResult Save(TblSpecialization model, IFormFile? imageFile)
    {
        if (string.IsNullOrWhiteSpace(model.SpecializationName))
        {
            TempData["Error"] = "Tên chuyên khoa không được để trống!";
            return RedirectToAction("Save", new { id = model.SpecializationsId });
        }

        string? uploadedPath = null;
        if (imageFile != null && imageFile.Length > 0)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "specializations");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(imageFile.FileName);
            using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            imageFile.CopyTo(stream);
            uploadedPath = "/uploads/specializations/" + fileName;
        }

        if (model.SpecializationsId == 0)
        {
            if (uploadedPath != null) model.Image = uploadedPath;
            _context.TblSpecializations.Add(model);
        }
        else
        {
            var existing = _context.TblSpecializations.Find(model.SpecializationsId);
            if (existing == null) return NotFound();
            existing.SpecializationName = model.SpecializationName;
            existing.Description = model.Description;
            existing.Sponsor = model.Sponsor;
            if (uploadedPath != null) existing.Image = uploadedPath;
        }

        _context.SaveChanges();
        TempData["Success"] = "Lưu chuyên khoa thành công!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var spec = _context.TblSpecializations.Find(id);
        if (spec == null) return NotFound();

        if (_context.TblDoctors.Any(d => d.SpecializationsId == id) || _context.TblAppointments.Any(a => a.SpecializationsId == id))
        {
            TempData["Error"] = "Không thể xóa chuyên khoa đang có bác sĩ hoặc lịch hẹn liên kết!";
            return RedirectToAction("Index");
        }

        _context.TblSpecializations.Remove(spec);
        _context.SaveChanges();
        TempData["Success"] = "Đã xóa chuyên khoa!";
        return RedirectToAction("Index");
    }
}
