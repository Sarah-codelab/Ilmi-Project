using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence;

/// <summary>platform.attachments. Soft-deleted rows are never returned.</summary>
public sealed class AttachmentRepository(PlatformDbContext db) : IAttachmentRepository
{
    public void Add(Attachment attachment) => db.Attachments.Add(attachment);

    public Task<Attachment?> FindActiveAsync(Guid id, CancellationToken ct) =>
        db.Attachments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, ct);

    public async Task<IReadOnlyList<Attachment>> FindActiveManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var distinct = ids.Distinct().ToList();
        return await db.Attachments.AsNoTracking().Where(a => distinct.Contains(a.Id) && !a.IsDeleted).ToListAsync(ct);
    }

    public Task<Attachment?> GetActiveForUpdateAsync(Guid id, CancellationToken ct) =>
        db.Attachments.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, ct);
}
