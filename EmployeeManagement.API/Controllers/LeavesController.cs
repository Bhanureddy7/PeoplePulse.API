using System.ComponentModel.DataAnnotations;
using EmployeeManagement.API.Extensions;
using EmployeeManagement.BusinessLogic.Services.Contracts;
using EmployeeManagement.DataAccess;
using EmployeeManagement.Models.DTOs.Common;
using EmployeeManagement.Models.DTOs.Leaves;
using EmployeeManagement.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EmployeeManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeavesController : ControllerBase
{
    private readonly ILeaveService _leaveService;
    private readonly AppDbContext _dbContext;

    public LeavesController(ILeaveService leaveService, AppDbContext dbContext)
    {
        _leaveService = leaveService;
        _dbContext = dbContext;
    }

    [HttpPost]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LeaveRequestResponseDto>> Apply(
        [FromBody] ApplyLeaveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var created = await _leaveService.ApplyLeaveAsync(
            User.GetRequiredUserId(),
            request,
            cancellationToken);

        await NotifyManagerOnLeaveAppliedAsync(created.Id, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("my")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(PagedResult<LeaveRequestResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<LeaveRequestResponseDto>>> GetMyLeaves(
        [FromQuery] LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var result = await _leaveService.GetMyLeavesAsync(
            User.GetRequiredUserId(),
            queryParameters,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("team")]
    [Authorize(Roles = "Admin,HR,Manager")]
    [ProducesResponseType(typeof(PagedResult<LeaveRequestResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<LeaveRequestResponseDto>>> GetTeamLeaves(
        [FromQuery] LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var result = await _leaveService.GetTeamLeavesAsync(
            User.GetRequiredUserId(),
            queryParameters,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(PagedResult<LeaveRequestResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<LeaveRequestResponseDto>>> GetCompanyLeaves(
        [FromQuery] LeaveQueryParametersDto queryParameters,
        CancellationToken cancellationToken = default)
    {
        var result = await _leaveService.GetCompanyLeavesAsync(queryParameters, cancellationToken);
        return Ok(result);
    }

    [HttpGet("summary")]
    [Authorize(Roles = "Admin,HR")]
    [ProducesResponseType(typeof(LeaveSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LeaveSummaryDto>> GetSummary(CancellationToken cancellationToken = default)
    {
        var summary = await _leaveService.GetCompanySummaryAsync(cancellationToken);
        return Ok(summary);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveRequestResponseDto>> GetById(
        [Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken = default)
    {
        var leave = await _leaveService.GetLeaveByIdAsync(
            User.GetRequiredUserId(),
            id,
            cancellationToken);

        return Ok(leave);
    }

    [HttpPut("{id:int}/approve")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LeaveRequestResponseDto>> Approve(
        [Range(1, int.MaxValue)] int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReviewLeaveRequestDto? request = null,
        CancellationToken cancellationToken = default)
    {
        var updated = await _leaveService.ApproveLeaveAsync(
            User.GetRequiredUserId(),
            id,
            request,
            cancellationToken);

        await NotifyEmployeeOnLeaveReviewedAsync(id, "Approved", cancellationToken);

        return Ok(updated);
    }

    [HttpPut("{id:int}/reject")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LeaveRequestResponseDto>> Reject(
        [Range(1, int.MaxValue)] int id,
        [FromBody] ReviewLeaveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var updated = await _leaveService.RejectLeaveAsync(
            User.GetRequiredUserId(),
            id,
            request,
            cancellationToken);

        await NotifyEmployeeOnLeaveReviewedAsync(id, "Rejected", cancellationToken);

        return Ok(updated);
    }

    [HttpPut("{id:int}/cancel")]
    [Authorize(Roles = "Admin,HR,Manager,Employee")]
    [ProducesResponseType(typeof(LeaveRequestResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LeaveRequestResponseDto>> Cancel(
        [Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken = default)
    {
        var updated = await _leaveService.CancelLeaveAsync(
            User.GetRequiredUserId(),
            id,
            cancellationToken);

        return Ok(updated);
    }

    private async Task NotifyManagerOnLeaveAppliedAsync(int leaveId, CancellationToken cancellationToken)
    {
        var leave = await _dbContext.LeaveRequests
            .AsNoTracking()
            .Include(l => l.Employee)
            .FirstOrDefaultAsync(l => l.Id == leaveId, cancellationToken);

        if (leave?.Employee?.ManagerId is null)
        {
            return;
        }

        var managerUserId = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.EmployeeId == leave.Employee.ManagerId && u.IsActive)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (managerUserId is null)
        {
            return;
        }

        _dbContext.Notifications.Add(new Notification
        {
            UserId = managerUserId.Value,
            Title = "New Leave Request",
            Message = $"{leave.Employee.FirstName} {leave.Employee.LastName} applied for leave ({leave.StartDate:MMM d} - {leave.EndDate:MMM d}).",
            Type = "Leave",
            RelatedEntityId = leave.Id
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task NotifyEmployeeOnLeaveReviewedAsync(int leaveId, string status, CancellationToken cancellationToken)
    {
        var leave = await _dbContext.LeaveRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == leaveId, cancellationToken);

        if (leave is null)
        {
            return;
        }

        var employeeUserId = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.EmployeeId == leave.EmployeeId && u.IsActive)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (employeeUserId is null)
        {
            return;
        }

        _dbContext.Notifications.Add(new Notification
        {
            UserId = employeeUserId.Value,
            Title = $"Leave Request {status}",
            Message = $"Your leave request ({leave.StartDate:MMM d} - {leave.EndDate:MMM d}) has been {status.ToLowerInvariant()}.",
            Type = "Leave",
            RelatedEntityId = leave.Id
        });

        _dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = User.GetRequiredUserId(),
            Username = User.Identity?.Name ?? "Admin/Manager",
            Action = $"Leave.{status}",
            EntityName = "LeaveRequest",
            EntityId = leave.Id,
            Details = $"Leave #{leave.Id} {status.ToLowerInvariant()} for Employee #{leave.EmployeeId}."
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
