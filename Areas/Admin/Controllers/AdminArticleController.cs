using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class AdminArticleController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminArticleController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? search, string? category)
    {
        var query = _context.TblArticles
            .Include(a => a.Doctor)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim();
            query = query.Where(a => a.Title.Contains(kw) || a.Content.Contains(kw));
        }
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(a => a.CategoryId == category);
        }

        ViewBag.Search = search;
        ViewBag.Category = category;
        ViewBag.Categories = _context.TblArticles
            .Where(a => a.CategoryId != null)
            .Select(a => a.CategoryId!)
            .Distinct()
            .ToList();

        return View(query.OrderByDescending(a => a.CreatedAt).ToList());
    }

    [HttpGet]
    public IActionResult Save(int? id)
    {
        ViewBag.Doctors = _context.TblDoctors.OrderBy(d => d.DoctorName).ToList();
        ViewBag.Specializations = _context.TblSpecializations.OrderBy(s => s.SpecializationName).ToList();

        if (id == null || id == 0) return View(new TblArticle());

        var article = _context.TblArticles.Find(id);
        if (article == null) return NotFound();
        return View(article);
    }

    [HttpPost]
    public IActionResult Save(TblArticle model, IFormFile? imageFile)
    {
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
            model.CreatedAt = DateTime.Now;
            model.Views = 0;
            if (uploadedPath != null) model.Image = uploadedPath;
            _context.TblArticles.Add(model);
        }
        else
        {
            var existing = _context.TblArticles.Find(model.ArticleId);
            if (existing == null) return NotFound();

            existing.Title = model.Title.Trim();
            existing.CategoryId = model.CategoryId?.Trim();
            existing.Content = model.Content.Trim();
            existing.DoctorId = model.DoctorId;
            if (uploadedPath != null) existing.Image = uploadedPath;
        }

        _context.SaveChanges();
        TempData["Success"] = "Lưu bài viết thành công!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var article = _context.TblArticles.Find(id);
        if (article == null) return NotFound();

        _context.TblArticles.Remove(article);
        _context.SaveChanges();
        TempData["Success"] = "Đã xóa bài viết!";
        return RedirectToAction("Index");
    }
}
