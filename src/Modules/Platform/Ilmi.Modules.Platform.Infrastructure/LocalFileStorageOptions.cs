namespace Ilmi.Modules.Platform.Infrastructure;

/// <summary>
/// Settings of <c>LocalFolderFileStorage</c> (Development only). The host passes the web root and the content root so the storage folder
/// can be refused when it is inside either (files must never be served as static content).
/// </summary>
public sealed record LocalFileStorageOptions(string? RootPath, string? WebRootPath, string? ContentRootPath)
{
    /// <summary>The checked, absolute root. Throws <see cref="InvalidOperationException"/> for a bad setting, so the host stops at start-up.</summary>
    public string ResolveRoot()
    {
        if (string.IsNullOrWhiteSpace(RootPath))
            throw new InvalidOperationException("Attachments:LocalStorage:RootPath is not configured.");
        if (!Path.IsPathFullyQualified(RootPath))
            throw new InvalidOperationException("Attachments:LocalStorage:RootPath must be an absolute path.");

        var root = Path.GetFullPath(RootPath);
        foreach (var (name, forbidden) in new[] { ("web root", WebRootPath), ("content root", ContentRootPath) })
            if (!string.IsNullOrWhiteSpace(forbidden) && IsSameOrInside(root, Path.GetFullPath(forbidden)))
                throw new InvalidOperationException($"Attachments:LocalStorage:RootPath must not be inside the {name}.");
        return root;
    }

    /// <summary>True when <paramref name="path"/> is <paramref name="folder"/> itself or anything below it.</summary>
    internal static bool IsSameOrInside(string path, string folder)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var p = Path.TrimEndingDirectorySeparator(path);
        var f = Path.TrimEndingDirectorySeparator(folder);
        return string.Equals(p, f, comparison) || p.StartsWith(f + Path.DirectorySeparatorChar, comparison);
    }
}
