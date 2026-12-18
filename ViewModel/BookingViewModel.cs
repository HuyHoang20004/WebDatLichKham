using System.ComponentModel.DataAnnotations;
using WebDatLichKham.Models;

namespace WebDatLichKham.ViewModel;

public class BookingViewModel
{
    public int? HospitalId { get; set; }
    public int? SpecializationsId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn bác sĩ")]
    public int DoctorId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày khám")]
    [DataType(DataType.Date)]
    public DateTime AppointmentDate { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "Vui lòng chọn khung giờ khám")]
    public string AppointmentTime { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng mô tả triệu chứng hoặc lý do khám")]
    public string AppDescribe { get; set; } = null!;

    public string? PatientName { get; set; }
    public string? PatientPhone { get; set; }
    public string? PatientEmail { get; set; }

    public List<TblHospital> Hospitals { get; set; } = new();
    public List<TblSpecialization> Specializations { get; set; } = new();
    public List<TblDoctor> Doctors { get; set; } = new();
    public List<string> AvailableSlots { get; set; } = new();
}
