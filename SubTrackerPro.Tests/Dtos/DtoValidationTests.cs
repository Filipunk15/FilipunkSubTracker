using System.ComponentModel.DataAnnotations;
using SubTrackerPro.Server.DTOs;
using Xunit;

namespace SubTrackerPro.Tests.Dtos;

public class DtoValidationTests
{
    private static bool TryValidate(object instance, out List<ValidationResult> results)
    {
        results = new List<ValidationResult>();
        var context = new ValidationContext(instance);
        return Validator.TryValidateObject(instance, context, results, validateAllProperties: true);
    }

    [Fact]
    public void RegisterRequest_ValidData_PassesValidation()
    {
        var dto = new RegisterRequest
        {
            Username = "Filip",
            Email = "filip@example.com",
            Password = "abc123",
            AcceptedTerms = true
        };

        Assert.True(TryValidate(dto, out _));
    }

    [Theory]
    [InlineData("", "filip@example.com", "abc123")]
    [InlineData("Filip", "not-an-email", "abc123")]
    [InlineData("Filip", "filip@example.com", "ab")]
    public void RegisterRequest_InvalidData_FailsValidation(string username, string email, string password)
    {
        var dto = new RegisterRequest { Username = username, Email = email, Password = password };

        Assert.False(TryValidate(dto, out _));
    }

    [Fact]
    public void RegisterRequest_UsernameOver100Chars_FailsValidation()
    {
        var dto = new RegisterRequest
        {
            Username = new string('a', 101),
            Email = "filip@example.com",
            Password = "abc123"
        };

        Assert.False(TryValidate(dto, out _));
    }

    [Fact]
    public void LoginRequest_MissingPassword_FailsValidation()
    {
        var dto = new LoginRequest { Email = "filip@example.com", Password = "" };

        Assert.False(TryValidate(dto, out _));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-5.0)]
    [InlineData(1000000.0)]
    public void SubscriptionDto_AmountOutOfRange_FailsValidation(double amount)
    {
        var dto = new SubscriptionDto { Name = "Netflix", Amount = (decimal)amount };

        Assert.False(TryValidate(dto, out _));
    }

    [Fact]
    public void SubscriptionDto_ValidAmount_PassesValidation()
    {
        var dto = new SubscriptionDto { Name = "Netflix", Amount = 199.99m };

        Assert.True(TryValidate(dto, out _));
    }

    [Fact]
    public void SubscriptionDto_MissingName_FailsValidation()
    {
        var dto = new SubscriptionDto { Name = "", Amount = 10m };

        Assert.False(TryValidate(dto, out _));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(31)]
    public void UpdateProfileRequest_NotificationDaysOutOfRange_FailsValidation(int days)
    {
        var dto = new UpdateProfileRequest
        {
            DisplayName = "Filip",
            PreferredCurrency = "CZK",
            NotificationDaysBefore = days
        };

        Assert.False(TryValidate(dto, out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    public void UpdateProfileRequest_NotificationDaysAtBoundaries_PassesValidation(int days)
    {
        var dto = new UpdateProfileRequest
        {
            DisplayName = "Filip",
            PreferredCurrency = "CZK",
            NotificationDaysBefore = days
        };

        Assert.True(TryValidate(dto, out _));
    }
}
