using System.Text.Json;
using System.Text.Json.Serialization;

namespace Garmin.Core.Models;

public sealed record HrvDailySummaryDTO
{
    [JsonPropertyName("hrvSummaries")]
    public IReadOnlyList<HrvSummaryDTO> HrvSummaries
    {
        get;
        init => field = value ?? Array.Empty<HrvSummaryDTO>();
    } = Array.Empty<HrvSummaryDTO>();

    [JsonPropertyName("userProfilePk")]
    public long? UserProfilePk { get; init; }
}

public sealed record HrvSummaryDTO
{
    [JsonPropertyName("calendarDate")]
    public string? CalendarDate { get; init; }

    [JsonPropertyName("weeklyAvg")]
    public int? WeeklyAvg { get; init; }

    [JsonPropertyName("lastNightAvg")]
    public int? LastNightAvg { get; init; }

    [JsonPropertyName("lastNight5MinHigh")]
    public int? LastNight5MinHigh { get; init; }

    [JsonPropertyName("baseline")]
    public BaselineScoreDTO? Baseline { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("feedbackPhrase")]
    public string? FeedbackPhrase { get; init; }

    [JsonPropertyName("createTimeStamp")]
    public required string CreateTimeStamp { get; init; }
}

public sealed record BaselineScoreDTO
{
    [JsonPropertyName("lowUpper")]
    public int? LowUpper { get; init; }

    [JsonPropertyName("balancedLow")]
    public int? BalancedLow { get; init; }

    [JsonPropertyName("balancedUpper")]
    public int? BalancedUpper { get; init; }

    [JsonPropertyName("markerValue")]
    public float? MarkerValue { get; init; }
}

public sealed record HrvChartDTO
{
    [JsonPropertyName("userProfilePk")]
    public long? UserProfilePk { get; init; }

    [JsonPropertyName("hrvSummary")]
    public HrvSummaryDTO? HrvSummary { get; init; }

    [JsonPropertyName("hrvReadings")]
    public IReadOnlyList<HrvReadingDTO> HrvReadings
    {
        get;
        init => field = value ?? Array.Empty<HrvReadingDTO>();
    } = Array.Empty<HrvReadingDTO>();

    [JsonPropertyName("startTimestampGMT")]
    public required string StartTimestampGMT { get; init; }

    [JsonPropertyName("endTimestampGMT")]
    public required string EndTimestampGMT { get; init; }

    [JsonPropertyName("startTimestampLocal")]
    public required string StartTimestampLocal { get; init; }

    [JsonPropertyName("endTimestampLocal")]
    public required string EndTimestampLocal { get; init; }

    [JsonPropertyName("sleepStartTimestampGMT")]
    public string? SleepStartTimestampGMT { get; init; }

    [JsonPropertyName("sleepEndTimestampGMT")]
    public string? SleepEndTimestampGMT { get; init; }

    [JsonPropertyName("sleepStartTimestampLocal")]
    public string? SleepStartTimestampLocal { get; init; }

    [JsonPropertyName("sleepEndTimestampLocal")]
    public string? SleepEndTimestampLocal { get; init; }
}

public sealed record HrvReadingDTO
{
    [JsonPropertyName("hrvValue")]
    public int? HrvValue { get; init; }

    [JsonPropertyName("readingTimeGMT")]
    public required string ReadingTimeGMT { get; init; }

    [JsonPropertyName("readingTimeLocal")]
    public required string ReadingTimeLocal { get; init; }
}

public sealed record DailySleepDTO
{
    [JsonPropertyName("id")]
    public long? Id { get; init; }

    [JsonPropertyName("userProfilePK")]
    public long? UserProfilePK { get; init; }

    [JsonPropertyName("calendarDate")]
    public string? CalendarDate { get; init; }

    [JsonPropertyName("sleepTimeSeconds")]
    public int? SleepTimeSeconds { get; init; }

    [JsonPropertyName("napTimeSeconds")]
    public int? NapTimeSeconds { get; init; }

    [JsonPropertyName("sleepWindowConfirmed")]
    public bool? SleepWindowConfirmed { get; init; }

    [JsonPropertyName("sleepWindowConfirmationType")]
    public string? SleepWindowConfirmationType { get; init; }

    [JsonPropertyName("sleepStartTimestampGMT")]
    public DateTimeOffset? SleepStartTimestampGMT { get; init; }

    [JsonPropertyName("sleepEndTimestampGMT")]
    public DateTimeOffset? SleepEndTimestampGMT { get; init; }

