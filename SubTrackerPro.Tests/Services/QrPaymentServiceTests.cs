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
    public void GenerateTotpQrCode_ReturnsValidPng()
    {
        var bytes = _service.GenerateTotpQrCode("otpauth://totp/SubTrackerPro:user@example.com?secret=ABC123&issuer=SubTrackerPro&digits=6");

        Assert.NotEmpty(bytes);
        Assert.Equal(PngSignature, bytes.Take(PngSignature.Length));
    }
}
