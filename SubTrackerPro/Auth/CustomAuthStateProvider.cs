using Microsoft.AspNetCore.Components.Authorization;
using SubTrackerPro.Services;
using System.Security.Claims;

namespace SubTrackerPro.Auth;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
    private readonly AuthService _auth;

    public CustomAuthStateProvider(AuthService auth) => _auth = auth;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var session = await _auth.GetSessionAsync();
        if (session == null)
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, session.UserId),
            new Claim(ClaimTypes.Name,           session.Username),
            new Claim(ClaimTypes.Email,          session.Email),
            new Claim("plan",                    session.Plan),
            new Claim("emailconfirmed",          session.EmailConfirmed.ToString().ToLower())
        };
        var identity  = new ClaimsIdentity(claims, "local");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public void Refresh() =>
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}
