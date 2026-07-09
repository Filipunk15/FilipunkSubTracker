using System.ComponentModel.DataAnnotations;

namespace SubTrackerPro.Server.DTOs;

public class Verify2FaSetupRequest
{
    [Required] public string Code { get; set; } = "";
}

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

public class Verify2FaLoginRequest
{
    [Required] public string TwoFactorToken { get; set; } = "";
    [Required] public string Code { get; set; } = "";
    public bool IsRecoveryCode { get; set; }
}