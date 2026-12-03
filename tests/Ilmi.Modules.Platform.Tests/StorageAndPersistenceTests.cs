using Ilmi.Modules.Platform.Domain.Entities;
using Ilmi.Modules.Platform.Infrastructure;
using Ilmi.Modules.Platform.Infrastructure.ExternalServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ilmi.Modules.Platform.Tests;

public sealed class LocalFolderFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ilmi-storage-tests", Guid.NewGuid().ToString("N"));
    private readonly string _content = Path.Combine(Path.GetTempPath(), "ilmi-content-root", Guid.NewGuid().ToString("N"));

    private LocalFolderFileStorage Storage(string? root = null, string? webRoot = null, string? contentRoot = null) =>
        new(new LocalFileStorageOptions(root ?? _root, webRoot, contentRoot ?? _content), NullLogger<LocalFolderFileStorage>.Instance);

    [Fact]
    public async Task Save_then_read_returns_the_same_bytes_under_the_root()
    {
        var storage = Storage();
        var bytes = Bytes.Of(300);
        await storage.SaveAsync("attachments/2026/12/a.pdf", new MemoryStream(bytes), default);

        Assert.True(File.Exists(Path.Combine(_root, "attachments", "2026", "12", "a.pdf")));
        await using var read = await storage.OpenReadAsync("attachments/2026/12/a.pdf", default);
        using var copy = new MemoryStream();
        await read!.CopyToAsync(copy);
        Assert.Equal(bytes, copy.ToArray());
    }

    [Fact]
    public async Task A_missing_file_reads_as_null_and_an_existing_file_is_never_overwritten()
    {
        var storage = Storage();
        Assert.Null(await storage.OpenReadAsync("attachments/none.pdf", default));
        await storage.SaveAsync("attachments/x.pdf", new MemoryStream([1]), default);
        await Assert.ThrowsAnyAsync<IOException>(() => storage.SaveAsync("attachments/x.pdf", new MemoryStream([2]), default));
    }

    [Theory]
    [InlineData("../outside.pdf")]
    [InlineData("attachments/../../outside.pdf")]
    [InlineData("")]
    public async Task Keys_that_escape_the_root_are_refused(string key) =>
        await Assert.ThrowsAsync<ArgumentException>(() => Storage().SaveAsync(key, new MemoryStream([1]), default));

    [Fact]
    public async Task Absolute_keys_are_refused() =>
        await Assert.ThrowsAsync<ArgumentException>(() => Storage().OpenReadAsync(Path.Combine(_root, "a.pdf"), default));

    [Fact]
    public void A_missing_or_relative_root_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => Storage(root: " "));
        Assert.Throws<InvalidOperationException>(() => Storage(root: "relative/attachments"));
    }

    [Fact]
    public void A_root_inside_the_web_root_or_the_content_root_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => Storage(root: Path.Combine(_content, "wwwroot", "files"), webRoot: Path.Combine(_content, "wwwroot")));
        Assert.Throws<InvalidOperationException>(() => Storage(root: Path.Combine(_content, "attachments")));
        Assert.Throws<InvalidOperationException>(() => Storage(root: _content));
    }

    [Fact]
    public async Task The_unconfigured_storage_refuses_every_call()
    {
        var storage = new UnconfiguredFileStorage();
        await Assert.ThrowsAsync<Ilmi.Modules.Platform.Application.Abstractions.ExternalIntegrationException>(() => storage.SaveAsync("a", Stream.Null, default));
        await Assert.ThrowsAsync<Ilmi.Modules.Platform.Application.Abstractions.ExternalIntegrationException>(() => storage.OpenReadAsync("a", default));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}

/// <summary>The table as created by the REAL migration: constraints, unique index and nullable uploader.</summary>
[Collection("sql")]
public class AttachmentPersistenceTests(SqlServerFixture db)
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private async Task Insert(long size, bool isDeleted, DateTime? deletedAt, Guid? deletedBy, string? storagePath = null)
    {
        await using var ctx = db.NewContext();
        var id = Guid.NewGuid();
        var path = storagePath ?? $"attachments/test/{id:N}.pdf";
        await ctx.Database.ExecuteSqlAsync($"""
            INSERT INTO platform.attachments (id, original_file_name, stored_file_name, file_extension, content_type, size_bytes, storage_path,
                                              is_deleted, deleted_at, deleted_by_user_id)
            VALUES ({id}, N'a.pdf', N'a.pdf', 'pdf', 'application/pdf', {size}, {path}, {isDeleted}, {deletedAt}, {deletedBy})
            """);
    }

    private static async Task<string> SqlError(Func<Task> action) =>
        (await Assert.ThrowsAnyAsync<Exception>(action)).GetBaseException().Message;

    [Fact]
    public async Task Size_must_be_positive() =>
        Assert.Contains("ck_attachments_size_bytes", await SqlError(() => Insert(0, false, null, null)));

    [Fact]
    public async Task Soft_delete_columns_must_be_consistent()
    {
        Assert.Contains("ck_attachments_soft_delete", await SqlError(() => Insert(1, true, null, Guid.NewGuid())));
        Assert.Contains("ck_attachments_soft_delete", await SqlError(() => Insert(1, false, Now, null)));
        Assert.Contains("ck_attachments_soft_delete", await SqlError(() => Insert(1, false, null, Guid.NewGuid())));
        await Insert(1, true, Now, null);        // deleted by the system: no actor
    }

    [Fact]
    public async Task The_storage_path_is_unique()
    {
        var path = $"attachments/test/{Guid.NewGuid():N}.pdf";
        await Insert(1, false, null, null, path);
        Assert.Contains("ux_attachments_storage_path", await SqlError(() => Insert(1, false, null, null, path)));
    }

    [Fact]
    public async Task An_attachment_without_an_uploader_round_trips()
    {
        var a = Attachment.Create("a.png", "png", "image/png", 5, new byte[32], uploadedBy: null, Now).Value;
        await using (var ctx = db.NewContext())
        {
            ctx.Attachments.Add(a);
            await ctx.SaveChangesAsync();
        }
        await using var read = db.NewContext();
        var row = await read.Attachments.AsNoTracking().SingleAsync(x => x.Id == a.Id);
        Assert.Null(row.UploadedBy);
        Assert.Equal(a.StoragePath, row.StoragePath);
        Assert.Equal(Now, row.UploadedAt);
        Assert.Equal(DateTimeKind.Utc, row.UploadedAt.Kind);
    }
}
