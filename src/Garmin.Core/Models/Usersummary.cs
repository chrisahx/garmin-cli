using System.Text.Json.Serialization;

namespace Garmin.Core.Models;

public sealed record StepsDailyStat
{
    [JsonPropertyName("calendarDate")]
    public DateOnly? CalendarDate { get; init; }

    [JsonPropertyName("totalSteps")]
    public int? TotalSteps { get; init; }

    [JsonPropertyName("totalDistance")]
    public int? TotalDistance { get; init; }

    [JsonPropertyName("stepGoal")]
    public int? StepGoal { get; init; }
}

public sealed record MultiValueWellnessChartItem
{
    [JsonPropertyName("calendarDate")]
    public DateOnly? CalendarDate { get; init; }

    [JsonPropertyName("values")]
    public IReadOnlyDictionary<string, double>? Values { get; init; }
}

public sealed record UserDailyHydration
{
    [JsonPropertyName("calendarDate")]
    public DateOnly? CalendarDate { get; init; }

    [JsonPropertyName("valueInML")]
    public double? ValueInMl { get; init; }

    [JsonPropertyName("goalInML")]
    public double? GoalInMl { get; init; }
}

public sealed record UserDailySummary
{
    [JsonPropertyName("userProfileId")]
    public long? UserProfileId { get; init; }

    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("totalKilocalories")]
    public double? TotalKilocalories { get; init; }

    [JsonPropertyName("activeKilocalories")]
    public double? ActiveKilocalories { get; init; }

    [JsonPropertyName("bmrKilocalories")]
    public double? BmrKilocalories { get; init; }

    [JsonPropertyName("consumedKilocalories")]
    public double? ConsumedKilocalories { get; init; }

    [JsonPropertyName("remainingKilocalories")]
    public double? RemainingKilocalories { get; init; }

    [JsonPropertyName("totalSteps")]
    public int? TotalSteps { get; init; }

    [JsonPropertyName("netCalorieGoal")]
    public int? NetCalorieGoal { get; init; }

    [JsonPropertyName("totalDistanceMeters")]
    public int? TotalDistanceMeters { get; init; }

    [JsonPropertyName("wellnessDistanceMeters")]
    public int? WellnessDistanceMeters { get; init; }

    [JsonPropertyName("userDailySummaryId")]
    public long? UserDailySummaryId { get; init; }

    [JsonPropertyName("calendarDate")]
    public DateOnly? CalendarDate { get; init; }

    [JsonPropertyName("uuid")]
    public string? Uuid { get; init; }

    [JsonPropertyName("dailyStepGoal")]
    public int? DailyStepGoal { get; init; }

    [JsonPropertyName("dailyPushesGoal")]
    public int? DailyPushesGoal { get; init; }

    [JsonPropertyName("totalPushDistance")]
    public int? TotalPushDistance { get; init; }

    [JsonPropertyName("totalPushes")]
    public int? TotalPushes { get; init; }

    [JsonPropertyName("wellnessStartTimeGmt")]
    public DateTimeOffset? WellnessStartTimeGmt { get; init; }

    [JsonPropertyName("wellnessStartTimeLocal")]
    public DateTimeOffset? WellnessStartTimeLocal { get; init; }

    [JsonPropertyName("wellnessEndTimeGmt")]
    public DateTimeOffset? WellnessEndTimeGmt { get; init; }

    [JsonPropertyName("wellnessEndTimeLocal")]
    public DateTimeOffset? WellnessEndTimeLocal { get; init; }

    [JsonPropertyName("durationInMilliseconds")]
    public long? DurationInMilliseconds { get; init; }

    [JsonPropertyName("wellnessDescription")]
    public string? WellnessDescription { get; init; }

    [JsonPropertyName("highlyActiveSeconds")]
    public int? HighlyActiveSeconds { get; init; }

    [JsonPropertyName("activeSeconds")]
    public int? ActiveSeconds { get; init; }

    [JsonPropertyName("sedentarySeconds")]
    public int? SedentarySeconds { get; init; }

    [JsonPropertyName("sleepingSeconds")]
    public int? SleepingSeconds { get; init; }

    [JsonPropertyName("includesWellnessData")]
    public bool? IncludesWellnessData { get; init; }

    [JsonPropertyName("includesActivityData")]
    public bool? IncludesActivityData { get; init; }

    [JsonPropertyName("includesCalorieConsumedData")]
    public bool? IncludesCalorieConsumedData { get; init; }

    [JsonPropertyName("moderateIntensityMinutes")]
    public int? ModerateIntensityMinutes { get; init; }

    [JsonPropertyName("vigorousIntensityMinutes")]
    public int? VigorousIntensityMinutes { get; init; }

    [JsonPropertyName("floorsAscendedInMeters")]
    public double? FloorsAscendedInMeters { get; init; }

    [JsonPropertyName("floorsDescendedInMeters")]
    public double? FloorsDescendedInMeters { get; init; }

    [JsonPropertyName("floorsAscended")]
    public double? FloorsAscended { get; init; }

    [JsonPropertyName("floorsDescended")]
    public double? FloorsDescended { get; init; }

    [JsonPropertyName("intensityMinutesGoal")]
    public int? IntensityMinutesGoal { get; init; }

    [JsonPropertyName("userFloorsAscendedGoal")]
    public int? UserFloorsAscendedGoal { get; init; }

    [JsonPropertyName("minHeartRate")]
    public int? MinHeartRate { get; init; }

    [JsonPropertyName("maxHeartRate")]
    public int? MaxHeartRate { get; init; }

    [JsonPropertyName("restingHeartRate")]
    public int? RestingHeartRate { get; init; }

    [JsonPropertyName("lastSevenDaysAvgRestingHeartRate")]
    public int? LastSevenDaysAvgRestingHeartRate { get; init; }

    [JsonPropertyName("source")]
    public string? Source { get; init; }

    [JsonPropertyName("averageStressLevel")]
    public int? AverageStressLevel { get; init; }

    [JsonPropertyName("maxStressLevel")]
    public int? MaxStressLevel { get; init; }

    [JsonPropertyName("stressDuration")]
    public int? StressDuration { get; init; }

    [JsonPropertyName("restStressDuration")]
    public int? RestStressDuration { get; init; }

    [JsonPropertyName("activityStressDuration")]
    public int? ActivityStressDuration { get; init; }

    [JsonPropertyName("uncategorizedStressDuration")]
    public int? UncategorizedStressDuration { get; init; }

    [JsonPropertyName("totalStressDuration")]
    public int? TotalStressDuration { get; init; }

    [JsonPropertyName("lowStressDuration")]
    public int? LowStressDuration { get; init; }

    [JsonPropertyName("mediumStressDuration")]
    public int? MediumStressDuration { get; init; }

    [JsonPropertyName("highStressDuration")]
    public int? HighStressDuration { get; init; }

    [JsonPropertyName("stressPercentage")]
    public double? StressPercentage { get; init; }

    [JsonPropertyName("restStressPercentage")]
    public double? RestStressPercentage { get; init; }

    [JsonPropertyName("activityStressPercentage")]
    public double? ActivityStressPercentage { get; init; }

    [JsonPropertyName("uncategorizedStressPercentage")]
    public double? UncategorizedStressPercentage { get; init; }

    [JsonPropertyName("lowStressPercentage")]
    public double? LowStressPercentage { get; init; }

    [JsonPropertyName("mediumStressPercentage")]
    public double? MediumStressPercentage { get; init; }

    [JsonPropertyName("highStressPercentage")]
    public double? HighStressPercentage { get; init; }

    [JsonPropertyName("stressQualifier")]
    public string? StressQualifier { get; init; }

    [JsonPropertyName("measurableAwakeDuration")]
    public int? MeasurableAwakeDuration { get; init; }

    [JsonPropertyName("measurableAsleepDuration")]
    public int? MeasurableAsleepDuration { get; init; }

    [JsonPropertyName("lastSyncTimestampGMT")]
    public DateTimeOffset? LastSyncTimestampGmt { get; init; }

    [JsonPropertyName("minAvgHeartRate")]
    public int? MinAvgHeartRate { get; init; }

    [JsonPropertyName("maxAvgHeartRate")]
    public int? MaxAvgHeartRate { get; init; }

    [JsonPropertyName("bodyBatteryChargedValue")]
    public int? BodyBatteryChargedValue { get; init; }

    [JsonPropertyName("bodyBatteryDrainedValue")]
    public int? BodyBatteryDrainedValue { get; init; }

    [JsonPropertyName("bodyBatteryHighestValue")]
    public int? BodyBatteryHighestValue { get; init; }

    [JsonPropertyName("bodyBatteryLowestValue")]
    public int? BodyBatteryLowestValue { get; init; }

    [JsonPropertyName("bodyBatteryMostRecentValue")]
    public int? BodyBatteryMostRecentValue { get; init; }

    [JsonPropertyName("bodyBatteryDuringSleep")]
    public int? BodyBatteryDuringSleep { get; init; }

    [JsonPropertyName("bodyBatteryAtWakeTime")]
    public int? BodyBatteryAtWakeTime { get; init; }

    [JsonPropertyName("bodyBatteryVersion")]
    public double? BodyBatteryVersion { get; init; }

    [JsonPropertyName("abnormalHeartRateAlertsCount")]
    public int? AbnormalHeartRateAlertsCount { get; init; }

    [JsonPropertyName("averageSpo2")]
    public double? AverageSpo2 { get; init; }

    [JsonPropertyName("lowestSpo2")]
    public int? LowestSpo2 { get; init; }

    [JsonPropertyName("latestSpo2")]
    public int? LatestSpo2 { get; init; }

    [JsonPropertyName("latestSpo2ReadingTimeGmt")]
    public DateTimeOffset? LatestSpo2ReadingTimeGmt { get; init; }

    [JsonPropertyName("latestSpo2ReadingTimeLocal")]
    public DateTimeOffset? LatestSpo2ReadingTimeLocal { get; init; }

    [JsonPropertyName("averageMonitoringEnvironmentAltitude")]
    public double? AverageMonitoringEnvironmentAltitude { get; init; }

    [JsonPropertyName("bodyBatteryDynamicFeedbackEvent")]
    public BodyBatteryDynamicFeedbackEventDTO? BodyBatteryDynamicFeedbackEvent { get; init; }

    [JsonPropertyName("endOfDayBodyBatteryDynamicFeedbackEvent")]
    public BodyBatteryDynamicFeedbackEventDTO? EndOfDayBodyBatteryDynamicFeedbackEvent { get; init; }

    [JsonPropertyName("bodyBatteryActivityEventList")]
    public IReadOnlyList<BodyBatteryActivityEventDTO>? BodyBatteryActivityEventList { get; init; }

    [JsonPropertyName("isJetLagDay")]
    public bool? IsJetLagDay { get; init; }

    [JsonPropertyName("jetLagTripName")]
    public string? JetLagTripName { get; init; }

    [JsonPropertyName("hydrationValueInML")]
    public double? HydrationValueInMl { get; init; }

    [JsonPropertyName("hydrationGoalInML")]
    public double? HydrationGoalInMl { get; init; }

    [JsonPropertyName("avgWakingRespirationValue")]
    public double? AvgWakingRespirationValue { get; init; }

    [JsonPropertyName("highestRespirationValue")]
    public double? HighestRespirationValue { get; init; }

    [JsonPropertyName("lowestRespirationValue")]
    public double? LowestRespirationValue { get; init; }

    [JsonPropertyName("latestRespirationValue")]
    public double? LatestRespirationValue { get; init; }

    [JsonPropertyName("latestRespirationTimeGMT")]
    public DateTimeOffset? LatestRespirationTimeGmt { get; init; }

    [JsonPropertyName("respirationAlgorithmVersion")]
    public int? RespirationAlgorithmVersion { get; init; }
}

