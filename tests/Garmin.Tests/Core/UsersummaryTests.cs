using System.Net;
using Garmin.Core;
using Garmin.Core.Models;

namespace Garmin.Tests.Core;

public class UsersummaryTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 1, 7);

    private static Task<string> ReadFixtureAsync(string name)
    {
        return File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"usersummary-{name}.json"));
    }

    private static void AssertRequest(FakeHttpMessageHandler handler, string pathAndQuery)
    {
        CapturedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(pathAndQuery, request.Uri?.PathAndQuery);
        Assert.Equal("Bearer test-token", request.GetHeader("Authorization"));
        Assert.Equal("application/json", request.GetHeader("Accept"));
    }

    // T002-TC01, T002-TC08: the additional futureMetric object must not affect the documented fields.
    [Fact]
    public async Task GetDailyStepsAsync_ReturnsStepsAndIgnoresUnknownFields()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("steps-daily"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        StepsDailyStat day = Assert.Single(await client.GetDailyStepsAsync(Start, End));

        AssertRequest(handler, "/usersummary-service/stats/steps/daily/2026-01-01/2026-01-07");
        Assert.Equal(Start, day.CalendarDate);
        Assert.Equal(8201, day.TotalSteps);
        Assert.Equal(6050, day.TotalDistance);
        Assert.Equal(8000, day.StepGoal);
    }

    // T002-TC06
    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task GetDailyStepsAsync_ErrorPreservesStatusCode(HttpStatusCode status)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}", status);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        GarminApiException error = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.GetDailyStepsAsync(Start, End)
        );

        Assert.Equal((int)status, error.StatusCode);
        Assert.Single(handler.Requests);
    }

    // T002-TC07
    [Fact]
    public async Task GetDailyStepsAsync_EmptyArrayReturnsEmptyList()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("[]");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        Assert.Empty(await client.GetDailyStepsAsync(Start, End));
    }

    // T002-TC02
    [Fact]
    public async Task GetDailyStressAsync_ReturnsDailyMetricMaps()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("stress-daily"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        MultiValueWellnessChartItem day = Assert.Single(await client.GetDailyStressAsync(Start, End));

        AssertRequest(handler, "/usersummary-service/stats/stress/daily/2026-01-01/2026-01-07");
        Assert.Equal(Start, day.CalendarDate);
        Assert.NotNull(day.Values);
        Assert.Equal(32.5, day.Values["overallStressLevel"]);
        Assert.Equal(2400, day.Values["restStressDuration"]);
    }

    // T002-TC03
    [Fact]
    public async Task GetDailyHydrationAsync_ReturnsDailyConsumptionAndGoal()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("hydration-daily"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        UserDailyHydration day = Assert.Single(await client.GetDailyHydrationAsync(Start, End));

        AssertRequest(handler, "/usersummary-service/stats/hydration/daily/2026-01-01/2026-01-07");
        Assert.Equal(Start, day.CalendarDate);
        Assert.Equal(1725.5, day.ValueInMl);
        Assert.Equal(2000, day.GoalInMl);
    }

    // T002-TC04
    [Theory]
    [InlineData(true, "/usersummary-service/usersummary/daily?calendarDate=2026-01-05")]
    [InlineData(false, "/usersummary-service/usersummary/daily")]
    public async Task GetDailySummaryAsync_OnlySendsSuppliedCalendarDate(bool supplied, string expectedPath)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("summary-daily"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));
        var date = new DateOnly(2026, 1, 5);

        UserDailySummary day = await client.GetDailySummaryAsync(supplied ? date : null);

        AssertRequest(handler, expectedPath);
        Assert.Equal(date, day.CalendarDate);
        Assert.Equal(5000000000L, day.UserProfileId);
        Assert.Equal(7030, day.TotalSteps);
        Assert.True(day.IncludesWellnessData);
        Assert.Equal(new DateTimeOffset(2026, 1, 5, 22, 15, 0, TimeSpan.Zero), day.LastSyncTimestampGmt);
        Assert.Equal(1520.5, day.HydrationValueInMl);
        Assert.Equal("72", day.BodyBatteryDynamicFeedbackEvent?.BodyBatteryLevel);
        Assert.NotNull(day.BodyBatteryActivityEventList);
        BodyBatteryActivityEventDTO activity = Assert.Single(day.BodyBatteryActivityEventList);
        Assert.Equal("NAP", activity.EventType);
        Assert.Equal(4, activity.BodyBatteryImpact);
        Assert.Null(day.RestingHeartRate);
    }

    // T002-TC05, T002-TC09: also check end-only, both dates and neither date.
    [Theory]
    [InlineData(true, false, "?startDate=2026-01-01")]
    [InlineData(false, true, "?endDate=2026-01-07")]
    [InlineData(true, true, "?startDate=2026-01-01&endDate=2026-01-07")]
    [InlineData(false, false, "")]
    public async Task GetDailySummariesV2Async_OnlySendsSuppliedDatesAndReadsNestedData(
        bool includeStart,
        bool includeEnd,
        string query
    )
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("summary-v2"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        UserDailySummariesV2 result = await client.GetDailySummariesV2Async(
            includeStart ? Start : null,
            includeEnd ? End : null
        );

        AssertRequest(handler, "/usersummary-service/v2/dailysummaries" + query);
        Assert.NotNull(result.Data);
        UserDailySummaryV2 day = Assert.Single(result.Data);
        Assert.Equal(Start, day.CalendarDate);
        Assert.Equal(new Guid("ec57fe78-3779-40ad-9a7c-5be3fdd365c4"), day.Uuid);
        Assert.Equal(TimeSpan.FromHours(2), day.WellnessChronology?.StartTimestampLocal?.Offset);
        Assert.Equal(8201, day.Movement?.Steps?.Value);
        Assert.Equal(6050.5, day.Movement?.Steps?.DistanceInMeters);
        Assert.Equal(410, day.Calories?.BurnedActive);
        Assert.Equal(56, day.HeartRate?.RestingValue);
        Assert.Equal(21, day.IntensityMinutes?.Moderate);
        Assert.Equal(0.25, day.Stress?.RestProportion);
        Assert.Equal(46, day.BodyBattery?.LatestValue);
        Assert.Equal("46", day.BodyBattery?.DynamicFeedbackEvent?.BodyBatteryLevel);
        Assert.NotNull(day.BodyBattery?.ActivityEvents);
        Assert.Equal(6000000000L, Assert.Single(day.BodyBattery.ActivityEvents).ActivityId);
        Assert.Equal(1725.5, day.Hydration?.ConsumedInFractionalMl);
        Assert.Equal(15, day.Respiration?.AvgValue);
        Assert.Equal(97, day.PulseOx?.AvgValue);
        Assert.Equal("Holiday", day.JetLag?.TripName);
    }
}
