using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using SubTrackerPro.Server.Controllers;
using SubTrackerPro.Server.DTOs;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Entities.Configuration;
using SubTrackerPro.Server.Services;
using SubTrackerPro.Tests.TestSupport;
using Xunit;

namespace SubTrackerPro.Tests.Controllers;

public class SubscriptionsControllerTests
{
    private static SubscriptionsController CreateController(
        Server.Data.AppDbContext db, Guid userId, IQrPaymentService? qr = null)
    {
        var controller = new SubscriptionsController(db, new FakeStringLocalizer(), qr ?? Mock.Of<IQrPaymentService>());
        controller.SetCurrentUser(userId);
        return controller;
    }

    private static SubscriptionDto ValidDto(Guid id = default) => new()
    {
        Id = id,
        Name = "  Netflix  ",
        Amount = 199.99m,
        Currency = "CZK",
        BillingCycle = 1,
        NextBillingDate = DateTime.UtcNow.AddDays(10),
        Category = "Streaming",
        IsActive = true
    };

    [Fact]
    public async Task Create_TrimsNameAndScopesToCurrentUser()
    {
        using var db = TestDb.Create();
        var userId = Guid.NewGuid();
        var controller = CreateController(db, userId);

        var result = await controller.Create(ValidDto());

        var created = Assert.IsType<CreatedResult>(result);
        var dto = Assert.IsType<SubscriptionDto>(created.Value);
        Assert.Equal("Netflix", dto.Name);

        var stored = await db.Subscriptions.SingleAsync();
        Assert.Equal(userId, stored.UserId);
        Assert.Equal("Netflix", stored.Name);
    }

    [Fact]
    public async Task Create_InvalidModelState_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var controller = CreateController(db, Guid.NewGuid());
        controller.ModelState.AddModelError("Name", "Required");

