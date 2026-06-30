using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Result_Notification_System.Pages
{
    public class SenateHistoryModel : PageModel
    {
        private readonly AppDbContext _db;
        public SenateHistoryModel(AppDbContext db) => _db = db;

        public int TotalApproved { get; set; }
        public int TotalRejected { get; set; }
        public List<VoteHistoryItem> Votes { get; set; } = new();

        public async Task OnGetAsync()
        {
            int senateUserId = int.TryParse(
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var sid) ? sid : 0;

            TotalApproved = await _db.SenateVotes
                .CountAsync(v => v.SenateUserId == senateUserId && v.Vote == "Approved");
            TotalRejected = await _db.SenateVotes
                .CountAsync(v => v.SenateUserId == senateUserId && v.Vote == "Rejected");

            Votes = await _db.SenateVotes
                .Include(v => v.Result)
                    .ThenInclude(r => r.Student)
                .Where(v => v.SenateUserId == senateUserId)
                .OrderByDescending(v => v.VotedAt)
                .Select(v => new VoteHistoryItem
                {
                    StudentName  = v.Result.Student.FullName,
                    MatricNumber = v.Result.Student.MatricNumber,
                    Department   = v.Result.Student.Department,
                    Session      = v.Result.Session,
                    Semester     = v.Result.Semester,
                    Vote         = v.Vote,
                    Comment      = v.Comment,
                    ResultStatus = v.Result.Status,
                    VotedAt      = v.VotedAt
                })
                .ToListAsync();
        }

        public class VoteHistoryItem
        {
            public string StudentName { get; set; } = string.Empty;
            public string MatricNumber { get; set; } = string.Empty;
            public string Department { get; set; } = string.Empty;
            public string Session { get; set; } = string.Empty;
            public string Semester { get; set; } = string.Empty;
            public string Vote { get; set; } = string.Empty;
            public string? Comment { get; set; }
            public string ResultStatus { get; set; } = string.Empty;
            public DateTime VotedAt { get; set; }
        }
    }
}
