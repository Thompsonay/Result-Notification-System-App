using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;

namespace Result_Notification_System.Pages
{
    public class HodResultUploadModel : PageModel
    {
        private readonly AppDbContext _db;
        public HodResultUploadModel(AppDbContext db) => _db = db;

        public UploadResult? LastUpload    { get; set; }
        public string?       DepartmentName { get; set; }
        public string?       Session        { get; set; }
        public string?       Semester       { get; set; }
        public string?       Level          { get; set; }

        public void OnGet()
        {
            DepartmentName = User.FindFirst("Department")?.Value;
        }

        public async Task<IActionResult> OnPostAsync(
            string session, string semester, string level, IFormFile? csvFile)
        {
            Session        = session;
            Semester       = semester;
            Level          = level;
            DepartmentName = User.FindFirst("Department")?.Value ?? string.Empty;

            int? hodUserId = int.TryParse(
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var hid) ? hid : null;

            if (string.IsNullOrWhiteSpace(session) || string.IsNullOrWhiteSpace(semester) || string.IsNullOrWhiteSpace(level))
            {
                LastUpload = Error("Please fill in Session, Semester, and Level before uploading.");
                return Page();
            }

            if (csvFile == null || csvFile.Length == 0)
            {
                LastUpload = Error("Please select a file to upload.");
                return Page();
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                LastUpload = Error("Only .csv files are accepted.");
                return Page();
            }

            var result = new UploadResult();
            using var reader = new StreamReader(csvFile.OpenReadStream());

            var headerLine = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(headerLine))
            {
                LastUpload = Error("The file is empty.");
                return Page();
            }

            // Auto-detect separator: tab or comma
            char sep = headerLine.Contains('\t') ? '\t' : ',';
            var headers = headerLine.Split(sep)
                          .Select(h => h.Trim().Trim('"'))
                          .ToArray();

            // Fixed column indices
            int iMatric = FindCol(headers, "MatricNumber");
            int iName   = FindCol(headers, "FullName");
            int iGPA    = FindCol(headers, "GPA");
            int iCGPA   = FindCol(headers, "CGPA");

            if (iMatric < 0)
            {
                LastUpload = Error("Column 'MatricNumber' not found in the file.");
                return Page();
            }

            // Discover course pairs: columns ending in _Score
            var courses = new List<(string Code, int ScoreIdx, int GradeIdx)>();
            for (int i = 0; i < headers.Length; i++)
            {
                if (headers[i].EndsWith("_Score", StringComparison.OrdinalIgnoreCase))
                {
                    string code      = headers[i][..^6]; // strip "_Score"
                    int gradeIdx     = FindCol(headers, code + "_Grade");
                    courses.Add((code, i, gradeIdx));
                }
            }

            if (courses.Count == 0)
            {
                LastUpload = Error("No course columns found. Expected columns like CSC401_Score, CSC401_Grade.");
                return Page();
            }

            int rowNum = 1;
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                rowNum++;
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = line.Split(sep).Select(c => c.Trim().Trim('"')).ToArray();

                var matric = Col(cols, iMatric).ToUpper();
                if (string.IsNullOrEmpty(matric))
                {
                    result.Errors++;
                    result.ErrorMessages.Add($"Row {rowNum}: MatricNumber is empty — skipped.");
                    continue;
                }

                // Find the student in this HOD's department
                var student = await _db.Students
                    .FirstOrDefaultAsync(s => s.MatricNumber == matric
                                           && s.Department   == DepartmentName);
                if (student == null)
                {
                    result.Errors++;
                    result.ErrorMessages.Add($"Row {rowNum}: Student '{matric}' not found in your department — skipped.");
                    continue;
                }

                // Remove existing result for same student+session+semester (re-upload)
                var existing = await _db.Results
                    .Include(r => r.Courses)
                    .FirstOrDefaultAsync(r => r.StudentId == student.Id
                                           && r.Session   == session
                                           && r.Semester  == semester);
                if (existing != null)
                {
                    _db.ResultCourses.RemoveRange(existing.Courses);
                    _db.Results.Remove(existing);
                }

