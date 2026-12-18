using Microsoft.EntityFrameworkCore;
using WebDatLichKham.Models;

namespace WebDatLichKham.Data;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<TblRole> TblRoles { get; set; }
    public virtual DbSet<TblUser> TblUsers { get; set; }
    public virtual DbSet<TblHospital> TblHospitals { get; set; }
    public virtual DbSet<TblSpecialization> TblSpecializations { get; set; }
    public virtual DbSet<TblHospitalSpecialization> TblHospitalSpecializations { get; set; }
    public virtual DbSet<TblDoctor> TblDoctors { get; set; }
    public virtual DbSet<TblPatient> TblPatients { get; set; }
    public virtual DbSet<TblHealth> TblHealths { get; set; }
    public virtual DbSet<TblSchedule> TblSchedules { get; set; }
    public virtual DbSet<TblAppointment> TblAppointments { get; set; }
    public virtual DbSet<TblArticle> TblArticles { get; set; }
    public virtual DbSet<TblContact> TblContacts { get; set; }
    public virtual DbSet<TblNotification> TblNotifications { get; set; }
    public virtual DbSet<TblAccessLog> TblAccessLogs { get; set; }
    public virtual DbSet<TblMedicalRecord> TblMedicalRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TblRole>(entity =>
        {
            entity.HasKey(e => e.RoleId);
            entity.ToTable("tblRoles");
            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.RoleName).HasColumnName("role_name").HasMaxLength(50).IsUnicode(false);
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(255);
        });

        modelBuilder.Entity<TblUser>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.ToTable("tblUsers");
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.UserName).HasColumnName("user_name").HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.Status).HasColumnName("status").HasDefaultValue((byte)1);
            entity.Property(e => e.ResetToken).HasColumnName("reset_token").HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.ResetTokenExpiry).HasColumnName("reset_token_expiry").HasColumnType("datetime");
            entity.Property(e => e.LockedUntil).HasColumnName("locked_until").HasColumnType("datetime");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Role).WithMany(p => p.TblUsers)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblHospital>(entity =>
        {
            entity.HasKey(e => e.HospitalId);
            entity.ToTable("tblHospitals");
            entity.Property(e => e.HospitalId).HasColumnName("hospital_id");
            entity.Property(e => e.HospitalName).HasColumnName("hospital_name").HasMaxLength(255);
            entity.Property(e => e.HospitalAddress).HasColumnName("hospital_address").HasMaxLength(255);
            entity.Property(e => e.City).HasColumnName("city").HasMaxLength(100);
            entity.Property(e => e.PhoneNumber).HasColumnName("phone_number").HasMaxLength(20).IsUnicode(false);
            entity.Property(e => e.HospitalEmail).HasColumnName("hospital_email").HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.Specializations).HasColumnName("specializations").HasMaxLength(255);
            entity.Property(e => e.Clinic).HasColumnName("clinic").HasMaxLength(255);
        });

        modelBuilder.Entity<TblSpecialization>(entity =>
        {
            entity.HasKey(e => e.SpecializationsId);
            entity.ToTable("tblSpecializations");
            entity.Property(e => e.SpecializationsId).HasColumnName("specializations_id");
            entity.Property(e => e.SpecializationName).HasColumnName("specialization_name").HasMaxLength(125);
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.Image).HasColumnName("image").HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.Sponsor).HasColumnName("sponsor").HasMaxLength(100);
        });

        modelBuilder.Entity<TblHospitalSpecialization>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("tblHospitalSpecializations");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.HospitalId).HasColumnName("hospital_id");
            entity.Property(e => e.SpecializationsId).HasColumnName("specializations_id");

            entity.HasOne(d => d.Hospital).WithMany(p => p.TblHospitalSpecializations)
                .HasForeignKey(d => d.HospitalId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Specialization).WithMany(p => p.TblHospitalSpecializations)
                .HasForeignKey(d => d.SpecializationsId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TblDoctor>(entity =>
        {
            entity.HasKey(e => e.DoctorId);
            entity.ToTable("tblDoctors");
            entity.Property(e => e.DoctorId).HasColumnName("doctor_id");
            entity.Property(e => e.DoctorName).HasColumnName("doctor_name").HasMaxLength(100);
            entity.Property(e => e.Image).HasColumnName("image").HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.Department).HasColumnName("department").HasMaxLength(255);
            entity.Property(e => e.ProfileDescription).HasColumnName("profile_description");
            entity.Property(e => e.Experience).HasColumnName("experience").HasMaxLength(100);
            entity.Property(e => e.Degree).HasColumnName("degree").HasMaxLength(255);
            entity.Property(e => e.AwardsCertifications).HasColumnName("awards_certifications").HasMaxLength(255);
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.SpecializationsId).HasColumnName("specializations_id");
            entity.Property(e => e.HospitalId).HasColumnName("hospital_id");

            entity.HasOne(d => d.User).WithMany(p => p.TblDoctors)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Specialization).WithMany(p => p.TblDoctors)
                .HasForeignKey(d => d.SpecializationsId);

            entity.HasOne(d => d.Hospital).WithMany(p => p.TblDoctors)
                .HasForeignKey(d => d.HospitalId);
        });

        modelBuilder.Entity<TblPatient>(entity =>
        {
            entity.HasKey(e => e.PatientId);
            entity.ToTable("tblPatients");
            entity.Property(e => e.PatientId).HasColumnName("patient_id");
            entity.Property(e => e.PatientName).HasColumnName("patient_name").HasMaxLength(100);
            entity.Property(e => e.PaAddress).HasColumnName("pa_address").HasMaxLength(255);
            entity.Property(e => e.DateOfBirth).HasColumnName("date_of_birth").HasColumnType("date");
            entity.Property(e => e.Gender).HasColumnName("gender").HasMaxLength(10);
            entity.Property(e => e.PhoneNumber).HasColumnName("phone_number").HasMaxLength(20).IsUnicode(false);
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.PaImg).HasColumnName("pa_img").HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.LateCancelCount).HasColumnName("late_cancel_count").HasDefaultValue(0);

            entity.HasOne(d => d.User).WithMany(p => p.TblPatients)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblHealth>(entity =>
        {
            entity.HasKey(e => e.HealthId);
            entity.ToTable("tblHealths");
            entity.Property(e => e.HealthId).HasColumnName("health_id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id");
            entity.Property(e => e.Age).HasColumnName("age");
            entity.Property(e => e.Weight).HasColumnName("weight").HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Height).HasColumnName("height").HasColumnType("decimal(5, 2)");
            entity.Property(e => e.ExaminationHistory).HasColumnName("examination_history");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Patient).WithMany(p => p.TblHealths)
                .HasForeignKey(d => d.PatientId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TblSchedule>(entity =>
        {
            entity.HasKey(e => e.ScheduleId);
            entity.ToTable("tblSchedules");
            entity.Property(e => e.ScheduleId).HasColumnName("schedule_id");
            entity.Property(e => e.DoctorId).HasColumnName("doctor_id");
            entity.Property(e => e.WorkDate).HasColumnName("work_date").HasColumnType("date");
            entity.Property(e => e.ScheduleTime).HasColumnName("schedule_time").HasMaxLength(100);
            entity.Property(e => e.IsAvailable).HasColumnName("is_available").HasDefaultValue(true);

            entity.HasOne(d => d.Doctor).WithMany(p => p.TblSchedules)
                .HasForeignKey(d => d.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TblAppointment>(entity =>
        {
            entity.HasKey(e => e.AppointmentId);
            entity.ToTable("tblAppointments");
            entity.Property(e => e.AppointmentId).HasColumnName("appointment_id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id");
            entity.Property(e => e.DoctorId).HasColumnName("doctor_id");
            entity.Property(e => e.HospitalId).HasColumnName("hospital_id");
            entity.Property(e => e.SpecializationsId).HasColumnName("specializations_id");
            entity.Property(e => e.AppointmentDate).HasColumnName("appointment_date").HasColumnType("date");
            entity.Property(e => e.AppointmentTime).HasColumnName("appointment_time").HasMaxLength(100);
            entity.Property(e => e.AppointmentStatus).HasColumnName("appointment_status").HasMaxLength(50).HasDefaultValue("Chờ xác nhận");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.Property(e => e.AppDescribe).HasColumnName("app_describe");
            entity.Property(e => e.DoctorNote).HasColumnName("doctor_note");
            entity.Property(e => e.CancelReason).HasColumnName("cancel_reason").HasMaxLength(500);
            entity.Property(e => e.FollowUpDate).HasColumnName("follow_up_date").HasColumnType("date");
            entity.Property(e => e.CheckinCode).HasColumnName("checkin_code").HasMaxLength(30).IsUnicode(false);
            entity.Property(e => e.RoomInfo).HasColumnName("room_info").HasMaxLength(255);
            entity.Property(e => e.IsLateCancel).HasColumnName("is_late_cancel").HasDefaultValue(false);

            entity.HasOne(d => d.Patient).WithMany(p => p.TblAppointments)
                .HasForeignKey(d => d.PatientId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Doctor).WithMany(p => p.TblAppointments)
                .HasForeignKey(d => d.DoctorId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Hospital).WithMany(p => p.TblAppointments)
                .HasForeignKey(d => d.HospitalId);

            entity.HasOne(d => d.Specialization).WithMany(p => p.TblAppointments)
                .HasForeignKey(d => d.SpecializationsId);
        });

        modelBuilder.Entity<TblArticle>(entity =>
        {
            entity.HasKey(e => e.ArticleId);
            entity.ToTable("tblArticles");
            entity.Property(e => e.ArticleId).HasColumnName("article_id");
            entity.Property(e => e.CategoryId).HasColumnName("category_id").HasMaxLength(50);
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(200);
            entity.Property(e => e.Content).HasColumnName("content");
            entity.Property(e => e.Image).HasColumnName("image").HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.Views).HasColumnName("views").HasDefaultValue(0);
            entity.Property(e => e.DoctorId).HasColumnName("doctor_id");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Doctor).WithMany(p => p.TblArticles)
                .HasForeignKey(d => d.DoctorId);
        });

        modelBuilder.Entity<TblContact>(entity =>
        {
            entity.HasKey(e => e.ContactId);
            entity.ToTable("tblContacts");
            entity.Property(e => e.ContactId).HasColumnName("contact_id");
            entity.Property(e => e.ContactName).HasColumnName("contact_name").HasMaxLength(100);
            entity.Property(e => e.ContactEmail).HasColumnName("contact_email").HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.Subject).HasColumnName("subject").HasMaxLength(255);
            entity.Property(e => e.Message).HasColumnName("message");
            entity.Property(e => e.Replied).HasColumnName("replied").HasDefaultValue(false);
            entity.Property(e => e.ReplyContent).HasColumnName("reply_content");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.Property(e => e.RepliedAt).HasColumnName("replied_at").HasColumnType("datetime");
        });

        modelBuilder.Entity<TblNotification>(entity =>
        {
            entity.HasKey(e => e.NotificationId);
            entity.ToTable("tblNotifications");
            entity.Property(e => e.NotificationId).HasColumnName("notification_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.AppointmentId).HasColumnName("appointment_id");
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(200);
            entity.Property(e => e.Message).HasColumnName("message");
            entity.Property(e => e.IsRead).HasColumnName("is_read").HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.User).WithMany(p => p.TblNotifications)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Appointment).WithMany(p => p.TblNotifications)
                .HasForeignKey(d => d.AppointmentId);
        });

        modelBuilder.Entity<TblAccessLog>(entity =>
        {
            entity.HasKey(e => e.LogId);
            entity.ToTable("tblAccessLogs");
            entity.Property(e => e.LogId).HasColumnName("log_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.Action).HasColumnName("action").HasMaxLength(150);
            entity.Property(e => e.IpAddress).HasColumnName("ip_address").HasMaxLength(50).IsUnicode(false);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.User).WithMany(p => p.TblAccessLogs)
                .HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<TblMedicalRecord>(entity =>
        {
            entity.HasKey(e => e.RecordId);
            entity.ToTable("tblMedicalRecords");
            entity.HasIndex(e => e.AppointmentId).IsUnique();
            entity.Property(e => e.RecordId).HasColumnName("record_id");
            entity.Property(e => e.AppointmentId).HasColumnName("appointment_id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id");
            entity.Property(e => e.DoctorId).HasColumnName("doctor_id");
            entity.Property(e => e.RecordCode).HasColumnName("record_code").HasMaxLength(30).IsUnicode(false);
            entity.Property(e => e.Diagnosis).HasColumnName("diagnosis").HasMaxLength(500);
            entity.Property(e => e.Symptoms).HasColumnName("symptoms");
            entity.Property(e => e.ClinicalExamination).HasColumnName("clinical_examination");
            entity.Property(e => e.TestResults).HasColumnName("test_results");
            entity.Property(e => e.Prescription).HasColumnName("prescription");
            entity.Property(e => e.DoctorAdvice).HasColumnName("doctor_advice");
            entity.Property(e => e.AttachmentUrl).HasColumnName("attachment_url").HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.FollowUpDate).HasColumnName("follow_up_date").HasColumnType("date");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Appointment).WithOne(p => p.MedicalRecord)
                .HasForeignKey<TblMedicalRecord>(d => d.AppointmentId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Patient).WithMany(p => p.TblMedicalRecords)
                .HasForeignKey(d => d.PatientId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Doctor).WithMany(p => p.TblMedicalRecords)
                .HasForeignKey(d => d.DoctorId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
