using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using SubTrackerPro.Server.Entities;
using SubTrackerPro.Server.Services;
using Xunit;

namespace SubTrackerPro.Tests.Services;

public class JwtServiceTests
{
    private static JwtService CreateService(string key = "SuperSecretTestKey_AtLeast32Characters!")
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = key,
                ["Jwt:Issuer"] = "SubTrackerPro.Tests",
                ["Jwt:Audience"] = "SubTrackerPro.Tests"
            })
            .Build();
        return new JwtService(config);
    }

    private static ApplicationUser CreateUser() => new()
    {
        Id = Guid.NewGuid(),
        UserName = "user@example.com",
        Email = "user@example.com",
        Plan = "Pro"
    };

    [Fact]
    public void GenerateToken_IncludesExpectedClaims()
    {
        var service = CreateService();
        var user = CreateUser();

        var token = service.GenerateToken(user, new[] { "Admin" });

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal(user.Id.ToString(), jwt.Claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal(user.UserName, jwt.Claims.Single(c => c.Type == ClaimTypes.Name).Value);
        Assert.Equal(user.Email, jwt.Claims.Single(c => c.Type == ClaimTypes.Email).Value);
        Assert.Equal("Pro", jwt.Claims.Single(c => c.Type == "plan").Value);
        Assert.Equal("Admin", jwt.Claims.Single(c => c.Type == ClaimTypes.Role).Value);
        Assert.Equal("SubTrackerPro.Tests", jwt.Issuer);
        Assert.Contains("SubTrackerPro.Tests", jwt.Audiences);
    }

    [Fact]
    public void GenerateToken_WithNoRoles_HasNoRoleClaims()
    {
        var service = CreateService();
        var user = CreateUser();

        var token = service.GenerateToken(user, Enumerable.Empty<string>());

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == ClaimTypes.Role);
    }

    [Fact]
    public void GenerateToken_ExpiresInAbout15Minutes()
    {
        var service = CreateService();
        var user = CreateUser();

        var before = DateTime.UtcNow;
        var token = service.GenerateToken(user, Enumerable.Empty<string>());
        var after = DateTime.UtcNow;

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        // JWT "exp" is a whole-second NumericDate, so allow +/-1s of rounding either side.
        Assert.InRange(jwt.ValidTo, before.AddMinutes(15).AddSeconds(-1), after.AddMinutes(15).AddSeconds(1));
    }

    [Fact]
    public void GenerateRefreshToken_ProducesUniqueBase64Values()
    {
        var service = CreateService();

        var token1 = service.GenerateRefreshToken();
        var token2 = service.GenerateRefreshToken();

        Assert.NotEqual(token1, token2);
        // 64 random bytes, base64-encoded
        Assert.Equal(64, Convert.FromBase64String(token1).Length);
        Assert.Equal(64, Convert.FromBase64String(token2).Length);
    }
}
