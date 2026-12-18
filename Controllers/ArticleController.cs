using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;

namespace WebDatLichKham.Controllers;

public class ArticleController : Controller
{
    private readonly ApplicationDbContext _context;

    public ArticleController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? category, string? search)
    {
        var query = _context.TblArticles
            .Include(a => a.Doctor)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(a => a.CategoryId == category);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim();
            query = query.Where(a => a.Title.Contains(kw) || a.Content.Contains(kw));
        }

        ViewBag.Categories = _context.TblArticles
            .Where(a => a.CategoryId != null)
            .Select(a => a.CategoryId!)
            .Distinct()
            .OrderBy(c => c)
            .ToList();
        ViewBag.Category = category;
        ViewBag.Search = search;

        return View(query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.ArticleId).ToList());
    }

    public IActionResult Details(int id)
    {
        var article = _context.TblArticles
            .Include(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .Include(a => a.Doctor).ThenInclude(d => d!.Hospital)
            .FirstOrDefault(a => a.ArticleId == id);

        if (article == null) return NotFound();

        article.Views += 1;
        _context.SaveChanges();

        ViewBag.RelatedArticles = _context.TblArticles
            .Where(a => a.ArticleId != id && a.CategoryId == article.CategoryId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(3)
            .ToList();

        return View(article);
    }
}
