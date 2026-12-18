using System.ComponentModel.DataAnnotations;
using WebDatLichKham.Models;

namespace WebDatLichKham.ViewModel;

public class PatientProfileViewModel
{
    public int PatientId { get; set; }
    public int UserId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
    public string PatientName { get; set; } = null!;

    public string Email { get; set; } = null!;
    public string? PaAddress { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? PaImg { get; set; }
    public int LateCancelCount { get; set; }

    // Thông tin sức khỏe (tblHealths)
    public int? Age { get; set; }
    public decimal? Weight { get; set; }
    public decimal? Height { get; set; }
    public string? ExaminationHistory { get; set; }

    // Danh sách hồ sơ bệnh án điện tử do bác sĩ đẩy lên (tblMedicalRecords)
    public List<TblMedicalRecord> MedicalRecords { get; set; } = new();
}