public sealed record UserDailySummariesV2
{
    [JsonPropertyName("data")]
    public IReadOnlyList<UserDailySummaryV2>? Data { get; init; }
}

public sealed record UserDailySummaryV2
{
    [JsonPropertyName("uuid")]
    public Guid? Uuid { get; init; }

    [JsonPropertyName("userProfilePk")]
    public long? UserProfilePk { get; init; }

    [JsonPropertyName("calendarDate")]
    public DateOnly? CalendarDate { get; init; }

    [JsonPropertyName("source")]
    public string? Source { get; init; }

    [JsonPropertyName("includesWellnessData")]
    public bool? IncludesWellnessData { get; init; }

    [JsonPropertyName("includesActivityData")]
    public bool? IncludesActivityData { get; init; }

    [JsonPropertyName("wellnessChronology")]
    public WellnessChronologyV2? WellnessChronology { get; init; }

    [JsonPropertyName("movement")]
    public MovementV2? Movement { get; init; }

    [JsonPropertyName("calories")]
    public CaloriesV2? Calories { get; init; }

    [JsonPropertyName("heartRate")]
    public HeartRateV2? HeartRate { get; init; }

    [JsonPropertyName("intensityMinutes")]
    public IntensityMinutesV2? IntensityMinutes { get; init; }

