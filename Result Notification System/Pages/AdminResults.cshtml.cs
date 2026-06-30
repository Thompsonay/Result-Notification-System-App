using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Result_Notification_System;
using Result_Notification_System.Services;
using System.Text;

namespace Result_Notification_System.Pages
{
    public class AdminResultsModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IEmailService _email;
        private readonly IWhatsAppService _whatsapp;

        public AdminResultsModel(AppDbContext db, IEmailService email, IWhatsAppService whatsapp)
        {
            _db = db;
            _email = email;
            _whatsapp = whatsapp;
        }

        public List<ResultDto> Results { get; set; } = new();
        public int TotalResults { get; set; }
        public int SentCount { get; set; }
        public int UnsentCount { get; set; }
        public int PageNum { get; set; } = 1;
        public int PageSize { get; set; } = 15;
        public int TotalPages => (int)Math.Ceiling((double)TotalResults / PageSize);
        public string? SendMessage { get; set; }

        public class ResultDto
        {
            public int Id { get; set; }
            public string StudentName { get; set; } = string.Empty;
            public string MatricNumber { get; set; } = string.Empty;
            public string Department { get; set; } = string.Empty;
            public string Level { get; set; } = string.Empty;
            public string Session { get; set; } = string.Empty;
            public string Semester { get; set; } = string.Empty;
            public int CourseCount { get; set; }
            public bool NotificationSent { get; set; }
            public DateTime UploadedAt { get; set; }
        }

