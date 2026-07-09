using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Configuration;

namespace SubTrackerPro.Server.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<SubscriptionEntity> Subscriptions { get; set; }

    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public DbSet<SubscriptionShare> SubscriptionShares { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>()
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

        builder.Entity<RefreshToken>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SubscriptionShare>()
            .HasOne(s => s.Subscription)
            .WithMany()
            .HasForeignKey(s => s.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SubscriptionShare>()
            .HasOne(s => s.InvitedUser)
            .WithMany()
            .HasForeignKey(s => s.InvitedUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<SubscriptionShare>()
            .Property(s => s.CustomPercentage)
            .HasPrecision(5, 2);
    }
}
