using System.Text;
using EmployeeManagement.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,HR,Manager")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public ReportsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("attendance/export")]
    public async Task<IActionResult> ExportAttendance(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Attendances
            .AsNoTracking()
            .Include(a => a.Employee)
            .AsQueryable();

        if (from.HasValue) query = query.Where(a => a.AttendanceDate >= from.Value);
        if (to.HasValue) query = query.Where(a => a.AttendanceDate <= to.Value);

        var rows = await query
            .OrderByDescending(a => a.AttendanceDate)
            .Take(2000)
            .Select(a => new
            {
                EmployeeCode = a.Employee != null ? a.Employee.EmployeeCode : "",
                EmployeeName = a.Employee != null ? $"{a.Employee.FirstName} {a.Employee.LastName}" : "",
                a.AttendanceDate,
                a.Status,
                a.CheckInAt,
                a.CheckOutAt,
                a.Remarks
            })
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("EmployeeCode,EmployeeName,Date,Status,CheckInAt,CheckOutAt,Remarks");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(r.EmployeeCode),
                EscapeCsv(r.EmployeeName),
                r.AttendanceDate.ToString("yyyy-MM-dd"),
                EscapeCsv(r.Status.ToString()),
                EscapeCsv(r.CheckInAt?.ToString("HH:mm") ?? ""),
                EscapeCsv(r.CheckOutAt?.ToString("HH:mm") ?? ""),
                EscapeCsv(r.Remarks ?? "")));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"attendance-report-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet("leaves/export")]
    public async Task<IActionResult> ExportLeaves(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.LeaveRequests
            .AsNoTracking()
            .Include(l => l.Employee)
            .AsQueryable();

        if (from.HasValue) query = query.Where(l => l.StartDate >= from.Value);
        if (to.HasValue) query = query.Where(l => l.EndDate <= to.Value);

        var rows = await query
            .OrderByDescending(l => l.CreatedAt)
            .Take(2000)
            .Select(l => new
            {
                EmployeeCode = l.Employee != null ? l.Employee.EmployeeCode : "",
                EmployeeName = l.Employee != null ? $"{l.Employee.FirstName} {l.Employee.LastName}" : "",
                l.LeaveType,
                l.StartDate,
                l.EndDate,
                l.TotalDays,
                l.Status,
                l.Reason
            })
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("EmployeeCode,EmployeeName,LeaveType,StartDate,EndDate,TotalDays,Status,Reason");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(r.EmployeeCode),
                EscapeCsv(r.EmployeeName),
                EscapeCsv(r.LeaveType.ToString()),
                r.StartDate.ToString("yyyy-MM-dd"),
                r.EndDate.ToString("yyyy-MM-dd"),
                r.TotalDays,
                EscapeCsv(r.Status.ToString()),
                EscapeCsv(r.Reason ?? "")));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"leaves-report-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
