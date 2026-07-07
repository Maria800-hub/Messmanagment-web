// ApplicationDbContext.cs
using Microsoft.EntityFrameworkCore;
using MessManagement.Models;

namespace MessManagement.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Member> Members { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<Attendance> Attendance { get; set; }
        public DbSet<MonthlyBills> MonthlyBills { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Fix decimal precision warning
            modelBuilder.Entity<MenuItem>()
                .Property(m => m.Price)
                .HasPrecision(18, 2);

            // Configure Member -> User relationship
            modelBuilder.Entity<Member>()
                .HasOne(m => m.User)
                .WithMany()  // Remove .WithMany(u => u.Members) for now
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure Attendance -> Member relationship
            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Member)
                .WithMany()  // Remove .WithMany(m => m.AttendanceRecords) for now
                .HasForeignKey(a => a.MemberId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure Attendance -> User (MarkedByUser) relationship
            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.MarkedByUser)
                .WithMany()
                .HasForeignKey(a => a.MarkedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // Configure Attendance -> User (VerifiedByUser) relationship
            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.VerifiedByUser)
                .WithMany()
                .HasForeignKey(a => a.VerifiedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
        }
    }
}