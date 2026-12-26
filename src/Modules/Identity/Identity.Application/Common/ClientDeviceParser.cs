namespace Identity.Application.Common;

public static class ClientDeviceParser
{
    public const int MaxIpAddressLength = 64;
    public const int MaxDeviceNameLength = 200;
    public const int MaxUserAgentLength = 512;

    public static string? NormalizeIp(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            return null;
        }

        var normalized = ipAddress.Trim();
        if (normalized.StartsWith("::ffff:", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[7..];
        }

        return Truncate(normalized, MaxIpAddressLength);
    }

    public static string? NormalizeUserAgent(string? userAgent) => Truncate(userAgent, MaxUserAgentLength);

    public static string? ResolveDeviceName(string? explicitDeviceName, string? userAgent)
    {
        var trimmedExplicit = Truncate(explicitDeviceName, MaxDeviceNameLength);
        if (trimmedExplicit is not null)
        {
            return trimmedExplicit;
        }

        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }

        var ua = userAgent.Trim();
        var browser = DetectBrowser(ua);
        var os = DetectOs(ua);

        return (browser, os) switch
        {
            (not null, not null) => Truncate($"{browser} · {os}", MaxDeviceNameLength),
            (not null, null) => Truncate(browser, MaxDeviceNameLength),
            (null, not null) => Truncate(os, MaxDeviceNameLength),
            _ => Truncate(ua, MaxDeviceNameLength)
        };
    }

    private static string? DetectBrowser(string ua)
    {
        if (Contains(ua, "Edg/") || Contains(ua, "Edge/")) return "Edge";
        if (Contains(ua, "OPR/") || Contains(ua, "Opera")) return "Opera";
        if (Contains(ua, "Chrome/") && !Contains(ua, "Chromium")) return "Chrome";
        if (Contains(ua, "Firefox/")) return "Firefox";
        if (Contains(ua, "Safari/") && !Contains(ua, "Chrome/")) return "Safari";
        if (Contains(ua, "PostmanRuntime")) return "Postman";
        if (Contains(ua, "curl/")) return "curl";
        return null;
    }

    private static string? DetectOs(string ua)
    {
        if (Contains(ua, "iPhone") || Contains(ua, "iPad") || Contains(ua, "iPod")) return "iOS";
        if (Contains(ua, "Android")) return "Android";
        if (Contains(ua, "Windows")) return "Windows";
        if (Contains(ua, "Mac OS X") || Contains(ua, "Macintosh")) return "macOS";
        if (Contains(ua, "Linux")) return "Linux";
        return null;
    }

    private static bool Contains(string source, string value) =>
        source.Contains(value, StringComparison.OrdinalIgnoreCase);

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
