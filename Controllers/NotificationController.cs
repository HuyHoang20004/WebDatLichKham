using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Services;

namespace WebDatLichKham.Controllers;

[Authorize]
public class NotificationController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly NotificationService _notificationService;

    public NotificationController(ApplicationDbContext context, NotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public IActionResult Index(bool unreadOnly = false)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        _notificationService.EnsureUpcomingAppointmentReminders(userId);

        var query = _context.TblNotifications
            .Include(n => n.Appointment)
            .Where(n => n.UserId == userId)
            .AsQueryable();

        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        ViewBag.UnreadOnly = unreadOnly;
        ViewBag.UnreadCount = _context.TblNotifications.Count(n => n.UserId == userId && !n.IsRead);

        return View(query.OrderByDescending(n => n.CreatedAt).ToList());
    }

    [HttpPost]
    public IActionResult MarkAsRead(int id)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var notif = _context.TblNotifications.FirstOrDefault(n => n.NotificationId == id && n.UserId == userId);
        if (notif != null)
        {
            notif.IsRead = true;
            _context.SaveChanges();
        }
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult MarkAllAsRead()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var unread = _context.TblNotifications.Where(n => n.UserId == userId && !n.IsRead).ToList();
        foreach (var n in unread)
        {
            n.IsRead = true;
        }
        _context.SaveChanges();
        TempData["Success"] = "Đã đánh dấu tất cả thông báo là đã đọc!";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult UnreadCount()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Json(new { count = _notificationService.GetUnreadCount(userId) });
    }
}
