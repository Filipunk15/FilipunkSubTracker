namespace SubTrackerPro.Models;

public class Enable2FaResponse
{
    public string SharedKey { get; set; } = "";
    public string QrCodeBase64 { get; set; } = "";
}

public class RecoveryCodesResponse
{
    public List<string> RecoveryCodes { get; set; } = new();
}

public class TwoFaStatusResponse
{
    public bool Enabled { get; set; }
}