        public async Task OnGetAsync(int pageNum = 1)
        {
            PageNum = pageNum;

            SentCount   = await _db.Results.CountAsync(r => r.Status == "Approved" && r.NotificationSent);
            UnsentCount = await _db.Results.CountAsync(r => r.Status == "Approved" && !r.NotificationSent);
            TotalResults = await _db.Results.CountAsync(r => r.Status == "Approved");

            Results = await _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .Where(r => r.Status == "Approved")
                .OrderByDescending(r => r.UploadedAt)
                .Skip((PageNum - 1) * PageSize)
                .Take(PageSize)
                .Select(r => new ResultDto
                {
                    Id = r.Id,
                    StudentName = r.Student.FullName,
                    MatricNumber = r.Student.MatricNumber,
                    Department = r.Student.Department,
                    Level = r.Student.Level,
                    Session = r.Session,
                    Semester = r.Semester,
                    CourseCount = r.Courses.Count,
                    NotificationSent = r.NotificationSent,
                    UploadedAt = r.UploadedAt
                })
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostSendAsync(int resultId)
        {
            var result = await _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .FirstOrDefaultAsync(r => r.Id == resultId && r.Status == "Approved");

            if (result == null) return RedirectToPage();

            var student = result.Student;
            var channel = student.ParentChannel ?? "Email";
            var subject = $"Academic Result — {student.FullName} | {result.Session} {result.Semester}";

            try
            {
                if (IsChannel(channel, "Email", "Both") && !string.IsNullOrWhiteSpace(student.ParentEmail))
                {
                    await _email.SendAsync(student.ParentEmail, subject, BuildHtmlEmail(student, result));
                    _db.NotificationLogs.Add(new NotificationLog { ResultId = resultId, Channel = "Email", Status = "Sent" });
                }
                if (IsChannel(channel, "WhatsApp", "Both") && !string.IsNullOrWhiteSpace(student.ParentWhatsApp))
                {
                    await _whatsapp.SendAsync(student.ParentWhatsApp, BuildWhatsAppTemplateData(student, result));
                    _db.NotificationLogs.Add(new NotificationLog { ResultId = resultId, Channel = "WhatsApp", Status = "Sent" });
                }
                result.NotificationSent = true;
            }
            catch (Exception ex)
            {
                _db.NotificationLogs.Add(new NotificationLog { ResultId = resultId, Channel = channel, Status = "Failed", ErrorMessage = ex.Message });
            }

            await _db.SaveChangesAsync();
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostSendAllAsync()
        {
            var unsent = await _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .Where(r => r.Status == "Approved" && !r.NotificationSent)
                .ToListAsync();

            foreach (var result in unsent)
            {
                var student = result.Student;
                var channel = student.ParentChannel ?? "Email";
                var subject = $"Academic Result — {student.FullName} | {result.Session} {result.Semester}";
                try
                {
                    if (IsChannel(channel, "Email", "Both") && !string.IsNullOrWhiteSpace(student.ParentEmail))
                    {
                        await _email.SendAsync(student.ParentEmail, subject, BuildHtmlEmail(student, result));
                        _db.NotificationLogs.Add(new NotificationLog { ResultId = result.Id, Channel = "Email", Status = "Sent" });
                    }
                    if (IsChannel(channel, "WhatsApp", "Both") && !string.IsNullOrWhiteSpace(student.ParentWhatsApp))
                    {
                        await _whatsapp.SendAsync(student.ParentWhatsApp, BuildWhatsAppTemplateData(student, result));
                        _db.NotificationLogs.Add(new NotificationLog { ResultId = result.Id, Channel = "WhatsApp", Status = "Sent" });
                    }
                    result.NotificationSent = true;
                }
                catch (Exception ex)
                {
                    _db.NotificationLogs.Add(new NotificationLog { ResultId = result.Id, Channel = channel, Status = "Failed", ErrorMessage = ex.Message });
                }
            }

            await _db.SaveChangesAsync();
            return RedirectToPage();
        }

        private static bool IsChannel(string channel, params string[] accepted) =>
            accepted.Any(a => string.Equals(channel, a, StringComparison.OrdinalIgnoreCase));

        // WhatsApp templates only support a handful of short variables (no dynamic
        // course tables) — keys here must match the variable names configured on
        // the approved template in the Termii dashboard.
        private static Dictionary<string, string> BuildWhatsAppTemplateData(Student s, Result r)
        {
            static int GradePoint(string grade) => grade switch
            {
                "A" => 5, "B" => 4, "C" => 3, "D" => 2, "E" => 1, _ => 0
            };

            int totalUnits = r.Courses.Sum(c => c.CreditUnits);
            double totalPoints = r.Courses.Sum(c => c.CreditUnits * GradePoint(c.Grade));
            double gpa = totalUnits > 0 ? Math.Round(totalPoints / totalUnits, 2) : 0;

            return new Dictionary<string, string>
            {
                ["parent_name"] = s.ParentName ?? "Parent/Guardian",
                ["student_name"] = s.FullName,
                ["session"] = r.Session,
                ["semester"] = r.Semester,
                ["gpa"] = gpa.ToString("F2")
            };
        }

        private static string BuildHtmlEmail(Student s, Result r)
        {
            static int GradePoint(string grade) => grade switch
            {
                "A" => 5, "B" => 4, "C" => 3, "D" => 2, "E" => 1, _ => 0
            };

            static string GradeColor(string grade) => grade switch
            {
                "A" => "#059669", "B" => "#2563eb", "C" => "#d97706",
                "D" => "#ea580c", "E" => "#dc2626", _ => "#dc2626"
            };

            int totalUnits        = r.Courses.Sum(c => c.CreditUnits);
            double totalPoints    = r.Courses.Sum(c => c.CreditUnits * GradePoint(c.Grade));
            double gpa            = totalUnits > 0 ? Math.Round(totalPoints / totalUnits, 2) : 0;
            int sn = 1;

            var courseRows = string.Join("", r.Courses.Select(c =>
            {
                int gp = GradePoint(c.Grade);
                double weightedPoints = c.CreditUnits * gp;
                string bg = sn % 2 == 0 ? "#f9fafb" : "#ffffff";
                return $@"
                <tr style='background:{bg};'>
                  <td style='padding:9px 12px;border-bottom:1px solid #e5e7eb;text-align:center;font-size:13px;color:#6b7280;'>{sn++}</td>
                  <td style='padding:9px 12px;border-bottom:1px solid #e5e7eb;font-size:13px;font-weight:700;color:#1e1b4b;'>{c.CourseCode}</td>
                  <td style='padding:9px 12px;border-bottom:1px solid #e5e7eb;font-size:12px;color:#374151;'>{(string.IsNullOrWhiteSpace(c.CourseTitle) ? "—" : c.CourseTitle)}</td>
                  <td style='padding:9px 12px;border-bottom:1px solid #e5e7eb;text-align:center;font-size:13px;'>{c.CreditUnits}</td>
                  <td style='padding:9px 12px;border-bottom:1px solid #e5e7eb;text-align:center;font-size:13px;font-weight:700;'>{c.Score}</td>
                  <td style='padding:9px 12px;border-bottom:1px solid #e5e7eb;text-align:center;'>
                    <span style='background:{GradeColor(c.Grade)}1a;color:{GradeColor(c.Grade)};padding:3px 10px;border-radius:20px;font-size:12px;font-weight:700;'>{c.Grade}</span>
                  </td>
                  <td style='padding:9px 12px;border-bottom:1px solid #e5e7eb;text-align:center;font-size:13px;font-weight:600;color:#4f46e5;'>{gp}</td>
                  <td style='padding:9px 12px;border-bottom:1px solid #e5e7eb;text-align:center;font-size:13px;font-weight:600;'>{weightedPoints:0.0}</td>
                </tr>";
            }));

            string gpaColor = gpa >= 4.5 ? "#059669" : gpa >= 3.5 ? "#2563eb" : gpa >= 2.5 ? "#d97706" : "#dc2626";
            string honourClass = gpa >= 4.5 ? "First Class" : gpa >= 3.5 ? "Second Class Upper" : gpa >= 2.5 ? "Second Class Lower" : gpa >= 1.5 ? "Third Class" : "Pass";
            string programme = s.Department;

            return $@"<!DOCTYPE html>
<html>
<head><meta charset='utf-8'/></head>
<body style='margin:0;padding:20px;background:#f1f5f9;font-family:Arial,Helvetica,sans-serif;'>
<div style='max-width:680px;margin:0 auto;'>

  <!-- University Header -->
  <div style='background:#1e1b4b;border-radius:12px 12px 0 0;padding:0;overflow:hidden;'>
    <div style='background:linear-gradient(135deg,#1e1b4b 0%,#312e81 60%,#4338ca 100%);padding:28px 32px;text-align:center;'>
      <div style='display:inline-block;background:rgba(255,255,255,.1);border:1px solid rgba(255,255,255,.2);border-radius:50%;width:60px;height:60px;line-height:60px;font-size:28px;margin-bottom:12px;'>🎓</div>
      <h1 style='color:#fff;margin:0 0 4px;font-size:18px;font-weight:800;letter-spacing:.5px;text-transform:uppercase;'>Mountain Top University</h1>
      <p style='color:rgba(255,255,255,.6);margin:0;font-size:12px;letter-spacing:.5px;text-transform:uppercase;'>EXAMINATION RESULT NOTIFICATION</p>
    </div>

    <!-- Info Strip -->
    <div style='background:#312e81;padding:14px 32px;display:flex;flex-wrap:wrap;gap:4px;'>
      <table width='100%' cellpadding='0' cellspacing='0'>
        <tr>
          <td style='color:rgba(255,255,255,.5);font-size:11px;text-transform:uppercase;letter-spacing:.5px;padding-bottom:2px;'>College of Basic and Applied Sciences</td>
          <td style='color:rgba(255,255,255,.5);font-size:11px;text-transform:uppercase;letter-spacing:.5px;text-align:right;padding-bottom:2px;'>DEPT: {s.Department}</td>
        </tr>
        <tr>
          <td style='color:#a5b4fc;font-size:12px;font-weight:600;'>PROGRAMME: {programme}</td>
          <td style='color:#a5b4fc;font-size:12px;font-weight:600;text-align:right;'>SESSION: {r.Session} | SEMESTER: {r.Semester}</td>
        </tr>
      </table>
    </div>
  </div>

  <!-- Student Info Box -->
  <div style='background:#fff;padding:20px 32px;border-left:1px solid #e5e7eb;border-right:1px solid #e5e7eb;'>
    <table width='100%' cellpadding='0' cellspacing='0'>
      <tr>
        <td style='vertical-align:top;width:60%;'>
          <div style='font-size:11px;font-weight:700;letter-spacing:.8px;text-transform:uppercase;color:#6b7280;margin-bottom:4px;'>Student Name</div>
          <div style='font-size:16px;font-weight:800;color:#1e1b4b;'>{s.FullName.ToUpper()}</div>
        </td>
        <td style='vertical-align:top;'>
          <div style='font-size:11px;font-weight:700;letter-spacing:.8px;text-transform:uppercase;color:#6b7280;margin-bottom:4px;'>Matric Number</div>
          <div style='font-size:15px;font-weight:700;color:#4338ca;'>{s.MatricNumber}</div>
        </td>
        <td style='vertical-align:top;text-align:right;'>
          <div style='font-size:11px;font-weight:700;letter-spacing:.8px;text-transform:uppercase;color:#6b7280;margin-bottom:4px;'>Level</div>
          <div style='font-size:15px;font-weight:700;color:#1e1b4b;'>{s.Level}</div>
        </td>
      </tr>
    </table>
    <div style='margin-top:6px;padding-top:10px;border-top:1px dashed #e5e7eb;font-size:12px;color:#9ca3af;'>
      Dear <strong style='color:#374151;'>{s.ParentName ?? "Parent/Guardian"}</strong>, below are the official examination results for your ward for the <strong style='color:#374151;'>{r.Semester} Semester, {r.Session}</strong> academic session.
    </div>
  </div>

  <!-- Results Table -->
  <div style='background:#fff;border-left:1px solid #e5e7eb;border-right:1px solid #e5e7eb;'>
    <table width='100%' cellpadding='0' cellspacing='0' style='border-collapse:collapse;'>
      <thead>
        <tr style='background:#1e1b4b;'>
          <th style='padding:10px 12px;font-size:11px;font-weight:700;color:rgba(255,255,255,.7);text-transform:uppercase;letter-spacing:.5px;text-align:center;'>S/N</th>
          <th style='padding:10px 12px;font-size:11px;font-weight:700;color:rgba(255,255,255,.7);text-transform:uppercase;letter-spacing:.5px;text-align:left;'>Course Code</th>
          <th style='padding:10px 12px;font-size:11px;font-weight:700;color:rgba(255,255,255,.7);text-transform:uppercase;letter-spacing:.5px;text-align:left;'>Course Title</th>
          <th style='padding:10px 12px;font-size:11px;font-weight:700;color:rgba(255,255,255,.7);text-transform:uppercase;letter-spacing:.5px;text-align:center;'>Units</th>
          <th style='padding:10px 12px;font-size:11px;font-weight:700;color:rgba(255,255,255,.7);text-transform:uppercase;letter-spacing:.5px;text-align:center;'>Score</th>
          <th style='padding:10px 12px;font-size:11px;font-weight:700;color:rgba(255,255,255,.7);text-transform:uppercase;letter-spacing:.5px;text-align:center;'>Grade</th>
          <th style='padding:10px 12px;font-size:11px;font-weight:700;color:rgba(255,255,255,.7);text-transform:uppercase;letter-spacing:.5px;text-align:center;'>GP</th>
          <th style='padding:10px 12px;font-size:11px;font-weight:700;color:rgba(255,255,255,.7);text-transform:uppercase;letter-spacing:.5px;text-align:center;'>WGP</th>
        </tr>
      </thead>
      <tbody>{courseRows}</tbody>
      <tfoot>
        <tr style='background:#f1f5f9;border-top:2px solid #e5e7eb;'>
          <td colspan='3' style='padding:11px 12px;font-size:13px;font-weight:700;color:#1e1b4b;'>SEMESTER TOTAL</td>
          <td style='padding:11px 12px;text-align:center;font-size:13px;font-weight:700;color:#1e1b4b;'>{totalUnits}</td>
          <td style='padding:11px 12px;'></td>
          <td style='padding:11px 12px;'></td>
          <td style='padding:11px 12px;'></td>
          <td style='padding:11px 12px;text-align:center;font-size:13px;font-weight:700;color:#4338ca;'>{totalPoints:0.0}</td>
        </tr>
      </tfoot>
    </table>
  </div>

  <!-- GPA Summary Box -->
  <div style='background:#fff;padding:20px 32px;border-left:1px solid #e5e7eb;border-right:1px solid #e5e7eb;border-top:1px solid #e5e7eb;'>
    <table width='100%' cellpadding='0' cellspacing='0'>
      <tr>
        <td style='text-align:center;padding:12px;background:#f8fafc;border-radius:10px;border:1px solid #e2e8f0;'>
          <div style='font-size:11px;font-weight:700;letter-spacing:.8px;text-transform:uppercase;color:#6b7280;margin-bottom:6px;'>Total Credit Units</div>
          <div style='font-size:28px;font-weight:800;color:#1e1b4b;'>{totalUnits}</div>
        </td>
        <td style='width:16px;'></td>
        <td style='text-align:center;padding:12px;background:#f8fafc;border-radius:10px;border:1px solid #e2e8f0;'>
          <div style='font-size:11px;font-weight:700;letter-spacing:.8px;text-transform:uppercase;color:#6b7280;margin-bottom:6px;'>Total Weight. GP</div>
          <div style='font-size:28px;font-weight:800;color:#1e1b4b;'>{totalPoints:0.0}</div>
        </td>
        <td style='width:16px;'></td>
        <td style='text-align:center;padding:12px;background:#f0fdf4;border-radius:10px;border:2px solid {gpaColor};'>
          <div style='font-size:11px;font-weight:700;letter-spacing:.8px;text-transform:uppercase;color:#6b7280;margin-bottom:6px;'>Semester GPA</div>
          <div style='font-size:32px;font-weight:800;color:{gpaColor};'>{gpa:0.00}</div>
          <div style='font-size:11px;font-weight:600;color:{gpaColor};margin-top:2px;'>{honourClass}</div>
        </td>
      </tr>
    </table>
  </div>

  <!-- Grade Key -->
  <div style='background:#f8fafc;padding:14px 32px;border-left:1px solid #e5e7eb;border-right:1px solid #e5e7eb;border-top:1px solid #e5e7eb;'>
    <div style='font-size:11px;font-weight:700;letter-spacing:.5px;text-transform:uppercase;color:#9ca3af;margin-bottom:8px;'>Grade Key</div>
    <table cellpadding='0' cellspacing='0'>
      <tr>
        <td style='padding-right:16px;font-size:11px;'><span style='font-weight:700;color:#059669;'>A (70–100)</span> <span style='color:#6b7280;'>= 5 pts · Excellent</span></td>
        <td style='padding-right:16px;font-size:11px;'><span style='font-weight:700;color:#2563eb;'>B (60–69)</span> <span style='color:#6b7280;'>= 4 pts · Very Good</span></td>
        <td style='padding-right:16px;font-size:11px;'><span style='font-weight:700;color:#d97706;'>C (50–59)</span> <span style='color:#6b7280;'>= 3 pts · Good</span></td>
        <td style='padding-right:16px;font-size:11px;'><span style='font-weight:700;color:#ea580c;'>D (45–49)</span> <span style='color:#6b7280;'>= 2 pts</span></td>
        <td style='font-size:11px;'><span style='font-weight:700;color:#dc2626;'>F (&lt;40)</span> <span style='color:#6b7280;'>= 0 pts · Fail</span></td>
      </tr>
    </table>
  </div>

  <!-- Footer -->
  <div style='background:#1e1b4b;border-radius:0 0 12px 12px;padding:18px 32px;text-align:center;'>
    <p style='color:rgba(255,255,255,.5);font-size:11px;margin:0;letter-spacing:.3px;'>
      This is an official automated result notification from <strong style='color:rgba(255,255,255,.8);'>Scholastic Archive</strong>.<br/>
      Results are subject to ratification by the Academic Board. For queries contact your department.
    </p>
  </div>

</div>
</body>
</html>";
        }
    }
}