    [JsonPropertyName("stress")]
    public StressV2? Stress { get; init; }

    [JsonPropertyName("bodyBattery")]
    public BodyBatteryV2? BodyBattery { get; init; }

    [JsonPropertyName("hydration")]
    public HydrationV2? Hydration { get; init; }

    [JsonPropertyName("respiration")]
    public RespirationV2? Respiration { get; init; }

    [JsonPropertyName("pulseOx")]
    public PulseOxV2? PulseOx { get; init; }

    [JsonPropertyName("jetLag")]
    public JetLagV2? JetLag { get; init; }
}

public sealed record WellnessChronologyV2
{
    [JsonPropertyName("startTimestampGmt")]
    public DateTimeOffset? StartTimestampGmt { get; init; }

    [JsonPropertyName("startTimestampLocal")]
    public DateTimeOffset? StartTimestampLocal { get; init; }

    [JsonPropertyName("endTimestampGmt")]
    public DateTimeOffset? EndTimestampGmt { get; init; }

    [JsonPropertyName("endTimestampLocal")]
    public DateTimeOffset? EndTimestampLocal { get; init; }

    [JsonPropertyName("totalDurationInMillis")]
    public int? TotalDurationInMillis { get; init; }
}

public sealed record MovementV2
{
    [JsonPropertyName("steps")]
    public MovementValueV2? Steps { get; init; }

