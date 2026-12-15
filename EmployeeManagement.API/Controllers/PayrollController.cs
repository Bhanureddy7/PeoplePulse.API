using System.ComponentModel.DataAnnotations;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PayrollController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public PayrollController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("salaries")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<IReadOnlyList<SalaryDto>>> GetSalaries(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.SalaryStructures
            .AsNoTracking()
            .Include(s => s.Employee)
            .OrderBy(s => s.Employee != null ? s.Employee.FirstName : "")
            .Select(s => new SalaryDto(
                s.Id,
                s.EmployeeId,
                s.Employee != null ? s.Employee.EmployeeCode : "",
                s.Employee != null ? $"{s.Employee.FirstName} {s.Employee.LastName}" : "",
                s.BasicSalary,
                s.Hra,
                s.Allowances,
                s.Deductions,
                s.BasicSalary + s.Hra + s.Allowances - s.Deductions,
                s.EffectiveFrom))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost("salaries")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<SalaryDto>> UpsertSalary(
        [FromBody] UpsertSalaryDto request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken);

        if (employee is null)
        {
            return NotFound("Employee not found.");
        }

        var existing = await _dbContext.SalaryStructures
            .FirstOrDefaultAsync(s => s.EmployeeId == request.EmployeeId, cancellationToken);

        if (existing is null)
        {
            existing = new SalaryStructure
            {
                EmployeeId = request.EmployeeId,
                BasicSalary = request.BasicSalary,
                Hra = request.Hra,
                Allowances = request.Allowances,
                Deductions = request.Deductions,
                EffectiveFrom = DateTime.UtcNow
            };
            _dbContext.SalaryStructures.Add(existing);
        }
        else
        {
            existing.BasicSalary = request.BasicSalary;
            existing.Hra = request.Hra;
            existing.Allowances = request.Allowances;
            existing.Deductions = request.Deductions;
            existing.EffectiveFrom = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new SalaryDto(
            existing.Id,
            existing.EmployeeId,
            employee.EmployeeCode,
            $"{employee.FirstName} {employee.LastName}",
            existing.BasicSalary,
            existing.Hra,
            existing.Allowances,
            existing.Deductions,
            existing.BasicSalary + existing.Hra + existing.Allowances - existing.Deductions,
            existing.EffectiveFrom);

        return Ok(dto);
    }

    [HttpPost("generate")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<GeneratePayrollResult>> GenerateMonthlyPayroll(
        [FromBody] GeneratePayrollDto request,
        CancellationToken cancellationToken = default)
    {
        var salaries = await _dbContext.SalaryStructures
            .Include(s => s.Employee)
            .ToListAsync(cancellationToken);

        var existingEmployeeIds = await _dbContext.Payslips
            .Where(p => p.Month == request.Month && p.Year == request.Year)
            .Select(p => p.EmployeeId)
            .ToListAsync(cancellationToken);

        var existingSet = existingEmployeeIds.ToHashSet();
        var createdCount = 0;

        foreach (var s in salaries)
        {
            if (existingSet.Contains(s.EmployeeId)) continue;

            var gross = s.BasicSalary + s.Hra + s.Allowances;
            var net = Math.Max(0, gross - s.Deductions);

            _dbContext.Payslips.Add(new Payslip
            {
                EmployeeId = s.EmployeeId,
                Month = request.Month,
                Year = request.Year,
                BasicSalary = s.BasicSalary,
                Hra = s.Hra,
                Allowances = s.Allowances,
                GrossPay = gross,
                TotalDeductions = s.Deductions,
                NetPay = net,
                Status = "Generated",
                GeneratedAt = DateTime.UtcNow
            });
            createdCount++;
        }

        if (createdCount > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Ok(new GeneratePayrollResult(createdCount, request.Month, request.Year));
    }

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<PayslipDto>>> GetMyPayslips(CancellationToken cancellationToken = default)
    {
        var userId = User.GetRequiredUserId();
        var employeeId = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.EmployeeId)
            .FirstOrDefaultAsync(cancellationToken);

        if (employeeId == 0)
        {
            return Ok(Array.Empty<PayslipDto>());
        }

        var items = await _dbContext.Payslips
            .AsNoTracking()
            .Include(p => p.Employee)
            .Where(p => p.EmployeeId == employeeId)
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Month)
            .Select(p => new PayslipDto(
                p.Id,
                p.EmployeeId,
                p.Employee != null ? p.Employee.EmployeeCode : "",
                p.Employee != null ? $"{p.Employee.FirstName} {p.Employee.LastName}" : "",
                p.Month,
                p.Year,
                p.BasicSalary,
                p.Hra,
                p.Allowances,
                p.GrossPay,
                p.TotalDeductions,
                p.NetPay,
                p.Status,
                p.GeneratedAt))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<IReadOnlyList<PayslipDto>>> GetAllPayslips(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Payslips
            .AsNoTracking()
            .Include(p => p.Employee)
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Month)
            .Take(200)
            .Select(p => new PayslipDto(
                p.Id,
                p.EmployeeId,
                p.Employee != null ? p.Employee.EmployeeCode : "",
                p.Employee != null ? $"{p.Employee.FirstName} {p.Employee.LastName}" : "",
                p.Month,
                p.Year,
                p.BasicSalary,
                p.Hra,
                p.Allowances,
                p.GrossPay,
                p.TotalDeductions,
                p.NetPay,
                p.Status,
                p.GeneratedAt))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    public record SalaryDto(
        int Id,
        int EmployeeId,
        string EmployeeCode,
        string EmployeeName,
        decimal BasicSalary,
        decimal Hra,
        decimal Allowances,
        decimal Deductions,
        decimal NetSalary,
        DateTime EffectiveFrom);

    public record UpsertSalaryDto(
        [Required] int EmployeeId,
        [Range(0, 10000000)] decimal BasicSalary,
        [Range(0, 10000000)] decimal Hra,
        [Range(0, 10000000)] decimal Allowances,
        [Range(0, 10000000)] decimal Deductions);

    public record GeneratePayrollDto(
        [Range(1, 12)] int Month,
        [Range(2020, 2100)] int Year);

    public record GeneratePayrollResult(int GeneratedCount, int Month, int Year);

    public record PayslipDto(
        int Id,
        int EmployeeId,
        string EmployeeCode,
        string EmployeeName,
        int Month,
        int Year,
        decimal BasicSalary,
        decimal Hra,
        decimal Allowances,
        decimal GrossPay,
        decimal TotalDeductions,
        decimal NetPay,
        string Status,
        DateTime GeneratedAt);
}
