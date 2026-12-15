using System.ComponentModel.DataAnnotations;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HolidaysController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public HolidaysController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<HolidayDto>>> GetAll(
        [FromQuery] int? year,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Holidays.AsNoTracking();

        if (year.HasValue)
        {
            query = query.Where(h => h.Date.Year == year.Value);
        }

        var holidays = await query
            .OrderBy(h => h.Date)
            .Select(h => new HolidayDto(h.Id, h.Name, h.Date, h.Description, h.IsOptional))
            .ToListAsync(cancellationToken);

        return Ok(holidays);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<HolidayDto>> Create(
        [FromBody] CreateHolidayDto request,
        CancellationToken cancellationToken = default)
    {
        var holiday = new Holiday
        {
            Name = request.Name.Trim(),
            Date = request.Date,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsOptional = request.IsOptional
        };

        _dbContext.Holidays.Add(holiday);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new HolidayDto(holiday.Id, holiday.Name, holiday.Date, holiday.Description, holiday.IsOptional);
        return CreatedAtAction(nameof(GetAll), new { id = holiday.Id }, dto);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var holiday = await _dbContext.Holidays.FindAsync([id], cancellationToken);
        if (holiday is null)
        {
            return NotFound();
        }

        _dbContext.Holidays.Remove(holiday);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    public record HolidayDto(int Id, string Name, DateOnly Date, string? Description, bool IsOptional);

    public record CreateHolidayDto(
        [Required, MaxLength(120)] string Name,
        [Required] DateOnly Date,
        [MaxLength(500)] string? Description,
        bool IsOptional);
}
