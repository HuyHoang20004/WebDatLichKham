using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Areas.Doctor.Controllers;

[Area("Doctor")]
[Authorize(Roles = "3")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ScheduleController : Controller
{
    private readonly ApplicationDbContext _context;

    public ScheduleController(ApplicationDbContext context)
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

        ViewBag.DoctorId = doctor.DoctorId;
        ViewBag.DoctorName = doctor.DoctorName;

        var schedules = _context.TblSchedules
            .Where(s => s.DoctorId == doctor.DoctorId)
            .OrderBy(s => s.ScheduleId)
            .ToList();

        return View(schedules);
    }

    [HttpPost]
    public IActionResult Add(DateTime? workDate, string scheduleTime)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        if (string.IsNullOrWhiteSpace(scheduleTime))
        {
            TempData["Error"] = "Vui lòng nhập hoặc chọn khung giờ làm việc!";
            return RedirectToAction("Index");
        }

        var cleanTime = scheduleTime.Trim();
        var cleanDate = workDate?.Date;

        bool duplicate = _context.TblSchedules.Any(s =>
            s.DoctorId == doctor.DoctorId &&
            s.WorkDate == cleanDate &&
            s.ScheduleTime == cleanTime);

        if (duplicate)
        {
            TempData["Error"] = "Khung giờ làm việc này đã tồn tại!";
            return RedirectToAction("Index");
        }

        _context.TblSchedules.Add(new TblSchedule
        {
            DoctorId = doctor.DoctorId,
            WorkDate = cleanDate,
            ScheduleTime = cleanTime,
            IsAvailable = true
        });
        _context.SaveChanges();

        TempData["Success"] = "Đã thêm khung giờ làm việc mới!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Toggle(int id)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        var schedule = _context.TblSchedules.FirstOrDefault(s => s.ScheduleId == id && s.DoctorId == doctor.DoctorId);
        if (schedule == null) return NotFound();

        schedule.IsAvailable = !schedule.IsAvailable;
        _context.SaveChanges();

        TempData["Success"] = schedule.IsAvailable ? "Đã mở lại khung giờ nhận khám!" : "Đã tạm khóa khung giờ này!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var doctor = GetCurrentDoctor();
        if (doctor == null) return NotFound();

        var schedule = _context.TblSchedules.FirstOrDefault(s => s.ScheduleId == id && s.DoctorId == doctor.DoctorId);
        if (schedule == null) return NotFound();

        _context.TblSchedules.Remove(schedule);
        _context.SaveChanges();
        TempData["Success"] = "Đã xóa khung giờ làm việc!";
        return RedirectToAction("Index");
    }
}
