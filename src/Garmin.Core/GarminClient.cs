namespace Garmin.Core;

/// <summary>
/// Typed client for the Garmin Connect Personal API. Domain operations live in
/// per-domain partial files (decision D007); this file owns the constructor and
/// shared plumbing only.
/// </summary>
public partial class GarminClient
{
    private readonly GarminTransport _transport;

    /// <summary>Creates a new instance.</summary>
    /// <param name="httpClient">Host-supplied HTTP client; its <see cref="HttpClient.BaseAddress"/> must target the Garmin API.</param>
    /// <param name="tokenProvider">Supplies the bearer token for each request.</param>
    public GarminClient(HttpClient httpClient, IGarminTokenProvider tokenProvider)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(tokenProvider);
        _transport = new GarminTransport(httpClient, tokenProvider);
    }

    internal GarminTransport Transport => _transport;
}
