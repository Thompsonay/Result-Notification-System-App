using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Result_Notification_System;
using Result_Notification_System.Services;
using System.Text;

namespace Result_Notification_System.Pages
{
    public class AdminResultsUploadModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly INotificationService _notify;

        public AdminResultsUploadModel(AppDbContext db, INotificationService notify)
        {
            _db = db;
            _notify = notify;
        }

        [BindProperty] public string Department { get; set; } = string.Empty;
        [BindProperty] public string Session { get; set; } = string.Empty;
        [BindProperty] public string Level { get; set; } = string.Empty;
        [BindProperty] public string Semester { get; set; } = string.Empty;

        public List<RecentUploadDto> RecentUploads { get; set; } = new();
        public UploadResult? LastUpload { get; set; }

        public class RecentUploadDto
        {
            public string Department { get; set; } = string.Empty;
            public string Level { get; set; } = string.Empty;
            public string Session { get; set; } = string.Empty;
            public string Semester { get; set; } = string.Empty;
            public int StudentCount { get; set; }
            public DateTime UploadedAt { get; set; }
        }

        public class UploadResult
        {
            public int Saved { get; set; }
            public int Notified { get; set; }
            public int NoContact { get; set; }
            public int Errors { get; set; }
            public List<string> ErrorMessages { get; set; } = new();
        }

