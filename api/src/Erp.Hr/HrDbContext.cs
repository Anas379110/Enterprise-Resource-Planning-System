using Microsoft.EntityFrameworkCore;

namespace Erp.Hr;

// This service owns its own schema and nothing else.
public class HrDbContext(DbContextOptions<HrDbContext> options) : DbContext(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(e => e.ToTable("departments", "hr"));
        modelBuilder.Entity<Position>(e => e.ToTable("positions", "hr"));
        modelBuilder.Entity<Employee>(e =>
        {
            e.ToTable("employees", "hr");
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Salary).HasPrecision(14, 2);
        });
        modelBuilder.Entity<LeaveRequest>(e =>
        {
            e.ToTable("leave_requests", "hr");
            e.Property(x => x.Type).HasConversion<string>();
            e.Property(x => x.Status).HasConversion<string>();
        });
    }
}
