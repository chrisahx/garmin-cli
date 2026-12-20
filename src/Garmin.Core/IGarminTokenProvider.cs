namespace Garmin.Core;

/// <summary>
/// Supplies the bearer token used for Garmin API requests. Core never caches,
/// stores or refreshes tokens; the host owns those concerns (decision D002/D003).
/// </summary>
public interface IGarminTokenProvider
{
    /// <summary>Returns a current bearer access token.</summary>
    /// <param name="cancellationToken">Propagates notification that operations should be canceled.</param>
    /// <returns>A task whose result is the bearer access token.</returns>
    ValueTask<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}