    [JsonPropertyName("pushes")]
    public MovementValueV2? Pushes { get; init; }

    [JsonPropertyName("floorsAscended")]
    public MovementValueV2? FloorsAscended { get; init; }

    [JsonPropertyName("floorsDescended")]
    public MovementValueV2? FloorsDescended { get; init; }
}

public sealed record CaloriesV2
{
    [JsonPropertyName("burnedResting")]
    public int? BurnedResting { get; init; }

    [JsonPropertyName("burnedActive")]
    public int? BurnedActive { get; init; }

    [JsonPropertyName("burnedTotal")]
    public int? BurnedTotal { get; init; }

    [JsonPropertyName("consumedGoal")]
    public int? ConsumedGoal { get; init; }

    [JsonPropertyName("consumedValue")]
    public int? ConsumedValue { get; init; }

    [JsonPropertyName("consumedRemaining")]
    public int? ConsumedRemaining { get; init; }
}

public sealed record HeartRateV2
{
    [JsonPropertyName("minValue")]
    public int? MinValue { get; init; }

    [JsonPropertyName("maxValue")]
    public int? MaxValue { get; init; }

    [JsonPropertyName("restingValue")]
    public int? RestingValue { get; init; }

    [JsonPropertyName("alertCount")]
    public int? AlertCount { get; init; }
}

public sealed record IntensityMinutesV2
{
    [JsonPropertyName("goal")]
    public int? Goal { get; init; }

    [JsonPropertyName("moderate")]
    public int? Moderate { get; init; }

    [JsonPropertyName("vigorous")]
    public int? Vigorous { get; init; }
}

public sealed record StressV2
{
    [JsonPropertyName("avgLevel")]
    public int? AvgLevel { get; init; }

    [JsonPropertyName("maxLevel")]
    public int? MaxLevel { get; init; }

    [JsonPropertyName("restProportion")]
    public double? RestProportion { get; init; }

    [JsonPropertyName("activityProportion")]
    public double? ActivityProportion { get; init; }

    [JsonPropertyName("uncategorizedProportion")]
    public double? UncategorizedProportion { get; init; }

    [JsonPropertyName("lowStressProportion")]
    public double? LowStressProportion { get; init; }

    [JsonPropertyName("mediumStressProportion")]
    public double? MediumStressProportion { get; init; }

    [JsonPropertyName("highStressProportion")]
    public double? HighStressProportion { get; init; }

    [JsonPropertyName("qualifier")]
    public string? Qualifier { get; init; }

    [JsonPropertyName("totalDurationInMillis")]
    public int? TotalDurationInMillis { get; init; }

    [JsonPropertyName("restDurationInMillis")]
    public int? RestDurationInMillis { get; init; }

    [JsonPropertyName("activityDurationInMillis")]
    public int? ActivityDurationInMillis { get; init; }

    [JsonPropertyName("uncategorizedDurationInMillis")]
    public int? UncategorizedDurationInMillis { get; init; }

    [JsonPropertyName("lowStressDurationInMillis")]
    public int? LowStressDurationInMillis { get; init; }

    [JsonPropertyName("mediumStressDurationInMillis")]
    public int? MediumStressDurationInMillis { get; init; }

