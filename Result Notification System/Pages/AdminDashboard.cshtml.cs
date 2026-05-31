using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Result_Notification_System.Pages
{
    public class AdminDashboardModel : PageModel
    {
        private readonly AppDbContext _db;
        public AdminDashboardModel(AppDbContext db) => _db = db;

        public int TotalStudents { get; set; }
        public int TotalResults { get; set; }
        public int NotifiedCount { get; set; }
        public int UnsentCount { get; set; }
        public List<RecentResultDto> RecentResults { get; set; } = new();

        public class RecentResultDto
        {
            public string StudentName { get; set; } = string.Empty;
            public string MatricNumber { get; set; } = string.Empty;
            public string Department { get; set; } = string.Empty;
            public string Session { get; set; } = string.Empty;
            public string Semester { get; set; } = string.Empty;
            public int CourseCount { get; set; }
            public bool NotificationSent { get; set; }
            public DateTime UploadedAt { get; set; }
        }

        public async Task OnGetAsync()
        {
            TotalStudents = await _db.Students.CountAsync();
            TotalResults  = await _db.Results.CountAsync();
            NotifiedCount = await _db.Results.CountAsync(r => r.NotificationSent);
            UnsentCount   = await _db.Results.CountAsync(r => !r.NotificationSent);

            RecentResults = await _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .OrderByDescending(r => r.UploadedAt)
                .Take(6)
                .Select(r => new RecentResultDto
                {
                    StudentName      = r.Student.FullName,
                    MatricNumber     = r.Student.MatricNumber,
                    Department       = r.Student.Department,
                    Session          = r.Session,
                    Semester         = r.Semester,
                    CourseCount      = r.Courses.Count,
                    NotificationSent = r.NotificationSent,
                    UploadedAt       = r.UploadedAt
                })
                .ToListAsync();
        }
    }
}
