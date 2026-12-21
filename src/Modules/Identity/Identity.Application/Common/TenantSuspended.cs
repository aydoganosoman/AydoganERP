namespace Identity.Application.Common;

public static class TenantSuspended
{
    public const string Message = "Bu kiracı askıya alınmış. Lütfen sistem yöneticisiyle iletişime geçin.";

    /// <summary>A machine-readable marker, so clients need not match the message.</summary>
    public const string CodeKey = "code";
    public const string Code = "tenant_suspended";
}
