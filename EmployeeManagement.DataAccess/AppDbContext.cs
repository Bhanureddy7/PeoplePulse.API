using EmployeeManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace EmployeeManagement.DataAccess;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Designation> Designations => Set<Designation>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    public DbSet<Attendance> Attendances => Set<Attendance>();

    public DbSet<Holiday> Holidays => Set<Holiday>();

    public DbSet<Announcement> Announcements => Set<Announcement>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<SalaryStructure> SalaryStructures => Set<SalaryStructure>();

    public DbSet<Payslip> Payslips => Set<Payslip>();

    public override int SaveChanges()
    {
        return SaveChanges(acceptAllChangesOnSuccess: true);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    private void ApplyAuditTimestamps()
    {
        var utcNow = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Added)
            {
                SetCreatedTimestamp(entry.Entity, utcNow);
            }
            else if (entry.State == EntityState.Modified)
            {
                SetUpdatedTimestamp(entry, utcNow);
            }
        }
    }

    private static void SetCreatedTimestamp(object entity, DateTime utcNow)
    {
        switch (entity)
        {
            case Department department:
                department.CreatedAt = utcNow;
                break;
            case Designation designation:
                designation.CreatedAt = utcNow;
                break;
            case Employee employee:
                employee.CreatedAt = utcNow;
                break;
            case User user:
                user.CreatedAt = utcNow;
                break;
            case Role role:
                role.CreatedAt = utcNow;
                break;
            case RefreshToken refreshToken:
                refreshToken.CreatedAt = utcNow;
                break;
            case UserRole userRole:
                userRole.AssignedAt = utcNow;
                break;
            case LeaveRequest leaveRequest:
                leaveRequest.CreatedAt = utcNow;
                break;
            case Attendance attendance:
                attendance.CreatedAt = utcNow;
                break;
        }
    }

    private static void SetUpdatedTimestamp(EntityEntry entry, DateTime utcNow)
    {
        var hasAuditTimestamps = true;

        switch (entry.Entity)
        {
            case Department department:
                department.UpdatedAt = utcNow;
                break;
            case Designation designation:
                designation.UpdatedAt = utcNow;
                break;
            case Employee employee:
                employee.UpdatedAt = utcNow;
                break;
            case User user:
                user.UpdatedAt = utcNow;
                break;
            case Role role:
                role.UpdatedAt = utcNow;
                break;
            case LeaveRequest leaveRequest:
                leaveRequest.UpdatedAt = utcNow;
                break;
            case Attendance attendance:
                attendance.UpdatedAt = utcNow;
                break;
            default:
                hasAuditTimestamps = false;
                break;
        }

        if (hasAuditTimestamps)
        {
            entry.Property("CreatedAt").IsModified = false;
        }
    }
}
