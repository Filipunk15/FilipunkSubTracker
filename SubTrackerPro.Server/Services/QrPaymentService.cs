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
        var cleanIban = iban.Replace(" ", "").ToUpper();
        var safeMessage = message.Length > 60 ? message[..60] : message;

        var spayd = $"SPD*1.0*ACC:{cleanIban}*AM:{amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}*CC:{currency.ToUpper()}*MSG:{safeMessage}";

        if (!string.IsNullOrEmpty(variableSymbol))
            spayd += $"*X-VS:{variableSymbol}";

        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(spayd, QRCodeGenerator.ECCLevel.M);
        var qrCode = new PngByteQRCode(qrData);

        return qrCode.GetGraphic(10);
    }

    public byte[] GenerateTotpQrCode(string otpauthUri)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(otpauthUri, QRCodeGenerator.ECCLevel.M);
        var qrCode = new PngByteQRCode(qrData);
        return qrCode.GetGraphic(10);
    }
}