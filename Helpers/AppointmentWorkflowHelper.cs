using System.Globalization;
using WebDatLichKham.Models;

namespace WebDatLichKham.Helpers;

/// <summary>
/// Hỗ trợ tính toán mã số khám, hướng dẫn phòng khám, giờ bắt đầu lịch hẹn và quy tắc hủy lịch sát giờ.
/// </summary>
public static class AppointmentWorkflowHelper
{
    public const double LateCancelHoursThreshold = 24.0;
    public const int MaxAllowedLateCancels = 3;
    public const int LockoutDays = 7;

    public static string GenerateCheckinCode(int appointmentId, DateTime appointmentDate)
    {
        return $"MS-{appointmentDate:yyMMdd}-{appointmentId:D4}";
    }

    public static string GenerateRecordCode(int appointmentId, DateTime appointmentDate)
    {
        return $"BA-{appointmentDate:yyMMdd}-{appointmentId:D4}";
    }

    public static string BuildDefaultRoomInfo(TblAppointment appointment, TblDoctor? doctor = null)
    {
        var doc = doctor ?? appointment.Doctor;
        var dept = !string.IsNullOrWhiteSpace(doc?.Department)
            ? doc.Department
            : appointment.Specialization?.SpecializationName ?? "Khám chuyên khoa";
        var facility = !string.IsNullOrWhiteSpace(appointment.Hospital?.Clinic)
            ? appointment.Hospital.Clinic
            : appointment.Hospital?.HospitalName ?? "Khu khám bệnh";

        return $"Đi thẳng lên Phòng khám {dept} — {facility}";
    }

    public static string BuildConfirmationInstructionHtml(TblAppointment appointment, string doctorName)
    {
        return $@"
<p>Bác sĩ <strong>{doctorName}</strong> đã <strong>CHẤP NHẬN</strong> lịch hẹn #{appointment.AppointmentId} của bạn.</p>
<ul>
    <li><strong>Mã số khám ưu tiên:</strong> <span style='font-size:1.1rem;color:#059669;'><strong>{appointment.CheckinCode}</strong></span></li>
    <li><strong>Thời gian hẹn:</strong> {appointment.AppointmentTime} ngày {appointment.AppointmentDate:dd/MM/yyyy}</li>
    <li><strong>Hướng dẫn di chuyển:</strong> {appointment.RoomInfo}. Bệnh nhân vui lòng đi thẳng lên phòng khám trên và chờ đọc mã số cùng thông tin cá nhân của mình để vào khám (không cần xếp hàng lấy số tại quầy).</li>
</ul>
<p style='color:#b91c1c;'><strong>LƯU Ý QUAN TRỌNG:</strong> Quý khách vui lòng có mặt đúng giờ hẹn. Nếu đến muộn, quý khách sẽ bị <strong>mất lượt ưu tiên</strong> và bị đẩy ra khám theo thứ tự đến lấy số trực tiếp tại quầy tiếp đón.</p>";
    }

    public static string BuildConfirmationNotificationMessage(TblAppointment appointment, string doctorName)
    {
        return $"Bác sĩ {doctorName} đã chấp nhận lịch hẹn #{appointment.AppointmentId} ({appointment.AppointmentDate:dd/MM/yyyy} {appointment.AppointmentTime}). " +
               $"MÃ SỐ KHÁM: {appointment.CheckinCode}. " +
               $"HƯỚNG DẪN: {appointment.RoomInfo}. Vui lòng đi thẳng lên phòng khám và chờ đọc mã số cùng thông tin cá nhân để vào khám. " +
               $"LƯU Ý: Hãy đến đúng giờ hẹn, nếu đến muộn sẽ bị mất lượt ưu tiên và bị đẩy ra theo thứ tự đến lấy số tại quầy!";
    }

    public static DateTime GetAppointmentStartDateTime(DateTime appointmentDate, string? appointmentTime)
    {
        var date = appointmentDate.Date;
        if (!string.IsNullOrWhiteSpace(appointmentTime))
        {
            var firstPart = appointmentTime.Split('-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(firstPart) &&
                TimeSpan.TryParseExact(firstPart, new[] { @"hh\:mm", @"h\:mm" }, CultureInfo.InvariantCulture, out var parsed))
            {
                return date.Add(parsed);
            }
        }
        return date.AddHours(8);
    }

    public static bool IsLateCancellation(TblAppointment appointment, DateTime now)
    {
        var start = GetAppointmentStartDateTime(appointment.AppointmentDate, appointment.AppointmentTime);
        return (start - now).TotalHours <= LateCancelHoursThreshold;
    }
}
