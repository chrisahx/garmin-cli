using System.Text.Json.Serialization;

namespace Garmin.Core.Models;

/// <summary>A weight measurement with local and GMT times in epoch milliseconds.</summary>
public sealed record DateWeightDTO
{
    [JsonPropertyName("date")]
    public double? Date { get; init; }

    [JsonPropertyName("calendarDate")]
    public string? CalendarDate { get; init; }

    [JsonPropertyName("weight")]
    public double? Weight { get; init; }

    [JsonPropertyName("bmi")]
    public double? Bmi { get; init; }

    [JsonPropertyName("bodyFat")]
    public double? BodyFat { get; init; }

    [JsonPropertyName("bodyWater")]
    public double? BodyWater { get; init; }

    [JsonPropertyName("boneMass")]
    public int? BoneMass { get; init; }

    [JsonPropertyName("muscleMass")]
    public int? MuscleMass { get; init; }

    [JsonPropertyName("physiqueRating")]
    public int? PhysiqueRating { get; init; }

    [JsonPropertyName("visceralFat")]
    public int? VisceralFat { get; init; }

    [JsonPropertyName("metabolicAge")]
    public double? MetabolicAge { get; init; }

    [JsonPropertyName("timestampGMT")]
    public double? TimestampGmt { get; init; }

    [JsonPropertyName("weightDelta")]
    public double? WeightDelta { get; init; }
}

public sealed record WeightRangeDTO
{
    [JsonPropertyName("dailyWeightSummaries")]
    public IReadOnlyList<DailyWeightSummary>? DailyWeightSummaries { get; init; }

    [JsonPropertyName("totalAverage")]
    public WeightAverageDTO? TotalAverage { get; init; }

    [JsonPropertyName("previousDateWeight")]
    public DateWeightDTO? PreviousDateWeight { get; init; }

    [JsonPropertyName("nextDateWeight")]
    public DateWeightDTO? NextDateWeight { get; init; }
}

public sealed record DailyWeightSummary
{
    [JsonPropertyName("summaryDate")]
    public string? SummaryDate { get; init; }

    [JsonPropertyName("numOfWeightEntries")]
    public int? NumOfWeightEntries { get; init; }

    [JsonPropertyName("minWeight")]
    public double? MinWeight { get; init; }

    [JsonPropertyName("maxWeight")]
    public double? MaxWeight { get; init; }

    [JsonPropertyName("latestWeight")]
    public DateWeightDTO? LatestWeight { get; init; }

    [JsonPropertyName("allWeightMetrics")]
    public IReadOnlyList<DateWeightDTO>? AllWeightMetrics { get; init; }
}

public sealed record WeightAverageDTO
{
    [JsonPropertyName("from")]
    public double? From { get; init; }

    [JsonPropertyName("until")]
    public double? Until { get; init; }

    [JsonPropertyName("weight")]
    public double? Weight { get; init; }

    [JsonPropertyName("bmi")]
    public double? Bmi { get; init; }

    [JsonPropertyName("bodyFat")]
    public double? BodyFat { get; init; }

    [JsonPropertyName("bodyWater")]
    public double? BodyWater { get; init; }

    [JsonPropertyName("boneMass")]
    public int? BoneMass { get; init; }

    [JsonPropertyName("muscleMass")]
    public int? MuscleMass { get; init; }

    [JsonPropertyName("physiqueRating")]
    public int? PhysiqueRating { get; init; }

    [JsonPropertyName("visceralFat")]
    public int? VisceralFat { get; init; }

    [JsonPropertyName("metabolicAge")]
    public double? MetabolicAge { get; init; }
}

public sealed record UserGoalsRangeDTO
{
    [JsonPropertyName("userGoals")]
    public IReadOnlyList<UserGoalDTO>? UserGoals { get; init; }

    [JsonPropertyName("userGoalRanges")]
    public IReadOnlyList<UserGoalHighLowRangeDTO>? UserGoalRanges { get; init; }
}

public sealed record UserGoalDTO
{
    [JsonPropertyName("userGoalCategory")]
    public string? UserGoalCategory { get; init; }

    [JsonPropertyName("userGoalType")]
    public string? UserGoalType { get; init; }

    [JsonPropertyName("startDate")]
    public ConnectDate? StartDate { get; init; }

    [JsonPropertyName("endDate")]
    public ConnectDate? EndDate { get; init; }

    [JsonPropertyName("goalName")]
    public string? GoalName { get; init; }

    [JsonPropertyName("goalValue")]
    public double? GoalValue { get; init; }

    [JsonPropertyName("updateDate")]
    public ConnectDate? UpdateDate { get; init; }

    [JsonPropertyName("createDate")]
    public ConnectTimestamp? CreateDate { get; init; }

    [JsonPropertyName("trackingPeriodType")]
    public string? TrackingPeriodType { get; init; }
}

public sealed record UserGoalHighLowRangeDTO
{
    [JsonPropertyName("userGoalCategory")]
    public string? UserGoalCategory { get; init; }

    [JsonPropertyName("userGoalType")]
    public string? UserGoalType { get; init; }

    [JsonPropertyName("startDate")]
    public ConnectDate? StartDate { get; init; }

    [JsonPropertyName("endDate")]
    public ConnectDate? EndDate { get; init; }

    [JsonPropertyName("lowWeightGoalInGrams")]
    public double? LowWeightGoalInGrams { get; init; }

    [JsonPropertyName("highWeightGoalInGrams")]
    public double? HighWeightGoalInGrams { get; init; }

    [JsonPropertyName("weekNum")]
    public int? WeekNum { get; init; }

    [JsonPropertyName("trackingPeriodType")]
    public string? TrackingPeriodType { get; init; }
}

public sealed record HeartRateZonesDTO
{
    [JsonPropertyName("trainingMethod")]
    public string? TrainingMethod { get; init; }

    [JsonPropertyName("restingHeartRateUsed")]
    public int? RestingHeartRateUsed { get; init; }

    [JsonPropertyName("lactateThresholdHeartRateUsed")]
    public int? LactateThresholdHeartRateUsed { get; init; }

    [JsonPropertyName("zone1Floor")]
    public int? Zone1Floor { get; init; }

    [JsonPropertyName("zone2Floor")]
    public int? Zone2Floor { get; init; }

    [JsonPropertyName("zone3Floor")]
    public int? Zone3Floor { get; init; }

    [JsonPropertyName("zone4Floor")]
    public int? Zone4Floor { get; init; }

    [JsonPropertyName("zone5Floor")]
    public int? Zone5Floor { get; init; }

    [JsonPropertyName("maxHeartRateUsed")]
    public int? MaxHeartRateUsed { get; init; }

    [JsonPropertyName("restingHrAutoUpdateUsed")]
    public bool? RestingHrAutoUpdateUsed { get; init; }

    [JsonPropertyName("sport")]
    public string? Sport { get; init; }
}

public sealed record MaxMetDTO
{
    [JsonPropertyName("generic")]
    public VO2MaxDTO? Generic { get; init; }

    [JsonPropertyName("cycling")]
    public VO2MaxDTO? Cycling { get; init; }

    [JsonPropertyName("rowing")]
    public VO2MaxDTO? Rowing { get; init; }
}

public sealed record VO2MaxDTO
{
    [JsonPropertyName("calendarDate")]
    public string? CalendarDate { get; init; }

    [JsonPropertyName("vo2MaxPreciseValue")]
    public double? Vo2MaxPreciseValue { get; init; }

    [JsonPropertyName("vo2MaxValue")]
    public double? Vo2MaxValue { get; init; }
}
