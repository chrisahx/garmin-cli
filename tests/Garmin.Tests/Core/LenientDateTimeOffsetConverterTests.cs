using System.Globalization;
using System.Text.Json;
using Garmin.Core;

namespace Garmin.Tests.Core;

/// <summary>
/// Converter-level coverage for the lenient Garmin timestamp binding (issue #3). The transport
/// registration itself is pinned by the client fixture tests in <see cref="WellnessTests"/>
/// (T001-TC10/TC11/TC14/TC15) and the existing ISO-Z assertions (T004-TC03/T004-TC14).
/// </summary>
public class LenientDateTimeOffsetConverterTests
{
    // Mirrors the single registration at GarminTransport.JsonOptions.
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new LenientDateTimeOffsetConverter() },
    };

    private sealed record TimestampProbe
    {
        public DateTimeOffset? Value { get; init; }

        public int? Sibling { get; init; }
    }

    private static TimestampProbe? Read(string json) => JsonSerializer.Deserialize<TimestampProbe>(json, Options);

    // T001-TC01: ISO-8601 with Z parses exactly as the strict binding did (zero offset).
    [Fact]
    public void Read_IsoWithZ_ParsesAsZeroOffset()
    {
        TimestampProbe? probe = Read("""{"value":"2026-01-04T22:00:00Z","sibling":7}""");

        Assert.Equal(new DateTimeOffset(2026, 1, 4, 22, 0, 0, TimeSpan.Zero), probe?.Value);
        Assert.Equal(TimeSpan.Zero, probe?.Value?.Offset);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC02: ISO-8601 with an explicit offset preserves the stated offset and instant.
    [Fact]
    public void Read_IsoWithOffset_PreservesOffsetAndInstant()
    {
        TimestampProbe? probe = Read("""{"value":"2026-01-04T22:00:00+01:00","sibling":7}""");

        Assert.Equal(new DateTimeOffset(2026, 1, 4, 22, 0, 0, TimeSpan.FromHours(1)), probe?.Value);
        Assert.Equal(TimeSpan.FromHours(1), probe?.Value?.Offset);
        Assert.Equal(new DateTime(2026, 1, 4, 21, 0, 0, DateTimeKind.Utc), probe?.Value?.UtcDateTime);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC03: ISO-8601 without offset is interpreted as UTC (D005), not machine-local.
    [Fact]
    public void Read_IsoWithoutOffset_InterpretsAsUtc()
    {
        TimestampProbe? probe = Read("""{"value":"2026-11-18T23:15:00","sibling":7}""");

        Assert.Equal(new DateTimeOffset(2026, 11, 18, 23, 15, 0, TimeSpan.Zero), probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC04: space-separated forms parse as UTC wall-clock time. InvariantCulture parsing
    // plus an explicit UTC kind keeps this machine-timezone independent (D005); the suite is run
    // under multiple TZ values to prove it.
    [Theory]
    [InlineData("2026-11-18 23:15:00.0")]
    [InlineData("2026-11-18 23:15:00")]
    public void Read_SpaceSeparatedWithoutOffset_InterpretsAsUtc(string timestamp)
    {
        TimestampProbe? probe = Read($$"""{"value":"{{timestamp}}","sibling":7}""");

        Assert.Equal(new DateTimeOffset(2026, 11, 18, 23, 15, 0, TimeSpan.Zero), probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC05: JSON number in the epoch-seconds range.
    [Fact]
    public void Read_EpochSeconds_ParsesAsUtcInstant()
    {
        TimestampProbe? probe = Read("""{"value":1797033600,"sibling":7}""");

        Assert.Equal(new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero), probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC06: JSON number at magnitude >= 1e11 is epoch milliseconds (D006).
    [Fact]
    public void Read_EpochMilliseconds_ParsesAsUtcInstant()
    {
        TimestampProbe? probe = Read("""{"value":1797033600000,"sibling":7}""");

        Assert.Equal(new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero), probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC07: JSON null deserializes to null without throwing.
    [Fact]
    public void Read_Null_ReturnsNull()
    {
        TimestampProbe? probe = Read("""{"value":null,"sibling":7}""");

        Assert.Null(probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC08: empty and whitespace-only strings deserialize to null (D004).
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Read_EmptyOrWhitespace_ReturnsNull(string value)
    {
        TimestampProbe? probe = Read($$"""{"value":"{{value}}","sibling":7}""");

        Assert.Null(probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC09: unparseable strings and unexpected kinds degrade to null without throwing;
    // sibling fields still deserialize (D004).
    [Theory]
    [InlineData("""{"value":"not-a-timestamp","sibling":7}""")]
    [InlineData("""{"value":true,"sibling":7}""")]
    [InlineData("""{"value":{"nested":{"deep":[1,2]}},"sibling":7}""")]
    [InlineData("""{"value":[1,2,3],"sibling":7}""")]
    public void Read_UnparseableStringOrUnexpectedKind_ReturnsNullAndKeepsSiblings(string json)
    {
        TimestampProbe? probe = Read(json);

        Assert.Null(probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC16 (added): Write emits ISO-8601 with offset and null as JSON null. The transport
    // only reads; this pins correctness for any future write reuse of the options.
    [Fact]
    public void Write_EmitsIsoWithOffsetAndNull()
    {
        string json = JsonSerializer.Serialize(
            new TimestampProbe { Value = new DateTimeOffset(2026, 1, 4, 22, 0, 0, TimeSpan.FromHours(1)), Sibling = 7 },
            Options
        );

        Assert.Contains("\"value\":\"2026-01-04T22:00:00+01:00\"", json);

        json = JsonSerializer.Serialize(new TimestampProbe { Sibling = 7 }, Options);

        Assert.Contains("\"value\":null", json);
    }

    // T001-TC17 (added): numeric magnitudes outside the DateTimeOffset range degrade to null
    // instead of throwing (D004/D006); the strict binding threw JsonException on every number.
    [Theory]
    [InlineData(1e30)]
    [InlineData(-1e30)]
    public void Read_OutOfRangeNumber_ReturnsNull(double value)
    {
        TimestampProbe? probe = Read(
            $$"""{"value":{{value.ToString("R", CultureInfo.InvariantCulture)}},"sibling":7}"""
        );

        Assert.Null(probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }

    // T001-TC18 (added): a string escape that cannot be materialized (unpaired surrogate)
    // degrades to null without throwing, mirroring the transport's best-effort handling of
    // malformed UTF-16 in error bodies.
    [Fact]
    public void Read_UnpairedSurrogateString_ReturnsNullWithoutThrowing()
    {
        TimestampProbe? probe = Read("""{"value":"\ud800","sibling":7}""");

        Assert.Null(probe?.Value);
        Assert.Equal(7, probe?.Sibling);
    }
}
