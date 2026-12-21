using System.Text.Json.Serialization;

namespace Garmin.Core.Models;

// Schemas owned by the women's health + user profile domain (task T006).
// Property names and JSON names are taken verbatim from the Garmin Personal API
// OpenAPI 3.0.1 spec; every property carries an explicit [JsonPropertyName]
// (decision D006). All properties are optional in the spec, so all are nullable.

/// <summary>Detailed menstrual cycle information for a single calendar day.</summary>
public sealed record DetailedMenstrualCycleDayDTO
{
    [JsonPropertyName("dayLog")]
    public DailyMenstrualCycleLogDTO? DayLog { get; init; }

    [JsonPropertyName("daySummary")]
    public MenstrualCycleSummaryDTO? DaySummary { get; init; }

    [JsonPropertyName("weightGoals")]
    public WeightGoalRangeDTO? WeightGoals { get; init; }
}

/// <summary>The user's logged menstrual cycle data for a single day.</summary>
public sealed record DailyMenstrualCycleLogDTO
{
    [JsonPropertyName("babyMovements")]
    public IReadOnlyList<BabyMovementDTO>? BabyMovements { get; init; }

    [JsonPropertyName("calendarDate")]
    public ConnectDate? CalendarDate { get; init; }

    [JsonPropertyName("discharge")]
    public IReadOnlyList<string>? Discharge { get; init; }

    [JsonPropertyName("flow")]
    public string? Flow { get; init; }

    [JsonPropertyName("hasBabyMovement")]
    public bool? HasBabyMovement { get; init; }

    [JsonPropertyName("hasGlucoseLog")]
    public bool? HasGlucoseLog { get; init; }

    [JsonPropertyName("moods")]
    public IReadOnlyList<string>? Moods { get; init; }

    [JsonPropertyName("notes")]
    public string? Notes { get; init; }

    [JsonPropertyName("ovulationDay")]
    public bool? OvulationDay { get; init; }

    [JsonPropertyName("reportTimestamp")]
    public ConnectTimestamp? ReportTimestamp { get; init; }

    [JsonPropertyName("sexDrive")]
    public string? SexDrive { get; init; }

    [JsonPropertyName("sexualActivity")]
    public string? SexualActivity { get; init; }

    [JsonPropertyName("symptoms")]
    public IReadOnlyList<string>? Symptoms { get; init; }

    [JsonPropertyName("userProfilePk")]
    public long? UserProfilePk { get; init; }
}

/// <summary>A recorded baby movement (kick count) event.</summary>
public sealed record BabyMovementDTO
{
    [JsonPropertyName("count")]
    public int? Count { get; init; }

    [JsonPropertyName("duration")]
    public int? Duration { get; init; }

    [JsonPropertyName("movementType")]
    public string? MovementType { get; init; }

    [JsonPropertyName("startTimestamp")]
    public ConnectTimestamp? StartTimestamp { get; init; }
}

/// <summary>Summary of the user's menstrual cycle for a calendar date.</summary>
public sealed record MenstrualCycleSummaryDTO
{
    [JsonPropertyName("analysis")]
    public MenstrualCycleAnalysisDTO? Analysis { get; init; }

    [JsonPropertyName("currentPhase")]
    public int? CurrentPhase { get; init; }

    [JsonPropertyName("cycleType")]
    public string? CycleType { get; init; }

    [JsonPropertyName("dayInCycle")]
    public int? DayInCycle { get; init; }

    [JsonPropertyName("daysUntilNextPhase")]
    public int? DaysUntilNextPhase { get; init; }

    [JsonPropertyName("deliveryDate")]
    public ConnectDate? DeliveryDate { get; init; }

    [JsonPropertyName("dueDate")]
    public ConnectDate? DueDate { get; init; }

    [JsonPropertyName("educationContentMod")]
    public int? EducationContentMod { get; init; }

    [JsonPropertyName("endDate")]
    public ConnectDate? EndDate { get; init; }

