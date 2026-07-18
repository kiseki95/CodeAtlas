namespace CodeAtlas.Web.Models;

public sealed record LocalPathEntry(
    string Name,
    string FullPath,
    bool IsDirectory,
    bool IsSolution);

public sealed record LocalPathListing(
    string CurrentPath,
    string? ParentPath,
    IReadOnlyList<LocalPathEntry> Entries);
