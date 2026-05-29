using AssignmentTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace AssignmentTracker.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<PortalUser> PortalUsers => Set<PortalUser>();
    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Assignment>(entity =>
        {
            entity.Property(item => item.Title).HasMaxLength(120).IsRequired();
            entity.Property(item => item.InternName).HasMaxLength(100).IsRequired();
            entity.Property(item => item.AssignedToEmail).HasMaxLength(200);
            entity.Property(item => item.MentorName).HasMaxLength(100).IsRequired();
            entity.Property(item => item.Company).HasMaxLength(120);
            entity.Property(item => item.Department).HasMaxLength(120);
            entity.Property(item => item.Description).HasMaxLength(1000);
            entity.Property(item => item.Feedback).HasMaxLength(1000);
            entity.Property(item => item.SubmissionLink).HasMaxLength(200);
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(item => item.Priority).HasConversion<string>().HasMaxLength(24);
            entity.Property(item => item.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<PortalUser>(entity =>
        {
            entity.ToTable("PortalUsers");
            entity.Property(item => item.Provider).HasMaxLength(40).IsRequired();
            entity.Property(item => item.ProviderKey).HasMaxLength(160).IsRequired();
            entity.Property(item => item.Email).HasMaxLength(200);
            entity.Property(item => item.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(item => item.PhotoUrl).HasMaxLength(500);
            entity.Property(item => item.Role).HasConversion<string>().HasMaxLength(24);
            entity.Property(item => item.CreatedAtUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(item => item.LastLoginAtUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(item => new { item.Provider, item.ProviderKey }).IsUnique();
        });

        modelBuilder.Entity<AssignmentSubmission>(entity =>
        {
            entity.ToTable("AssignmentSubmissions");
            entity.Property(item => item.SubmittedByEmail).HasMaxLength(200).IsRequired();
            entity.Property(item => item.SubmittedByName).HasMaxLength(160).IsRequired();
            entity.Property(item => item.SubmittedByRole).HasMaxLength(24).IsRequired();
            entity.Property(item => item.SubmissionUrl).HasMaxLength(500);
            entity.Property(item => item.FilePath).HasMaxLength(500);
            entity.Property(item => item.OriginalFileName).HasMaxLength(200);
            entity.Property(item => item.Notes).HasMaxLength(1000);
            entity.Property(item => item.SubmittedAtUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasOne(item => item.Assignment)
                .WithMany()
                .HasForeignKey(item => item.AssignmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