    [JsonPropertyName("feedbackPhrase")]
    public string? FeedbackPhrase { get; init; }

    [JsonPropertyName("fertileWindowStart")]
    public int? FertileWindowStart { get; init; }

    [JsonPropertyName("isSkinTempMct")]
    public bool? IsSkinTempMct { get; init; }

    [JsonPropertyName("lengthOfCurrentPhase")]
    public int? LengthOfCurrentPhase { get; init; }

    [JsonPropertyName("lengthOfFertileWindow")]
    public int? LengthOfFertileWindow { get; init; }

    [JsonPropertyName("lutealPhaseStart")]
    public int? LutealPhaseStart { get; init; }

    [JsonPropertyName("numberOfWeek")]
    public int? NumberOfWeek { get; init; }

    [JsonPropertyName("overlapCycleList")]
    public IReadOnlyList<OverlapCycle>? OverlapCycleList { get; init; }

    [JsonPropertyName("periodLength")]
    public int? PeriodLength { get; init; }

    [JsonPropertyName("predictedCycle")]
    public bool? PredictedCycle { get; init; }

    [JsonPropertyName("predictedCycleLength")]
    public int? PredictedCycleLength { get; init; }

    [JsonPropertyName("predictedOvulationDate")]
    public ConnectDate? PredictedOvulationDate { get; init; }

    [JsonPropertyName("pregnancyCycle")]
    public bool? PregnancyCycle { get; init; }

    [JsonPropertyName("startDate")]
    public ConnectDate? StartDate { get; init; }
}

/// <summary>Menstrual cycle analysis data provided by the Firstbeat algorithm.</summary>
public sealed record MenstrualCycleAnalysisDTO
{
    [JsonPropertyName("cycleTypeAnalysis")]
    public CycleTypeAnalysisDTO? CycleTypeAnalysis { get; init; }

    [JsonPropertyName("perimenopauseDetected")]
    public bool? PerimenopauseDetected { get; init; }
}

/// <summary>Analysis of the user's cycle type.</summary>
public sealed record CycleTypeAnalysisDTO
{
    [JsonPropertyName("cycleLengthDeviationDays")]
    public int? CycleLengthDeviationDays { get; init; }

    [JsonPropertyName("cycleStartDate")]
    public ConnectDate? CycleStartDate { get; init; }

    [JsonPropertyName("cycleType")]
    public string? CycleType { get; init; }

    [JsonPropertyName("cycleVariability")]
    public int? CycleVariability { get; init; }

    [JsonPropertyName("cycleVariabilityClassifier")]
    public string? CycleVariabilityClassifier { get; init; }

    [JsonPropertyName("follicularLengthDeviationDays")]
    public int? FollicularLengthDeviationDays { get; init; }

    [JsonPropertyName("hasAmenorrhea")]
    public bool? HasAmenorrhea { get; init; }

    [JsonPropertyName("isAtypical")]
    public bool? IsAtypical { get; init; }

    [JsonPropertyName("lutealLengthDeviationDays")]
    public int? LutealLengthDeviationDays { get; init; }

    [JsonPropertyName("medianCycleLength")]
    public int? MedianCycleLength { get; init; }

    [JsonPropertyName("medianCycleLengthClassifier")]
    public string? MedianCycleLengthClassifier { get; init; }

    [JsonPropertyName("periodLengthDeviationDays")]
    public int? PeriodLengthDeviationDays { get; init; }

    [JsonPropertyName("prolongedPeriods")]
    public int? ProlongedPeriods { get; init; }

    [JsonPropertyName("prolongedPeriodsClassifier")]
    public string? ProlongedPeriodsClassifier { get; init; }
}

/// <summary>A cycle that overlaps a neighboring cycle in the overlap list.</summary>
public sealed record OverlapCycle
{
    [JsonPropertyName("periodLength")]
    public int? PeriodLength { get; init; }

    [JsonPropertyName("startDate")]
    public ConnectDate? StartDate { get; init; }
}

