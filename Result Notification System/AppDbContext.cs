using Microsoft.EntityFrameworkCore;

namespace Result_Notification_System
{
    public class AdminUser
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? StaffId { get; set; }
        public string? AdminUnit { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class HodUser
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string StaffId { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string HodPosition { get; set; } = string.Empty;
        public string Faculty { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SenateUser
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string StaffId { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string SenateRole { get; set; } = string.Empty;
        public string Faculty { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class Student
    {
        public int Id { get; set; }
        public string MatricNumber { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string College { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public string? ParentName { get; set; }
        public string? ParentEmail { get; set; }
        public string? ParentWhatsApp { get; set; }
        public string? ParentChannel { get; set; }
        public int? HodUserId { get; set; }
        public HodUser? HodUser { get; set; }
        public List<Result> Results { get; set; } = new();
    }

    public class Result
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public Student Student { get; set; } = null!;
        public string Session { get; set; } = string.Empty;
        public string Semester { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public int? HodUserId { get; set; }
        public HodUser? HodUser { get; set; }
        public string? SenateComment { get; set; }
        public decimal? GPA  { get; set; }
        public decimal? CGPA { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        public bool NotificationSent { get; set; }
        public List<ResultCourse> Courses { get; set; } = new();
        public List<SenateVote> SenateVotes { get; set; } = new();
    }

    public class ResultCourse
    {
        public int Id { get; set; }
        public int ResultId { get; set; }
        public Result Result { get; set; } = null!;
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public int CreditUnits { get; set; } = 3;
        public int Score { get; set; }
        public string Grade { get; set; } = string.Empty;
    }

    public class SenateVote
    {
        public int Id { get; set; }
        public int ResultId { get; set; }
        public Result Result { get; set; } = null!;
        public int SenateUserId { get; set; }
        public SenateUser SenateUser { get; set; } = null!;
        public string Vote { get; set; } = string.Empty;
        public string? Comment { get; set; }
        public DateTime VotedAt { get; set; } = DateTime.UtcNow;
    }

    public class NotificationLog
    {
        public int Id { get; set; }
        public int ResultId { get; set; }
        public Result Result { get; set; } = null!;
        public string Channel { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }

    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
        public DbSet<HodUser> HodUsers => Set<HodUser>();
        public DbSet<SenateUser> SenateUsers => Set<SenateUser>();
        public DbSet<Student> Students => Set<Student>();
        public DbSet<Result> Results => Set<Result>();
        public DbSet<ResultCourse> ResultCourses => Set<ResultCourse>();
        public DbSet<SenateVote> SenateVotes => Set<SenateVote>();
        public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    }
}