    [JsonPropertyName("sleepStartTimestampLocal")]
    public DateTimeOffset? SleepStartTimestampLocal { get; init; }

    [JsonPropertyName("sleepEndTimestampLocal")]
    public DateTimeOffset? SleepEndTimestampLocal { get; init; }

    [JsonPropertyName("autoSleepStartTimestampGMT")]
    public DateTimeOffset? AutoSleepStartTimestampGMT { get; init; }

    [JsonPropertyName("autoSleepEndTimestampGMT")]
    public DateTimeOffset? AutoSleepEndTimestampGMT { get; init; }

    [JsonPropertyName("sleepQualityTypePK")]
    public string? SleepQualityTypePK { get; init; }

    [JsonPropertyName("sleepResultTypePK")]
    public string? SleepResultTypePK { get; init; }

    [JsonPropertyName("unmeasurableSleepSeconds")]
    public int? UnmeasurableSleepSeconds { get; init; }

    [JsonPropertyName("deepSleepSeconds")]
    public int? DeepSleepSeconds { get; init; }

    [JsonPropertyName("lightSleepSeconds")]
    public int? LightSleepSeconds { get; init; }

    [JsonPropertyName("remSleepSeconds")]
    public int? RemSleepSeconds { get; init; }

    [JsonPropertyName("awakeSleepSeconds")]
    public int? AwakeSleepSeconds { get; init; }

    [JsonPropertyName("deviceRemCapable")]
    public bool? DeviceRemCapable { get; init; }

    [JsonPropertyName("sleepFromDevice")]
    public bool? SleepFromDevice { get; init; }

    [JsonPropertyName("averageSpO2Value")]
    public double? AverageSpO2Value { get; init; }

    [JsonPropertyName("lowestSpO2Value")]
    public int? LowestSpO2Value { get; init; }

    [JsonPropertyName("highestSpO2Value")]
    public int? HighestSpO2Value { get; init; }

    [JsonPropertyName("numberOfEventsBelowThreshold")]
    public int? NumberOfEventsBelowThreshold { get; init; }

    [JsonPropertyName("averageSpO2HRSleep")]
    public double? AverageSpO2HRSleep { get; init; }

    [JsonPropertyName("spo2Threshold")]
    public int? Spo2Threshold { get; init; }

    [JsonPropertyName("averageRespirationValue")]
    public double? AverageRespirationValue { get; init; }

    [JsonPropertyName("lowestRespirationValue")]
    public float? LowestRespirationValue { get; init; }

    [JsonPropertyName("highestRespirationValue")]
    public float? HighestRespirationValue { get; init; }

    [JsonPropertyName("awakeCount")]
    public int? AwakeCount { get; init; }

    [JsonPropertyName("avgSleepStress")]
    public double? AvgSleepStress { get; init; }

    [JsonPropertyName("ageGroup")]
    public string? AgeGroup { get; init; }

    [JsonPropertyName("avgHeartRate")]
    public double? AvgHeartRate { get; init; }

    [JsonPropertyName("sleepScoreFeedback")]
    public string? SleepScoreFeedback { get; init; }

    [JsonPropertyName("sleepScoreInsight")]
    public string? SleepScoreInsight { get; init; }

    [JsonPropertyName("sleepScorePersonalizedInsight")]
    public string? SleepScorePersonalizedInsight { get; init; }

    [JsonPropertyName("sleepScores")]
    public IReadOnlyDictionary<string, SleepScoreItem>? SleepScores { get; init; }

    [JsonPropertyName("userNote")]
    public string? UserNote { get; init; }

    [JsonPropertyName("kidSleepNote")]
    public string? KidSleepNote { get; init; }

    [JsonPropertyName("sleepVersion")]
    public int? SleepVersion { get; init; }

    [JsonPropertyName("sleepNeed")]
    public SleepNeedDTO? SleepNeed { get; init; }

    [JsonPropertyName("nextSleepNeed")]
    public SleepNeedDTO? NextSleepNeed { get; init; }

    [JsonPropertyName("dailyNapDTOS")]
    public IReadOnlyList<DailyNapDTO> DailyNapDTOS
    {
        get;
        init => field = value ?? Array.Empty<DailyNapDTO>();
    } = Array.Empty<DailyNapDTO>();

    [JsonPropertyName("breathingDisruptionSeverity")]
    public string? BreathingDisruptionSeverity { get; init; }

    [JsonPropertyName("sleepAlignment")]
    public SleepAlignmentDto? SleepAlignment { get; init; }
}

public sealed record SleepScoreItem
{
    [JsonPropertyName("value")]
    public int? Value { get; init; }