/// <summary>The recommended weight goal range for the current pregnancy week.</summary>
public sealed record WeightGoalRangeDTO
{
    [JsonPropertyName("highWeightGoalInGrams")]
    public double? HighWeightGoalInGrams { get; init; }

    [JsonPropertyName("lowWeightGoalInGrams")]
    public double? LowWeightGoalInGrams { get; init; }

    [JsonPropertyName("weekNum")]
    public int? WeekNum { get; init; }
}

/// <summary>The user's profile settings: display name, locale and unit formats.</summary>
public sealed record UserSettingsDTO
{
    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("preferredLocale")]
    public string? PreferredLocale { get; init; }

    [JsonPropertyName("measurementSystem")]
    public string? MeasurementSystem { get; init; }

    [JsonPropertyName("firstDayOfWeek")]
    public DayOfWeekDTO? FirstDayOfWeek { get; init; }

    [JsonPropertyName("numberFormat")]
    public string? NumberFormat { get; init; }

    [JsonPropertyName("timeFormat")]
    public UnitFormatDTO? TimeFormat { get; init; }

    [JsonPropertyName("dateFormat")]
    public UnitFormatDTO? DateFormat { get; init; }

    [JsonPropertyName("powerFormat")]
    public UnitFormatDTO? PowerFormat { get; init; }

    [JsonPropertyName("heartRateFormat")]
    public UnitFormatDTO? HeartRateFormat { get; init; }

    [JsonPropertyName("timeZone")]
    public string? TimeZone { get; init; }

    [JsonPropertyName("hydrationMeasurementUnit")]
    public string? HydrationMeasurementUnit { get; init; }

    [JsonPropertyName("hydrationContainers")]
    public IReadOnlyList<HydrationContainer>? HydrationContainers { get; init; }

    [JsonPropertyName("glucoseMeasurementUnit")]
    public string? GlucoseMeasurementUnit { get; init; }

    [JsonPropertyName("golfDistanceUnit")]
    public string? GolfDistanceUnit { get; init; }

    [JsonPropertyName("golfElevationUnit")]
    public string? GolfElevationUnit { get; init; }

    [JsonPropertyName("golfSpeedUnit")]
    public string? GolfSpeedUnit { get; init; }

    [JsonPropertyName("wheelchairModeEnabled")]
    public bool? WheelchairModeEnabled { get; init; }

    [JsonPropertyName("availableTrainingDays")]
    public IReadOnlyList<string>? AvailableTrainingDays { get; init; }

    [JsonPropertyName("preferredLongTrainingDays")]
    public IReadOnlyList<string>? PreferredLongTrainingDays { get; init; }
}

/// <summary>A day of the week with its local ordering and settings.</summary>
public sealed record DayOfWeekDTO
{
    [JsonPropertyName("dayId")]
    public int? DayId { get; init; }

    [JsonPropertyName("dayName")]
    public string? DayName { get; init; }

    [JsonPropertyName("sortOrder")]
    public int? SortOrder { get; init; }

    [JsonPropertyName("isPossibleFirstDay")]
    public bool? IsPossibleFirstDay { get; init; }
}

/// <summary>A unit display format such as the user's preferred time or date format.</summary>
public sealed record UnitFormatDTO
{
    [JsonPropertyName("formatId")]
    public long? FormatId { get; init; }

    [JsonPropertyName("formatKey")]
    public string? FormatKey { get; init; }

    [JsonPropertyName("minFraction")]
    public int? MinFraction { get; init; }

    [JsonPropertyName("maxFraction")]
    public int? MaxFraction { get; init; }

    [JsonPropertyName("groupingUsed")]
    public bool? GroupingUsed { get; init; }

    [JsonPropertyName("displayFormat")]
    public string? DisplayFormat { get; init; }
}

/// <summary>A named hydration container and its volume.</summary>
public sealed record HydrationContainer
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("volume")]
    public int? Volume { get; init; }

    [JsonPropertyName("unit")]
    public string? Unit { get; init; }
}
