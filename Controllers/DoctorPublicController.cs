using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;
using WebDatLichKham.ViewModel;

namespace WebDatLichKham.Controllers;

public class DoctorPublicController : Controller
{
    private readonly ApplicationDbContext _context;

    public DoctorPublicController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? keyword, int? specializationId, int? hospitalId, DateTime? workDate)
    {
        var query = _context.TblDoctors
            .Include(d => d.Specialization)
            .Include(d => d.Hospital)
            .Include(d => d.TblSchedules)
            .Include(d => d.User)
            .Where(d => d.User.Status == 1)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(d =>
                d.DoctorName.Contains(keyword) ||
                (d.Department != null && d.Department.Contains(keyword)) ||
                (d.Degree != null && d.Degree.Contains(keyword)));
        }
        if (specializationId.HasValue)
        {
            query = query.Where(d => d.SpecializationsId == specializationId.Value);
        }
        if (hospitalId.HasValue)
        {
            query = query.Where(d => d.HospitalId == hospitalId.Value);
        }
        if (workDate.HasValue)
        {
            var targetDate = workDate.Value.Date;
            query = query.Where(d => d.TblSchedules.Any(s => s.IsAvailable && (s.WorkDate == null || s.WorkDate == targetDate)));
        }

        var vm = new DoctorSearchViewModel
        {
            Keyword = keyword,
            SpecializationId = specializationId,
            HospitalId = hospitalId,
            WorkDate = workDate,
            Doctors = query.OrderBy(d => d.DoctorId).ToList(),
            Specializations = _context.TblSpecializations.OrderBy(s => s.SpecializationName).ToList(),
            Hospitals = _context.TblHospitals.OrderBy(h => h.HospitalName).ToList()
        };

        return View(vm);
    }

    public IActionResult Details(int id)
    {
        var doctor = _context.TblDoctors
            .Include(d => d.Specialization)
            .Include(d => d.Hospital)
            .Include(d => d.TblSchedules)
            .FirstOrDefault(d => d.DoctorId == id);

        if (doctor == null) return NotFound();
        return View(doctor);
    }
}
