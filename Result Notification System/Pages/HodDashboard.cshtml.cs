using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Result_Notification_System.Pages
{
    public class HodDashboardModel : PageModel
    {
        private readonly AppDbContext _db;
        public HodDashboardModel(AppDbContext db) => _db = db;

        public string DepartmentName { get; set; } = string.Empty;
        public string CollegeName    { get; set; } = string.Empty;
        public string HodFullName    { get; set; } = string.Empty;
        public int TotalStudents  { get; set; }
        public int TotalSubmitted { get; set; }
        public int PendingCount   { get; set; }
        public int ApprovedCount  { get; set; }
        public int RejectedCount  { get; set; }
        public List<RecentResultItem> RecentResults { get; set; } = new();

        public async Task OnGetAsync()
        {
            DepartmentName = User.FindFirst("Department")?.Value ?? string.Empty;
            CollegeName    = User.FindFirst("Faculty")?.Value    ?? string.Empty;
            HodFullName    = User.FindFirst("FullName")?.Value   ?? User.Identity?.Name ?? "HOD";

            if (string.IsNullOrEmpty(DepartmentName)) return;

            TotalStudents = await _db.Students
                .CountAsync(s => s.Department == DepartmentName);

            TotalSubmitted = await _db.Results
                .CountAsync(r => r.Student.Department == DepartmentName);

            PendingCount = await _db.Results
                .CountAsync(r => r.Student.Department == DepartmentName && r.Status == "Pending");

            ApprovedCount = await _db.Results
                .CountAsync(r => r.Student.Department == DepartmentName && r.Status == "Approved");

            RejectedCount = await _db.Results
                .CountAsync(r => r.Student.Department == DepartmentName && r.Status == "Rejected");

            RecentResults = await _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .Where(r => r.Student.Department == DepartmentName)
                .OrderByDescending(r => r.UploadedAt)
                .Take(8)
                .Select(r => new RecentResultItem
                {
                    Id          = r.Id,
                    StudentName = r.Student.FullName,
                    MatricNumber = r.Student.MatricNumber,
                    Session     = r.Session,
                    Semester    = r.Semester,
                    CourseCount = r.Courses.Count,
                    Status      = r.Status,
                    UploadedAt  = r.UploadedAt
                })
                .ToListAsync();
        }

        public class RecentResultItem
        {
            public int Id { get; set; }
            public string StudentName  { get; set; } = string.Empty;
            public string MatricNumber { get; set; } = string.Empty;
            public string Session      { get; set; } = string.Empty;
            public string Semester     { get; set; } = string.Empty;
            public int CourseCount { get; set; }
            public string Status   { get; set; } = "Pending";
            public DateTime UploadedAt { get; set; }
        }
    }
}
