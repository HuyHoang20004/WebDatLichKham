using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Areas.Doctor.Controllers;

[Area("Doctor")]
[Authorize(Roles = "3")]
public class ArticleController : Controller
{
    private readonly ApplicationDbContext _context;

    public ArticleController(ApplicationDbContext context)
    {
        _context = context;
    }

    private TblDoctor? GetCurrentDoctor()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return _context.TblDoctors.FirstOrDefault(d => d.UserId == userId);
    }

    public IActionResult Index()
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        var articles = _context.TblArticles
            .Where(a => a.DoctorId == doctor.DoctorId)
            .OrderByDescending(a => a.CreatedAt)
            .ToList();

        return View(articles);
    }

    [HttpGet]
    public IActionResult Save(int? id)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        ViewBag.Specializations = _context.TblSpecializations.OrderBy(s => s.SpecializationName).ToList();

        if (id == null || id == 0)
        {
            return View(new TblArticle { DoctorId = doctor.DoctorId });
        }

        var article = _context.TblArticles.FirstOrDefault(a => a.ArticleId == id && a.DoctorId == doctor.DoctorId);
        if (article == null) return NotFound();
        return View(article);
    }

    [HttpPost]
    public IActionResult Save(TblArticle model, IFormFile? imageFile)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        if (string.IsNullOrWhiteSpace(model.Title) || string.IsNullOrWhiteSpace(model.Content))
        {
            TempData["Error"] = "Tiêu đề và nội dung bài viết không được để trống!";
            return RedirectToAction("Save", new { id = model.ArticleId });
        }

        string? uploadedPath = null;
        if (imageFile != null && imageFile.Length > 0)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "articles");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(imageFile.FileName);
            using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            imageFile.CopyTo(stream);
            uploadedPath = "/uploads/articles/" + fileName;
        }

        if (model.ArticleId == 0)
        {
            model.Title = model.Title.Trim();
            model.Content = model.Content.Trim();
            model.DoctorId = doctor.DoctorId;
            model.CreatedAt = DateTime.Now;
            model.Views = 0;
            if (uploadedPath != null) model.Image = uploadedPath;
            _context.TblArticles.Add(model);
        }
        else
        {
            var existing = _context.TblArticles.FirstOrDefault(a => a.ArticleId == model.ArticleId && a.DoctorId == doctor.DoctorId);
            if (existing == null) return NotFound();

            existing.Title = model.Title.Trim();
            existing.CategoryId = model.CategoryId?.Trim();
            existing.Content = model.Content.Trim();
            if (uploadedPath != null) existing.Image = uploadedPath;
        }

        _context.SaveChanges();
        TempData["Success"] = "Lưu bài viết y khoa thành công!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        var article = _context.TblArticles.FirstOrDefault(a => a.ArticleId == id && a.DoctorId == doctor.DoctorId);
        if (article == null) return NotFound();

        _context.TblArticles.Remove(article);
        _context.SaveChanges();
        TempData["Success"] = "Đã xóa bài viết!";
        return RedirectToAction("Index");
    }
}