    [JsonPropertyName("qualifierKey")]
    public string? QualifierKey { get; init; }

    [JsonPropertyName("optimalStart")]
    public double? OptimalStart { get; init; }

    [JsonPropertyName("optimalEnd")]
    public double? OptimalEnd { get; init; }

    [JsonPropertyName("idealStartInSeconds")]
    public double? IdealStartInSeconds { get; init; }

    [JsonPropertyName("idealEndInSeconds")]
    public double? IdealEndInSeconds { get; init; }
}

public sealed record SleepNeedDTO
{
    [JsonPropertyName("userProfilePk")]
    public long? UserProfilePk { get; init; }

    [JsonPropertyName("calendarDate")]
    public DateOnly? CalendarDate { get; init; }

    [JsonPropertyName("deviceId")]
    public long? DeviceId { get; init; }

    [JsonPropertyName("timestampGmt")]
    public DateTimeOffset? TimestampGmt { get; init; }

    [JsonPropertyName("baseline")]
    public int? Baseline { get; init; }

    [JsonPropertyName("actual")]
    public int? Actual { get; init; }

    [JsonPropertyName("feedback")]
    public string? Feedback { get; init; }

    [JsonPropertyName("trainingFeedback")]
    public string? TrainingFeedback { get; init; }

    [JsonPropertyName("sleepHistoryAdjustment")]
    public string? SleepHistoryAdjustment { get; init; }

    [JsonPropertyName("hrvAdjustment")]
    public string? HrvAdjustment { get; init; }

    [JsonPropertyName("napAdjustment")]
    public string? NapAdjustment { get; init; }

    [JsonPropertyName("displayedForTheDay")]
    public bool? DisplayedForTheDay { get; init; }

    [JsonPropertyName("recommendedBedtimeStartMins")]
    public int? RecommendedBedtimeStartMins { get; init; }

    [JsonPropertyName("recommendedBedtimeEndMins")]
    public int? RecommendedBedtimeEndMins { get; init; }

    [JsonPropertyName("preferredActivityTracker")]
    public bool? PreferredActivityTracker { get; init; }
}

public sealed record DailyNapDTO
{
    [JsonPropertyName("userProfilePK")]
    public long? UserProfilePK { get; init; }

    [JsonPropertyName("deviceId")]
    public long? DeviceId { get; init; }

    [JsonPropertyName("calendarDate")]
    public DateOnly? CalendarDate { get; init; }

    [JsonPropertyName("napTimeSec")]
    public int? NapTimeSec { get; init; }

    [JsonPropertyName("napStartTimestampGMT")]
    public DateTimeOffset? NapStartTimestampGMT { get; init; }

    [JsonPropertyName("napEndTimestampGMT")]
    public DateTimeOffset? NapEndTimestampGMT { get; init; }

    [JsonPropertyName("napFeedback")]
    public string? NapFeedback { get; init; }

    [JsonPropertyName("napSource")]
    public int? NapSource { get; init; }

    [JsonPropertyName("napStartTimeOffset")]
    public int? NapStartTimeOffset { get; init; }

    [JsonPropertyName("napEndTimeOffset")]
    public int? NapEndTimeOffset { get; init; }

    [JsonPropertyName("createTimestampGMT")]
    public DateTimeOffset? CreateTimestampGMT { get; init; }

    [JsonPropertyName("updateTimestampGMT")]
    public DateTimeOffset? UpdateTimestampGMT { get; init; }
}

public sealed record SleepAlignmentDto
{
    [JsonPropertyName("userId")]
    public long? UserId { get; init; }

    [JsonPropertyName("calendarDate")]
    public DateOnly? CalendarDate { get; init; }

    [JsonPropertyName("deviceId")]
    public long? DeviceId { get; init; }

    [JsonPropertyName("isPreferredActivityTracker")]
    public bool? IsPreferredActivityTracker { get; init; }

    [JsonPropertyName("sleepNeedBaselineMins")]
    public int? SleepNeedBaselineMins { get; init; }

    [JsonPropertyName("optimalSleepWindowStartMins")]
    public int? OptimalSleepWindowStartMins { get; init; }

    [JsonPropertyName("optimalSleepWindowEndMins")]
    public int? OptimalSleepWindowEndMins { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("optimalSleepWindowMidpointMins")]
    public int? OptimalSleepWindowMidpointMins { get; init; }

    [JsonPropertyName("lastSleepMidpointMins")]
    public int? LastSleepMidpointMins { get; init; }
}

public sealed record BodyBatteryDailyReportDTO
{
    [JsonPropertyName("date")]
    public DateOnly? Date { get; init; }

