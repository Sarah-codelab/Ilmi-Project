using FluentValidation;
using Ilmi.Modules.Platform.Application.Services;
using Ilmi.Modules.Platform.Contracts.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Platform.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the Platform handlers, validators and the public <see cref="IAttachmentDirectory"/> contract.
    /// <see cref="AttachmentOptions"/> is registered (and checked at start-up) by AddPlatformPresentation, because the check
    /// compares it with the HTTP request limit; a host without the Presentation registers an AttachmentOptions instance itself.
    /// </summary>
    public static IServiceCollection AddPlatformApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Scoped, includeInternalTypes: true);

        // command / query handlers
        foreach (var type in typeof(DependencyInjection).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
            foreach (var i in type.GetInterfaces().Where(i => i.IsGenericType &&
                         (i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.ICommandHandler<,>) ||
                          i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.IQueryHandler<,>))))
                services.AddScoped(i, type);

        // public Contracts (for other modules)
        services.AddScoped<IAttachmentDirectory, AttachmentDirectory>();
        return services;
    }
}
