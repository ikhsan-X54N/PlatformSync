using Microsoft.EntityFrameworkCore;
using PlatformSync.Models;

namespace PlatformSync;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Platform> Platforms => Set<Platform>();
    public DbSet<Well> Wells => Set<Well>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Platform>(e =>
        {
            e.ToTable("Platform");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UniqueName).HasMaxLength(200);
        });

        b.Entity<Well>(e =>
        {
            e.ToTable("Well");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.UniqueName).HasMaxLength(200);
            e.HasOne(x => x.Platform)
             .WithMany(p => p.Wells)
             .HasForeignKey(x => x.PlatformId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
