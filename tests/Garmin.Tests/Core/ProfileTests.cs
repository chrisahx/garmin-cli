using System.Net;
using Garmin.Core;
using Garmin.Core.Models;

namespace Garmin.Tests.Core;

public class ProfileTests
{
    private static readonly DateOnly CalendarDate = new(2026, 1, 5);

    private static Task<string> FixtureAsync(string name) =>
        File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"profile-{name}.json"));

    private static void AssertGet(FakeHttpMessageHandler handler, string pathAndQuery)
    {
        CapturedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(pathAndQuery, request.Uri?.PathAndQuery);
        Assert.Equal("Bearer token", request.GetHeader("Authorization"));
        Assert.Equal("application/json", request.GetHeader("Accept"));
    }

    // T006-TC01 (required date only)
    [Fact]
    public async Task GetMenstrualCycleDayViewAsync_DeserializesFixture_WithRequiredDateOnly()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await FixtureAsync("dayview"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        DetailedMenstrualCycleDayDTO dayView = await client.GetMenstrualCycleDayViewAsync(CalendarDate);

        AssertGet(handler, "/periodichealth-service/menstrualcycle/dayview/2026-01-05");

        DailyMenstrualCycleLogDTO dayLog = Assert.IsType<DailyMenstrualCycleLogDTO>(dayView.DayLog);
        Assert.Equal("medium", dayLog.Flow);
        Assert.Equal(new[] { "cramps", "fatigue" }, dayLog.Symptoms);
        Assert.Equal(1234567890123456789L, dayLog.UserProfilePk);
        Assert.Equal(new DateOnly(2026, 1, 5), dayLog.CalendarDate?.LocalDate);
        BabyMovementDTO movement = Assert.Single(dayLog.BabyMovements!);
        Assert.Equal(3, movement.Count);
        Assert.Equal("KICK", movement.MovementType);
        Assert.Equal(new DateTimeOffset(2026, 1, 5, 10, 0, 0, TimeSpan.Zero), movement.StartTimestamp?.Date);
        Assert.Equal(new DateOnly(2026, 1, 5), dayLog.ReportTimestamp?.LocalDate);

        MenstrualCycleSummaryDTO daySummary = Assert.IsType<MenstrualCycleSummaryDTO>(dayView.DaySummary);
        Assert.Equal(2, daySummary.CurrentPhase);
        Assert.Equal("regular", daySummary.CycleType);
        Assert.Equal(new DateOnly(2026, 1, 1), daySummary.StartDate?.LocalDate);

        WeightGoalRangeDTO weightGoals = Assert.IsType<WeightGoalRangeDTO>(dayView.WeightGoals);
        Assert.Equal(75500.75, weightGoals.HighWeightGoalInGrams);
        Assert.Equal(70250.25, weightGoals.LowWeightGoalInGrams);
        Assert.Equal(12, weightGoals.WeekNum);
    }

    // T006-TC01 (all optional params set)
    [Fact]
    public async Task GetMenstrualCycleDayViewAsync_AppendsAllOptionalQueryParameters()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        await client.GetMenstrualCycleDayViewAsync(
            CalendarDate,
            todayDate: new DateOnly(2026, 1, 5),
            reducedResponse: true,
            skipbm: false,
            includeAnalysis: true
        );

        AssertGet(
            handler,
            "/periodichealth-service/menstrualcycle/dayview/2026-01-05"
                + "?todayDate=2026-01-05&reducedResponse=true&skipbm=false&includeAnalysis=true"
        );
    }

    // T006-TC01 (only-set query params: a single optional param appears alone, booleans lowercase)
    [Fact]
    public async Task GetMenstrualCycleDayViewAsync_AppendsOnlySetQueryParameters()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        await client.GetMenstrualCycleDayViewAsync(CalendarDate, skipbm: false);

        AssertGet(handler, "/periodichealth-service/menstrualcycle/dayview/2026-01-05?skipbm=false");
    }

    // T006-TC02
    [Fact]
    public async Task GetMenstrualCycleSummaryAsync_ReturnsPhaseAndAnalysis()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await FixtureAsync("summary"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        MenstrualCycleSummaryDTO summary = await client.GetMenstrualCycleSummaryAsync(CalendarDate);

        AssertGet(handler, "/periodichealth-service/menstrualcycle/summary/2026-01-05");
        Assert.Equal(1, summary.CurrentPhase);
        Assert.Equal("regular", summary.CycleType);
        Assert.Equal(5, summary.DayInCycle);
        Assert.Equal(10, summary.FertileWindowStart);
        Assert.Equal(6, summary.LengthOfFertileWindow);
        Assert.True(summary.IsSkinTempMct);
        Assert.False(summary.PredictedCycle);
        Assert.Equal(28, summary.PredictedCycleLength);
        Assert.Equal(new DateOnly(2026, 1, 14), summary.PredictedOvulationDate?.LocalDate);
        Assert.Null(summary.DueDate);
        OverlapCycle overlap = Assert.Single(summary.OverlapCycleList!);
        Assert.Equal(4, overlap.PeriodLength);
        Assert.Equal(new DateOnly(2026, 1, 27), overlap.StartDate?.LocalDate);
        Assert.False(summary.Analysis?.PerimenopauseDetected);
        CycleTypeAnalysisDTO? analysis = summary.Analysis?.CycleTypeAnalysis;
        Assert.NotNull(analysis);
        Assert.Equal(new DateOnly(2026, 1, 1), analysis.CycleStartDate?.LocalDate);
        Assert.Equal(-1, analysis.CycleLengthDeviationDays);
        Assert.Equal("low", analysis.CycleVariabilityClassifier);
        Assert.False(analysis.IsAtypical);
    }

    // T006-TC03 (displayName camelCase casing, D006)
    [Fact]
    public async Task GetUserProfileSettingsAsync_DeserializesFixture_IncludingDisplayName()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await FixtureAsync("settings"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        UserSettingsDTO settings = await client.GetUserProfileSettingsAsync();

        AssertGet(handler, "/userprofile-service/userprofile/settings");
        Assert.Equal("Alex Mercer", settings.DisplayName);
        Assert.Equal("en-US", settings.PreferredLocale);
        Assert.Equal("metric", settings.MeasurementSystem);
        Assert.Equal("Europe/Amsterdam", settings.TimeZone);
        Assert.Equal("MONDAY", settings.FirstDayOfWeek?.DayName);
        Assert.Equal(1, settings.FirstDayOfWeek?.SortOrder);
        Assert.Equal("h:mm a", settings.TimeFormat?.DisplayFormat);
        Assert.Equal(900000000000000001L, settings.TimeFormat?.FormatId);
        Assert.Equal("MM-dd-yyyy", settings.DateFormat?.DisplayFormat);
        Assert.Null(settings.PowerFormat);
        Assert.Null(settings.HeartRateFormat);
        IReadOnlyList<HydrationContainer> containers = settings.HydrationContainers!;
        Assert.Equal(2, containers.Count);
        HydrationContainer bottle = containers[0];
        Assert.Equal("Bottle", bottle.Name);
        Assert.Equal(500, bottle.Volume);
        Assert.Equal("ml", bottle.Unit);
        Assert.False(settings.WheelchairModeEnabled);
        Assert.Equal(new[] { "MONDAY", "WEDNESDAY" }, settings.AvailableTrainingDays);
        Assert.Equal(new[] { "SATURDAY" }, settings.PreferredLongTrainingDays);
    }

    // T006-TC04
    [Fact]
    public async Task GetMenstrualCycleSummaryAsync_Unauthorized_PreservesStatus()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}", HttpStatusCode.Unauthorized);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        GarminApiException exception = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.GetMenstrualCycleSummaryAsync(CalendarDate)
        );

        Assert.Equal(401, exception.StatusCode);
    }

    // T006-TC04
    [Fact]
    public async Task GetMenstrualCycleSummaryAsync_AcceptsEmptyAndNullResults()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}");
        handler.EnqueueJson("""{"analysis":null,"overlapCycleList":[],"unknown":true}""");
        handler.EnqueueJson("null");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        MenstrualCycleSummaryDTO empty = await client.GetMenstrualCycleSummaryAsync(CalendarDate);
        Assert.Null(empty.CurrentPhase);
        Assert.Null(empty.OverlapCycleList);
        MenstrualCycleSummaryDTO partial = await client.GetMenstrualCycleSummaryAsync(CalendarDate);
        Assert.Null(partial.Analysis);
        Assert.Empty(partial.OverlapCycleList!);
        Assert.Null(await client.GetMenstrualCycleSummaryAsync(CalendarDate));
    }

    // T006-TC04 (dayview: empty object and unknown properties at every level)
    [Fact]
    public async Task GetMenstrualCycleDayViewAsync_AcceptsEmptyAndUnknownResults()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"dayLog":{"flow":"medium","futureField":1},"weightGoals":null}""");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        DetailedMenstrualCycleDayDTO dayView = await client.GetMenstrualCycleDayViewAsync(CalendarDate);

        Assert.Equal("medium", dayView.DayLog?.Flow);
        Assert.Null(dayView.DaySummary);
        Assert.Null(dayView.WeightGoals);
    }

    // T006-TC04 (settings: empty object deserializes without exception)
    [Fact]
    public async Task GetUserProfileSettingsAsync_AcceptsEmptyResult()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        UserSettingsDTO settings = await client.GetUserProfileSettingsAsync();

        Assert.Null(settings.DisplayName);
        Assert.Null(settings.HydrationContainers);
    }
}
