using Ilmi.Modules.Platform.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Ilmi.Modules.Platform.Infrastructure.ExternalServices;

/// <summary>
/// The default outside Development: no storage is configured yet (future task F001), so every call is refused
/// and answered 503 integration.not_configured. Never a silent success.
/// </summary>
public sealed class UnconfiguredFileStorage : IFileStorage
{
    private static ExternalIntegrationException NotConfigured() =>
        new("file-storage", "File storage is not configured in this environment.");

    public Task SaveAsync(string storagePath, Stream content, CancellationToken ct) => throw NotConfigured();
    public Task<Stream?> OpenReadAsync(string storagePath, CancellationToken ct) => throw NotConfigured();
}

/// <summary>
/// Development only. Stores files under a local root folder that is outside the web and content roots (checked at start-up).
/// The relative storage key is resolved against the root, and any key that would land outside the root is refused.
/// File content is never logged.
/// </summary>
public sealed class LocalFolderFileStorage : IFileStorage
{
    private readonly string _root;
    private readonly ILogger<LocalFolderFileStorage> _logger;

    public LocalFolderFileStorage(LocalFileStorageOptions options, ILogger<LocalFolderFileStorage> logger)
    {
        _root = options.ResolveRoot();
        _logger = logger;
        Directory.CreateDirectory(_root);
    }

    public string Root => _root;

    public async Task SaveAsync(string storagePath, Stream content, CancellationToken ct)
    {
        var path = Resolve(storagePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // CreateNew: never overwrite an existing file.
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(file, ct);
    }

    public Task<Stream?> OpenReadAsync(string storagePath, CancellationToken ct)
    {
        var path = Resolve(storagePath);
        if (!File.Exists(path))
        {
            _logger.LogWarning("Attachment content is missing in local storage: {StoragePath}", storagePath);
            return Task.FromResult<Stream?>(null);
        }
        return Task.FromResult<Stream?>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true));
    }

    /// <summary>Relative key -> absolute path under the root. Refuses absolute keys and keys that escape the root ("..").</summary>
    internal string Resolve(string storagePath)
    {
        if (string.IsNullOrWhiteSpace(storagePath) || Path.IsPathRooted(storagePath))
            throw new ArgumentException("The storage path must be a relative key.", nameof(storagePath));
        var full = Path.GetFullPath(Path.Combine(_root, storagePath));
        if (!LocalFileStorageOptions.IsSameOrInside(full, _root) || string.Equals(Path.TrimEndingDirectorySeparator(full), Path.TrimEndingDirectorySeparator(_root), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The storage path points outside the storage root.", nameof(storagePath));
        return full;
    }
}
