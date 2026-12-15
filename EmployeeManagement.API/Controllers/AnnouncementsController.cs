using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AnnouncementsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AnnouncementsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AnnouncementDto>>> GetAll(
        [FromQuery] bool includeExpired = false,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var query = _dbContext.Announcements
            .AsNoTracking()
            .Include(a => a.CreatedByUser)
            .Where(a => a.IsActive);

        if (!includeExpired)
        {
            query = query.Where(a => a.ExpiresAt == null || a.ExpiresAt > now);
        }

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AnnouncementDto(
                a.Id,
                a.Title,
                a.Message,
                a.CreatedByUser != null ? a.CreatedByUser.Username : "System",
                a.CreatedAt,
                a.ExpiresAt))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<AnnouncementDto>> Create(
        [FromBody] CreateAnnouncementDto request,
        CancellationToken cancellationToken = default)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var announcement = new Announcement
        {
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            CreatedByUserId = userId,
            ExpiresAt = request.ExpiresAt,
            IsActive = true
        };

        _dbContext.Announcements.Add(announcement);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var username = User.FindFirstValue(ClaimTypes.Name) ?? "Admin";
        var dto = new AnnouncementDto(
            announcement.Id,
            announcement.Title,
            announcement.Message,
            username,
            announcement.CreatedAt,
            announcement.ExpiresAt);

        return CreatedAtAction(nameof(GetAll), new { id = announcement.Id }, dto);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var announcement = await _dbContext.Announcements.FindAsync([id], cancellationToken);
        if (announcement is null)
        {
            return NotFound();
        }

        _dbContext.Announcements.Remove(announcement);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    public record AnnouncementDto(
        int Id,
        string Title,
        string Message,
        string CreatedBy,
        DateTime CreatedAt,
        DateTime? ExpiresAt);

    public record CreateAnnouncementDto(
        [Required, MaxLength(150)] string Title,
        [Required, MaxLength(2000)] string Message,
        DateTime? ExpiresAt);
}
