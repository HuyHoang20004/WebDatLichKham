using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;
using WebDatLichKham.Data;
using WebDatLichKham.Models;
using WebDatLichKham.ViewModel;

namespace WebDatLichKham.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index()
    {
        var vm = new HomeViewModel
        {
            TotalDoctors = _context.TblDoctors.Count(d => d.User.Status == 1),
            TotalHospitals = _context.TblHospitals.Count(),
            TotalPatients = _context.TblPatients.Count(p => p.User.Status == 1),
            TotalAppointments = _context.TblAppointments.Count(),
            Specializations = _context.TblSpecializations.OrderBy(s => s.SpecializationsId).ToList(),
            FeaturedDoctors = _context.TblDoctors
                .Include(d => d.Specialization)
                .Include(d => d.Hospital)
                .Include(d => d.User)
                .Where(d => d.User.Status == 1)
                .OrderBy(d => d.DoctorId)
                .Take(8)
                .ToList(),
            LatestArticles = _context.TblArticles
                .Include(a => a.Doctor)
                .OrderByDescending(a => a.CreatedAt)
                .Take(6)
                .ToList(),
            Hospitals = _context.TblHospitals.OrderBy(h => h.HospitalId).ToList()
        };

        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult About()
    {
        ViewBag.TotalHospitals = _context.TblHospitals.Count();
        ViewBag.TotalDoctors = _context.TblDoctors.Count(d => d.User.Status == 1);
        ViewBag.TotalSpecializations = _context.TblSpecializations.Count();
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Hospitals(string? search)
    {
        var query = _context.TblHospitals
            .Include(h => h.TblHospitalSpecializations)
            .ThenInclude(hs => hs.Specialization)
            .Include(h => h.TblDoctors).ThenInclude(d => d.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(h => h.HospitalName.Contains(search) || h.HospitalAddress.Contains(search));
        }

        ViewBag.Search = search;
        return View(query.OrderBy(h => h.HospitalId).ToList());
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Specializations()
    {
        var list = _context.TblSpecializations
            .Include(s => s.TblDoctors).ThenInclude(d => d.User)
            .OrderBy(s => s.SpecializationsId)
            .ToList();
        return View(list);
    }

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Contact()
    {
        ViewBag.Hospitals = _context.TblHospitals.OrderBy(h => h.HospitalId).ToList();
        var model = new TblContact();
        if (User.Identity?.IsAuthenticated == true)
        {
            model.ContactName = User.Identity.Name ?? "";
            model.ContactEmail = User.FindFirstValue(ClaimTypes.Email) ?? "";
        }
        return View(model);
    }

    [HttpPost]
    public IActionResult Contact(TblContact model)
    {
        ViewBag.Hospitals = _context.TblHospitals.OrderBy(h => h.HospitalId).ToList();
        if (string.IsNullOrWhiteSpace(model.ContactName) ||
            string.IsNullOrWhiteSpace(model.ContactEmail) ||
            string.IsNullOrWhiteSpace(model.Subject) ||
            string.IsNullOrWhiteSpace(model.Message))
        {
            ViewBag.Error = "Vui lòng điền đầy đủ họ tên, email, tiêu đề và nội dung liên hệ!";
            return View(model);
        }

        model.ContactName = model.ContactName.Trim();
        model.ContactEmail = model.ContactEmail.Trim();
        model.Subject = model.Subject.Trim();
        model.Message = model.Message.Trim();
        model.Replied = false;
        model.CreatedAt = DateTime.Now;

        _context.TblContacts.Add(model);
        _context.SaveChanges();

        TempData["Success"] = "Gửi liên hệ thành công! Quản trị viên sẽ phản hồi qua Email của bạn trong thời gian sớm nhất.";
        return RedirectToAction("Contact");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