    [JsonPropertyName("charged")]
    public int? Charged { get; init; }

    [JsonPropertyName("drained")]
    public int? Drained { get; init; }

    [JsonPropertyName("startTimestampGMT")]
    public DateTimeOffset? StartTimestampGMT { get; init; }

    [JsonPropertyName("endTimestampGMT")]
    public DateTimeOffset? EndTimestampGMT { get; init; }

    [JsonPropertyName("startTimestampLocal")]
    public DateTimeOffset? StartTimestampLocal { get; init; }

    [JsonPropertyName("endTimestampLocal")]
    public DateTimeOffset? EndTimestampLocal { get; init; }

    [JsonPropertyName("bodyBatteryValuesArray")]
    public IReadOnlyList<IReadOnlyList<JsonElement>> BodyBatteryValuesArray
    {
        get;
        init => field = WellnessRows.Normalize(value);
    } = Array.Empty<IReadOnlyList<JsonElement>>();

    [JsonPropertyName("bodyBatteryValueDescriptorDTOList")]
    public IReadOnlyList<BodyBatteryValueDescriptorDTO> BodyBatteryValueDescriptorDTOList
    {
        get;
        init => field = value ?? Array.Empty<BodyBatteryValueDescriptorDTO>();
    } = Array.Empty<BodyBatteryValueDescriptorDTO>();

    [JsonPropertyName("bodyBatteryDynamicFeedbackEvent")]
    public BodyBatteryDynamicFeedbackEventDTO? BodyBatteryDynamicFeedbackEvent { get; init; }

    [JsonPropertyName("bodyBatteryActivityEvent")]
    public IReadOnlyList<BodyBatteryActivityEventDTO> BodyBatteryActivityEvent
    {
        get;
        init => field = value ?? Array.Empty<BodyBatteryActivityEventDTO>();
    } = Array.Empty<BodyBatteryActivityEventDTO>();

    [JsonPropertyName("endOfDayBodyBatteryDynamicFeedbackEvent")]
    public BodyBatteryDynamicFeedbackEventDTO? EndOfDayBodyBatteryDynamicFeedbackEvent { get; init; }
}

public sealed record BodyBatteryValueDescriptorDTO
{
    [JsonPropertyName("bodyBatteryValueDescriptorIndex")]
    public int? BodyBatteryValueDescriptorIndex { get; init; }

    [JsonPropertyName("bodyBatteryValueDescriptorKey")]
    public string? BodyBatteryValueDescriptorKey { get; init; }
}

public sealed record DailySpO2AndAcclimationDTO
{
    [JsonPropertyName("userProfilePK")]
    public long? UserProfilePK { get; init; }

    [JsonPropertyName("calendarDate")]
    public string? CalendarDate { get; init; }

    [JsonPropertyName("startTimestampGMT")]
    public string? StartTimestampGMT { get; init; }

    [JsonPropertyName("endTimestampGMT")]
    public string? EndTimestampGMT { get; init; }

    [JsonPropertyName("startTimestampLocal")]
    public string? StartTimestampLocal { get; init; }

    [JsonPropertyName("endTimestampLocal")]
    public string? EndTimestampLocal { get; init; }

    [JsonPropertyName("sleepStartTimestampGMT")]
    public string? SleepStartTimestampGMT { get; init; }

    [JsonPropertyName("sleepEndTimestampGMT")]
    public string? SleepEndTimestampGMT { get; init; }

    [JsonPropertyName("sleepStartTimestampLocal")]
    public string? SleepStartTimestampLocal { get; init; }

    [JsonPropertyName("sleepEndTimestampLocal")]
    public string? SleepEndTimestampLocal { get; init; }

    [JsonPropertyName("tomorrowSleepStartTimestampGMT")]
    public string? TomorrowSleepStartTimestampGMT { get; init; }

    [JsonPropertyName("tomorrowSleepEndTimestampGMT")]
    public string? TomorrowSleepEndTimestampGMT { get; init; }

    [JsonPropertyName("tomorrowSleepStartTimestampLocal")]
    public string? TomorrowSleepStartTimestampLocal { get; init; }

    [JsonPropertyName("tomorrowSleepEndTimestampLocal")]
    public string? TomorrowSleepEndTimestampLocal { get; init; }

    [JsonPropertyName("averageSpO2")]
    public double? AverageSpO2 { get; init; }

    [JsonPropertyName("lowestSpO2")]
    public int? LowestSpO2 { get; init; }

    [JsonPropertyName("lastSevenDaysAvgSpO2")]
    public double? LastSevenDaysAvgSpO2 { get; init; }

