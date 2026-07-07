using Microsoft.EntityFrameworkCore;
using SubTrackerPro.Server.Entities;

namespace SubTrackerPro.Server.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser>          Users         { get; set; }
    public DbSet<SubscriptionEntity> Subscriptions { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<AppUser>()
            .HasIndex(u => u.Email)
            .IsUnique();

        builder.Entity<SubscriptionEntity>()
            .HasOne(s => s.User)
            .WithMany(u => u.Subscriptions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SubscriptionEntity>()
            .Property(s => s.Amount)
            .HasPrecision(18, 4);
    }
}
