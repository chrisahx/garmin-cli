using System.Text.Json.Serialization;

namespace Garmin.Core.Models;

// Schemas shared across domain tasks (decision D007). Property names and JSON
// names are taken verbatim from the Garmin Personal API OpenAPI 3.0.1 spec;
// every property carries an explicit [JsonPropertyName] (decision D006).

/// <summary>A Connect-style date: a UTC date-time and the user-local calendar date.</summary>
public sealed class ConnectDate
{
    /// <summary>UTC date-time representation.</summary>
    [JsonPropertyName("date")]
    public DateTimeOffset? Date { get; init; }

    /// <summary>User-local calendar date.</summary>
    [JsonPropertyName("localDate")]
    public DateOnly? LocalDate { get; init; }
}

/// <summary>A Connect-style timestamp: a UTC timestamp and the corresponding user-local calendar date.</summary>
public sealed class ConnectTimestamp
{
    /// <summary>UTC timestamp.</summary>
    [JsonPropertyName("date")]
    public DateTimeOffset? Date { get; init; }

    /// <summary>User-local calendar date corresponding to the timestamp.</summary>
    [JsonPropertyName("localDate")]
    public DateOnly? LocalDate { get; init; }
}

/// <summary>A Body Battery activity event.</summary>
public sealed class BodyBatteryActivityEventDTO
{
    /// <summary>The type of Body Battery event — 'ACTIVITY', 'SLEEP', 'STRESS', 'RECOVERY', or 'NAP'.</summary>
    [JsonPropertyName("eventType")]
    public string? EventType { get; init; }

    /// <summary>Start time of the event, in UTC.</summary>
    [JsonPropertyName("eventStartTimeGmt")]
    public DateTimeOffset? EventStartTimeGmt { get; init; }

    /// <summary>Timezone offset from UTC, in ms.</summary>
    [JsonPropertyName("timezoneOffset")]
    public int? TimezoneOffset { get; init; }

    /// <summary>Event duration, in ms.</summary>
    [JsonPropertyName("durationInMilliseconds")]
    public long? DurationInMilliseconds { get; init; }

    /// <summary>Body Battery impact of the event.</summary>
    [JsonPropertyName("bodyBatteryImpact")]
    public int? BodyBatteryImpact { get; init; }

    /// <summary>Type of feedback/insight associated with this event.</summary>
    [JsonPropertyName("feedbackType")]
    public string? FeedbackType { get; init; }

    /// <summary>Short feedback text.</summary>
    [JsonPropertyName("shortFeedback")]
    public string? ShortFeedback { get; init; }
}

/// <summary>A Body Battery dynamic feedback event.</summary>
public sealed class BodyBatteryDynamicFeedbackEventDTO
{
    /// <summary>Event timestamp, in UTC.</summary>
    [JsonPropertyName("eventTimestampGmt")]
    public DateTimeOffset? EventTimestampGmt { get; init; }

    /// <summary>Body Battery level (0-100).</summary>
    [JsonPropertyName("bodyBatteryLevel")]
    public string? BodyBatteryLevel { get; init; }

    /// <summary>Short feedback type.</summary>
    [JsonPropertyName("feedbackShortType")]
    public string? FeedbackShortType { get; init; }

    /// <summary>Long feedback type.</summary>
    [JsonPropertyName("feedbackLongType")]
    public string? FeedbackLongType { get; init; }
}