    [JsonPropertyName("latestSpO2")]
    public int? LatestSpO2 { get; init; }

    [JsonPropertyName("latestSpO2TimestampGMT")]
    public string? LatestSpO2TimestampGMT { get; init; }

    [JsonPropertyName("latestSpO2TimestampLocal")]
    public string? LatestSpO2TimestampLocal { get; init; }

    [JsonPropertyName("avgSleepSpO2")]
    public double? AvgSleepSpO2 { get; init; }

    [JsonPropertyName("avgTomorrowSleepSpO2")]
    public double? AvgTomorrowSleepSpO2 { get; init; }

    [JsonPropertyName("spO2SingleValuesDescriptorList")]
    public IReadOnlyList<SPO2ValueDescriptorDTO> SpO2SingleValuesDescriptorList
    {
        get;
        init => field = value ?? Array.Empty<SPO2ValueDescriptorDTO>();
    } = Array.Empty<SPO2ValueDescriptorDTO>();

    [JsonPropertyName("spO2SingleValues")]
    public IReadOnlyList<IReadOnlyList<JsonElement>> SpO2SingleValues
    {
        get;
        init => field = WellnessRows.Normalize(value);
    } = Array.Empty<IReadOnlyList<JsonElement>>();

    [JsonPropertyName("spO2HourlyAveragesDescriptorList")]
    public IReadOnlyList<SPO2AcclimationValueDescriptorDTO> SpO2HourlyAveragesDescriptorList
    {
        get;
        init => field = value ?? Array.Empty<SPO2AcclimationValueDescriptorDTO>();
    } = Array.Empty<SPO2AcclimationValueDescriptorDTO>();

    [JsonPropertyName("spO2HourlyAverages")]
    public IReadOnlyList<IReadOnlyList<JsonElement>> SpO2HourlyAverages
    {
        get;
        init => field = WellnessRows.Normalize(value);
    } = Array.Empty<IReadOnlyList<JsonElement>>();

    [JsonPropertyName("monitoringEnvironmentValuesDescriptorList")]
    public IReadOnlyList<MonitoringEnvironmentValueDescriptorDTO> MonitoringEnvironmentValuesDescriptorList
    {
        get;
        init => field = value ?? Array.Empty<MonitoringEnvironmentValueDescriptorDTO>();
    } = Array.Empty<MonitoringEnvironmentValueDescriptorDTO>();

    [JsonPropertyName("monitoringEnvironmentValues")]
    public IReadOnlyList<IReadOnlyList<JsonElement>> MonitoringEnvironmentValues
    {
        get;
        init => field = WellnessRows.Normalize(value);
    } = Array.Empty<IReadOnlyList<JsonElement>>();
}

public sealed record SPO2ValueDescriptorDTO
{
    [JsonPropertyName("spo2ValueDescriptorIndex")]
    public int? Spo2ValueDescriptorIndex { get; init; }

    [JsonPropertyName("spo2ValueDescriptorKey")]
    public string? Spo2ValueDescriptorKey { get; init; }
}

public sealed record SPO2AcclimationValueDescriptorDTO
{
    [JsonPropertyName("spo2ValueDescIndex")]
    public int? Spo2ValueDescIndex { get; init; }

    [JsonPropertyName("spo2ValueDescKey")]
    public string? Spo2ValueDescKey { get; init; }
}

public sealed record MonitoringEnvironmentValueDescriptorDTO
{
    [JsonPropertyName("monEnvValueDescIndex")]
    public int? MonEnvValueDescIndex { get; init; }

    [JsonPropertyName("monEnvValueDescKey")]
    public string? MonEnvValueDescKey { get; init; }
}

public sealed record DailyHeartRateDTO
{
    [JsonPropertyName("userProfilePK")]
    public long? UserProfilePK { get; init; }

    [JsonPropertyName("calendarDate")]
    public ConnectDate? CalendarDate { get; init; }

    [JsonPropertyName("startTimestampGMT")]
    public ConnectTimestamp? StartTimestampGMT { get; init; }

    [JsonPropertyName("endTimestampGMT")]
    public ConnectTimestamp? EndTimestampGMT { get; init; }

    [JsonPropertyName("startTimestampLocal")]
    public ConnectTimestamp? StartTimestampLocal { get; init; }

    [JsonPropertyName("endTimestampLocal")]
    public ConnectTimestamp? EndTimestampLocal { get; init; }

    [JsonPropertyName("maxHeartRate")]
    public int? MaxHeartRate { get; init; }

