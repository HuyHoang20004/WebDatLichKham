using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Data;
using WebDatLichKham.Models;

namespace WebDatLichKham.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "1")]
public class AdminHospitalController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminHospitalController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? search)
    {
        var query = _context.TblHospitals
            .Include(h => h.TblHospitalSpecializations)
            .ThenInclude(hs => hs.Specialization)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(h => h.HospitalName.Contains(search) || h.HospitalAddress.Contains(search) || h.City.Contains(search));
        }

        ViewBag.Search = search;
        return View(query.OrderBy(h => h.HospitalId).ToList());
    }

    [HttpGet]
    public IActionResult Save(int? id)
    {
        ViewBag.AllSpecializations = _context.TblSpecializations.OrderBy(s => s.SpecializationName).ToList();

        if (id == null || id == 0)
        {
            ViewBag.SelectedSpecIds = new List<int>();
            return View(new TblHospital { City = "Thành phố Vinh" });
        }

        var hospital = _context.TblHospitals
            .Include(h => h.TblHospitalSpecializations)
            .FirstOrDefault(h => h.HospitalId == id);
        if (hospital == null) return NotFound();

        ViewBag.SelectedSpecIds = hospital.TblHospitalSpecializations.Select(x => x.SpecializationsId).ToList();
        return View(hospital);
    }

    [HttpPost]
    public IActionResult Save(TblHospital model, int[] selectedSpecIds)
    {
        if (string.IsNullOrWhiteSpace(model.HospitalName))
        {
            TempData["Error"] = "Tên bệnh viện không được để trống!";
            return RedirectToAction("Save", new { id = model.HospitalId });
        }

        var specNames = _context.TblSpecializations
            .Where(s => selectedSpecIds.Contains(s.SpecializationsId))
            .Select(s => s.SpecializationName)
            .ToList();

        TblHospital target;
        if (model.HospitalId == 0)
        {
            model.Specializations = string.Join(", ", specNames);
            _context.TblHospitals.Add(model);
            _context.SaveChanges();
            target = model;
        }
        else
        {
            target = _context.TblHospitals
                .Include(h => h.TblHospitalSpecializations)
                .FirstOrDefault(h => h.HospitalId == model.HospitalId)!;
            if (target == null) return NotFound();

            target.HospitalName = model.HospitalName;
            target.HospitalAddress = model.HospitalAddress;
            target.City = model.City;
            target.PhoneNumber = model.PhoneNumber;
            target.HospitalEmail = model.HospitalEmail;
            target.Clinic = model.Clinic;
            target.Specializations = string.Join(", ", specNames);

            _context.TblHospitalSpecializations.RemoveRange(target.TblHospitalSpecializations);
            _context.SaveChanges();
        }

        foreach (var specId in selectedSpecIds.Distinct())
        {
            _context.TblHospitalSpecializations.Add(new TblHospitalSpecialization
            {
                HospitalId = target.HospitalId,
                SpecializationsId = specId
            });
        }
        _context.SaveChanges();

        TempData["Success"] = "Lưu thông tin bệnh viện thành công!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var hospital = _context.TblHospitals.Find(id);
        if (hospital == null) return NotFound();

        if (_context.TblDoctors.Any(d => d.HospitalId == id) || _context.TblAppointments.Any(a => a.HospitalId == id))
        {
            TempData["Error"] = "Không thể xóa bệnh viện đang có bác sĩ hoặc lịch hẹn liên kết!";
            return RedirectToAction("Index");
        }

        _context.TblHospitals.Remove(hospital);
        _context.SaveChanges();
        TempData["Success"] = "Đã xóa bệnh viện!";
        return RedirectToAction("Index");
    }
}
