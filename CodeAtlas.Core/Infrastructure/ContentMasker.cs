using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace CodeAtlas.Core.Infrastructure;

internal static class ContentMasker {
    private const string PasswordKeyPattern = @"(?:password|passwd|passphrase|pwd|dbpassword|databasepassword)";
    private const string UserIdKeyPattern = @"(?:user(?:name|id|_id|_name)?|login(?:id|name)?|account(?:id|name)?|uid)";
    private const string SecretKeyPattern = @"(?:ConnectionString|ConnectionStrings|DefaultConnection|SqlConnectionString|DbConnectionString|ApiKey|ApiSecret|ClientSecret|AccessToken|RefreshToken|BearerToken|Secret|Token|LicenseKey|SasToken|PrivateKey|TenantId|ClientId)";
    private const string SensitiveKeyPattern = "(?:" + PasswordKeyPattern + "|" + UserIdKeyPattern + "|" + SecretKeyPattern + ")";
    private const RegexOptions DefaultOptions = RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Multiline;

    private static readonly Regex PasswordKeyRegex = new("^(?:" + PasswordKeyPattern + ")$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex UserIdKeyRegex = new("^(?:" + UserIdKeyPattern + ")$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Ipv4Regex = new(@"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b", RegexOptions.Compiled);
    private static readonly Regex Ipv6CandidateRegex = new(@"(?<![A-Za-z0-9])\[?(?:[A-Fa-f0-9]{0,4}:){2,7}(?:[A-Fa-f0-9]{0,4}|(?:\d{1,3}\.){3}\d{1,3})\]?(?![A-Za-z0-9])", RegexOptions.Compiled);

    private static readonly Regex[] KeyValueRegexes =
    [
        new("(?<prefix>\"(?<key>" + SensitiveKeyPattern + ")\"\\s*:\\s*\")(?<value>[^\"]*)(?<suffix>\")", DefaultOptions),
        new("(?<prefix>'(?<key>" + SensitiveKeyPattern + ")'\\s*:\\s*')(?<value>[^']*)(?<suffix>')", DefaultOptions),
        new("(?<prefix>\\b(?<key>" + SensitiveKeyPattern + ")\\b\\s*=\\s*\")(?<value>[^\"]*)(?<suffix>\")", DefaultOptions),
        new("(?<prefix>\\b(?<key>" + SensitiveKeyPattern + ")\\b\\s*=\\s*')(?<value>[^']*)(?<suffix>')", DefaultOptions),
        new("(?<prefix>^\\s*(?<key>" + SensitiveKeyPattern + ")\\s*:\\s*)(?<value>(?![\"'])[^\\s#,}\\]]+)", DefaultOptions),
        new("(?<prefix>^\\s*(?<key>" + SensitiveKeyPattern + ")\\s*=\\s*)(?<value>(?![\"'])(?![=>])[^\\s#;]+)(?=\\s*(?:#.*)?$)", DefaultOptions),
        new("(?<prefix>[?&](?<key>" + PasswordKeyPattern + "|" + UserIdKeyPattern + ")=)(?<value>[^&\\s\"'<>]+)", DefaultOptions),
        new("(?<prefix>--(?<key>" + PasswordKeyPattern + "|" + UserIdKeyPattern + ")(?:=|\\s+))(?<value>[^\\s\"']+)", DefaultOptions),
        new("(?<prefix><(?<key>" + PasswordKeyPattern + "|" + UserIdKeyPattern + ")>\\s*)(?<value>[^<]*)(?<suffix>\\s*</\\k<key>>)", DefaultOptions),
        new("(?<prefix><add\\s+name=\"(?<key>ConnectionString|DefaultConnection|SqlConnectionString|DbConnectionString)\"\\s+connectionString=\")(?<value>[^\"]*)(?<suffix>\"[^>]*?/?>)", DefaultOptions),
        new("(?<prefix><add\\s+(?:key|name)=\"(?<key>" + SensitiveKeyPattern + ")\"\\s+value=\")(?<value>[^\"]*)(?<suffix>\"\\s*/?>)", DefaultOptions),
        new("(?<prefix>(?:^|[;\"']\\s*)(?<key>User\\s*Id|UID|User|Username|Password|Pwd)\\s*=\\s*)(?<value>[^;\"'\\r\\n]*)(?<suffix>(?=;|[\"']|$))", DefaultOptions)
    ];

    private static readonly Regex UriCredentialsRegex = new(@"(?<prefix>\b[a-z][a-z0-9+.-]*://)(?<user>[^\s/:@]+):(?<password>[^\s/@]+)@", DefaultOptions);
    private static readonly Regex WindowsProfileRegex = new("(?<prefix>\\b[A-Za-z]:\\\\Users\\\\)(?<value>[^\\\\/\\r\\n\"']+)", DefaultOptions);
    private static readonly Regex UnixProfileRegex = new("(?<prefix>(?:^|[\\s\"'])/(?:home|Users)/)(?<value>[^/\\s\"']+)", DefaultOptions);

    public static string Mask(string content, AnalyzerOptions options) {
        if (!options.MaskSecrets) {
            return content;
        }

        var masked = MaskKeyedValues(content);
        masked = UriCredentialsRegex.Replace(masked, "${prefix}<MASKED:USER_ID>:<MASKED:PASSWORD>@");
        masked = WindowsProfileRegex.Replace(masked, "${prefix}<MASKED:USER_ID>");
        masked = UnixProfileRegex.Replace(masked, "${prefix}<MASKED:USER_ID>");
        masked = Regex.Replace(masked, "(?im)(?<prefix>[?&](?:token|access_token|refresh_token|sig)=)(?<value>[^&\\s\"']+)", "${prefix}<MASKED:TOKEN>");
        masked = Regex.Replace(masked, @"(?im)(?<![A-Za-z0-9._%+-])([A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,})(?![A-Za-z0-9._%+-])", "<MASKED:EMAIL>");
        masked = MaskUncPaths(masked);
        masked = MaskIpv4Addresses(masked);
        masked = MaskIpv6Addresses(masked);

        foreach (var pattern in options.AdditionalMaskRegex) {
            if (!string.IsNullOrWhiteSpace(pattern)) {
                masked = Regex.Replace(masked, pattern, "<MASKED:CUSTOM>", RegexOptions.IgnoreCase);
            }
        }

        return masked;
    }

    private static string MaskKeyedValues(string input) {
        var masked = input;
        foreach (var regex in KeyValueRegexes) {
            masked = regex.Replace(masked, match => match.Groups["prefix"].Value + GetMask(match.Groups["key"].Value) + match.Groups["suffix"].Value);
        }
        return masked;
    }

    private static string GetMask(string key) {
        if (PasswordKeyRegex.IsMatch(key.Replace(" ", ""))) return "<MASKED:PASSWORD>";
        if (UserIdKeyRegex.IsMatch(key.Replace(" ", ""))) return "<MASKED:USER_ID>";
        return "<MASKED:" + Regex.Replace(key, "[^A-Za-z0-9]+", "_").Trim('_').ToUpperInvariant() + ">";
    }

    private static string MaskIpv4Addresses(string input) => Ipv4Regex.Replace(input, match => IsVersionContext(input, match.Index) ? match.Value : "<MASKED:IPV4>");

    private static bool IsVersionContext(string input, int matchIndex) {
        var prefixStart = Math.Max(0, matchIndex - 48);
        var prefix = input[prefixStart..matchIndex];
        return Regex.IsMatch(prefix, "(?i)(?:assembly|file|package|product)?version(?:\\s*[:=]|\\s*\\()\\s*[\"']?\\s*$");
    }

    private static string MaskIpv6Addresses(string input) => Ipv6CandidateRegex.Replace(input, match => IPAddress.TryParse(match.Value.Trim('[', ']'), out var address) && address.AddressFamily == AddressFamily.InterNetworkV6 ? "<MASKED:IPV6>" : match.Value);

    private static string MaskUncPaths(string input) => Regex.Replace(input, @"\\\\\\\\[A-Za-z0-9._$ -]+\\\\[A-Za-z0-9._$ \-]+(?:\\\\[A-Za-z0-9._$ \-]+)*", "<MASKED:UNC_PATH>");
}