    [JsonPropertyName("minHeartRate")]
    public int? MinHeartRate { get; init; }

    [JsonPropertyName("restingHeartRate")]
    public int? RestingHeartRate { get; init; }

    [JsonPropertyName("lastSevenDaysAvgRestingHeartRate")]
    public int? LastSevenDaysAvgRestingHeartRate { get; init; }

    [JsonPropertyName("abnormalHrThresholdValue")]
    public int? AbnormalHrThresholdValue { get; init; }

    [JsonPropertyName("lowAbnormalHrThresholdValue")]
    public int? LowAbnormalHrThresholdValue { get; init; }

    [JsonPropertyName("abnormalHRValuesArray")]
    public IReadOnlyList<IReadOnlyList<JsonElement>> AbnormalHRValuesArray
    {
        get;
        init => field = WellnessRows.Normalize(value);
    } = Array.Empty<IReadOnlyList<JsonElement>>();

    [JsonPropertyName("heartRateValueDescriptors")]
    public IReadOnlyList<HeartRateValueDescriptorDTO> HeartRateValueDescriptors
    {
        get;
        init => field = value ?? Array.Empty<HeartRateValueDescriptorDTO>();
    } = Array.Empty<HeartRateValueDescriptorDTO>();

    [JsonPropertyName("heartRateValues")]
    public IReadOnlyList<IReadOnlyList<JsonElement>> HeartRateValues
    {
        get;
        init => field = WellnessRows.Normalize(value);
    } = Array.Empty<IReadOnlyList<JsonElement>>();
}

public sealed record HeartRateValueDescriptorDTO
{
    [JsonPropertyName("index")]
    public int? Index { get; init; }

    [JsonPropertyName("key")]
    public string? Key { get; init; }
}

public sealed record DailyNutritionSummaryDTO
{
    [JsonPropertyName("dailyNutritionContent")]
    public ThinNutritionContentDTO? DailyNutritionContent { get; init; }

    [JsonPropertyName("dailyNutritionGoals")]
    public NutritionGoalsDTO? DailyNutritionGoals { get; init; }

    [JsonPropertyName("dayEndTime")]
    public LocalTime? DayEndTime { get; init; }

    [JsonPropertyName("dayStartTime")]
    public LocalTime? DayStartTime { get; init; }

    [JsonPropertyName("loggedFoodsWithServingSizes")]
    public IReadOnlyList<FoodDTO> LoggedFoodsWithServingSizes
    {
        get;
        init => field = value ?? Array.Empty<FoodDTO>();
    } = Array.Empty<FoodDTO>();

    [JsonPropertyName("mealDate")]
    public required string MealDate { get; init; }

    [JsonPropertyName("mealDetails")]
    public IReadOnlyList<MealDetailsDTO> MealDetails
    {
        get;
        init => field = value ?? Array.Empty<MealDetailsDTO>();
    } = Array.Empty<MealDetailsDTO>();
}

public sealed record ThinNutritionContentDTO
{
    [JsonPropertyName("calories")]
    public int? Calories { get; init; }

    [JsonPropertyName("caloriesPercentage")]
    public double? CaloriesPercentage { get; init; }

    [JsonPropertyName("carbs")]
    public double? Carbs { get; init; }

    [JsonPropertyName("protein")]
    public double? Protein { get; init; }

    [JsonPropertyName("fat")]
    public double? Fat { get; init; }
}

public sealed record NutritionGoalsDTO
{
    [JsonPropertyName("adjustedCalories")]
    public int? AdjustedCalories { get; init; }

    [JsonPropertyName("adjustedCarbs")]
    public double? AdjustedCarbs { get; init; }

    [JsonPropertyName("adjustedFat")]
    public double? AdjustedFat { get; init; }

    [JsonPropertyName("adjustedProtein")]
    public double? AdjustedProtein { get; init; }

    [JsonPropertyName("calories")]
    public required int Calories { get; init; }

    [JsonPropertyName("carbs")]
    public required double Carbs { get; init; }

    [JsonPropertyName("fat")]
    public required double Fat { get; init; }

    [JsonPropertyName("protein")]
    public required double Protein { get; init; }
}

public sealed record LocalTime
{
    [JsonPropertyName("hour")]
    public int? Hour { get; init; }

    [JsonPropertyName("minute")]
    public int? Minute { get; init; }

    [JsonPropertyName("nano")]
    public int? Nano { get; init; }

    [JsonPropertyName("second")]
    public int? Second { get; init; }
}