    [JsonPropertyName("highStressDurationInMillis")]
    public int? HighStressDurationInMillis { get; init; }
}

public sealed record BodyBatteryV2
{
    [JsonPropertyName("minValue")]
    public int? MinValue { get; init; }

    [JsonPropertyName("maxValue")]
    public int? MaxValue { get; init; }

    [JsonPropertyName("chargedValue")]
    public int? ChargedValue { get; init; }

    [JsonPropertyName("drainedValue")]
    public int? DrainedValue { get; init; }

    [JsonPropertyName("latestValue")]
    public int? LatestValue { get; init; }

    [JsonPropertyName("endOfDayValue")]
    public int? EndOfDayValue { get; init; }

    [JsonPropertyName("featureVersion")]
    public string? FeatureVersion { get; init; }

    [JsonPropertyName("dynamicFeedbackEvent")]
    public BodyBatteryDynamicFeedbackEventDTO? DynamicFeedbackEvent { get; init; }

    [JsonPropertyName("endOfDayDynamicFeedbackEvent")]
    public BodyBatteryDynamicFeedbackEventDTO? EndOfDayDynamicFeedbackEvent { get; init; }

    [JsonPropertyName("activityEvents")]
    public IReadOnlyList<BodyBatteryActivityEventV2>? ActivityEvents { get; init; }
}

public sealed record HydrationV2
{
    [JsonPropertyName("goalInMl")]
    public int? GoalInMl { get; init; }

    [JsonPropertyName("goalInFractionalMl")]
    public double? GoalInFractionalMl { get; init; }

    [JsonPropertyName("consumedInFractionalMl")]
    public double? ConsumedInFractionalMl { get; init; }
}

public sealed record RespirationV2
{
    [JsonPropertyName("avgValue")]
    public int? AvgValue { get; init; }

    [JsonPropertyName("maxValue")]
    public int? MaxValue { get; init; }

    [JsonPropertyName("minValue")]
    public int? MinValue { get; init; }

    [JsonPropertyName("latestValue")]
    public int? LatestValue { get; init; }

    [JsonPropertyName("latestTimestampGmt")]
    public DateTimeOffset? LatestTimestampGmt { get; init; }

    [JsonPropertyName("algorithmVersion")]
    public int? AlgorithmVersion { get; init; }
}

public sealed record PulseOxV2
{
    [JsonPropertyName("avgValue")]
    public int? AvgValue { get; init; }

    [JsonPropertyName("minValue")]
    public int? MinValue { get; init; }

    [JsonPropertyName("latestValue")]
    public int? LatestValue { get; init; }

    [JsonPropertyName("latestTimestampGmt")]
    public DateTimeOffset? LatestTimestampGmt { get; init; }

    [JsonPropertyName("latestTimestampLocal")]
    public DateTimeOffset? LatestTimestampLocal { get; init; }

    [JsonPropertyName("avgAltitudeInMeters")]
    public double? AvgAltitudeInMeters { get; init; }
}

public sealed record JetLagV2
{
    [JsonPropertyName("tripName")]
    public string? TripName { get; init; }
}

public sealed record MovementValueV2
{
    [JsonPropertyName("goal")]
    public int? Goal { get; init; }

    [JsonPropertyName("value")]
    public int? Value { get; init; }

    [JsonPropertyName("distanceInMeters")]
    public double? DistanceInMeters { get; init; }
}

public sealed record BodyBatteryActivityEventV2
{
    [JsonPropertyName("eventType")]
    public string? EventType { get; init; }

    [JsonPropertyName("eventStartTimeGmt")]
    public DateTimeOffset? EventStartTimeGmt { get; init; }

    [JsonPropertyName("eventStartTimeLocal")]
    public DateTimeOffset? EventStartTimeLocal { get; init; }

    [JsonPropertyName("bodyBatteryImpact")]
    public int? BodyBatteryImpact { get; init; }

    [JsonPropertyName("feedbackType")]
    public string? FeedbackType { get; init; }

    [JsonPropertyName("shortFeedback")]
    public string? ShortFeedback { get; init; }

    [JsonPropertyName("deviceId")]
    public long? DeviceId { get; init; }

    [JsonPropertyName("activityName")]
    public string? ActivityName { get; init; }

    [JsonPropertyName("activityType")]
    public string? ActivityType { get; init; }

    [JsonPropertyName("activityId")]
    public long? ActivityId { get; init; }

    [JsonPropertyName("durationInMillis")]
    public int? DurationInMillis { get; init; }
}
