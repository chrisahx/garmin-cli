using System.Net;
using Garmin.Core;
using Garmin.Core.Models;

namespace Garmin.Tests.Core;

public class BodyMetricsTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 1, 31);

    private static Task<string> FixtureAsync(string name) =>
        File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"bodymetrics-{name}.json"));

    private static void AssertGet(FakeHttpMessageHandler handler, string pathAndQuery)
    {
        CapturedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(pathAndQuery, request.Uri?.PathAndQuery);
        Assert.Equal("Bearer token", request.GetHeader("Authorization"));
        Assert.Equal("application/json", request.GetHeader("Accept"));
    }

    // T003-TC01
    [Fact]
    public async Task GetWeightMeasurementsAsync_ReturnsDatedMeasurements()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await FixtureAsync("weights"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        IReadOnlyList<DateWeightDTO> weights = await client.GetWeightMeasurementsAsync(Start, End);

        AssertGet(handler, "/weight-service/weight/all/2026-01-01/2026-01-31");
        DateWeightDTO entry = Assert.Single(weights);
        Assert.Equal(1767225600000d, entry.Date);
        Assert.Equal("2026-01-01", entry.CalendarDate);
        Assert.Equal(72.5, entry.Weight);
        Assert.Equal(22.4, entry.Bmi);
        Assert.Equal(16.7, entry.BodyFat);
        Assert.Equal(60.2, entry.BodyWater);
        Assert.Equal(3100, entry.BoneMass);
        Assert.Equal(35000, entry.MuscleMass);
        Assert.Equal(5, entry.PhysiqueRating);
        Assert.Equal(6, entry.VisceralFat);
        Assert.Equal(32.5, entry.MetabolicAge);
        Assert.Equal(1767250800000d, entry.TimestampGmt);
        Assert.Equal(-0.3, entry.WeightDelta);
    }

    // T003-TC06
    [Fact]
    public async Task GetWeightMeasurementsAsync_Unauthorized_PreservesStatus()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}", HttpStatusCode.Unauthorized);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.GetWeightMeasurementsAsync(Start, End)
        );

        Assert.Equal(401, exception.StatusCode);
    }

    // T003-TC02
    [Theory]
    [InlineData(null, "")]
    [InlineData(true, "?includeAll=true")]
    [InlineData(false, "?includeAll=false")]
    public async Task GetWeightRangeAsync_ReturnsSummariesAndAverage(bool? includeAll, string query)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await FixtureAsync("range"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        WeightRangeDTO range = await client.GetWeightRangeAsync(Start, End, includeAll);

        AssertGet(handler, "/weight-service/weight/range/2026-01-01/2026-01-31" + query);
        DailyWeightSummary day = Assert.Single(range.DailyWeightSummaries!);
        Assert.Equal("2026-01-01", day.SummaryDate);
        Assert.Equal(1, day.NumOfWeightEntries);
        Assert.Equal(72.5, day.MinWeight);
        Assert.Equal(72.5, day.MaxWeight);
        Assert.Equal(72.5, day.LatestWeight?.Weight);
        Assert.Equal(72.5, Assert.Single(day.AllWeightMetrics!).Weight);
        Assert.Equal(72.8, range.PreviousDateWeight?.Weight);
        Assert.Equal(72.3, range.NextDateWeight?.Weight);
        WeightAverageDTO? average = range.TotalAverage;
        Assert.NotNull(average);
        Assert.Equal(1767225600000d, average.From);
        Assert.Equal(1769817600000d, average.Until);
        Assert.Equal(72.5, average.Weight);
        Assert.Equal(22.4, average.Bmi);
        Assert.Equal(16.7, average.BodyFat);
        Assert.Equal(60.2, average.BodyWater);
        Assert.Equal(3100, average.BoneMass);
        Assert.Equal(35000, average.MuscleMass);
        Assert.Equal(5, average.PhysiqueRating);
        Assert.Equal(6, average.VisceralFat);
        Assert.Equal(32.5, average.MetabolicAge);
    }

    // T003-TC03
    [Fact]
    public async Task GetEffectiveWeightGoalsAsync_ReturnsGoalsAndRanges()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await FixtureAsync("goals"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));
        var end = new DateOnly(2026, 3, 31);

        UserGoalsRangeDTO result = await client.GetEffectiveWeightGoalsAsync(Start, end);

        AssertGet(handler, "/goal-service/goal/user/effective/weightgoal/2026-01-01/2026-03-31");
        UserGoalDTO goal = Assert.Single(result.UserGoals!);
        Assert.Equal("MANUAL", goal.UserGoalCategory);
        Assert.Equal("WEIGHT_GRAMS", goal.UserGoalType);
        Assert.Equal(Start, goal.StartDate?.LocalDate);
        Assert.Equal(end, goal.EndDate?.LocalDate);
        Assert.Equal("Spring target", goal.GoalName);
        Assert.Equal(71000d, goal.GoalValue);
        Assert.Equal(Start.AddDays(1), goal.UpdateDate?.LocalDate);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 8, 30, 0, TimeSpan.Zero), goal.CreateDate?.Date);
        Assert.Equal("DAILY", goal.TrackingPeriodType);
        UserGoalHighLowRangeDTO range = Assert.Single(result.UserGoalRanges!);
        Assert.Equal("MANUAL", range.UserGoalCategory);
        Assert.Equal("WEIGHT_GRAMS", range.UserGoalType);
        Assert.Equal(Start, range.StartDate?.LocalDate);
        Assert.Equal(Start.AddDays(6), range.EndDate?.LocalDate);
        Assert.Equal(70500d, range.LowWeightGoalInGrams);
        Assert.Equal(71500d, range.HighWeightGoalInGrams);
        Assert.Equal(1, range.WeekNum);
        Assert.Equal("SEVEN_DAYS", range.TrackingPeriodType);
    }

    // T003-TC04
    [Theory]
    [InlineData(null, "")]
    [InlineData(false, "?generateDefaults=false")]
    [InlineData(true, "?generateDefaults=true")]
    public async Task GetHeartRateZonesAsync_ReturnsSportZones(bool? generateDefaults, string query)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await FixtureAsync("zones"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        IReadOnlyList<HeartRateZonesDTO> zones = await client.GetHeartRateZonesAsync(generateDefaults);

        AssertGet(handler, "/biometric-service/heartRateZones/v2" + query);
        HeartRateZonesDTO zone = Assert.Single(zones);
        Assert.Equal("HR_MAX", zone.TrainingMethod);
        Assert.Equal(55, zone.RestingHeartRateUsed);
        Assert.Equal(165, zone.LactateThresholdHeartRateUsed);
        Assert.Equal(95, zone.Zone1Floor);
        Assert.Equal(114, zone.Zone2Floor);
        Assert.Equal(133, zone.Zone3Floor);
        Assert.Equal(152, zone.Zone4Floor);
        Assert.Equal(171, zone.Zone5Floor);
        Assert.Equal(190, zone.MaxHeartRateUsed);
        Assert.False(zone.RestingHrAutoUpdateUsed);
        Assert.Equal("RUNNING", zone.Sport);
    }

    // T003-TC05 and T003-TC08 (reserved characters remain within one sport value)
    [Theory]
    [InlineData(null, "")]
    [InlineData(new string[] { }, "")]
    [InlineData(new[] { "running", "cycling" }, "?sport=running&sport=cycling")]
    [InlineData(new[] { "a&b=c #" }, "?sport=a%26b%3Dc%20%23")]
    public async Task GetMaxMetDailyAsync_ReturnsVo2MaxForSports(string[]? sport, string query)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await FixtureAsync("maxmet"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        IReadOnlyList<MaxMetDTO> days = await client.GetMaxMetDailyAsync(Start, Start.AddDays(6), sport);

        AssertGet(handler, "/metrics-service/metrics/maxmet/daily/2026-01-01/2026-01-07" + query);
        MaxMetDTO day = Assert.Single(days);
        Assert.Equal("2026-01-01", day.Generic?.CalendarDate);
        Assert.Equal(47.8, day.Generic?.Vo2MaxPreciseValue);
        Assert.Equal(48d, day.Generic?.Vo2MaxValue);
        Assert.Equal(45.1, day.Cycling?.Vo2MaxPreciseValue);
        Assert.Null(day.Rowing);
    }

    // T003-TC07
    [Fact]
    public async Task BodyMetrics_EmptyArrays_ReturnEmptyCollections()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("[]");
        handler.EnqueueJson("""{"dailyWeightSummaries":[]}""");
        handler.EnqueueJson("""{"userGoals":[],"userGoalRanges":[]}""");
        handler.EnqueueJson("[]");
        handler.EnqueueJson("[]");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        Assert.Empty(await client.GetWeightMeasurementsAsync(Start, End));
        WeightRangeDTO range = await client.GetWeightRangeAsync(Start, End);
        Assert.Empty(range.DailyWeightSummaries!);
        Assert.Null(range.TotalAverage);
        UserGoalsRangeDTO goals = await client.GetEffectiveWeightGoalsAsync(Start, End);
        Assert.Empty(goals.UserGoals!);
        Assert.Empty(goals.UserGoalRanges!);
        Assert.Empty(await client.GetHeartRateZonesAsync());
        Assert.Empty(await client.GetMaxMetDailyAsync(Start, End));
        Assert.Equal(5, handler.Requests.Count);
    }
}
