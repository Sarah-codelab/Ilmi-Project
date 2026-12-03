using System.Collections.Concurrent;
using Ilmi.Modules.Platform.Application;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Infrastructure;
using Ilmi.Modules.Platform.Infrastructure.Persistence;
using Ilmi.Modules.UsersIdentity.Infrastructure.Persistence;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Platform.Tests;

public sealed class FakeClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

public sealed class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
}

/// <summary>Keeps stored files in memory. Same contract as the real adapters: never overwrites, null when missing.</summary>
public sealed class InMemoryFileStorage : IFileStorage
{
    public ConcurrentDictionary<string, byte[]> Files { get; } = new();

    public async Task SaveAsync(string storagePath, Stream content, CancellationToken ct)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, ct);
        if (!Files.TryAdd(storagePath, copy.ToArray())) throw new IOException($"A file already exists at {storagePath}.");
    }

    public Task<Stream?> OpenReadAsync(string storagePath, CancellationToken ct) =>
        Task.FromResult<Stream?>(Files.TryGetValue(storagePath, out var bytes) ? new MemoryStream(bytes, writable: false) : null);
}

/// <summary>
/// One real SQL Server (LocalDB) database for all integration tests, with the REAL migrations of Users &amp; Identity
/// (for signing in over HTTP) and Platform. Set ILMI_TEST_SQLSERVER to use another server.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public string ConnectionString { get; } =
        (Environment.GetEnvironmentVariable("ILMI_TEST_SQLSERVER") ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
        + $";Database=IlmiPlatformTest_{Guid.NewGuid():N}";

    public async Task InitializeAsync()
    {
        await using (var users = NewUsersContext()) await users.Database.MigrateAsync();
        await using var platform = NewContext();
        await platform.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
    }

    public PlatformDbContext NewContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", PlatformDbContext.Schema)).Options);

    private UsersIdentityDbContext NewUsersContext() =>
        new(new DbContextOptionsBuilder<UsersIdentityDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", UsersIdentityDbContext.Schema)).Options);
}

[CollectionDefinition("sql")]
public sealed class SqlCollection : ICollectionFixture<SqlServerFixture>;

/// <summary>The Platform module wired like the host (Application + Infrastructure), with fakes only for the clock, the caller and storage.</summary>
public sealed class TestApp : IAsyncDisposable
{
    public FakeClock Clock { get; } = new();
    public TestCurrentUser Current { get; } = new();
    public InMemoryFileStorage Storage { get; } = new();
    public AttachmentOptions Options { get; } = new();
    public ServiceProvider Root { get; }

    public TestApp(SqlServerFixture db)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<ICurrentUser>(Current);
        services.AddSingleton(Options);
        services.AddPlatformApplication();
        services.AddPlatformInfrastructure(db.ConnectionString);
        services.AddSingleton<IFileStorage>(Storage);      // replaces the "unconfigured" default
        Root = services.BuildServiceProvider();
    }

    public TestApp As(Guid? userId) { Current.UserId = userId; return this; }

    public async Task<Result<TResponse>> Send<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = Root.CreateAsyncScope();
        dynamic handler = scope.ServiceProvider.GetRequiredService(typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResponse)));
        return await handler.HandleAsync((dynamic)command, CancellationToken.None);
    }

    public async Task<Result<TResponse>> Ask<TResponse>(IQuery<TResponse> query)
    {
        await using var scope = Root.CreateAsyncScope();
        dynamic handler = scope.ServiceProvider.GetRequiredService(typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResponse)));
        return await handler.HandleAsync((dynamic)query, CancellationToken.None);
    }

    public async Task<T> WithScope<T>(Func<IServiceProvider, Task<T>> work)
    {
        await using var scope = Root.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    public async ValueTask DisposeAsync() => await Root.DisposeAsync();
}

public static class Bytes
{
    public static byte[] Of(int length, byte seed = 7)
    {
        var bytes = new byte[length];
        for (var i = 0; i < length; i++) bytes[i] = (byte)(seed + i);
        return bytes;
    }
}
