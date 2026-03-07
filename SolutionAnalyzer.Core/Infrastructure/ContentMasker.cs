using SolutionAnalyzer.Core;
using System.Text.RegularExpressions;

namespace SolutionAnalyzer.Infrastructure;

internal static class ContentMasker {
    private static readonly Regex[] DefaultRegexes =
    {
        new(@"(?im)(?<prefix>""(?:ConnectionString|ConnectionStrings|DefaultConnection|SqlConnectionString|DbConnectionString|ApiKey|ApiSecret|ClientSecret|AccessToken|RefreshToken|BearerToken|Password|Pwd|Secret|Token|LicenseKey|SasToken|PrivateKey|TenantId|ClientId)""\s*:\s*"")(?<value>[^""]*)(?<suffix>"")", RegexOptions.Compiled),
        new(@"(?im)(?<prefix>'(?:ConnectionString|ConnectionStrings|DefaultConnection|SqlConnectionString|DbConnectionString|ApiKey|ApiSecret|ClientSecret|AccessToken|RefreshToken|BearerToken|Password|Pwd|Secret|Token|LicenseKey|SasToken|PrivateKey|TenantId|ClientId)'\s*:\s*')(?<value>[^']*)(?<suffix>')", RegexOptions.Compiled),
        new(@"(?im)(?<prefix><add\s+name=""(?:ConnectionString|DefaultConnection|SqlConnectionString|DbConnectionString)""\s+connectionString="")(?<value>[^""]*)(?<suffix>""[^>]*?/?>)", RegexOptions.Compiled),
        new(@"(?im)(?<prefix><add\s+key=""(?:ConnectionString|DefaultConnection|ApiKey|ApiSecret|ClientSecret|Password|Pwd|Secret|Token|TenantId|ClientId)""\s+value="")(?<value>[^""]*)(?<suffix>""\s*/?>)", RegexOptions.Compiled),
        new(@"(?im)(?<prefix>\b(?:connectionString|connStr|apiKey|apiSecret|clientSecret|accessToken|refreshToken|password|pwd|secret|token|licenseKey|sasToken|privateKey|tenantId|clientId)\b\s*=\s*"")(?<value>[^""]*)(?<suffix>"")", RegexOptions.Compiled),
        new(@"(?im)(?<prefix>\b(?:connectionString|connStr|apiKey|apiSecret|clientSecret|accessToken|refreshToken|password|pwd|secret|token|licenseKey|sasToken|privateKey|tenantId|clientId)\b\s*=\s*')(?<value>[^']*)(?<suffix>')", RegexOptions.Compiled),
    };

    public static string Mask(string content, AnalyzerOptionsEx options) {
        if (!options.MaskSecrets) {
            return content;
        }

        var masked = content;

        foreach (var regex in DefaultRegexes) {
            masked = regex.Replace(masked, m => {
                var text = m.Value;
                var keyMatch = Regex.Match(
                    text,
                    "(ConnectionString|ConnectionStrings|DefaultConnection|SqlConnectionString|DbConnectionString|ApiKey|ApiSecret|ClientSecret|AccessToken|RefreshToken|BearerToken|Password|Pwd|Secret|Token|LicenseKey|SasToken|PrivateKey|TenantId|ClientId)",
                    RegexOptions.IgnoreCase);

                var tag = keyMatch.Success ? keyMatch.Value.ToUpperInvariant() : "SECRET";
                return m.Groups["prefix"].Value + $"<MASKED:{tag}>" + m.Groups["suffix"].Value;
            });
        }

        masked = Regex.Replace(masked,
            @"(?im)(?<prefix>[?&](?:token|access_token|refresh_token|sig)=)(?<value>[^&\s""]+)",
            "${prefix}<MASKED:TOKEN>");

        masked = Regex.Replace(masked,
            @"(?im)(?<![A-Za-z0-9._%+-])([A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,})(?![A-Za-z0-9._%+-])",
            "<MASKED:EMAIL>");

        masked = MaskUncPaths(masked);

        masked = Regex.Replace(masked,
            @"(?im)\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b",
            "<MASKED:IPV4>");

        foreach (var pattern in options.AdditionalMaskRegex) {
            if (string.IsNullOrWhiteSpace(pattern)) {
                continue;
            }

            masked = Regex.Replace(masked, pattern, "<MASKED:CUSTOM>", RegexOptions.IgnoreCase);
        }

        return masked;
    }
    private static string MaskUncPaths(string input) {
        // JSONやC#文字列中で表現された UNC パスのみを対象にする
        // 例:
        // "\\\\server\\share\\path"
        // @"\\server\share\path"
        // 通常の C:\path は対象外
        return Regex.Replace(
            input,
            @"\\\\\\\\[A-Za-z0-9._$ -]+\\\\[A-Za-z0-9._$ \-]+(?:\\\\[A-Za-z0-9._$ \-]+)*",
            "<MASKED:UNC_PATH>");
    }
}