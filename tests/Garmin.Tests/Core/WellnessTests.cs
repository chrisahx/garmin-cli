using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.Json;
using Garmin.Core;
using Garmin.Core.Models;

namespace Garmin.Tests.Core;

public class WellnessTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly Day = new(2026, 1, 5);
    private static readonly DateOnly End = new(2026, 1, 7);

    private static async Task<T> GetFixtureAsync<T>(string fixture, string path, Func<GarminClient, Task<T>> get)
    {
        using var handler = new FakeHttpMessageHandler();
        string file = Path.Combine(AppContext.BaseDirectory, "Fixtures", $"wellness-{fixture}.json");
        handler.EnqueueJson(await File.ReadAllTextAsync(file));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("wellness-token"));

        T result = await get(client);

        CapturedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(path, request.Uri?.PathAndQuery);
        Assert.Equal("Bearer wellness-token", request.GetHeader("Authorization"));
        Assert.Equal("application/json", request.GetHeader("Accept"));
        return result;
    }

    // T004-TC01
    [Fact]
    public async Task GetHrvDailyAsync_ReturnsSummariesForRange()
    {
        HrvDailySummaryDTO? result = await GetFixtureAsync(
            "hrv-daily",
            "/hrv-service/hrv/daily/2026-01-01/2026-01-07",
            client => client.GetHrvDailyAsync(Start, End)
        );

        Assert.NotNull(result);
        Assert.Equal(5000000000L, result.UserProfilePk);
        HrvSummaryDTO summary = Assert.Single(result.HrvSummaries);
        Assert.Equal(56, summary.WeeklyAvg);
        Assert.Equal(0.75f, summary.Baseline?.MarkerValue);
        Assert.Equal("2026-01-05T07:30:00.123", summary.CreateTimeStamp);
    }

    // T004-TC02
    [Fact]
    public async Task GetHrvAsync_ReturnsReadingsForDay()
    {
        HrvChartDTO? result = await GetFixtureAsync("hrv", "/hrv-service/hrv/2026-01-05", client =>
            client.GetHrvAsync(Day)
        );

        Assert.NotNull(result);
        HrvReadingDTO reading = Assert.Single(result.HrvReadings);
        Assert.Equal(55, reading.HrvValue);
        Assert.Equal("2026-01-05T02:05:00.000", reading.ReadingTimeGMT);
    }

    // T004-TC13
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Hrv_NoContent_ReturnsNull(bool range)
    {
        using var handler = new FakeHttpMessageHandler();
        using var response = new HttpResponseMessage(HttpStatusCode.NoContent);
        handler.EnqueueResponse(response);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        if (range)
        {
            Assert.Null(await client.GetHrvDailyAsync(Start, End));
        }
        else
        {
            Assert.Null(await client.GetHrvAsync(Day));
        }
    }

    // T004-TC14
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    public async Task Hrv_InvalidOkResponse_ThrowsJsonException(string json)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(json);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        await Assert.ThrowsAsync<JsonException>(() => client.GetHrvAsync(Day));
    }

    // T004-TC03
    [Theory]
    [InlineData(true, "?date=2026-01-05")]
    [InlineData(false, "")]
    public async Task GetDailySleepAsync_ReturnsSleepWithOptionalDate(bool dated, string query)
    {
        DailySleepDTO sleep = await GetFixtureAsync("sleep", "/sleep-service/sleep/dailySleep" + query, client =>
            client.GetDailySleepAsync(dated ? Day : null)
        );

        Assert.Equal(27000, sleep.SleepTimeSeconds);
        Assert.Equal(new DateTimeOffset(2026, 1, 4, 22, 0, 0, TimeSpan.Zero), sleep.SleepStartTimestampGMT);
        Assert.Equal(85, sleep.SleepScores?["overall"].Value);
        Assert.Equal(Day, sleep.SleepNeed?.CalendarDate);
        Assert.Equal(460, sleep.NextSleepNeed?.Actual);
        Assert.Equal(900, Assert.Single(sleep.DailyNapDTOS).NapTimeSec);
        Assert.Equal(1320, sleep.SleepAlignment?.OptimalSleepWindowStartMins);
    }

    // T004-TC04
    [Theory]
    [InlineData(true, "?startDate=2026-01-01&endDate=2026-01-07")]
    [InlineData(false, "?endDate=2026-01-07")]
    public async Task GetDailySleepSummariesAsync_ReturnsDaysForRange(bool withStart, string query)
    {
        IReadOnlyList<DailySleepDTO> days = await GetFixtureAsync(
            "sleep-summaries",
            "/sleep-service/sleep/dailySleepSummariesByDate" + query,
            client => client.GetDailySleepSummariesAsync(withStart ? Start : null, End)
        );

        Assert.Collection(
            days,
            day => Assert.Equal(28800, day.SleepTimeSeconds),
            day => Assert.Equal(25200, day.SleepTimeSeconds)
        );
    }

    // T004-TC05
    [Theory]
    [InlineData(true, "?startDate=2026-01-01&endDate=2026-01-07&chunks=2")]
    [InlineData(false, "")]
    public async Task GetBodyBatteryDailyReportAsync_ReturnsReportsAndEvents(bool filtered, string query)
    {
        IReadOnlyList<BodyBatteryDailyReportDTO> reports = await GetFixtureAsync(
            "battery",
            "/wellness-service/wellness/bodyBattery/reports/daily" + query,
            client =>
                filtered
                    ? client.GetBodyBatteryDailyReportAsync(Start, End, 2)
                    : client.GetBodyBatteryDailyReportAsync(null, null, null)
        );

        BodyBatteryDailyReportDTO report = Assert.Single(reports);
        Assert.Equal(Day, report.Date);
        Assert.Equal(42, report.Charged);
        Assert.Equal(71, report.BodyBatteryValuesArray[0][0].GetProperty("value").GetInt32());
        Assert.Equal("level", Assert.Single(report.BodyBatteryValueDescriptorDTOList).BodyBatteryValueDescriptorKey);
        Assert.Equal(4, Assert.Single(report.BodyBatteryActivityEvent).BodyBatteryImpact);
        Assert.Equal("71", report.BodyBatteryDynamicFeedbackEvent?.BodyBatteryLevel);
        Assert.Equal("25", report.EndOfDayBodyBatteryDynamicFeedbackEvent?.BodyBatteryLevel);
    }

    // T004-TC06
    [Fact]
    public async Task GetSpo2AcclimationAsync_ReturnsReadingsAndDescriptors()
    {
        DailySpO2AndAcclimationDTO result = await GetFixtureAsync(
            "spo2",
            "/wellness-service/wellness/daily/spo2acclimation/2026-01-05",
            client => client.GetSpo2AcclimationAsync(Day)
        );

        Assert.Equal(97.5, result.AverageSpO2);
        Assert.Equal("spo2", Assert.Single(result.SpO2SingleValuesDescriptorList).Spo2ValueDescriptorKey);
        Assert.Equal(98, result.SpO2SingleValues[0][0].GetProperty("value").GetInt32());
        Assert.Equal("average", Assert.Single(result.SpO2HourlyAveragesDescriptorList).Spo2ValueDescKey);
        Assert.Equal(97, result.SpO2HourlyAverages[0][0].GetProperty("value").GetInt32());
        Assert.Equal("level", Assert.Single(result.MonitoringEnvironmentValuesDescriptorList).MonEnvValueDescKey);
        Assert.Equal(2, result.MonitoringEnvironmentValues[0][0].GetProperty("value").GetInt32());
    }

    // T004-TC07
    [Theory]
    [InlineData(true, "?date=2026-01-05")]
    [InlineData(false, "")]
    public async Task GetDailyHeartRateAsync_ReturnsReadingsWithOptionalDate(bool dated, string query)
    {
        DailyHeartRateDTO result = await GetFixtureAsync(
            "heart-rate",
            "/wellness-service/wellness/dailyHeartRate" + query,
            client => client.GetDailyHeartRateAsync(dated ? Day : null)
        );

        Assert.Equal(Day, result.CalendarDate?.LocalDate);
        Assert.Equal(new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero), result.StartTimestampGMT?.Date);
        Assert.Equal(59, result.RestingHeartRate);
        Assert.Equal("bpm", Assert.Single(result.HeartRateValueDescriptors).Key);
        Assert.Equal(64, result.HeartRateValues[0][0].GetProperty("value").GetInt32());
        Assert.Empty(result.AbnormalHRValuesArray);
    }

    // T004-TC08
    [Theory]
    [InlineData(true, "?includeGoals=true&includeNutrition=false&includeMedia=true&mealId=42")]
    [InlineData(false, "")]
    public async Task GetFoodLogsAsync_ReturnsMealsAndFoods(bool filtered, string query)
    {
        DailyNutritionSummaryDTO result = await GetFixtureAsync(
            "food",
            "/nutrition-service/food/logs/2026-01-05" + query,
            client => filtered ? client.GetFoodLogsAsync(Day, true, false, true, 42) : client.GetFoodLogsAsync(Day)
        );

        Assert.Equal("2026-01-05", result.MealDate);
        Assert.Equal(30, result.DayStartTime?.Minute);
        Assert.Equal(2000, result.DailyNutritionGoals?.Calories);
        FoodDTO food = Assert.Single(result.LoggedFoodsWithServingSizes);
        Assert.Equal("Toast", food.FoodMetaData.FoodName);
        Assert.Equal("0", Assert.Single(food.FoodImages).ImageType);
        Assert.Equal(80, Assert.Single(food.NutritionContents).Calories);
        MealDetailsDTO details = Assert.Single(result.MealDetails);
        Assert.NotNull(details.Meal);
        Assert.Equal("Breakfast", details.Meal.MealName);
        Assert.Equal(4.5, details.MealNutritionContent.Protein);
        LoggedFoodDTO logged = Assert.Single(details.LoggedFoods);
        Assert.Equal(1.5, logged.ServingQty);
        Assert.Equal(80, logged.NutritionContent.Calories);
        Assert.Equal("piece", logged.NutritionContent.ServingUnit);
        Assert.Equal(new TimeOnly(8, 0), logged.MealTime);
        Assert.Equal(TimeSpan.FromHours(-7), logged.MealDateTimeWithOffset?.Offset);
    }

    // T004-TC15
    [Fact]
    public async Task GetFoodLogsAsync_AllowsNullServingSizeCalories()
    {
        DailyNutritionSummaryDTO result = await GetFixtureAsync(
            "food-serving-null",
            "/nutrition-service/food/logs/2026-01-05",
            client => client.GetFoodLogsAsync(Day)
        );

        FoodDTO food = Assert.Single(result.LoggedFoodsWithServingSizes);
        Assert.Null(Assert.Single(food.NutritionContents).Calories);
    }

    // T004-TC16
    [Fact]
    public async Task GetFoodLogsAsync_AllowsNullLoggedCalories()
    {
        DailyNutritionSummaryDTO result = await GetFixtureAsync(
            "food-logged-null",
            "/nutrition-service/food/logs/2026-01-05",
            client => client.GetFoodLogsAsync(Day)
        );

        MealDetailsDTO details = Assert.Single(result.MealDetails);
        Assert.Null(Assert.Single(details.LoggedFoods).NutritionContent.Calories);
    }

    // T004-TC17
    [Fact]
    public async Task GetFoodLogsAsync_NullMeal_MatchesNullablePublicContract()
    {
        DailyNutritionSummaryDTO result = await GetFixtureAsync(
            "food-meal-null",
            "/nutrition-service/food/logs/2026-01-05",
            client => client.GetFoodLogsAsync(Day)
        );

        Assert.Null(Assert.Single(result.MealDetails).Meal);
        PropertyInfo? meal = typeof(MealDetailsDTO).GetProperty(nameof(MealDetailsDTO.Meal));
        Assert.NotNull(meal);
        Assert.Equal(NullabilityState.Nullable, new NullabilityInfoContext().Create(meal).ReadState);
    }

    // T004-TC09
    [Theory]
    [InlineData(true, "?fullHistoryScan=true")]
    [InlineData(false, "?fullHistoryScan=false")]
    [InlineData(null, "")]
    public async Task GetFitNessageAsync_ReturnsAgesAndComponents(bool? fullHistoryScan, string query)
    {
        IReadOnlyList<FitnessAgeDTO> ages = await GetFixtureAsync(
            "fitness-age",
            "/fitnessage-service/fitnessage/v2/2026-01-05" + query,
            client => client.GetFitNessageAsync(Day, fullHistoryScan)
        );

        FitnessAgeDTO age = Assert.Single(ages);
        Assert.Equal(37.5, age.FitnessAge);
        Assert.NotNull(age.Components);
        FitnessAgeComponent component = age.Components["restingHeartRate"];
        Assert.Equal(56.5, component.TargetValue);
        Assert.Equal("heartRate", Assert.Single(component.StaleInputs));
    }

    // T004-TC10
    [Fact]
    public async Task GetHrvAsync_Unauthorized_PreservesStatusCode()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}", HttpStatusCode.Unauthorized);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("expired"));

        GarminApiException error = await Assert.ThrowsAsync<GarminApiException>(() => client.GetHrvAsync(Day));

        Assert.Equal(401, error.StatusCode);
        Assert.Single(handler.Requests);
    }

    // T004-TC10
    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    public async Task Wellness_EmptyOrNullResponses_ReturnEmptyLists(string json)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(json);
        handler.EnqueueJson(json);
        handler.EnqueueJson(json);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        Assert.Empty(await client.GetDailySleepSummariesAsync());
        Assert.Empty(await client.GetBodyBatteryDailyReportAsync());
        Assert.Empty(await client.GetFitNessageAsync(Day));
    }

    // T004-TC10
    [Theory]
    [InlineData("{}")]
    [InlineData("""{"heartRateValues":[],"heartRateValueDescriptors":[]}""")]
    [InlineData("""{"heartRateValues":null,"heartRateValueDescriptors":null}""")]
    public async Task GetDailyHeartRateAsync_EmptyOrNullProperties_ReturnEmptyLists(string json)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(json);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        DailyHeartRateDTO result = await client.GetDailyHeartRateAsync();

        Assert.Empty(result.HeartRateValues);
        Assert.Empty(result.HeartRateValueDescriptors);
    }

    // T004-TC11: null inner arrays preserve their row position as empty rows.
    [Fact]
    public async Task GetDailyHeartRateAsync_NullRow_PreservesReadingPositions()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("""{"heartRateValues":[null,[],[{"value":72}]]}""");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("token"));

        DailyHeartRateDTO result = await client.GetDailyHeartRateAsync();

        Assert.Empty(result.HeartRateValues[0]);
        Assert.Empty(result.HeartRateValues[1]);
        Assert.Equal(72, result.HeartRateValues[2][0].GetProperty("value").GetInt32());
    }

    // T004-TC12: partial filters, a 64-bit ID and a non-Gregorian current calendar.
    [Fact]
    public async Task GetFoodLogsAsync_FormatsDateAndPartialFiltersInvariantly()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("th-TH");
            await GetFixtureAsync(
                "food",
                "/nutrition-service/food/logs/2026-01-05?includeMedia=false&mealId=5000000000",
                client => client.GetFoodLogsAsync(Day, includeMedia: false, mealId: 5000000000L)
            );
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
