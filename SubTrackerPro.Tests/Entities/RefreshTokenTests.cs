using SubTrackerPro.Server.Entities;
using Xunit;

namespace SubTrackerPro.Tests.Entities;

public class RefreshTokenTests
{
    [Fact]
    public void IsActive_TrueWhenNotRevokedAndNotExpired()
    {
        var token = new RefreshToken
        {
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            RevokedAt = null
        };

        Assert.True(token.IsActive);
    }

    [Fact]
    public void IsActive_FalseWhenRevoked()
    {
        var token = new RefreshToken
        {
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            RevokedAt = DateTime.UtcNow
        };

        Assert.False(token.IsActive);
    }

    [Fact]
    public void IsActive_FalseWhenExpired()
    {
        var token = new RefreshToken
        {
            ExpiresAt = DateTime.UtcNow.AddSeconds(-1),
            RevokedAt = null
        };

        Assert.False(token.IsActive);
    }

    [Fact]
    public void IsActive_FalseWhenExpiredAndRevoked()
    {
        var token = new RefreshToken
        {
            ExpiresAt = DateTime.UtcNow.AddDays(-1),
            RevokedAt = DateTime.UtcNow.AddDays(-1)
        };

        Assert.False(token.IsActive);
    }
}
