using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDatLichKham.Data;
using WebDatLichKham.Services;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class AdminContactController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly EmailService _emailService;

    public AdminContactController(ApplicationDbContext context, EmailService emailService)
    {
        _context = context;
        _emailService = emailService;
    }

    public IActionResult Index(string? filter, string? search)
    {
        var query = _context.TblContacts.AsQueryable();

        if (filter == "unreplied") query = query.Where(c => !c.Replied);
        else if (filter == "replied") query = query.Where(c => c.Replied);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim();
            query = query.Where(c => c.ContactName.Contains(kw) || c.ContactEmail.Contains(kw) || c.Subject.Contains(kw));
        }

        ViewBag.Filter = filter ?? "all";
        ViewBag.Search = search;
        return View(query.OrderBy(c => c.Replied).ThenByDescending(c => c.CreatedAt).ToList());
    }

    public IActionResult Details(int id)
    {
        var contact = _context.TblContacts.Find(id);
        if (contact == null) return NotFound();
        return View(contact);
    }

    [HttpPost]
    public async Task<IActionResult> Reply(int id, string replyContent)
    {
        var contact = _context.TblContacts.Find(id);
        if (contact == null) return NotFound();

        if (string.IsNullOrWhiteSpace(replyContent))
        {
            TempData["Error"] = "Nội dung phản hồi không được để trống!";
            return RedirectToAction("Details", new { id });
        }

        contact.ReplyContent = replyContent.Trim();
        contact.Replied = true;
        contact.RepliedAt = DateTime.Now;
        _context.SaveChanges();

        await _emailService.SendEmailAsync(
            contact.ContactEmail,
            $"Phản hồi liên hệ: {contact.Subject} - Klinik Vinh",
            $"<p>Xin chào <strong>{contact.ContactName}</strong>,</p><p>{contact.ReplyContent}</p>");

        TempData["Success"] = "Đã gửi phản hồi liên hệ và đánh dấu Đã phản hồi!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var contact = _context.TblContacts.Find(id);
        if (contact == null) return NotFound();

        _context.TblContacts.Remove(contact);
        _context.SaveChanges();
        TempData["Success"] = "Đã xóa yêu cầu liên hệ!";
        return RedirectToAction("Index");
    }
}
