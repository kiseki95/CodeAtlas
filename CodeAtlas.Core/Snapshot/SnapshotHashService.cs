using System.Security.Cryptography;
using System.Text;

namespace CodeAtlas.Core.Snapshot;

internal static class SnapshotHashService {
    public static string ComputeSha256(string content) {
        var normalized = NormalizeText(content);
        var bytes = Encoding.UTF8.GetBytes(normalized);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    private static string NormalizeText(string content) {
        if (string.IsNullOrEmpty(content)) {
            return "";
        }

        return content
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
    }
}
