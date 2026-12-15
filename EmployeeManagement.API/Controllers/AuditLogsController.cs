using EmployeeManagement.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Admin")]
public class AuditLogsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AuditLogsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> GetAll(
        [FromQuery] string? action,
        [FromQuery] string? search,
        [FromQuery] int take = 100,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(action))
        {
            var act = action.Trim();
            query = query.Where(a => a.Action == act);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(a =>
                a.Username.Contains(term) ||
                a.EntityName.Contains(term) ||
                (a.Details != null && a.Details.Contains(term)));
        }

        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Take(Math.Clamp(take, 1, 500))
            .Select(a => new AuditLogDto(
                a.Id,
                a.UserId,
                a.Username,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.Details,
                a.Timestamp))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    public record AuditLogDto(
        int Id,
        int? UserId,
        string Username,
        string Action,
        string EntityName,
        int? EntityId,
        string? Details,
        DateTime Timestamp);
}
