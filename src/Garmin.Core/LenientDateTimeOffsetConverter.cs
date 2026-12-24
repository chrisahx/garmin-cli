using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Garmin.Core;

/// <summary>
/// Lenient <see cref="DateTimeOffset"/> binding for Garmin API timestamp fields (issue #3),
/// registered once at the transport's response options so every endpoint's timestamp property
/// shares the same rules:
/// <list type="bullet">
/// <item>ISO-8601 with an explicit offset or <c>Z</c> parses through System.Text.Json's own
/// reader — byte-identical to the strict binding this replaces.</item>
/// <item>ISO-8601 without offset — including space-separated <c>yyyy-MM-dd HH:mm:ss[.f]</c>
/// forms — is interpreted as UTC, deterministically regardless of the machine's time zone
/// (the reader itself would interpret offset-less values as machine-local).</item>
/// <item>JSON numbers are epoch milliseconds when the magnitude is at least 1e11, otherwise
/// epoch seconds.</item>
/// <item>JSON null and empty/whitespace-only strings deserialize to null.</item>
/// <item>Unparseable strings and unexpected JSON kinds (out-of-range numbers, bool, object,
/// array) deserialize to null without throwing, so the rest of the payload still deserializes.
/// Document-level malformed JSON is unaffected and still throws <see cref="JsonException"/>.</item>
/// </list>
/// Writing emits ISO-8601 with offset, and null as JSON null, for correctness if the options are
/// ever reused for serialization; the transport only reads.
/// </summary>
internal sealed class LenientDateTimeOffsetConverter : JsonConverter<DateTimeOffset?>
{
    /// <summary>Magnitude separating epoch milliseconds from epoch seconds (issue #3, D006).</summary>
    private const double EpochMillisecondThreshold = 1e11;

    /// <summary>The epoch range representable as a <see cref="DateTimeOffset"/>, in milliseconds.</summary>
    private static readonly double MinEpochMilliseconds = DateTimeOffset.MinValue.ToUnixTimeMilliseconds();

    private static readonly double MaxEpochMilliseconds = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    /// <summary>
    /// Offset-less wall-clock forms Garmin sends. Each format anchors the whole string, so a
    /// string matching one cannot carry an offset and never reaches the reader's local-offset
    /// interpretation (issue #3, D005).
    /// </summary>
    private static readonly string[] OffsetlessFormats =
    [
        "yyyy'-'MM'-'dd'T'HH':'mm':'ss",
        "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'FFFFFFF",
        "yyyy'-'MM'-'dd HH':'mm':'ss",
        "yyyy'-'MM'-'dd HH':'mm':'ss'.'FFFFFFF",
    ];

    public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Null => null,
            JsonTokenType.String => ReadString(reader),
            JsonTokenType.Number => ReadNumber(reader),
            _ => ReadUnexpectedKind(ref reader),
        };
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
        }
        else
        {
            writer.WriteStringValue(value.Value);
        }
    }

    private static DateTimeOffset? ReadString(Utf8JsonReader reader)
    {
        string text;
        try
        {
            text = reader.GetString() ?? string.Empty;
        }
        catch (InvalidOperationException)
        {
            // Malformed UTF-16 (e.g. an unpaired surrogate escape) parses but cannot be
            // materialized; degrade like any other unusable value (issue #3, D004). The reader
            // stays positioned on the string token, so the rest of the payload still deserializes.
            return null;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (
            DateTime.TryParseExact(
                text,
                OffsetlessFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime wallClock
            )
        )
        {
            // Offset-less wall-clock time: UTC, independent of the machine's time zone (D005).
            return new DateTimeOffset(DateTime.SpecifyKind(wallClock, DateTimeKind.Utc));
        }

        // ISO-8601 with an explicit offset: the reader's own parse, identical to the pre-lenient
        // binding (issue #3 regression guard).
        if (reader.TryGetDateTimeOffset(out DateTimeOffset stamped))
        {
            return stamped;
        }

        return null; // Unparseable strings degrade to null (D004).
    }

    private static DateTimeOffset? ReadNumber(Utf8JsonReader reader)
    {
        if (!reader.TryGetDouble(out double epoch))
        {
            return null;
        }

        double milliseconds = Math.Abs(epoch) >= EpochMillisecondThreshold ? epoch : epoch * 1000.0;
        if (milliseconds < MinEpochMilliseconds || milliseconds > MaxEpochMilliseconds)
        {
            return null; // Out-of-range magnitudes degrade to null (D004/D006).
        }

        return DateTimeOffset.FromUnixTimeMilliseconds((long)milliseconds);
    }

    private static DateTimeOffset? ReadUnexpectedKind(ref Utf8JsonReader reader)
    {
        reader.Skip(); // bool/object/array: skip the value and degrade to null (D004).
        return null;
    }
}
