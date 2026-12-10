using System.Collections.Concurrent;

namespace Pelihuone.Api.Tests;

/// <summary>
/// Tallentaa jokaisen vastauksen rungon, jotta tietosuojatesti voi käydä läpi kaikki specin vastaukset (spec 001 kriteeri 50).
/// </summary>
public sealed class RecordingHandler : DelegatingHandler
{
    private readonly ConcurrentQueue<string> _bodies;

    /// <summary>
    /// Luo käsittelijän.
    /// </summary>
    /// <param name="bodies">Jono, johon rungot tallennetaan.</param>
    public RecordingHandler(ConcurrentQueue<string> bodies)
    {
        _bodies = bodies;
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
        await response.Content.LoadIntoBufferAsync(cancellationToken);

        // Kuvan tavut eivät ole tekstiä; tietosuojatarkistus koskee tekstirunkoja (spec 013).
        if (response.Content.Headers.ContentType?.MediaType?.StartsWith("image/", StringComparison.Ordinal) != true)
        {
            _bodies.Enqueue(await response.Content.ReadAsStringAsync(cancellationToken));
        }
        return response;
    }
}
