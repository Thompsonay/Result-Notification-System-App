using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Result_Notification_System.Pages
{
    public class SenateDashboardModel : PageModel
    {
        private readonly AppDbContext _db;
        public SenateDashboardModel(AppDbContext db) => _db = db;

        public int PendingCount       { get; set; }
        public int MyApprovedCount    { get; set; }
        public int MyRejectedCount    { get; set; }
        public int TotalResolvedCount { get; set; }
        public List<PendingResultItem> PendingResults { get; set; } = new();

        public async Task OnGetAsync()
        {
            int senateUserId = int.TryParse(
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var sid) ? sid : 0;

            // All results still awaiting Senate decision
            PendingCount = await _db.Results
                .CountAsync(r => r.Status == "Pending");

            // My personal vote counts
            MyApprovedCount = await _db.SenateVotes
                .CountAsync(v => v.SenateUserId == senateUserId && v.Vote == "Approved");

            MyRejectedCount = await _db.SenateVotes
                .CountAsync(v => v.SenateUserId == senateUserId && v.Vote == "Rejected");

            TotalResolvedCount = await _db.Results
                .CountAsync(r => r.Status == "Approved" || r.Status == "Rejected");

            // Load the pending queue with vote info
            PendingResults = await _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .Include(r => r.SenateVotes)
                .Include(r => r.HodUser)
                .Where(r => r.Status == "Pending")
                .OrderBy(r => r.UploadedAt)
                .Select(r => new PendingResultItem
                {
                    Id             = r.Id,
                    StudentName    = r.Student.FullName,
                    MatricNumber   = r.Student.MatricNumber,
                    Department     = r.Student.Department,
                    HodName        = r.HodUser != null
                                        ? (r.HodUser.Title + " " + r.HodUser.FullName).Trim()
                                        : "—",
                    Session        = r.Session,
                    Semester       = r.Semester,
                    Level          = r.Level,
                    CourseCount    = r.Courses.Count,
                    ApprovalsCount = r.SenateVotes.Count(v => v.Vote == "Approved"),
                    QuorumRequired = 3,
                    MyVote         = r.SenateVotes
                                      .Where(v => v.SenateUserId == senateUserId)
                                      .Select(v => v.Vote)
                                      .FirstOrDefault()
                })
                .ToListAsync();
        }

        public class PendingResultItem
        {
            public int    Id             { get; set; }
            public string StudentName    { get; set; } = string.Empty;
            public string MatricNumber   { get; set; } = string.Empty;
            public string Department     { get; set; } = string.Empty;
            public string HodName        { get; set; } = string.Empty;
            public string Session        { get; set; } = string.Empty;
            public string Semester       { get; set; } = string.Empty;
            public string Level          { get; set; } = string.Empty;
            public int    CourseCount    { get; set; }
            public int    ApprovalsCount { get; set; }
            public int    QuorumRequired { get; set; } = 3;
            public string? MyVote        { get; set; }
        }
    }
}
