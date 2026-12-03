using System.Security.Cryptography;
using Ilmi.Modules.Platform.Application.Commands.Attachments;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.Modules.Platform.Application.Queries.Attachments;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Platform.Tests;

/// <summary>The use cases against a real database (LocalDB, real migrations), with in-memory storage.</summary>
[Collection("sql")]
public class AttachmentFlowTests(SqlServerFixture db)
{
    private static UploadAttachmentCommand Upload(byte[] bytes, string name = "report.pdf", string clientType = "application/pdf", long? declared = null) =>
        new(new MemoryStream(bytes), name, clientType, declared ?? bytes.Length);

    private static async Task<AttachmentDto> UploadAs(TestApp app, Guid user, byte[] bytes, string name = "report.pdf")
    {
        var result = await app.As(user).Send(Upload(bytes, name));
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value;
    }

    private static async Task<byte[]> ReadAll(Stream stream)
    {
        await using (stream)
        {
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            return copy.ToArray();
        }
    }

    // ------------------------------------------------------------------ upload
    [Fact]
    public async Task Upload_stores_the_file_and_the_row_with_the_server_content_type_and_the_hash()
    {
        await using var app = new TestApp(db);
        var user = Guid.NewGuid();
        var bytes = Bytes.Of(1000);

        var result = await app.As(user).Send(Upload(bytes, @"C:\fakepath\My CV.PDF", clientType: "text/html"));

        Assert.True(result.IsSuccess, result.Error?.Message);
        var dto = result.Value;
        Assert.Equal("My CV.PDF", dto.OriginalFileName);              // the directory part is dropped
        Assert.Equal("pdf", dto.FileExtension);
        Assert.Equal("application/pdf", dto.ContentType);              // the client's "text/html" is ignored
        Assert.Equal(1000, dto.SizeBytes);
        Assert.Equal(user, dto.UploadedByUserId);
        Assert.Equal(app.Clock.Now.UtcDateTime, dto.UploadedAt);

        await using var ctx = db.NewContext();
        var row = await ctx.Attachments.AsNoTracking().SingleAsync(a => a.Id == dto.Id);
        Assert.Equal(SHA256.HashData(bytes), row.Sha256);
        Assert.Equal($"attachments/2026/12/{dto.Id:N}.pdf", row.StoragePath);
        Assert.Equal(bytes, app.Storage.Files[row.StoragePath]);
    }

    [Fact]
    public async Task Upload_refuses_empty_too_large_and_disallowed_files_and_stores_nothing()
    {
        await using var app = new TestApp(db);
        app.As(Guid.NewGuid());

        Assert.Equal("attachment.empty", (await app.Send(Upload([]))).Error!.Code);
        Assert.Equal("attachment.too_large", (await app.Send(Upload(Bytes.Of(3_145_729)))).Error!.Code);
        // a small declared size does not help: the real bytes are counted
        Assert.Equal("attachment.too_large", (await app.Send(Upload(Bytes.Of(3_145_729), declared: 10))).Error!.Code);
        Assert.Equal("attachment.type_not_allowed", (await app.Send(Upload(Bytes.Of(10), "tool.exe"))).Error!.Code);
        Assert.Equal("attachment.type_not_allowed", (await app.Send(Upload(Bytes.Of(10), "page.html"))).Error!.Code);
        Assert.Equal("validation.failed", (await app.Send(Upload(Bytes.Of(10), "no-extension"))).Error!.Code);
        Assert.Empty(app.Storage.Files);
    }

    [Fact]
    public async Task Exactly_the_size_limit_is_accepted()
    {
        await using var app = new TestApp(db);
        Assert.True((await app.As(Guid.NewGuid()).Send(Upload(Bytes.Of(3_145_728), "big.png"))).IsSuccess);
    }

    [Fact]
    public async Task Upload_needs_a_signed_in_user()
    {
        await using var app = new TestApp(db);
        Assert.Equal("auth.unauthenticated", (await app.As(null).Send(Upload(Bytes.Of(10)))).Error!.Code);
        Assert.Empty(app.Storage.Files);
    }

    // ------------------------------------------------------------------ access rule
    [Fact]
    public async Task Another_signed_in_user_can_read_the_details_and_the_content()
    {
        await using var app = new TestApp(db);
        var bytes = Bytes.Of(500);
        var dto = await UploadAs(app, Guid.NewGuid(), bytes);

        app.As(Guid.NewGuid());
        var details = await app.Ask(new GetAttachmentQuery(dto.Id));
        Assert.True(details.IsSuccess);
        Assert.Equal(dto, details.Value);

        var content = await app.Ask(new GetAttachmentContentQuery(dto.Id));
        Assert.True(content.IsSuccess);
        Assert.Equal(bytes, await ReadAll(content.Value.Content));
    }

    [Fact]
    public async Task Another_signed_in_user_cannot_delete_and_the_row_is_unchanged()
    {
        await using var app = new TestApp(db);
        var dto = await UploadAs(app, Guid.NewGuid(), Bytes.Of(10));

        var result = await app.As(Guid.NewGuid()).Send(new DeleteAttachmentCommand(dto.Id));

        Assert.Equal("attachment.not_found", result.Error!.Code);
        await using var ctx = db.NewContext();
        var row = await ctx.Attachments.AsNoTracking().SingleAsync(a => a.Id == dto.Id);
        Assert.False(row.IsDeleted);
        Assert.Null(row.DeletedAt);
        Assert.Null(row.DeletedBy);
    }

