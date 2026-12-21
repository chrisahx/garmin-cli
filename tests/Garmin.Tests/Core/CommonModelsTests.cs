using System.Text.Json;
using Garmin.Core.Models;

namespace Garmin.Tests.Core;

public class CommonModelsTests
{
    // T001-TC09: fixture round-trip — every documented property deserializes with its exact value.
    [Fact]
    public async Task CommonSchemas_FixtureRoundTrip_PopulatesAllProperties()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "common-models.json");
        await using Stream stream = File.OpenRead(path);
        CommonModelsFixture? fixture = await JsonSerializer.DeserializeAsync<CommonModelsFixture>(
            stream,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)
        );

        Assert.NotNull(fixture);

        ConnectDate connectDate = fixture.ConnectDate;
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), connectDate.Date);
        Assert.Equal(new DateOnly(2026, 1, 1), connectDate.LocalDate);

        ConnectTimestamp connectTimestamp = fixture.ConnectTimestamp;
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 14, 30, 45, 123, TimeSpan.Zero), connectTimestamp.Date);
        Assert.Equal(new DateOnly(2026, 1, 1), connectTimestamp.LocalDate);

        BodyBatteryActivityEventDTO activityEvent = Assert.Single(fixture.ActivityEvents);
        Assert.Equal("ACTIVITY", activityEvent.EventType);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 8, 15, 0, TimeSpan.Zero), activityEvent.EventStartTimeGmt);
        Assert.Equal(-18000000, activityEvent.TimezoneOffset);
        Assert.Equal(3720000L, activityEvent.DurationInMilliseconds);
        Assert.Equal(-12, activityEvent.BodyBatteryImpact);
        Assert.Equal("activity_intensity", activityEvent.FeedbackType);
        Assert.Equal("Great workout", activityEvent.ShortFeedback);

        BodyBatteryDynamicFeedbackEventDTO feedbackEvent = Assert.Single(fixture.FeedbackEvents);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero), feedbackEvent.EventTimestampGmt);
        Assert.Equal("45", feedbackEvent.BodyBatteryLevel);
        Assert.Equal("positive", feedbackEvent.FeedbackShortType);
        Assert.Equal("Your body battery is recovering", feedbackEvent.FeedbackLongType);
    }

    // T001-TC09 (casing aspect): web defaults bind spec names regardless of casing (D006).
    [Fact]
    public void ConnectDate_UpperCaseJsonNames_Deserializes()
    {
        const string json = """{"DATE":"2026-01-01T00:00:00.0Z","LOCALDATE":"2026-01-01"}""";

        ConnectDate? value = JsonSerializer.Deserialize<ConnectDate>(
            json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)
        );

        Assert.NotNull(value);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), value.Date);
        Assert.Equal(new DateOnly(2026, 1, 1), value.LocalDate);
    }

    private sealed class CommonModelsFixture
    {
        public ConnectDate ConnectDate { get; init; } = null!;

        public ConnectTimestamp ConnectTimestamp { get; init; } = null!;

        public List<BodyBatteryActivityEventDTO> ActivityEvents { get; init; } = null!;

        public List<BodyBatteryDynamicFeedbackEventDTO> FeedbackEvents { get; init; } = null!;
    }
}
