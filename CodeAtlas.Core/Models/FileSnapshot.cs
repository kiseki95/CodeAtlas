namespace CodeAtlas.Core.Models;

public sealed class FileSnapshot {
    public string RelativePath { get; set; } = "";
    public string FullPath { get; set; } = "";
    public string ProjectName { get; set; } = "";

    public string HashAlgorithm { get; set; } = "SHA256";
    public string ContentHash { get; set; } = "";

    public long Length { get; set; }
    public DateTimeOffset LastWriteTimeUtc { get; set; }

    public bool IsCodeFile { get; set; }
}