public sealed record FoodDTO
{
    [JsonPropertyName("foodImages")]
    public IReadOnlyList<FoodImageDTO> FoodImages
    {
        get;
        init => field = value ?? Array.Empty<FoodImageDTO>();
    } = Array.Empty<FoodImageDTO>();

    [JsonPropertyName("foodMetaData")]
    public required FoodMetadataDTO FoodMetaData { get; init; }

    [JsonPropertyName("isFavorite")]
    public bool? IsFavorite { get; init; }

    [JsonPropertyName("nutritionContents")]
    public required IReadOnlyList<NutritionContentDTO> NutritionContents
    {
        get;
        init => field = value ?? Array.Empty<NutritionContentDTO>();
    } = Array.Empty<NutritionContentDTO>();
}

public sealed record FoodImageDTO
{
    [JsonPropertyName("imageType")]
    public string? ImageType { get; init; }

    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; init; }
}

public sealed record FoodMetadataDTO
{
    [JsonPropertyName("brandName")]
    public string? BrandName { get; init; }

    [JsonPropertyName("customFoodType")]
    public string? CustomFoodType { get; init; }

    [JsonPropertyName("foodId")]
    public string? FoodId { get; init; }

    [JsonPropertyName("foodImageUrl")]
    public string? FoodImageUrl { get; init; }

    [JsonPropertyName("foodName")]
    public required string FoodName { get; init; }

    [JsonPropertyName("foodType")]
    public string? FoodType { get; init; }

    [JsonPropertyName("imageUuid")]
    public string? ImageUuid { get; init; }

    [JsonPropertyName("languageCode")]
    public required string LanguageCode { get; init; }

    [JsonPropertyName("regionCode")]
    public required string RegionCode { get; init; }

    [JsonPropertyName("source")]
    public string? Source { get; init; }
}

public sealed record NutritionContentDTO
{
    [JsonPropertyName("addedSugars")]
    public double? AddedSugars { get; init; }

    [JsonPropertyName("calcium")]
    public double? Calcium { get; init; }

    [JsonPropertyName("calories")]
    public required int? Calories { get; init; }

    [JsonPropertyName("carbs")]
    public double? Carbs { get; init; }

    [JsonPropertyName("cholesterol")]
    public double? Cholesterol { get; init; }

    [JsonPropertyName("fat")]
    public double? Fat { get; init; }

    [JsonPropertyName("fiber")]
    public double? Fiber { get; init; }

    [JsonPropertyName("iron")]
    public double? Iron { get; init; }

    [JsonPropertyName("monounsaturatedFat")]
    public double? MonounsaturatedFat { get; init; }

    [JsonPropertyName("numberOfUnits")]
    public required double NumberOfUnits { get; init; }

    [JsonPropertyName("polyunsaturatedFat")]
    public double? PolyunsaturatedFat { get; init; }

    [JsonPropertyName("potassium")]
    public double? Potassium { get; init; }

    [JsonPropertyName("protein")]
    public double? Protein { get; init; }

    [JsonPropertyName("saturatedFat")]
    public double? SaturatedFat { get; init; }

    [JsonPropertyName("servingId")]
    public string? ServingId { get; init; }

    [JsonPropertyName("servingUnit")]
    public required string ServingUnit { get; init; }

    [JsonPropertyName("sodium")]
    public double? Sodium { get; init; }

    [JsonPropertyName("sugar")]
    public double? Sugar { get; init; }

    [JsonPropertyName("transFat")]
    public double? TransFat { get; init; }

    [JsonPropertyName("unitHasServing")]
    public bool? UnitHasServing { get; init; }

    [JsonPropertyName("vitaminA")]
    public double? VitaminA { get; init; }

    [JsonPropertyName("vitaminC")]
    public double? VitaminC { get; init; }

    [JsonPropertyName("vitaminD")]
    public double? VitaminD { get; init; }
}

public sealed record MealDetailsDTO
{
    [JsonPropertyName("loggedFoods")]
    public IReadOnlyList<LoggedFoodDTO> LoggedFoods
    {
        get;
        init => field = value ?? Array.Empty<LoggedFoodDTO>();
    } = Array.Empty<LoggedFoodDTO>();

    [JsonPropertyName("meal")]
    public required MealDTO? Meal { get; init; }

    [JsonPropertyName("mealNutritionContent")]
    public required ThinNutritionContentDTO MealNutritionContent { get; init; }

    [JsonPropertyName("mealNutritionGoals")]
    public NutritionGoalsDTO? MealNutritionGoals { get; init; }
}

public sealed record LoggedFoodDTO
{
    [JsonPropertyName("customMealId")]
    public long? CustomMealId { get; init; }