                // Parse GPA / CGPA
                decimal.TryParse(Col(cols, iGPA),  out var gpa);
                decimal.TryParse(Col(cols, iCGPA), out var cgpa);

                var resultRecord = new Result
                {
                    StudentId       = student.Id,
                    Session         = session,
                    Semester        = semester,
                    Level           = level,
                    Status          = "Pending",
                    HodUserId       = hodUserId,
                    GPA             = gpa  > 0 ? gpa  : null,
                    CGPA            = cgpa > 0 ? cgpa : null,
                    UploadedAt      = DateTime.UtcNow,
                    NotificationSent = false
                };

                // Add courses
                foreach (var (code, scoreIdx, gradeIdx) in courses)
                {
                    var scoreStr = Col(cols, scoreIdx);
                    if (string.IsNullOrEmpty(scoreStr)) continue;

                    if (!int.TryParse(scoreStr, out int score)) continue;

                    string grade = gradeIdx >= 0 ? Col(cols, gradeIdx) : ScoreToGrade(score);
                    if (string.IsNullOrEmpty(grade)) grade = ScoreToGrade(score);

                    resultRecord.Courses.Add(new ResultCourse
                    {
                        CourseCode   = code,
                        CourseTitle  = string.Empty,
                        CreditUnits  = 3,
                        Score        = score,
                        Grade        = grade
                    });
                }

                if (resultRecord.Courses.Count == 0)
                {
                    result.Errors++;
                    result.ErrorMessages.Add($"Row {rowNum}: No valid course scores for {matric} — skipped.");
                    continue;
                }

                _db.Results.Add(resultRecord);
                result.Saved++;
            }

            if (result.Saved > 0)
                await _db.SaveChangesAsync();

            LastUpload = result;
            return Page();
        }

        public IActionResult OnGetTemplate()
        {
            // Build a sample template matching the user's actual format
            var sb = new StringBuilder();
            sb.Append("FullName\tMatricNumber\tDepartment\tLevel\t");
            sb.Append("CSC401_Score\tCSC401_Grade\tCSC403_Score\tCSC403_Grade\t");
            sb.Append("CSC405_Score\tCSC405_Grade\tCSC407_Score\tCSC407_Grade\t");
            sb.Append("CSC411_Score\tCSC411_Grade\tCSC413_Score\tCSC413_Grade\t");
            sb.AppendLine("GPA\tCGPA");

            // Example row
            sb.Append("John Doe\tCSC/2021/001\tComputer Science\t400\t");
            sb.Append("75\tA\t62\tB\t55\tC\t70\tA\t48\tD\t66\tB\t");
            sb.AppendLine("3.33\t3.20");

            var bytes = Encoding.UTF8.GetPreamble()
                        .Concat(Encoding.UTF8.GetBytes(sb.ToString()))
                        .ToArray();

            return new FileContentResult(bytes, "text/csv;charset=utf-8")
            {
                FileDownloadName = "result_upload_template.csv"
            };
        }

        // ── helpers ──────────────────────────────────────────────────────────

        private static UploadResult Error(string msg) =>
            new() { Errors = 1, ErrorMessages = new List<string> { msg } };

        private static int FindCol(string[] headers, string name) =>
            Array.FindIndex(headers, h => h.Equals(name, StringComparison.OrdinalIgnoreCase));

        private static string Col(string[] cols, int idx) =>
            idx >= 0 && idx < cols.Length ? cols[idx] : string.Empty;

        private static string ScoreToGrade(int score) => score switch
        {
            >= 70 => "A",
            >= 60 => "B",
            >= 50 => "C",
            >= 45 => "D",
            _     => "F"
        };

        public class UploadResult
        {
            public int Saved  { get; set; }
            public int Errors { get; set; }
            public List<string> ErrorMessages { get; set; } = new();
        }
    }
}
