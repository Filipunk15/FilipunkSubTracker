using QRCoder;

namespace SubTrackerPro.Server.Services;

public interface IQrPaymentService
{
    byte[] GeneratePaymentQrCode(string iban, decimal amount, string currency, string message, string? variableSymbol = null);
    byte[] GenerateTotpQrCode(string otpauthUri);
}

public class QrPaymentService : IQrPaymentService
{
    public byte[] GeneratePaymentQrCode(string iban, decimal amount, string currency, string message, string? variableSymbol = null)
    {
        var cleanIban = SanitizeSpaydField(iban.Replace(" ", "")).ToUpper();
        var safeCurrency = SanitizeSpaydField(currency).ToUpper();
        var safeMessage = SanitizeSpaydField(message);
        if (safeMessage.Length > 60)
            safeMessage = safeMessage[..60];

        var spayd = $"SPD*1.0*ACC:{cleanIban}*AM:{amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}*CC:{safeCurrency}*MSG:{safeMessage}";

        if (!string.IsNullOrEmpty(variableSymbol))
            spayd += $"*X-VS:{SanitizeSpaydField(variableSymbol)}";

        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(spayd, QRCodeGenerator.ECCLevel.M);
        var qrCode = new PngByteQRCode(qrData);

        return qrCode.GetGraphic(10);
    }

    /// <summary>
    /// SPAYD (Czech "QR platba") uses '*' as the field delimiter and has no escape
    /// mechanism, so any '*' or '+' let through from user-controlled fields (e.g. a
    /// subscription name) could inject extra SPAYD fields and alter the amount/account
    /// shown to whoever scans the code.
    /// </summary>
    private static string SanitizeSpaydField(string value) =>
        value.Replace("*", "").Replace("+", "");

    public byte[] GenerateTotpQrCode(string otpauthUri)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(otpauthUri, QRCodeGenerator.ECCLevel.M);
        var qrCode = new PngByteQRCode(qrData);
        return qrCode.GetGraphic(10);
    }
}