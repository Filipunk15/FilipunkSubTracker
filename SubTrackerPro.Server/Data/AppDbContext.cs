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

    public DbSet<SupportTicket> SupportTicket { get; set; }

    public DbSet<Group> Groups { get; set; }
    public DbSet<GroupMember> GroupMembers { get; set; }
    public DbSet<SubscriptionMemberShare> SubscriptionMemberShares { get; set; }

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

        builder.Entity<SupportTicket>()
            .HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Group>()
    .HasOne(g => g.Owner)
    .WithMany()
    .HasForeignKey(g => g.OwnerId)
    .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<GroupMember>()
            .HasOne(m => m.Group)
            .WithMany(g => g.Members)
            .HasForeignKey(m => m.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<GroupMember>()
            .HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SubscriptionEntity>()
    .HasOne(s => s.Group)
    .WithMany()
    .HasForeignKey(s => s.GroupId)
    .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SubscriptionMemberShare>()
            .HasOne(s => s.Subscription)
            .WithMany()
            .HasForeignKey(s => s.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SubscriptionMemberShare>()
            .HasOne(s => s.GroupMember)
            .WithMany()
            .HasForeignKey(s => s.GroupMemberId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SubscriptionMemberShare>()
            .Property(s => s.Percentage)
            .HasPrecision(5, 2);
    }
}
