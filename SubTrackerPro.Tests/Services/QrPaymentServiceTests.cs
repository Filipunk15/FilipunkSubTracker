using SubTrackerPro.Server.Services;
using Xunit;

namespace SubTrackerPro.Tests.Services;

public class QrPaymentServiceTests
{
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    private readonly QrPaymentService _service = new();

    [Fact]
    public void GeneratePaymentQrCode_ReturnsValidPng()
    {
        var bytes = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 199.99m, "CZK", "Netflix");

        Assert.NotEmpty(bytes);
        Assert.Equal(PngSignature, bytes.Take(PngSignature.Length));
    }

    [Fact]
    public void GeneratePaymentQrCode_IsDeterministicForSameInput()
    {
        var bytes1 = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 199.99m, "CZK", "Netflix");
        var bytes2 = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 199.99m, "CZK", "Netflix");

        Assert.Equal(bytes1, bytes2);
    }

    [Fact]
    public void GeneratePaymentQrCode_DifferentAmountsProduceDifferentOutput()
    {
        var bytes1 = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 100m, "CZK", "Netflix");
        var bytes2 = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 200m, "CZK", "Netflix");

        Assert.NotEqual(bytes1, bytes2);
    }

    [Fact]
    public void GeneratePaymentQrCode_WithVariableSymbol_DoesNotThrow()
    {
        var bytes = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 50m, "EUR", "Spotify", "123456");

        Assert.NotEmpty(bytes);
        Assert.Equal(PngSignature, bytes.Take(PngSignature.Length));
    }

    [Fact]
    public void GeneratePaymentQrCode_MessageLongerThan60Chars_DoesNotThrow()
    {
        var longMessage = new string('A', 200);

        var bytes = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 10m, "CZK", longMessage);

        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void GeneratePaymentQrCode_LowercaseIbanIsNormalized()
    {
        var upper = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 10m, "CZK", "Test");
        var lower = _service.GeneratePaymentQrCode("cz6508000000192000145399", 10m, "CZK", "Test");

        Assert.Equal(upper, lower);
    }

    [Fact]
    public void GeneratePaymentQrCode_MessageWithAsteriskIsSanitizedNotInjected()
    {
        // SPAYD uses '*' as its field delimiter with no escape mechanism. A subscription
        // name like "Foo*AM:0.01*" must not be able to inject a bogus extra "AM" field -
        // the '*' characters should simply be stripped, producing the same QR as the
        // message with those characters removed outright.
        var withAsterisks = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 199.99m, "CZK", "Foo*AM:0.01*");
        var starsStripped = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 199.99m, "CZK", "FooAM:0.01");

        Assert.Equal(starsStripped, withAsterisks);
    }

    [Fact]
    public void GeneratePaymentQrCode_MessageWithAsterisk_DiffersFromUnsanitizedMessage()
    {
        // Sanity check that the asterisk actually gets removed (i.e. the sanitizer is
        // doing something), not just that two equally-mangled strings happen to match.
        var sanitized = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 199.99m, "CZK", "Foo*Bar");
        var withoutInjectionAttempt = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 199.99m, "CZK", "Foo Bar");

        Assert.NotEqual(withoutInjectionAttempt, sanitized); // "Foo*Bar" -> "FooBar", not "Foo Bar"
    }

    [Fact]
    public void GeneratePaymentQrCode_VariableSymbolWithAsteriskIsSanitized()
    {
        var withAsterisk = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 10m, "CZK", "Test", "123*456");
        var stripped = _service.GeneratePaymentQrCode("CZ6508000000192000145399", 10m, "CZK", "Test", "123456");

        Assert.Equal(stripped, withAsterisk);
    }

    [Fact]
    public void GenerateTotpQrCode_ReturnsValidPng()
    {
        var bytes = _service.GenerateTotpQrCode("otpauth://totp/SubTrackerPro:user@example.com?secret=ABC123&issuer=SubTrackerPro&digits=6");

        Assert.NotEmpty(bytes);
        Assert.Equal(PngSignature, bytes.Take(PngSignature.Length));
    }
}
