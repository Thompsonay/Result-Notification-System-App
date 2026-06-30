using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Result_Notification_System.Pages
{
    public class SenateReviewModel : PageModel
    {
        private readonly AppDbContext _db;
        public SenateReviewModel(AppDbContext db) => _db = db;

        public int QuorumRequired     { get; set; } = 3;
        public int TotalSenateMembers { get; set; }
        public int PendingCount       { get; set; }
        public int? HighlightResultId { get; set; }
        public string? HighlightLevel { get; set; }
        public List<LevelGroup> LevelGroups { get; set; } = new();

        public async Task OnGetAsync(int? highlight, string? level)
        {
            HighlightResultId = highlight;
            HighlightLevel    = level;

            int senateUserId = GetSenateUserId();

            TotalSenateMembers = await _db.SenateUsers.CountAsync();
            PendingCount       = await _db.Results.CountAsync(r => r.Status == "Pending");

            var rawResults = await _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .Include(r => r.SenateVotes)
                .Include(r => r.HodUser)
                .Where(r => r.Status == "Pending")
                .OrderBy(r => r.UploadedAt)
                .ToListAsync();

            var results = rawResults.Select(r => new ReviewResultItem
            {
                Id              = r.Id,
                StudentName     = r.Student.FullName,
                MatricNumber    = r.Student.MatricNumber,
                Department      = r.Student.Department,
                HodName         = r.HodUser != null
                                    ? ((r.HodUser.Title != null ? r.HodUser.Title + " " : "") + r.HodUser.FullName).Trim()
                                    : "—",
                Session         = r.Session,
                Semester        = r.Semester,
                Level           = r.Level,
                CourseCount     = r.Courses.Count,
                ApprovalsCount  = r.SenateVotes.Count(v => v.Vote == "Approved"),
                RejectionsCount = r.SenateVotes.Count(v => v.Vote == "Rejected"),
                QuorumRequired  = 3,
                MyVote          = r.SenateVotes
                                   .Where(v => v.SenateUserId == senateUserId)
                                   .Select(v => v.Vote)
                                   .FirstOrDefault(),
                Courses         = r.Courses.Select(c => new CourseItem
                {
                    CourseCode  = c.CourseCode,
                    CourseTitle = c.CourseTitle,
                    CreditUnits = c.CreditUnits,
                    Score       = c.Score,
                    Grade       = c.Grade
                }).ToList()
            }).ToList();

            LevelGroups = results
                .GroupBy(r => r.Level)
                .OrderBy(g => int.TryParse(g.Key, out var lvl) ? lvl : int.MaxValue)
                .ThenBy(g => g.Key)
                .Select(g =>
                {
                    var groupResults = g.ToList();
                    var courseSummary = groupResults
                        .SelectMany(r => r.Courses)
                        .GroupBy(c => new { c.CourseCode, c.CourseTitle })
                        .Select(cg => new CourseSummaryItem
                        {
                            CourseCode    = cg.Key.CourseCode,
                            CourseTitle   = cg.Key.CourseTitle,
                            TotalStudents = cg.Count(),
                            PassCount     = cg.Count(c => c.Grade != "F"),
                            FailCount     = cg.Count(c => c.Grade == "F")
                        })
                        .OrderBy(c => c.CourseCode)
                        .ToList();

                    return new LevelGroup
                    {
                        Level         = g.Key,
                        Results       = groupResults,
                        CourseSummary = courseSummary
                    };
                })
                .ToList();
        }

        public async Task<IActionResult> OnPostVoteLevelAsync(string level, string vote, string? comment)
        {
            if (!User.IsInRole("Senate"))
                return RedirectToPage("/SenateLogin");

            if (vote != "Approved" && vote != "Rejected")
                return RedirectToPage("/SenateReview");

            int senateUserId = GetSenateUserId();
            if (senateUserId == 0)
                return RedirectToPage("/SenateLogin");

            var resultIds = await _db.Results
                .Where(r => r.Status == "Pending" && r.Level == level)
                .Where(r => !r.SenateVotes.Any(v => v.SenateUserId == senateUserId))
                .Select(r => r.Id)
                .ToListAsync();

            foreach (var resultId in resultIds)
                await CastVoteAsync(resultId, senateUserId, vote, comment);

            return RedirectToPage("/SenateReview", new { level });
        }

        private int GetSenateUserId() =>
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var sid) ? sid : 0;

        private async Task CastVoteAsync(int resultId, int senateUserId, string vote, string? comment)
        {
            bool alreadyVoted = await _db.SenateVotes
                .AnyAsync(v => v.ResultId == resultId && v.SenateUserId == senateUserId);
            if (alreadyVoted)
                return;

            _db.SenateVotes.Add(new SenateVote
            {
                ResultId     = resultId,
                SenateUserId = senateUserId,
                Vote         = vote,
                Comment      = comment,
                VotedAt      = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            // Check quorum: 3 approvals = Approved, 3 rejections = Rejected
            var result = await _db.Results
                .Include(r => r.SenateVotes)
                .FirstOrDefaultAsync(r => r.Id == resultId);
            if (result == null)
                return;

            int approvals  = result.SenateVotes.Count(v => v.Vote == "Approved");
            int rejections = result.SenateVotes.Count(v => v.Vote == "Rejected");

            if (approvals >= 3)
            {
                result.Status = "Approved";
                if (!string.IsNullOrWhiteSpace(comment))
                    result.SenateComment = comment;
                await _db.SaveChangesAsync();
            }
            else if (rejections >= 3)
            {
                result.Status = "Rejected";
                if (!string.IsNullOrWhiteSpace(comment))
                    result.SenateComment = comment;
                await _db.SaveChangesAsync();
            }
        }

        public class LevelGroup
        {
            public string Level { get; set; } = string.Empty;
            public List<ReviewResultItem> Results { get; set; } = new();
            public List<CourseSummaryItem> CourseSummary { get; set; } = new();
            public int PendingForMeCount => Results.Count(r => r.MyVote == null);
        }

        public class ReviewResultItem
        {
            public int     Id              { get; set; }
            public string  StudentName     { get; set; } = string.Empty;
            public string  MatricNumber    { get; set; } = string.Empty;
            public string  Department      { get; set; } = string.Empty;
            public string  HodName         { get; set; } = string.Empty;
            public string  Session         { get; set; } = string.Empty;
            public string  Semester        { get; set; } = string.Empty;
            public string  Level           { get; set; } = string.Empty;
            public int     CourseCount     { get; set; }
            public int     ApprovalsCount  { get; set; }
            public int     RejectionsCount { get; set; }
            public int     QuorumRequired  { get; set; } = 3;
            public string? MyVote          { get; set; }
            public List<CourseItem> Courses { get; set; } = new();
        }

        public class CourseItem
        {
            public string CourseCode  { get; set; } = string.Empty;
            public string CourseTitle { get; set; } = string.Empty;
            public int    CreditUnits { get; set; }
            public int    Score       { get; set; }
            public string Grade       { get; set; } = string.Empty;
        }

        public class CourseSummaryItem
        {
            public string CourseCode    { get; set; } = string.Empty;
            public string CourseTitle   { get; set; } = string.Empty;
            public int    TotalStudents { get; set; }
            public int    PassCount     { get; set; }
            public int    FailCount     { get; set; }
        }
    }
}
