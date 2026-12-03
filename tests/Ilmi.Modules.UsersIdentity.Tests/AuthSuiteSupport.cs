using System.Collections.Concurrent;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>
/// Writes what a test actually saw as an "OBSERVED:" line. The test report reads these lines from the test run, so the
/// "Actual Result" column of the workbook is real output, not a restatement of the expectation.
/// </summary>
public static class Obs
{
    public static void Write(ITestOutputHelper output, string text) => output.WriteLine("OBSERVED: " + text);
}

/// <summary>Collects every log message (any level, any category) with its exception, so a test can prove a secret was never logged.</summary>
public sealed class LogCapture : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _lines = new();
    public IReadOnlyList<string> Lines => _lines.ToArray();
    public ILogger CreateLogger(string categoryName) => new Capture(categoryName, _lines);
    public void Dispose() { }

    private sealed class Capture(string category, ConcurrentQueue<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue($"[{logLevel}] {category}: {formatter(state, exception)} {exception}");
    }
}

/// <summary>The real API host against the test database, with the email sender, country list, clock and log capture replaced.</summary>
public static class ApiHost
{
    public static WebApplicationFactory<Program> Create(SqlServerFixture db, RecordingEmailSender email, FakeClock? clock = null, LogCapture? logs = null, int? otpLength = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:UsersIdentity", db.ConnectionString);
            if (otpLength is not null) b.UseSetting("UsersIdentity:Security:OtpLength", otpLength.Value.ToString());   // a long code cannot appear by chance in a log or a timestamp
            if (logs is not null) b.ConfigureLogging(l => { l.AddProvider(logs); l.AddFilter<LogCapture>(null, LogLevel.Trace); });
            b.ConfigureTestServices(s =>
            {
                s.AddSingleton<Ilmi.Modules.Platform.Contracts.Services.ICountryDirectory>(new FakeCountryDirectory());
                s.AddSingleton<IIdentityEmailSender>(email);
                if (clock is not null) { s.RemoveAll<TimeProvider>(); s.AddSingleton<TimeProvider>(clock); }
            });
        });
}