    [Fact]
    public async Task The_uploader_deletes_and_then_the_attachment_is_not_found_for_everyone()
    {
        await using var app = new TestApp(db);
        var owner = Guid.NewGuid();
        var dto = await UploadAs(app, owner, Bytes.Of(10));
        app.Clock.Now = app.Clock.Now.AddMinutes(5);

        Assert.True((await app.As(owner).Send(new DeleteAttachmentCommand(dto.Id))).IsSuccess);

        await using (var ctx = db.NewContext())
        {
            var row = await ctx.Attachments.AsNoTracking().SingleAsync(a => a.Id == dto.Id);
            Assert.True(row.IsDeleted);
            Assert.Equal(app.Clock.Now.UtcDateTime, row.DeletedAt);
            Assert.Equal(owner, row.DeletedBy);
        }
        foreach (var user in new[] { owner, Guid.NewGuid() })
        {
            app.As(user);
            Assert.Equal("attachment.not_found", (await app.Ask(new GetAttachmentQuery(dto.Id))).Error!.Code);
            Assert.Equal("attachment.not_found", (await app.Ask(new GetAttachmentContentQuery(dto.Id))).Error!.Code);
            Assert.Equal("attachment.not_found", (await app.Send(new DeleteAttachmentCommand(dto.Id))).Error!.Code);
        }
    }

    [Fact]
    public async Task A_missing_id_is_not_found_and_reads_need_a_signed_in_user()
    {
        await using var app = new TestApp(db);
        var id = Guid.NewGuid();
        app.As(Guid.NewGuid());
        Assert.Equal("attachment.not_found", (await app.Ask(new GetAttachmentQuery(id))).Error!.Code);
        Assert.Equal("attachment.not_found", (await app.Ask(new GetAttachmentContentQuery(id))).Error!.Code);
        Assert.Equal("attachment.not_found", (await app.Send(new DeleteAttachmentCommand(id))).Error!.Code);

        app.As(null);
        Assert.Equal("auth.unauthenticated", (await app.Ask(new GetAttachmentQuery(id))).Error!.Code);
        Assert.Equal("auth.unauthenticated", (await app.Ask(new GetAttachmentContentQuery(id))).Error!.Code);
        Assert.Equal("auth.unauthenticated", (await app.Send(new DeleteAttachmentCommand(id))).Error!.Code);
    }

    [Fact]
    public async Task A_row_whose_file_is_missing_in_storage_answers_content_missing()
    {
        await using var app = new TestApp(db);
        var dto = await UploadAs(app, Guid.NewGuid(), Bytes.Of(10));
        app.Storage.Files.Clear();

        Assert.Equal("attachment.content_missing", (await app.Ask(new GetAttachmentContentQuery(dto.Id))).Error!.Code);
        Assert.True((await app.Ask(new GetAttachmentQuery(dto.Id))).IsSuccess);      // the metadata is still there
    }
}

/// <summary>The public contract for other modules.</summary>
[Collection("sql")]
public class AttachmentDirectoryTests(SqlServerFixture db)
{
    private static async Task<Guid> NewAttachment(TestApp app, Guid owner)
    {
        var result = await app.As(owner).Send(new UploadAttachmentCommand(new MemoryStream(Bytes.Of(20)), "a.docx", "x", 20));
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value.Id;
    }

    [Fact]
    public async Task Get_and_get_many_return_active_attachments_only()
    {
        await using var app = new TestApp(db);
        var owner = Guid.NewGuid();
        var kept = await NewAttachment(app, owner);
        var deleted = await NewAttachment(app, owner);
        Assert.True((await app.As(owner).Send(new DeleteAttachmentCommand(deleted))).IsSuccess);

        var (one, gone, many) = await app.WithScope(async sp =>
        {
            var directory = sp.GetRequiredService<IAttachmentDirectory>();
            return (await directory.GetAsync(kept), await directory.GetAsync(deleted),
                await directory.GetManyAsync([kept, deleted, Guid.NewGuid(), kept]));
        });

        Assert.NotNull(one);
        Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", one.ContentType);
        Assert.Equal(32, one.Sha256!.Length);
        Assert.Equal(owner, one.UploadedByUserId);
        Assert.Null(gone);
        Assert.Equal([kept], many.Select(a => a.Id).ToArray());
        Assert.Empty(await app.WithScope(sp => sp.GetRequiredService<IAttachmentDirectory>().GetManyAsync([])));
    }

    [Fact]
    public async Task MarkDeleted_records_the_actor_and_is_idempotent()
    {
        await using var app = new TestApp(db);
        var id = await NewAttachment(app, Guid.NewGuid());
        var actor = Guid.NewGuid();

        await app.WithScope(async sp => { await sp.GetRequiredService<IAttachmentDirectory>().MarkDeletedAsync(id, actor); return 0; });
        app.Clock.Now = app.Clock.Now.AddHours(1);
        await app.WithScope(async sp => { await sp.GetRequiredService<IAttachmentDirectory>().MarkDeletedAsync(id, null); return 0; });
        await app.WithScope(async sp => { await sp.GetRequiredService<IAttachmentDirectory>().MarkDeletedAsync(Guid.NewGuid(), null); return 0; });

        await using var ctx = db.NewContext();
        var row = await ctx.Attachments.AsNoTracking().SingleAsync(a => a.Id == id);
        Assert.True(row.IsDeleted);
        Assert.Equal(actor, row.DeletedBy);
        Assert.Equal(app.Clock.Now.UtcDateTime.AddHours(-1), row.DeletedAt);
    }
}
