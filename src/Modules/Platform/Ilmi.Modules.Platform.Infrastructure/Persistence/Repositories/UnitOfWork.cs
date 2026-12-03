using System.Text.RegularExpressions;
using Ilmi.Modules.Platform.Application.Abstractions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence;

/// <summary>Commits the Platform DbContext. Same behaviour as the Users &amp; Identity unit of work (unique-index errors become an exception).</summary>
public sealed partial class UnitOfWork(PlatformDbContext db) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 } sql)
        {
            var match = ConstraintName().Match(sql.Message);
            throw new UniqueConstraintViolationException(match.Success ? match.Groups[1].Value : sql.Message);
        }
    }

    [GeneratedRegex(@"(?:unique index|constraint) '([^']+)'")]
    private static partial Regex ConstraintName();
}
