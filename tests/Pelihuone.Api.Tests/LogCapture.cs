using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Kaappaa kaikki lokirivit tasolta Debug alkaen, jotta tietosuojatesti voi todistaa, ettei lokissa ole sähköpostia eikä koodia
/// (spec 005 kriteeri 39, kielto 8).
/// </summary>
public sealed class LogCapture : ILoggerProvider
{
    /// <summary>Lokirivit poikkeuksineen.</summary>
    public ConcurrentQueue<string> Lines { get; } = new();

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, Lines);

    /// <inheritdoc />
    public void Dispose()
    {
    }

    private sealed class CapturingLogger(string category, ConcurrentQueue<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue($"{logLevel} {category}: {formatter(state, exception)} {exception}");
    }
}