        var result = await controller.Create(ValidDto());

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task GetAll_OnlyReturnsSubscriptionsForCurrentUser()
    {
        using var db = TestDb.Create();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        db.Subscriptions.Add(new SubscriptionEntity { UserId = userId, Name = "Mine", NextBillingDate = DateTime.UtcNow.AddDays(5) });
        db.Subscriptions.Add(new SubscriptionEntity { UserId = otherUserId, Name = "NotMine", NextBillingDate = DateTime.UtcNow.AddDays(2) });
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId);
        var result = await controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result);
        var items = Assert.IsAssignableFrom<IEnumerable<SubscriptionDto>>(ok.Value);
        Assert.Single(items);
        Assert.Equal("Mine", items.Single().Name);
    }

    [Fact]
    public async Task GetById_SubscriptionBelongingToAnotherUser_ReturnsNotFound()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var attacker = Guid.NewGuid();

        var sub = new SubscriptionEntity { UserId = owner, Name = "Private" };
        db.Subscriptions.Add(sub);
        await db.SaveChangesAsync();

        var controller = CreateController(db, attacker);
        var result = await controller.GetById(sub.Id);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Update_SubscriptionBelongingToAnotherUser_ReturnsNotFoundAndDoesNotModify()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var attacker = Guid.NewGuid();

        var sub = new SubscriptionEntity { UserId = owner, Name = "Private", Amount = 10m };
        db.Subscriptions.Add(sub);
        await db.SaveChangesAsync();

        var controller = CreateController(db, attacker);
        var result = await controller.Update(sub.Id, ValidDto(sub.Id));

        Assert.IsType<NotFoundResult>(result);
        var unchanged = await db.Subscriptions.FindAsync(sub.Id);
        Assert.Equal("Private", unchanged!.Name);
        Assert.Equal(10m, unchanged.Amount);
    }

    [Fact]
    public async Task Delete_RemovesSubscriptionAndRelatedShares()
    {
        using var db = TestDb.Create();
        var userId = Guid.NewGuid();
        var sub = new SubscriptionEntity { UserId = userId, Name = "Netflix" };
        db.Subscriptions.Add(sub);
        db.SubscriptionShares.Add(new SubscriptionShare { SubscriptionId = sub.Id, InvitedEmail = "a@b.com" });
        await db.SaveChangesAsync();

        var controller = CreateController(db, userId);
        var result = await controller.Delete(sub.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(await db.Subscriptions.ToListAsync());
        Assert.Empty(await db.SubscriptionShares.ToListAsync());
    }

    [Fact]
    public async Task UpdateMemberShares_TotalOver100Percent_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = owner, Name = "Netflix", GroupId = group.Id };
        var member = new GroupMember { GroupId = group.Id, InvitedEmail = "a@b.com", Status = GroupMemberStatus.Accepted };
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        db.GroupMembers.Add(member);
        await db.SaveChangesAsync();

        var controller = CreateController(db, owner);
        var req = new UpdateMemberSharesRequest
        {
            Shares = new List<MemberShareEntry> { new() { GroupMemberId = member.Id, Percentage = 150 } }
        };

        var result = await controller.UpdateMemberShares(sub.Id, req);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateMemberShares_NegativePercentage_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = owner, Name = "Netflix", GroupId = group.Id };
        var member = new GroupMember { GroupId = group.Id, InvitedEmail = "a@b.com", Status = GroupMemberStatus.Accepted };
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        db.GroupMembers.Add(member);
        await db.SaveChangesAsync();

        var controller = CreateController(db, owner);
        var req = new UpdateMemberSharesRequest
        {
            Shares = new List<MemberShareEntry> { new() { GroupMemberId = member.Id, Percentage = -10 } }
        };

        var result = await controller.UpdateMemberShares(sub.Id, req);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateMemberShares_UnknownGroupMember_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = owner, Name = "Netflix", GroupId = group.Id };
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        await db.SaveChangesAsync();

        var controller = CreateController(db, owner);
        var req = new UpdateMemberSharesRequest
        {
            Shares = new List<MemberShareEntry> { new() { GroupMemberId = Guid.NewGuid(), Percentage = 50 } }
        };

        var result = await controller.UpdateMemberShares(sub.Id, req);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateMemberShares_SubscriptionNotInGroup_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var sub = new SubscriptionEntity { UserId = owner, Name = "Netflix", GroupId = null };
        db.Subscriptions.Add(sub);
        await db.SaveChangesAsync();

        var controller = CreateController(db, owner);
        var req = new UpdateMemberSharesRequest { Shares = new List<MemberShareEntry>() };

        var result = await controller.UpdateMemberShares(sub.Id, req);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateMemberShares_ValidRequest_PersistsSharesAndDropsZeroPercentageEntries()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = owner, Name = "Netflix", GroupId = group.Id };
        var member1 = new GroupMember { GroupId = group.Id, InvitedEmail = "a@b.com", Status = GroupMemberStatus.Accepted };
        var member2 = new GroupMember { GroupId = group.Id, InvitedEmail = "c@d.com", Status = GroupMemberStatus.Accepted };
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        db.GroupMembers.AddRange(member1, member2);
        await db.SaveChangesAsync();

        var controller = CreateController(db, owner);
        var req = new UpdateMemberSharesRequest
        {
            Shares = new List<MemberShareEntry>
            {
                new() { GroupMemberId = member1.Id, Percentage = 60 },
                new() { GroupMemberId = member2.Id, Percentage = 0 }
            }
        };

        var result = await controller.UpdateMemberShares(sub.Id, req);

        Assert.IsType<OkObjectResult>(result);
        var stored = await db.SubscriptionMemberShares.Where(s => s.SubscriptionId == sub.Id).ToListAsync();
        Assert.Single(stored);
        Assert.Equal(member1.Id, stored[0].GroupMemberId);
        Assert.Equal(60, stored[0].Percentage);
    }

    [Fact]
    public async Task AssignToGroup_SplitsShareEquallyBetweenOwnerAndAcceptedMembers()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = owner, Name = "Netflix", Amount = 300m };
        var accepted1 = new GroupMember { GroupId = group.Id, InvitedEmail = "a@b.com", Status = GroupMemberStatus.Accepted };
        var accepted2 = new GroupMember { GroupId = group.Id, InvitedEmail = "c@d.com", Status = GroupMemberStatus.Accepted };
        var pending = new GroupMember { GroupId = group.Id, InvitedEmail = "e@f.com", Status = GroupMemberStatus.Pending };
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        db.GroupMembers.AddRange(accepted1, accepted2, pending);
        await db.SaveChangesAsync();

        var controller = CreateController(db, owner);
        var result = await controller.AssignToGroup(sub.Id, new AssignSubscriptionToGroupRequest { GroupId = group.Id });

        Assert.IsType<OkObjectResult>(result);
        var shares = await db.SubscriptionMemberShares.Where(s => s.SubscriptionId == sub.Id).ToListAsync();
        // 2 accepted members + 1 owner = 3-way equal split; pending member gets no share
        Assert.Equal(2, shares.Count);
        Assert.All(shares, s => Assert.Equal(Math.Round(100m / 3, 2), s.Percentage));
    }

    [Fact]
    public async Task AssignToGroup_UserNotAMemberOfTargetGroup_ReturnsForbid()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var outsider = Guid.NewGuid();
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = outsider, Name = "Netflix" };
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        await db.SaveChangesAsync();

        var controller = CreateController(db, outsider);
        var result = await controller.AssignToGroup(sub.Id, new AssignSubscriptionToGroupRequest { GroupId = group.Id });

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task GetGroupPaymentQr_UserNotAcceptedGroupMember_ReturnsForbid()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var outsider = Guid.NewGuid();
        var ownerUser = new ApplicationUser { Id = owner, UserName = "owner@example.com", Email = "owner@example.com", Iban = "CZ6508000000192000145399" };
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = owner, User = ownerUser, Name = "Netflix", GroupId = group.Id, Amount = 100m };
        db.Users.Add(ownerUser);
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        await db.SaveChangesAsync();

        var controller = CreateController(db, outsider);
        var result = await controller.GetGroupPaymentQr(sub.Id);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task GetGroupPaymentQr_OwnerHasNoIban_ReturnsBadRequest()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var ownerUser = new ApplicationUser { Id = owner, UserName = "owner@example.com", Email = "owner@example.com", Iban = null };
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = owner, User = ownerUser, Name = "Netflix", GroupId = group.Id, Amount = 100m };
        var member = new GroupMember { GroupId = group.Id, UserId = owner, InvitedEmail = "owner@example.com", Status = GroupMemberStatus.Accepted };
        db.Users.Add(ownerUser);
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        db.GroupMembers.Add(member);
        db.SubscriptionMemberShares.Add(new SubscriptionMemberShare { SubscriptionId = sub.Id, GroupMemberId = member.Id, Percentage = 100 });
        await db.SaveChangesAsync();

        var controller = CreateController(db, owner);
        var result = await controller.GetGroupPaymentQr(sub.Id);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task GetGroupPaymentQr_ComputesAmountFromMemberSharePercentage()
    {
        using var db = TestDb.Create();
        var owner = Guid.NewGuid();
        var ownerUser = new ApplicationUser { Id = owner, UserName = "owner@example.com", Email = "owner@example.com", Iban = "CZ6508000000192000145399" };
        var group = new Group { OwnerId = owner, Name = "Family" };
        var sub = new SubscriptionEntity { UserId = owner, User = ownerUser, Name = "Netflix", GroupId = group.Id, Amount = 300m };
        var member = new GroupMember { GroupId = group.Id, UserId = owner, InvitedEmail = "owner@example.com", Status = GroupMemberStatus.Accepted };
        db.Users.Add(ownerUser);
        db.Groups.Add(group);
        db.Subscriptions.Add(sub);
        db.GroupMembers.Add(member);
        db.SubscriptionMemberShares.Add(new SubscriptionMemberShare { SubscriptionId = sub.Id, GroupMemberId = member.Id, Percentage = 25 });
        await db.SaveChangesAsync();

        decimal? capturedAmount = null;
        var qrMock = new Mock<IQrPaymentService>();
        qrMock.Setup(q => q.GeneratePaymentQrCode(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string>(), null))
            .Callback<string, decimal, string, string, string?>((_, amount, _, _, _) => capturedAmount = amount)
            .Returns(new byte[] { 1, 2, 3 });

        var controller = CreateController(db, owner, qrMock.Object);
        var result = await controller.GetGroupPaymentQr(sub.Id);

        Assert.IsType<FileContentResult>(result);
        Assert.Equal(75m, capturedAmount); // 300 * 25%
    }
}