        public async Task OnGetAsync()
        {
            RecentUploads = await _db.Results
                .Include(r => r.Student)
                .GroupBy(r => new { r.Session, r.Semester, Date = r.UploadedAt.Date, r.Student.Department, r.Student.Level })
                .OrderByDescending(g => g.Key.Date)
                .Take(5)
                .Select(g => new RecentUploadDto
                {
                    Department = g.Key.Department,
                    Level = g.Key.Level,
                    Session = g.Key.Session,
                    Semester = g.Key.Semester,
                    StudentCount = g.Count(),
                    UploadedAt = g.Max(r => r.UploadedAt)
                })
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostAsync(IFormFile csvFile)
        {

            if (string.IsNullOrWhiteSpace(Department) || string.IsNullOrWhiteSpace(Session) || string.IsNullOrWhiteSpace(Semester) || string.IsNullOrWhiteSpace(Level))
            {
                ModelState.AddModelError(string.Empty, "Department, Session, Semester and Level are required.");
                await OnGetAsync();
                return Page();
            }

            var result = new UploadResult();

            if (csvFile == null || csvFile.Length == 0)
            {
                result.Errors = 1;
                result.ErrorMessages.Add("No file uploaded.");
                LastUpload = result;
                await OnGetAsync();
                return Page();
            }

            using var reader = new StreamReader(csvFile.OpenReadStream());
            var headerLine = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(headerLine))
            {
                result.Errors = 1;
                result.ErrorMessages.Add("CSV file is empty.");
                LastUpload = result;
                await OnGetAsync();
                return Page();
            }

            // Header: FullName, MatricNumber, Department, Level, [CourseCode...]
            var headers = SplitCsvLine(headerLine);
            if (headers.Length < 5)
            {
                result.Errors = 1;
                result.ErrorMessages.Add("CSV must have at least 5 columns: FullName, MatricNumber, Department, Level, then course codes.");
                LastUpload = result;
                await OnGetAsync();
                return Page();
            }

            var courseCodes = headers.Skip(4).Select(h => h.Trim()).ToArray();
            int rowNumber = 1;
            var savedResults = new List<(Result res, Student stu)>();

            while (!reader.EndOfStream)
            {
                rowNumber++;
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = SplitCsvLine(line);
                if (cols.Length < 5)
                {
                    result.Errors++;
                    if (result.ErrorMessages.Count < 10)
                        result.ErrorMessages.Add($"Row {rowNumber}: not enough columns.");
                    continue;
                }

                var matric = cols[1].Trim();
                var rowDept = cols.Length > 2 ? cols[2].Trim() : string.Empty;
                var rowLevel = cols.Length > 3 ? cols[3].Trim() : string.Empty;

                if (string.IsNullOrWhiteSpace(matric))
                {
                    result.Errors++;
                    if (result.ErrorMessages.Count < 10)
                        result.ErrorMessages.Add($"Row {rowNumber}: MatricNumber is empty.");
                    continue;
                }

                // Skip rows that don't belong to the selected department or level
                if (!string.IsNullOrWhiteSpace(rowDept) &&
                    !rowDept.Equals(Department.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!string.IsNullOrWhiteSpace(rowLevel) &&
                    !rowLevel.Equals(Level.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                var student = await _db.Students.FirstOrDefaultAsync(s => s.MatricNumber == matric);
                if (student == null)
                {
                    result.Errors++;
                    if (result.ErrorMessages.Count < 10)
                        result.ErrorMessages.Add($"Row {rowNumber}: Student '{matric}' not found. Import students first.");
                    continue;
                }

                // Remove existing result for this student/session/semester before re-uploading
                var existing = await _db.Results
                    .Include(r => r.Courses)
                    .FirstOrDefaultAsync(r => r.StudentId == student.Id && r.Session == Session && r.Semester == Semester);
                if (existing != null)
                {
                    _db.ResultCourses.RemoveRange(existing.Courses);
                    _db.Results.Remove(existing);
                }

                var newResult = new Result
                {
                    StudentId = student.Id,
                    Session = Session,
                    Semester = Semester,
                    UploadedAt = DateTime.UtcNow
                };

                for (int i = 0; i < courseCodes.Length; i++)
                {
                    var scoreStr = i + 4 < cols.Length ? cols[i + 4].Trim() : "";
                    if (!int.TryParse(scoreStr, out int score)) continue;
                    score = Math.Clamp(score, 0, 100);

                    newResult.Courses.Add(new ResultCourse
                    {
                        CourseCode = courseCodes[i],
                        Score = score,
                        Grade = CalcGrade(score)
                    });
                }

                if (!newResult.Courses.Any())
                {
                    result.Errors++;
                    if (result.ErrorMessages.Count < 10)
                        result.ErrorMessages.Add($"Row {rowNumber}: No valid scores found for '{matric}'.");
                    continue;
                }

                _db.Results.Add(newResult);
                result.Saved++;
                savedResults.Add((newResult, student));
            }

            await _db.SaveChangesAsync();

            // Send notifications for each saved result
            foreach (var (res, stu) in savedResults)
            {
                bool hasContact = !string.IsNullOrWhiteSpace(stu.ParentEmail) ||
                                  !string.IsNullOrWhiteSpace(stu.ParentWhatsApp);
                if (hasContact)
                {
                    await _notify.NotifyParentAsync(res.Id);
                    result.Notified++;
                }
                else
                {
                    result.NoContact++;
                }
            }

            LastUpload = result;
            await OnGetAsync();
            return Page();
        }

        public IActionResult OnGetTemplate()
        {
            var csv = new StringBuilder();
            csv.AppendLine("FullName,MatricNumber,Department,Level,CSC201,CSC203,CSC205,CSC207,CSC209");
            csv.AppendLine("John Adewale,CSC/2021/001,Computer Science,300,78,65,82,70,55");
            csv.AppendLine("Fatima Bello,CSC/2021/002,Computer Science,300,90,88,76,91,84");

            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "results_template.csv");
        }

        public static string CalcGrade(int score) => score switch
        {
            >= 70 => "A",
            >= 60 => "B",
            >= 50 => "C",
            // School does not use E grade — treat 40-49 as D
            >= 40 => "D",
            _ => "F"
        };

        private static string[] SplitCsvLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var current = new StringBuilder();
            foreach (char c in line)
            {
                if (c == '"') inQuotes = !inQuotes;
                else if (c == ',' && !inQuotes) { result.Add(current.ToString()); current.Clear(); }
                else current.Append(c);
            }
            result.Add(current.ToString());
            return result.ToArray();
        }
    }
}
