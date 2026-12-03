using Ilmi.Modules.Platform.Application;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Presentation.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ilmi.Modules.Platform.Presentation;

public static class DependencyInjection
{
    /// <summary>
    /// Controllers, the current user and error handling of Platform, plus <see cref="AttachmentOptions"/> checked at start-up
    /// (ValidateOnStart): bad limits stop the host instead of failing on the first upload.
    /// The IlmiSession scheme itself is registered by Users &amp; Identity. Add the Application and Infrastructure registrations too.
    /// </summary>
    public static IServiceCollection AddPlatformPresentation(this IServiceCollection services, Action<AttachmentOptions>? configure = null)
    {
        var options = services.AddOptions<AttachmentOptions>();
        if (configure is not null) options.Configure(configure);
        options.ValidateOnStart();
        services.AddSingleton<IValidateOptions<AttachmentOptions>, AttachmentOptionsValidator>();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<AttachmentOptions>>().Value);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddProblemDetails();
        services.AddExceptionHandler<IntegrationExceptionHandler>();
        services.AddControllers().AddApplicationPart(typeof(DependencyInjection).Assembly);
        return services;
    }
}

/// <summary>The start-up check of <see cref="AttachmentOptions"/>, including "file limit below the request limit".</summary>
public sealed class AttachmentOptionsValidator : IValidateOptions<AttachmentOptions>
{
    public ValidateOptionsResult Validate(string? name, AttachmentOptions options)
    {
        var problems = options.GetProblems(AttachmentsController.MaxRequestBytes);
        return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
    }
}
