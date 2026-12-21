using System.Text;

namespace Garmin.Tests.Cli;

/// <summary>
/// Builds unsigned JWTs with a chosen <c>exp</c> claim for the fake token endpoint; the shape
/// mirrors the fixtures in <see cref="Core.GarminAuthClientTests"/> (header/payload/signature,
/// base64url payload).
/// </summary>
internal static class TestJwt
{
    internal static string Create(DateTimeOffset expiresAt)
    {
        string payload = $$"""{"sub":"user-1","exp":{{expiresAt.ToUnixTimeSeconds()}}}""";
        string encoded = Convert
            .ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        return $"header.{encoded}.signature";
    }
}
