using System.Globalization;
using System.Text.RegularExpressions;
using Ilmi.Modules.Platform.Application;
using Ilmi.Modules.Platform.Domain.Entities;
using Ilmi.Modules.Platform.Presentation;
using Ilmi.Modules.Platform.Presentation.Controllers;
using Ilmi.Modules.UsersIdentity.Presentation;

namespace Ilmi.Modules.Platform.Tests;

public class AttachmentDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
    private static readonly byte[] Hash = new byte[32];

    [Fact]
    public void Create_builds_the_stored_name_and_a_relative_storage_key_from_the_id()
    {
        var a = Attachment.Create(" cv.PDF ", ".PDF", "application/pdf", 10, Hash, Guid.NewGuid(), Now).Value;

        Assert.Equal("cv.PDF", a.OriginalFileName);
        Assert.Equal("pdf", a.FileExtension);
        Assert.Equal($"{a.Id:N}.pdf", a.StoredFileName);
        Assert.Equal($"attachments/2026/12/{a.Id:N}.pdf", a.StoragePath);
        Assert.False(Path.IsPathRooted(a.StoragePath));
        Assert.DoesNotContain("cv", a.StoragePath);
        Assert.False(a.IsDeleted);
    }

    [Fact]
    public void The_storage_key_uses_the_gregorian_year_whatever_the_current_culture()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");      // Hijri calendar by default
            var a = Attachment.Create("x.png", "png", "image/png", 1, null, null, Now).Value;
            Assert.Matches(new Regex("^attachments/2026/12/[0-9a-f]{32}\\.png$"), a.StoragePath);
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Theory]
    [InlineData("", "pdf", "application/pdf", 10, "attachment.file_name_required")]
    [InlineData("a.pdf", "", "application/pdf", 10, "attachment.extension_invalid")]
    [InlineData("a.pdf", "p/f", "application/pdf", 10, "attachment.extension_invalid")]
    [InlineData("a.pdf", "pdf", " ", 10, "attachment.content_type_required")]
    [InlineData("a.pdf", "pdf", "application/pdf", 0, "attachment.size_invalid")]
    public void Create_rejects_invalid_metadata(string name, string extension, string type, long size, string code) =>
        Assert.Equal(code, Attachment.Create(name, extension, type, size, null, null, Now).Error!.Code);

    [Fact]
    public void Create_rejects_a_hash_that_is_not_32_bytes() =>
        Assert.Equal("attachment.hash_invalid", Attachment.Create("a.pdf", "pdf", "application/pdf", 1, new byte[31], null, Now).Error!.Code);

    [Fact]
    public void MarkDeleted_sets_the_fields_once_and_is_idempotent()
    {
        var owner = Guid.NewGuid();
        var a = Attachment.Create("a.pdf", "pdf", "application/pdf", 1, null, owner, Now).Value;
        Assert.True(a.IsUploadedBy(owner));
        Assert.False(a.IsUploadedBy(Guid.NewGuid()));

        a.MarkDeleted(owner, Now);
        a.MarkDeleted(Guid.NewGuid(), Now.AddDays(1));

        Assert.True(a.IsDeleted);
        Assert.Equal(Now, a.DeletedAt);
        Assert.Equal(owner, a.DeletedBy);
    }
}

public class ConstantAndOptionsTests
{
    [Fact]
    public void The_request_limit_is_above_the_file_limit() =>
        Assert.True(AttachmentsController.MaxRequestBytes > AttachmentOptions.DefaultMaxSizeBytes);

    [Fact]
    public void Platform_names_the_same_session_scheme_as_Users_and_Identity() =>
        Assert.Equal(SessionAuthentication.Scheme, PlatformAuth.SessionScheme);

    [Fact]
    public void The_default_options_are_valid_and_map_every_extension_to_a_server_content_type()
    {
        var options = new AttachmentOptions();
        Assert.Empty(options.GetProblems(AttachmentsController.MaxRequestBytes));
        Assert.Equal(3_145_728, options.MaxSizeBytes);
        Assert.Equal(["jpg", "jpeg", "png", "pdf", "pptx", "doc", "docx"], options.AllowedExtensions);
        Assert.True(options.TryGetContentType(".PDF", out var type));
        Assert.Equal("application/pdf", type);
        Assert.False(options.TryGetContentType("exe", out _));
    }

    [Fact]
    public void Bad_options_are_reported()
    {
        Assert.NotEmpty(new AttachmentOptions { MaxSizeBytes = 0 }.GetProblems(AttachmentsController.MaxRequestBytes));
        Assert.NotEmpty(new AttachmentOptions { MaxSizeBytes = AttachmentsController.MaxRequestBytes }.GetProblems(AttachmentsController.MaxRequestBytes));
        Assert.NotEmpty(new AttachmentOptions { AllowedExtensions = [] }.GetProblems(AttachmentsController.MaxRequestBytes));
        Assert.NotEmpty(new AttachmentOptions { AllowedExtensions = ["pdf", "exe"] }.GetProblems(AttachmentsController.MaxRequestBytes));
    }
}
