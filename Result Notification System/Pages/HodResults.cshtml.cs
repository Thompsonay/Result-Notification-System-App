using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Result_Notification_System.Pages
{
    public class HodResultsModel : PageModel
    {
        private readonly AppDbContext _db;
        public HodResultsModel(AppDbContext db) => _db = db;

        public string? CurrentFilter { get; set; }
        public List<ResultItem> Results { get; set; } = new();

        public async Task OnGetAsync(string? filter)
        {
            CurrentFilter = filter ?? "all";

            string department = User.FindFirst("Department")?.Value ?? string.Empty;
            if (string.IsNullOrEmpty(department)) return;

            var query = _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .Include(r => r.SenateVotes)
                .Where(r => r.Student.Department == department);

            query = CurrentFilter switch
            {
                "pending"  => query.Where(r => r.Status == "Pending"),
                "approved" => query.Where(r => r.Status == "Approved"),
                "rejected" => query.Where(r => r.Status == "Rejected"),
                _ => query
            };

            Results = await query
                .OrderByDescending(r => r.UploadedAt)
                .Select(r => new ResultItem
                {
                    Id             = r.Id,
                    StudentName    = r.Student.FullName,
                    MatricNumber   = r.Student.MatricNumber,
                    Session        = r.Session,
                    Semester       = r.Semester,
                    Level          = r.Level,
                    CourseCount    = r.Courses.Count,
                    Status         = r.Status,
                    ApprovalsCount = r.SenateVotes.Count(v => v.Vote == "Approved"),
                    TotalVotes     = r.SenateVotes.Count,
                    QuorumRequired = 3,
                    SenateComment  = r.SenateComment,
                    UploadedAt     = r.UploadedAt
                })
                .ToListAsync();
        }

        public class ResultItem
        {
            public int Id { get; set; }
            public string StudentName { get; set; } = string.Empty;
            public string MatricNumber { get; set; } = string.Empty;
            public string Session { get; set; } = string.Empty;
            public string Semester { get; set; } = string.Empty;
            public string Level { get; set; } = string.Empty;
            public int CourseCount { get; set; }
            public string Status { get; set; } = "Pending";
            public int ApprovalsCount { get; set; }
            public int TotalVotes { get; set; }
            public int QuorumRequired { get; set; } = 3;
            public string? SenateComment { get; set; }
            public DateTime UploadedAt { get; set; }
        }
    }
}
