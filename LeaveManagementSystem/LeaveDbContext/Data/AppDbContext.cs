using DataModel.TableModels;
using Microsoft.EntityFrameworkCore;

namespace LeaveDbContext.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<LeaveSettlement> LeaveSettlements => Set<LeaveSettlement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.Property(e => e.FullName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.EmployeeCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Department).HasMaxLength(100).IsRequired();
            entity.HasIndex(e => e.FullName);
            entity.HasIndex(e => e.EmployeeCode).IsUnique();
        });

        modelBuilder.Entity<LeaveType>(entity =>
        {
            entity.Property(lt => lt.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(lt => lt.Name).IsUnique();
            entity.Property(lt => lt.AccrualRatePerMonth).HasPrecision(5, 2);
        });

        modelBuilder.Entity<LeaveBalance>(entity =>
        {
            entity.Property(lb => lb.TotalDays).HasPrecision(6, 2);
            entity.Property(lb => lb.UsedDays).HasPrecision(6, 2);
            entity.Property(lb => lb.RemainingDays).HasPrecision(6, 2);
            entity.HasIndex(lb => new { lb.EmployeeId, lb.LeaveTypeId }).IsUnique();

            entity.HasOne(lb => lb.Employee)
                .WithMany(e => e.LeaveBalances)
                .HasForeignKey(lb => lb.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(lb => lb.LeaveType)
                .WithMany()
                .HasForeignKey(lb => lb.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.Property(lr => lr.Reason).HasMaxLength(500).IsRequired();
            entity.Property(lr => lr.RejectionReason).HasMaxLength(500);

            entity.HasOne(lr => lr.Employee)
                .WithMany(e => e.LeaveRequests)
                .HasForeignKey(lr => lr.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(lr => lr.LeaveType)
                .WithMany()
                .HasForeignKey(lr => lr.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeaveSettlement>(entity =>
        {
            entity.Property(s => s.Remarks).HasMaxLength(500).IsRequired();
            entity.Property(s => s.AdjustmentDays).HasPrecision(6, 2);

            entity.HasOne(s => s.Employee)
                .WithMany()
                .HasForeignKey(s => s.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.LeaveType)
                .WithMany()
                .HasForeignKey(s => s.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeaveType>().HasData(
            new LeaveType
            {
                Id = 1,
                Name = "Annual Leave",
                DefaultDays = 20,
                IsAccrued = true,
                AccrualRatePerMonth = 1.67m
            },
            new LeaveType
            {
                Id = 2,
                Name = "Sick Leave",
                DefaultDays = 10,
                IsAccrued = false,
                AccrualRatePerMonth = 0
            },
            new LeaveType
            {
                Id = 3,
                Name = "Casual Leave",
                DefaultDays = 5,
                IsAccrued = false,
                AccrualRatePerMonth = 0
            },
            new LeaveType
            {
                Id = 4,
                Name = "Maternity Leave",
                DefaultDays = 90,
                IsAccrued = false,
                AccrualRatePerMonth = 0
            });
    }
}
