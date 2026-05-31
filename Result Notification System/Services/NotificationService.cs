using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text;

namespace Result_Notification_System.Services
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _db;
        private readonly IEmailService _email;
        private readonly IWhatsAppService _whatsapp;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(AppDbContext db, IEmailService email, IWhatsAppService whatsapp, ILogger<NotificationService> logger)
        {
            _db = db;
            _email = email;
            _whatsapp = whatsapp;
            _logger = logger;
        }

        public async Task NotifyParentAsync(int resultId)
        {
            var result = await _db.Results
                .Include(r => r.Student)
                .Include(r => r.Courses)
                .FirstOrDefaultAsync(r => r.Id == resultId);

            if (result == null) return;

            var student = result.Student;
            bool hasEmail = !string.IsNullOrWhiteSpace(student.ParentEmail);
            bool hasWhatsApp = !string.IsNullOrWhiteSpace(student.ParentWhatsApp);

            if (!hasEmail && !hasWhatsApp) return;

            string htmlBody = BuildEmailHtml(result, student);
            string textBody = BuildWhatsAppText(result, student);
            string subject = $"[MTU] {result.Semester} {result.Session} Result – {student.FullName}";

            if (hasEmail)
            {
                try
                {
                    await _email.SendAsync(student.ParentEmail!, subject, htmlBody);
                    _db.NotificationLogs.Add(new NotificationLog
                    {
                        ResultId = resultId,
                        Channel = "Email",
                        Status = "Sent",
                        SentAt = DateTime.UtcNow
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Email notification failed for result {ResultId}", resultId);
                    _db.NotificationLogs.Add(new NotificationLog
                    {
                        ResultId = resultId,
                        Channel = "Email",
                        Status = "Failed",
                        ErrorMessage = ex.Message,
                        SentAt = DateTime.UtcNow
                    });
                }
            }

            if (hasWhatsApp)
            {
                try
                {
                    var toNumber = student.ParentWhatsApp!.Trim();
                    if (!toNumber.StartsWith("whatsapp:"))
                        toNumber = "whatsapp:" + toNumber;

                    await _whatsapp.SendAsync(toNumber, textBody);
                    _db.NotificationLogs.Add(new NotificationLog
                    {
                        ResultId = resultId,
                        Channel = "WhatsApp",
                        Status = "Sent",
                        SentAt = DateTime.UtcNow
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "WhatsApp notification failed for result {ResultId}", resultId);
                    _db.NotificationLogs.Add(new NotificationLog
                    {
                        ResultId = resultId,
                        Channel = "WhatsApp",
                        Status = "Failed",
                        ErrorMessage = ex.Message,
                        SentAt = DateTime.UtcNow
                    });
                }
            }

            result.NotificationSent = true;
            await _db.SaveChangesAsync();
        }

        // ── Helpers ────────────────────────────────────────────────────────────

        private static int GradePoints(string grade) => grade switch
        {
            "A" => 5, "B" => 4, "C" => 3, "D" => 2, "E" => 1, _ => 0
        };

        private static string GpaClass(double gpa) => gpa switch
        {
            >= 4.50 => "First Class",
            >= 3.50 => "Second Class Upper (2:1)",
            >= 2.40 => "Second Class Lower (2:2)",
            >= 1.50 => "Third Class",
            >= 1.00 => "Pass",
            _ => "Fail"
        };

        private static string GpaColor(double gpa) => gpa switch
        {
            >= 4.50 => "#166534",
            >= 3.50 => "#1e40af",
            >= 2.40 => "#1e3a5f",
            >= 1.50 => "#92400e",
            _ => "#b91c1c"
        };

        // ── HTML Email ─────────────────────────────────────────────────────────

        private static string BuildEmailHtml(Result result, Student student)
        {
            var courses = result.Courses.ToList();
            int totalUnits = courses.Sum(c => c.CreditUnits);
            int unitsPassed = courses.Where(c => c.Grade != "F").Sum(c => c.CreditUnits);
            int totalQP = courses.Sum(c => c.CreditUnits * GradePoints(c.Grade));
            double gpa = totalUnits > 0 ? Math.Round((double)totalQP / totalUnits, 2) : 0;
            string cls = GpaClass(gpa);
            string gpaClr = GpaColor(gpa);

            var nameParts = student.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string surnameFirst = nameParts.Length > 1
                ? nameParts[^1].ToUpper() + ", " + string.Join(" ", nameParts[..^1])
                : student.FullName.ToUpper();

            var rows = new StringBuilder();
            foreach (var c in courses)
            {
                string gradeClr = c.Grade == "A" ? "#166534" : c.Grade == "F" ? "#b91c1c" : "#1e1b4b";
                rows.Append($@"
            <tr>
              <td style='padding:9px 12px;border:1px solid #d1d5db;font-size:13px;font-family:Arial,sans-serif;'>{c.CourseCode}</td>
              <td style='padding:9px 12px;border:1px solid #d1d5db;font-size:13px;text-align:center;font-family:Arial,sans-serif;'>{c.CreditUnits}</td>
              <td style='padding:9px 12px;border:1px solid #d1d5db;font-size:13px;text-align:center;font-weight:700;font-family:Arial,sans-serif;'>{c.Score}</td>
              <td style='padding:9px 12px;border:1px solid #d1d5db;font-size:13px;text-align:center;font-weight:800;color:{gradeClr};font-family:Arial,sans-serif;'>{c.Grade}</td>
              <td style='padding:9px 12px;border:1px solid #d1d5db;font-size:13px;text-align:center;font-family:Arial,sans-serif;'>{GradePoints(c.Grade)}</td>
              <td style='padding:9px 12px;border:1px solid #d1d5db;font-size:13px;text-align:center;font-family:Arial,sans-serif;'>{c.CreditUnits * GradePoints(c.Grade)}</td>
            </tr>");
            }

            string prog = string.IsNullOrWhiteSpace(student.Programme) ? student.Department : student.Programme;

            return $@"<!DOCTYPE html>
<html lang='en'>
<head><meta charset='utf-8'/><meta name='viewport' content='width=device-width,initial-scale=1'/></head>
<body style='margin:0;padding:0;background:#f1f5f9;font-family:Arial,sans-serif;'>
<table width='100%' cellpadding='0' cellspacing='0' style='background:#f1f5f9;padding:32px 16px;'>
<tr><td align='center'>
<table width='660' cellpadding='0' cellspacing='0' style='background:#ffffff;border-radius:12px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,.10);'>

  <!-- University Header -->
  <tr>
    <td style='background:#1e1b4b;padding:28px 32px;'>
      <table width='100%' cellpadding='0' cellspacing='0'><tr>
        <td>
          <div style='font-size:10px;color:#a5b4fc;letter-spacing:2px;text-transform:uppercase;font-family:Arial,sans-serif;'>Mountain Top University</div>
          <div style='font-size:22px;font-weight:800;color:#ffffff;margin-top:6px;font-family:Arial,sans-serif;letter-spacing:.3px;'>EXAMINATION RESULT</div>
          <div style='font-size:12px;color:#c7d2fe;margin-top:4px;font-family:Arial,sans-serif;'>College of Basic and Applied Sciences</div>
        </td>
        <td align='right' style='vertical-align:middle;'>
          <div style='font-size:40px;'>&#127891;</div>
        </td>
      </tr></table>
    </td>
  </tr>

  <!-- Meta strip -->
  <tr>
    <td style='background:#eef2ff;padding:16px 32px;border-bottom:2px solid #c7d2fe;'>
      <table width='100%' cellpadding='0' cellspacing='0' style='font-size:13px;font-family:Arial,sans-serif;'>
        <tr>
          <td style='padding:3px 0;color:#374151;width:50%;'><span style='color:#6b7280;'>DEPARTMENT:</span> <b>{student.Department.ToUpper()}</b></td>
          <td style='padding:3px 0;color:#374151;'><span style='color:#6b7280;'>SESSION:</span> <b>{result.Session}</b></td>
        </tr>
        <tr>
          <td style='padding:3px 0;color:#374151;'><span style='color:#6b7280;'>PROGRAMME:</span> <b>{prog}</b></td>
          <td style='padding:3px 0;color:#374151;'><span style='color:#6b7280;'>SEMESTER:</span> <b>{result.Semester}</b></td>
        </tr>
        <tr>
          <td style='padding:3px 0;color:#374151;'><span style='color:#6b7280;'>LEVEL:</span> <b>{student.Level}</b></td>
          <td></td>
        </tr>
      </table>
    </td>
  </tr>

  <!-- Student identity -->
  <tr>
    <td style='padding:18px 32px 8px;'>
      <table width='100%' cellpadding='0' cellspacing='0' style='font-size:13px;font-family:Arial,sans-serif;'>
        <tr>
          <td style='color:#111827;'><span style='color:#6b7280;font-size:11px;text-transform:uppercase;letter-spacing:.5px;'>Name (Surname First)</span><br/><b style='font-size:15px;'>{surnameFirst}</b></td>
          <td style='color:#111827;'><span style='color:#6b7280;font-size:11px;text-transform:uppercase;letter-spacing:.5px;'>Matric Number</span><br/><b style='font-size:15px;'>{student.MatricNumber}</b></td>
        </tr>
      </table>
    </td>
  </tr>

  <!-- Section label -->
  <tr>
    <td style='padding:12px 32px 6px;'>
      <div style='font-size:11px;font-weight:700;color:#6366f1;letter-spacing:1.5px;text-transform:uppercase;font-family:Arial,sans-serif;border-left:3px solid #6366f1;padding-left:10px;'>Current Semester Courses</div>
    </td>
  </tr>

  <!-- Courses table -->
  <tr>
    <td style='padding:0 32px;'>
      <table width='100%' cellpadding='0' cellspacing='0' style='border-collapse:collapse;'>
        <thead>
          <tr style='background:#1e1b4b;'>
            <th style='padding:10px 12px;border:1px solid #312e81;color:#e0e7ff;font-size:12px;text-align:left;font-family:Arial,sans-serif;'>Course Code</th>
            <th style='padding:10px 12px;border:1px solid #312e81;color:#e0e7ff;font-size:12px;text-align:center;font-family:Arial,sans-serif;'>Cr. Units</th>
            <th style='padding:10px 12px;border:1px solid #312e81;color:#e0e7ff;font-size:12px;text-align:center;font-family:Arial,sans-serif;'>Score</th>
            <th style='padding:10px 12px;border:1px solid #312e81;color:#e0e7ff;font-size:12px;text-align:center;font-family:Arial,sans-serif;'>Grade</th>
            <th style='padding:10px 12px;border:1px solid #312e81;color:#e0e7ff;font-size:12px;text-align:center;font-family:Arial,sans-serif;'>Grade Pts</th>
            <th style='padding:10px 12px;border:1px solid #312e81;color:#e0e7ff;font-size:12px;text-align:center;font-family:Arial,sans-serif;'>Quality Pts</th>
          </tr>
        </thead>
        <tbody>
          {rows}
        </tbody>
      </table>
    </td>
  </tr>

  <!-- Semester summary bar -->
  <tr>
    <td style='padding:14px 32px 0;'>
      <table width='100%' cellpadding='0' cellspacing='0' style='border-collapse:collapse;border-radius:8px;overflow:hidden;'>
        <tr>
          <td style='padding:12px 14px;background:#f8fafc;border:1px solid #e2e8f0;font-size:11px;color:#6b7280;font-weight:700;text-transform:uppercase;letter-spacing:.5px;font-family:Arial,sans-serif;'>Units Taken</td>
          <td style='padding:12px 14px;background:#f8fafc;border:1px solid #e2e8f0;font-size:16px;font-weight:800;color:#1e1b4b;text-align:center;font-family:Arial,sans-serif;'>{totalUnits}</td>
          <td style='padding:12px 14px;background:#f8fafc;border:1px solid #e2e8f0;font-size:11px;color:#6b7280;font-weight:700;text-transform:uppercase;letter-spacing:.5px;font-family:Arial,sans-serif;'>Units Passed</td>
          <td style='padding:12px 14px;background:#f8fafc;border:1px solid #e2e8f0;font-size:16px;font-weight:800;color:#166534;text-align:center;font-family:Arial,sans-serif;'>{unitsPassed}</td>
          <td style='padding:12px 14px;background:#f8fafc;border:1px solid #e2e8f0;font-size:11px;color:#6b7280;font-weight:700;text-transform:uppercase;letter-spacing:.5px;font-family:Arial,sans-serif;'>GPA</td>
          <td style='padding:12px 14px;background:#f8fafc;border:1px solid #e2e8f0;font-size:16px;font-weight:800;color:{gpaClr};text-align:center;font-family:Arial,sans-serif;'>{gpa:F2}</td>
          <td style='padding:12px 14px;background:#eef2ff;border:1px solid #c7d2fe;font-size:13px;font-weight:700;color:#1e1b4b;text-align:center;font-family:Arial,sans-serif;'>{cls}</td>
        </tr>
      </table>
    </td>
  </tr>

  <!-- Grading key -->
  <tr>
    <td style='padding:14px 32px 0;'>
      <div style='background:#fafafa;border:1px solid #e5e7eb;border-radius:8px;padding:10px 14px;font-size:11.5px;color:#6b7280;font-family:Arial,sans-serif;'>
        <b style='color:#374151;'>Grading Scale:</b>&nbsp;
        A&nbsp;=&nbsp;70–100&nbsp;(5pts)&nbsp;|&nbsp;
        B&nbsp;=&nbsp;60–69&nbsp;(4pts)&nbsp;|&nbsp;
        C&nbsp;=&nbsp;50–59&nbsp;(3pts)&nbsp;|&nbsp;
        D&nbsp;=&nbsp;45–49&nbsp;(2pts)&nbsp;|&nbsp;
        E&nbsp;=&nbsp;40–44&nbsp;(1pt)&nbsp;|&nbsp;
        F&nbsp;=&nbsp;0–39&nbsp;(0pts)
      </div>
    </td>
  </tr>

  <!-- Footer -->
  <tr>
    <td style='padding:24px 32px;background:#f8fafc;border-top:1px solid #e5e7eb;margin-top:16px;'>
      <div style='font-size:12px;color:#9ca3af;font-family:Arial,sans-serif;line-height:1.6;'>
        This is an automated result notification from the <b style='color:#374151;'>Mountain Top University Result Notification System</b>.<br/>
        For enquiries, contact the academic registrar's office.
      </div>
      <div style='font-size:11px;color:#a5b4fc;margin-top:8px;font-family:Arial,sans-serif;'>Mountain Top University — Academic Excellence</div>
    </td>
  </tr>

</table>
</td></tr>
</table>
</body>
</html>";
        }

        // ── WhatsApp Text ──────────────────────────────────────────────────────

        private static string BuildWhatsAppText(Result result, Student student)
        {
            var courses = result.Courses.ToList();
            int totalUnits = courses.Sum(c => c.CreditUnits);
            int unitsPassed = courses.Where(c => c.Grade != "F").Sum(c => c.CreditUnits);
            int totalQP = courses.Sum(c => c.CreditUnits * GradePoints(c.Grade));
            double gpa = totalUnits > 0 ? Math.Round((double)totalQP / totalUnits, 2) : 0;
            string cls = GpaClass(gpa);

            var sb = new StringBuilder();
            sb.AppendLine("🎓 *MOUNTAIN TOP UNIVERSITY*");
            sb.AppendLine("*EXAMINATION RESULT NOTIFICATION*");
            sb.AppendLine("━━━━━━━━━━━━━━━━━━━━━━");
            sb.AppendLine($"*Student:* {student.FullName}");
            sb.AppendLine($"*Matric No:* {student.MatricNumber}");
            sb.AppendLine($"*Department:* {student.Department}");
            sb.AppendLine($"*Session:* {result.Session}");
            sb.AppendLine($"*Semester:* {result.Semester}  |  *Level:* {student.Level}");
            sb.AppendLine("━━━━━━━━━━━━━━━━━━━━━━");
            sb.AppendLine("📋 *COURSE RESULTS*");
            sb.AppendLine();
            foreach (var c in courses)
            {
                string icon = c.Grade == "A" ? "🟢" : c.Grade == "F" ? "🔴" : "🔵";
                sb.AppendLine($"{icon} *{c.CourseCode}* — Score: {c.Score} | Grade: *{c.Grade}*");
            }
            sb.AppendLine();
            sb.AppendLine("━━━━━━━━━━━━━━━━━━━━━━");
            sb.AppendLine($"📊 *SEMESTER SUMMARY*");
            sb.AppendLine($"Units Taken: *{totalUnits}*  |  Units Passed: *{unitsPassed}*");
            sb.AppendLine($"GPA: *{gpa:F2}*  |  Classification: *{cls}*");
            sb.AppendLine("━━━━━━━━━━━━━━━━━━━━━━");
            sb.AppendLine("_Automated notification — MTU Result System_");

            return sb.ToString();
        }
    }
}