    [JsonPropertyName("foodImages")]
    public IReadOnlyList<FoodImageDTO> FoodImages
    {
        get;
        init => field = value ?? Array.Empty<FoodImageDTO>();
    } = Array.Empty<FoodImageDTO>();

    [JsonPropertyName("foodInactive")]
    public bool? FoodInactive { get; init; }

    [JsonPropertyName("foodMetaData")]
    public FoodMetadataDTO? FoodMetaData { get; init; }

    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("isFavorite")]
    public bool? IsFavorite { get; init; }

    [JsonPropertyName("logCategory")]
    public string? LogCategory { get; init; }

    [JsonPropertyName("logId")]
    public string? LogId { get; init; }

    [JsonPropertyName("logSource")]
    public string? LogSource { get; init; }

    [JsonPropertyName("logTimestamp")]
    public DateTimeOffset? LogTimestamp { get; init; }

    [JsonPropertyName("mealDateTimeWithOffset")]
    public DateTimeOffset? MealDateTimeWithOffset { get; init; }

    [JsonPropertyName("mealId")]
    public long? MealId { get; init; }

    [JsonPropertyName("mealTime")]
    public TimeOnly? MealTime { get; init; }

    [JsonPropertyName("nutritionContent")]
    public required NutritionContentDTO NutritionContent { get; init; }

    [JsonPropertyName("servingQty")]
    public required double ServingQty { get; init; }

    [JsonPropertyName("type")]
    public required string Type { get; init; }
}

public sealed record MealDTO
{
    [JsonPropertyName("defaultMealName")]
    public string? DefaultMealName { get; init; }

    [JsonPropertyName("displayOrder")]
    public int? DisplayOrder { get; init; }

    [JsonPropertyName("endTime")]
    public LocalTime? EndTime { get; init; }

    [JsonPropertyName("goals")]
    public NutritionGoalsDTO? Goals { get; init; }

    [JsonPropertyName("mealId")]
    public long? MealId { get; init; }

    [JsonPropertyName("mealIndex")]
    public int? MealIndex { get; init; }

    [JsonPropertyName("mealName")]
    public required string MealName { get; init; }

    [JsonPropertyName("startTime")]
    public LocalTime? StartTime { get; init; }

    [JsonPropertyName("translated")]
    public bool? Translated { get; init; }
}

public sealed record FitnessAgeDTO
{
    [JsonPropertyName("chronologicalAge")]
    public int? ChronologicalAge { get; init; }

    [JsonPropertyName("fitnessAge")]
    public double? FitnessAge { get; init; }

    [JsonPropertyName("achievableFitnessAge")]
    public double? AchievableFitnessAge { get; init; }

    [JsonPropertyName("previousFitnessAge")]
    public double? PreviousFitnessAge { get; init; }

    [JsonPropertyName("components")]
    public IReadOnlyDictionary<string, FitnessAgeComponent>? Components { get; init; }

    [JsonPropertyName("lastUpdated")]
    public string? LastUpdated { get; init; }

    [JsonPropertyName("invalidReason")]
    public string? InvalidReason { get; init; }
}

public sealed record FitnessAgeComponent
{
    [JsonPropertyName("value")]
    public double? Value { get; init; }

    [JsonPropertyName("targetValue")]
    public double? TargetValue { get; init; }

    [JsonPropertyName("improvementValue")]
    public double? ImprovementValue { get; init; }

    [JsonPropertyName("potentialAge")]
    public double? PotentialAge { get; init; }

    [JsonPropertyName("priority")]
    public double? Priority { get; init; }

    [JsonPropertyName("stale")]
    public bool? Stale { get; init; }

    [JsonPropertyName("staleInputs")]
    public IReadOnlyList<string> StaleInputs
    {
        get;
        init => field = value ?? Array.Empty<string>();
    } = Array.Empty<string>();

    [JsonPropertyName("lastMeasurementDate")]
    public string? LastMeasurementDate { get; init; }

    [JsonPropertyName("numOfWeeksForIm")]
    public int? NumOfWeeksForIm { get; init; }
}

// The schema leaves cells unstructured. Preserve row positions even when a readings array contains null rows.
file static class WellnessRows
{
    internal static IReadOnlyList<IReadOnlyList<JsonElement>> Normalize(IReadOnlyList<IReadOnlyList<JsonElement>>? rows)
    {
        if (rows is null)
        {
            return Array.Empty<IReadOnlyList<JsonElement>>();
        }

        return rows.Any(row => row is null)
            ? rows.Select(row => row ?? Array.Empty<JsonElement>()).ToArray()
            : rows;
    }
}
