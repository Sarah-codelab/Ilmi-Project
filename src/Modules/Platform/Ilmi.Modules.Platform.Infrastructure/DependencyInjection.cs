using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Infrastructure.ExternalServices;
using Ilmi.Modules.Platform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Ilmi.Modules.Platform.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers PlatformDbContext on the <c>platform</c> schema, the repositories and the file storage.
    /// The connection string comes from the host; migrations are never applied automatically.
    /// <paramref name="localStorage"/> enables <see cref="LocalFolderFileStorage"/>; the host passes it in Development only.
    /// Without it, storage stays <see cref="UnconfiguredFileStorage"/> (503) until a production adapter exists (F001).
    /// </summary>
    public static IServiceCollection AddPlatformInfrastructure(this IServiceCollection services, string connectionString,
        LocalFileStorageOptions? localStorage = null)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditSaveChangesInterceptor>();
        services.AddDbContext<PlatformDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", PlatformDbContext.Schema))
            .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));
        services.AddScoped<Ilmi.Modules.Platform.Contracts.Services.ICountryDirectory, CountryDirectory>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAttachmentRepository, AttachmentRepository>();

        if (localStorage is not null)
        {
            localStorage.ResolveRoot();      // a bad setting stops the host now, not on the first upload
            services.AddSingleton<IFileStorage>(sp =>
                new LocalFolderFileStorage(localStorage, sp.GetRequiredService<ILogger<LocalFolderFileStorage>>()));
        }
        services.TryAddSingleton<IFileStorage, UnconfiguredFileStorage>();
        return services;
    }
}
