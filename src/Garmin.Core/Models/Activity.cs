using System.Text.Json.Serialization;

namespace Garmin.Core.Models;

public sealed record SimpleActivityType
{
    [JsonPropertyName("key")]
    public string? Key { get; init; }

    [JsonPropertyName("parent")]
    public string? Parent { get; init; }
}

public sealed record ActivityWorkout
{
    [JsonPropertyName("index")]
    public int? Index { get; init; }

    [JsonPropertyName("workoutName")]
    public string? WorkoutName { get; init; }

    [JsonPropertyName("timeCreated")]
    public string? TimeCreated { get; init; }

    [JsonPropertyName("sport")]
    public string? Sport { get; init; }

    [JsonPropertyName("manufacturer")]
    public string? Manufacturer { get; init; }

    [JsonPropertyName("multisportSet")]
    public int? MultisportSet { get; init; }

    [JsonPropertyName("steps")]
    public IReadOnlyList<WorkoutStep>? Steps { get; init; }

    [JsonPropertyName("workoutPhrase")]
    public string? WorkoutPhrase { get; init; }
}

public sealed record WellnessActivitySummary
{
    [JsonPropertyName("userProfilePk")]
    public long? UserProfilePk { get; init; }

    [JsonPropertyName("activityUuid")]
    public GarminUuid? ActivityUuid { get; init; }

    [JsonPropertyName("calendarDate")]
    public ConnectDate? CalendarDate { get; init; }

    [JsonPropertyName("rulePK")]
    public long? RulePk { get; init; }

    [JsonPropertyName("activityName")]
    public string? ActivityName { get; init; }

    [JsonPropertyName("notes")]
    public string? Notes { get; init; }

    [JsonPropertyName("wellnessActivityType")]
    public string? WellnessActivityType { get; init; }

    [JsonPropertyName("startTimestampGMT")]
    public ConnectTimestamp? StartTimestampGmt { get; init; }

    [JsonPropertyName("endTimestampGMT")]
    public ConnectTimestamp? EndTimestampGmt { get; init; }

    [JsonPropertyName("startTimestampLocal")]
    public ConnectTimestamp? StartTimestampLocal { get; init; }

    [JsonPropertyName("endTimestampLocal")]
    public ConnectTimestamp? EndTimestampLocal { get; init; }

    [JsonPropertyName("summaryTypeDataList")]
    public IReadOnlyList<SummaryTypeData>? SummaryTypeDataList { get; init; }

    [JsonPropertyName("timeInZoneList")]
    public IReadOnlyList<TimeInZone>? TimeInZoneList { get; init; }

    [JsonPropertyName("deviceMetaData")]
    public DeviceMetaData? DeviceMetaData { get; init; }
}

public sealed record WorkoutStep
{
    [JsonPropertyName("stepIndex")]
    public int? StepIndex { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("intensity")]
    public string? Intensity { get; init; }

    [JsonPropertyName("durationType")]
    public string? DurationType { get; init; }

    [JsonPropertyName("durationValue")]
    public double? DurationValue { get; init; }

    [JsonPropertyName("targetType")]
    public string? TargetType { get; init; }

    [JsonPropertyName("targetValue")]
    public double? TargetValue { get; init; }

    [JsonPropertyName("targetValueLow")]
    public double? TargetValueLow { get; init; }

    [JsonPropertyName("targetValueHigh")]
    public double? TargetValueHigh { get; init; }

    [JsonPropertyName("notes")]
    public string? Notes { get; init; }

    [JsonPropertyName("equipmentType")]
    public string? EquipmentType { get; init; }

    [JsonPropertyName("exerciseCategory")]
    public string? ExerciseCategory { get; init; }

    [JsonPropertyName("exerciseName")]
    public string? ExerciseName { get; init; }

    [JsonPropertyName("exerciseWeightValue")]
    public double? ExerciseWeightValue { get; init; }

    [JsonPropertyName("weightDisplayUnit")]
    public string? WeightDisplayUnit { get; init; }
}

public sealed record GarminUuid
{
    [JsonPropertyName("leastSignificantBits")]
    public long? LeastSignificantBits { get; init; }

    [JsonPropertyName("mostSignificantBits")]
    public long? MostSignificantBits { get; init; }

    [JsonPropertyName("baseUUID")]
    public Guid? BaseUuid { get; init; }
}

public sealed record SummaryTypeData
{
    [JsonPropertyName("summaryType")]
    public string? SummaryType { get; init; }

    [JsonPropertyName("minValue")]
    public double? MinValue { get; init; }

    [JsonPropertyName("maxValue")]
    public double? MaxValue { get; init; }

    [JsonPropertyName("avgValue")]
    public double? AvgValue { get; init; }
}

public sealed record TimeInZone
{
    [JsonPropertyName("zoneNumber")]
    public int? ZoneNumber { get; init; }

    [JsonPropertyName("millisInZone")]
    public int? MillisInZone { get; init; }

    [JsonPropertyName("zoneLowBoundary")]
    public int? ZoneLowBoundary { get; init; }
}

public sealed record DeviceMetaData
{
    [JsonPropertyName("deviceId")]
    public long? DeviceId { get; init; }

    [JsonPropertyName("deviceTypeId")]
    public long? DeviceTypeId { get; init; }

    [JsonPropertyName("deviceVersionId")]
    public long? DeviceVersionId { get; init; }

    [JsonPropertyName("deviceVersion")]
    public string? DeviceVersion { get; init; }

    [JsonPropertyName("deviceName")]
    public string? DeviceName { get; init; }
}

public sealed record Activity
{
    [JsonPropertyName("activityId")]
    public long? ActivityId { get; init; }

    [JsonPropertyName("activityUUID")]
    public UUID? ActivityUuid { get; init; }

    [JsonPropertyName("activityName")]
    public string? ActivityName { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("userProfileId")]
    public long? UserProfileId { get; init; }

    [JsonPropertyName("parentId")]
    public long? ParentId { get; init; }

    [JsonPropertyName("parentName")]
    public string? ParentName { get; init; }

    [JsonPropertyName("isMultiSportParent")]
    public bool? IsMultiSportParent { get; init; }

    [JsonPropertyName("activityTypeDTO")]
    public ActivityType? ActivityTypeDto { get; init; }

    [JsonPropertyName("eventTypeDTO")]
    public EventType? EventTypeDto { get; init; }

    [JsonPropertyName("accessControlRuleDTO")]
    public AccessControlRule? AccessControlRuleDto { get; init; }

    [JsonPropertyName("timeZoneUnitDTO")]
    public TimeZoneUnit? TimeZoneUnitDto { get; init; }

    [JsonPropertyName("metadataDTO")]
    public Metadata? MetadataDto { get; init; }

    [JsonPropertyName("summaryDTO")]
    public Summary? SummaryDto { get; init; }

    [JsonPropertyName("locationName")]
    public string? LocationName { get; init; }

    [JsonPropertyName("diveInfo")]
    public DiveInfo? DiveInfo { get; init; }

    [JsonPropertyName("splitSummaries")]
    public IReadOnlyList<SplitSummary>? SplitSummaries { get; init; }

    [JsonPropertyName("videoGameInfo")]
    public VideoGameInfo? VideoGameInfo { get; init; }

    [JsonPropertyName("deviceDisplayUnitsDTO")]
    public DeviceDisplayUnits? DeviceDisplayUnitsDto { get; init; }
}

public sealed record UUID
{
    [JsonPropertyName("uuid")]
    public string? Uuid { get; init; }
}

public sealed record ActivityType
{
    [JsonPropertyName("typeId")]
    public long? TypeId { get; init; }

    [JsonPropertyName("typeKey")]
    public string? TypeKey { get; init; }

    [JsonPropertyName("parentTypeId")]
    public long? ParentTypeId { get; init; }
}

public sealed record EventType
{
    [JsonPropertyName("typeId")]
    public long? TypeId { get; init; }

    [JsonPropertyName("typeKey")]
    public string? TypeKey { get; init; }
}

public sealed record AccessControlRule
{
    [JsonPropertyName("typeId")]
    public long? TypeId { get; init; }

    [JsonPropertyName("typeKey")]
    public string? TypeKey { get; init; }
}

public sealed record TimeZoneUnit
{
    [JsonPropertyName("unitId")]
    public long? UnitId { get; init; }

    [JsonPropertyName("unitKey")]
    public string? UnitKey { get; init; }

    [JsonPropertyName("timeZone")]
    public string? TimeZone { get; init; }
}

public sealed record Metadata
{
    [JsonPropertyName("isOriginal")]
    public bool? IsOriginal { get; init; }

    [JsonPropertyName("fileFormat")]
    public ApplicationFormat? FileFormat { get; init; }

    [JsonPropertyName("lastUpdateDate")]
    public string? LastUpdateDate { get; init; }

    [JsonPropertyName("uploadedDate")]
    public string? UploadedDate { get; init; }

    [JsonPropertyName("videoUrl")]
    public string? VideoUrl { get; init; }

    [JsonPropertyName("userInfoDto")]
    public UserInfoDto? UserInfoDto { get; init; }

    [JsonPropertyName("childIds")]
    public IReadOnlyList<long>? ChildIds { get; init; }

    [JsonPropertyName("childActivityTypes")]
    public IReadOnlyList<string>? ChildActivityTypes { get; init; }

    [JsonPropertyName("sensors")]
    public IReadOnlyList<SensorInfo>? Sensors { get; init; }

    [JsonPropertyName("activityImages")]
    public IReadOnlyList<ActivityImage>? ActivityImages { get; init; }

    [JsonPropertyName("manufacturer")]
    public string? Manufacturer { get; init; }

    [JsonPropertyName("lapCount")]
    public int? LapCount { get; init; }

    [JsonPropertyName("eBikeMaxAssistModes")]
    public int? EBikeMaxAssistModes { get; init; }

    [JsonPropertyName("eBikeBatteryUsage")]
    public int? EBikeBatteryUsage { get; init; }

    [JsonPropertyName("eBikeBatteryRemaining")]
    public int? EBikeBatteryRemaining { get; init; }

    [JsonPropertyName("eBikeAssistModeInfoDTOList")]
    public IReadOnlyList<EBikeAssistModeInfo>? EBikeAssistModeInfoDtoList { get; init; }

    [JsonPropertyName("hasRunPowerWindData")]
    public bool? HasRunPowerWindData { get; init; }

    [JsonPropertyName("calendarEventInfo")]
    public CalendarEventInfo? CalendarEventInfo { get; init; }

    [JsonPropertyName("isWheelchair")]
    public bool? IsWheelchair { get; init; }

    [JsonPropertyName("specializedWorkoutCategories")]
    public IReadOnlyList<string>? SpecializedWorkoutCategories { get; init; }

    [JsonPropertyName("hasMultiDayActivities")]
    public bool? HasMultiDayActivities { get; init; }

    [JsonPropertyName("personalRecord")]
    public bool? PersonalRecord { get; init; }

    [JsonPropertyName("gcj02")]
    public bool? Gcj02 { get; init; }

    [JsonPropertyName("runPowerWindDataEnabled")]
    public bool? RunPowerWindDataEnabled { get; init; }

    [JsonPropertyName("trimmed")]
    public bool? Trimmed { get; init; }

    [JsonPropertyName("manualActivity")]
    public bool? ManualActivity { get; init; }

    [JsonPropertyName("elevationCorrected")]
    public bool? ElevationCorrected { get; init; }

    [JsonPropertyName("autoCalcCalories")]
    public bool? AutoCalcCalories { get; init; }

    [JsonPropertyName("favorite")]
    public bool? Favorite { get; init; }
}

public sealed record Summary
{
    [JsonPropertyName("startTimeLocal")]
    public string? StartTimeLocal { get; init; }

    [JsonPropertyName("startTimeGMT")]
    public string? StartTimeGmt { get; init; }

    [JsonPropertyName("startLatitude")]
    public double? StartLatitude { get; init; }

    [JsonPropertyName("startLongitude")]
    public double? StartLongitude { get; init; }

    [JsonPropertyName("distance")]
    public double? Distance { get; init; }

    [JsonPropertyName("duration")]
    public double? Duration { get; init; }

    [JsonPropertyName("movingDuration")]
    public double? MovingDuration { get; init; }

    [JsonPropertyName("elapsedDuration")]
    public double? ElapsedDuration { get; init; }

    [JsonPropertyName("elevationGain")]
    public double? ElevationGain { get; init; }

    [JsonPropertyName("elevationLoss")]
    public double? ElevationLoss { get; init; }

    [JsonPropertyName("maxElevation")]
    public double? MaxElevation { get; init; }

    [JsonPropertyName("minElevation")]
    public double? MinElevation { get; init; }

    [JsonPropertyName("avgElevation")]
    public double? AvgElevation { get; init; }

    [JsonPropertyName("averageSpeed")]
    public double? AverageSpeed { get; init; }

    [JsonPropertyName("averageMovingSpeed")]
    public double? AverageMovingSpeed { get; init; }

    [JsonPropertyName("maxSpeed")]
    public double? MaxSpeed { get; init; }

    [JsonPropertyName("calories")]
    public double? Calories { get; init; }

    [JsonPropertyName("bmrCalories")]
    public double? BmrCalories { get; init; }

    [JsonPropertyName("averageHR")]
    public double? AverageHr { get; init; }

    [JsonPropertyName("maxHR")]
    public double? MaxHr { get; init; }

    [JsonPropertyName("minHR")]
    public double? MinHr { get; init; }

    [JsonPropertyName("averageRunCadence")]
    public double? AverageRunCadence { get; init; }

    [JsonPropertyName("maxRunCadence")]
    public double? MaxRunCadence { get; init; }

    [JsonPropertyName("maxLapAvgRunCadence")]
    public double? MaxLapAvgRunCadence { get; init; }

    [JsonPropertyName("averageBikeCadence")]
    public double? AverageBikeCadence { get; init; }

    [JsonPropertyName("maxBikeCadence")]
    public double? MaxBikeCadence { get; init; }

    [JsonPropertyName("averageSwimCadence")]
    public double? AverageSwimCadence { get; init; }

    [JsonPropertyName("maxSwimCadence")]
    public double? MaxSwimCadence { get; init; }

    [JsonPropertyName("averageTemperature")]
    public double? AverageTemperature { get; init; }

    [JsonPropertyName("maxTemperature")]
    public double? MaxTemperature { get; init; }

    [JsonPropertyName("minTemperature")]
    public double? MinTemperature { get; init; }

    [JsonPropertyName("averagePower")]
    public double? AveragePower { get; init; }

    [JsonPropertyName("maxPower")]
    public double? MaxPower { get; init; }

    [JsonPropertyName("maxPowerTwentyMinutes")]
    public double? MaxPowerTwentyMinutes { get; init; }

    [JsonPropertyName("minPower")]
    public double? MinPower { get; init; }

    [JsonPropertyName("normalizedPower")]
    public double? NormalizedPower { get; init; }

    [JsonPropertyName("functionalThresholdPower")]
    public double? FunctionalThresholdPower { get; init; }

    [JsonPropertyName("totalWork")]
    public double? TotalWork { get; init; }

    [JsonPropertyName("leftBalance")]
    public double? LeftBalance { get; init; }

    [JsonPropertyName("rightBalance")]
    public double? RightBalance { get; init; }

    [JsonPropertyName("leftTorqueEffectiveness")]
    public double? LeftTorqueEffectiveness { get; init; }

    [JsonPropertyName("rightTorqueEffectiveness")]
    public double? RightTorqueEffectiveness { get; init; }

    [JsonPropertyName("leftPedalSmoothness")]
    public double? LeftPedalSmoothness { get; init; }

    [JsonPropertyName("rightPedalSmoothness")]
    public double? RightPedalSmoothness { get; init; }

    [JsonPropertyName("groundContactTime")]
    public double? GroundContactTime { get; init; }

    [JsonPropertyName("groundContactBalanceLeft")]
    public double? GroundContactBalanceLeft { get; init; }

    [JsonPropertyName("strideLength")]
    public double? StrideLength { get; init; }

    [JsonPropertyName("verticalOscillation")]
    public double? VerticalOscillation { get; init; }

    [JsonPropertyName("trainingEffect")]
    public double? TrainingEffect { get; init; }

    [JsonPropertyName("anaerobicTrainingEffect")]
    public double? AnaerobicTrainingEffect { get; init; }

    [JsonPropertyName("aerobicTrainingEffectMessage")]
    public string? AerobicTrainingEffectMessage { get; init; }

    [JsonPropertyName("anaerobicTrainingEffectMessage")]
    public string? AnaerobicTrainingEffectMessage { get; init; }

    [JsonPropertyName("trainingStressScore")]
    public double? TrainingStressScore { get; init; }

    [JsonPropertyName("intensityFactor")]
    public double? IntensityFactor { get; init; }

    [JsonPropertyName("poolLength")]
    public double? PoolLength { get; init; }

    [JsonPropertyName("numberOfActiveLengths")]
    public int? NumberOfActiveLengths { get; init; }

    [JsonPropertyName("unitOfPoolLength")]
    public Unit? UnitOfPoolLength { get; init; }

    [JsonPropertyName("totalNumberOfStrokes")]
    public int? TotalNumberOfStrokes { get; init; }

    [JsonPropertyName("averageStrokes")]
    public double? AverageStrokes { get; init; }

    [JsonPropertyName("minimumStrokes")]
    public double? MinimumStrokes { get; init; }

    [JsonPropertyName("averageSWOLF")]
    public double? AverageSwolf { get; init; }

    [JsonPropertyName("minSWOLF")]
    public double? MinSwolf { get; init; }

    [JsonPropertyName("strokeDistance")]
    public double? StrokeDistance { get; init; }

    [JsonPropertyName("standingCount")]
    public int? StandingCount { get; init; }

    [JsonPropertyName("seatedTime")]
    public double? SeatedTime { get; init; }

    [JsonPropertyName("standingTime")]
    public double? StandingTime { get; init; }

    [JsonPropertyName("maxSeatedPower")]
    public double? MaxSeatedPower { get; init; }

    [JsonPropertyName("maxStandingPower")]
    public double? MaxStandingPower { get; init; }

    [JsonPropertyName("averageSeatedPower")]
    public double? AverageSeatedPower { get; init; }

    [JsonPropertyName("averageStandingPower")]
    public double? AverageStandingPower { get; init; }

    [JsonPropertyName("maxSeatedCadence")]
    public double? MaxSeatedCadence { get; init; }

    [JsonPropertyName("maxStandingCadence")]
    public double? MaxStandingCadence { get; init; }

    [JsonPropertyName("averageSeatedCadence")]
    public double? AverageSeatedCadence { get; init; }

    [JsonPropertyName("averageStandingCadence")]
    public double? AverageStandingCadence { get; init; }

    [JsonPropertyName("leftPowerPhaseStart")]
    public double? LeftPowerPhaseStart { get; init; }

    [JsonPropertyName("leftPowerPhaseEnd")]
    public double? LeftPowerPhaseEnd { get; init; }

    [JsonPropertyName("leftPowerPhaseArcLength")]
    public double? LeftPowerPhaseArcLength { get; init; }

    [JsonPropertyName("leftPowerPhaseArcCenter")]
    public double? LeftPowerPhaseArcCenter { get; init; }

    [JsonPropertyName("leftPowerPhasePeakStart")]
    public double? LeftPowerPhasePeakStart { get; init; }

    [JsonPropertyName("leftPowerPhasePeakEnd")]
    public double? LeftPowerPhasePeakEnd { get; init; }

    [JsonPropertyName("leftPowerPhasePeakArcLength")]
    public double? LeftPowerPhasePeakArcLength { get; init; }

    [JsonPropertyName("leftPowerPhasePeakArcCenter")]
    public double? LeftPowerPhasePeakArcCenter { get; init; }

    [JsonPropertyName("leftPlatformCenterOffset")]
    public double? LeftPlatformCenterOffset { get; init; }

    [JsonPropertyName("rightPowerPhaseStart")]
    public double? RightPowerPhaseStart { get; init; }

    [JsonPropertyName("rightPowerPhaseEnd")]
    public double? RightPowerPhaseEnd { get; init; }

    [JsonPropertyName("rightPowerPhaseArcLength")]
    public double? RightPowerPhaseArcLength { get; init; }

    [JsonPropertyName("rightPowerPhaseArcCenter")]
    public double? RightPowerPhaseArcCenter { get; init; }

    [JsonPropertyName("rightPowerPhasePeakStart")]
    public double? RightPowerPhasePeakStart { get; init; }

    [JsonPropertyName("rightPowerPhasePeakEnd")]
    public double? RightPowerPhasePeakEnd { get; init; }

    [JsonPropertyName("rightPowerPhasePeakArcLength")]
    public double? RightPowerPhasePeakArcLength { get; init; }

    [JsonPropertyName("rightPowerPhasePeakArcCenter")]
    public double? RightPowerPhasePeakArcCenter { get; init; }

    [JsonPropertyName("rightPlatformCenterOffset")]
    public double? RightPlatformCenterOffset { get; init; }

    [JsonPropertyName("lactateThresholdHeartRate")]
    public double? LactateThresholdHeartRate { get; init; }

    [JsonPropertyName("averageGforce")]
    public double? AverageGforce { get; init; }

    [JsonPropertyName("maxGforce")]
    public double? MaxGforce { get; init; }

    [JsonPropertyName("verticalRatio")]
    public double? VerticalRatio { get; init; }

    [JsonPropertyName("lactateThresholdSpeed")]
    public double? LactateThresholdSpeed { get; init; }

    [JsonPropertyName("directFunctionalThresholdPower")]
    public double? DirectFunctionalThresholdPower { get; init; }

    [JsonPropertyName("distancePerStroke")]
    public double? DistancePerStroke { get; init; }

    [JsonPropertyName("strokeCadence")]
    public double? StrokeCadence { get; init; }

    [JsonPropertyName("averageStrokeDistance")]
    public double? AverageStrokeDistance { get; init; }

    [JsonPropertyName("averageStrokeCadence")]
    public double? AverageStrokeCadence { get; init; }

    [JsonPropertyName("maxStrokeCadence")]
    public double? MaxStrokeCadence { get; init; }

    [JsonPropertyName("riderPosition")]
    public int? RiderPosition { get; init; }

    [JsonPropertyName("startTimeGMTDoubleValue")]
    public double? StartTimeGmtDoubleValue { get; init; }

    [JsonPropertyName("totalExerciseReps")]
    public int? TotalExerciseReps { get; init; }

    [JsonPropertyName("totalReps")]
    public int? TotalReps { get; init; }

    [JsonPropertyName("totalSets")]
    public int? TotalSets { get; init; }

    [JsonPropertyName("activeSets")]
    public int? ActiveSets { get; init; }

    [JsonPropertyName("maxLapRepCount")]
    public int? MaxLapRepCount { get; init; }

    [JsonPropertyName("maxDepth")]
    public double? MaxDepth { get; init; }

    [JsonPropertyName("averageDepth")]
    public double? AverageDepth { get; init; }

    [JsonPropertyName("surfaceInterval")]
    public double? SurfaceInterval { get; init; }

    [JsonPropertyName("startCns")]
    public double? StartCns { get; init; }

    [JsonPropertyName("endCns")]
    public double? EndCns { get; init; }

    [JsonPropertyName("startN2")]
    public double? StartN2 { get; init; }

    [JsonPropertyName("endN2")]
    public double? EndN2 { get; init; }

    [JsonPropertyName("bottomTime")]
    public double? BottomTime { get; init; }

    [JsonPropertyName("maxBottomTime")]
    public double? MaxBottomTime { get; init; }

    [JsonPropertyName("diveAlert")]
    public string? DiveAlert { get; init; }

    [JsonPropertyName("endLatitude")]
    public double? EndLatitude { get; init; }

    [JsonPropertyName("endLongitude")]
    public double? EndLongitude { get; init; }

    [JsonPropertyName("isDecoDive")]
    public bool? IsDecoDive { get; init; }

    [JsonPropertyName("floorsClimbed")]
    public double? FloorsClimbed { get; init; }

    [JsonPropertyName("floorsDescended")]
    public double? FloorsDescended { get; init; }

    [JsonPropertyName("avgVerticalSpeed")]
    public double? AvgVerticalSpeed { get; init; }

    [JsonPropertyName("maxVerticalSpeed")]
    public double? MaxVerticalSpeed { get; init; }

    [JsonPropertyName("perceivedWorkoutEffort")]
    public int? PerceivedWorkoutEffort { get; init; }

    [JsonPropertyName("flow")]
    public double? Flow { get; init; }

    [JsonPropertyName("grit")]
    public double? Grit { get; init; }

    [JsonPropertyName("jumpCount")]
    public int? JumpCount { get; init; }

    [JsonPropertyName("caloriesEstimated")]
    public double? CaloriesEstimated { get; init; }

    [JsonPropertyName("caloriesConsumed")]
    public double? CaloriesConsumed { get; init; }

    [JsonPropertyName("waterEstimated")]
    public double? WaterEstimated { get; init; }

    [JsonPropertyName("waterConsumed")]
    public double? WaterConsumed { get; init; }

    [JsonPropertyName("minRespirationRate")]
    public double? MinRespirationRate { get; init; }

    [JsonPropertyName("maxRespirationRate")]
    public double? MaxRespirationRate { get; init; }

    [JsonPropertyName("avgRespirationRate")]
    public double? AvgRespirationRate { get; init; }

    [JsonPropertyName("trainingEffectLabel")]
    public string? TrainingEffectLabel { get; init; }

    [JsonPropertyName("activityTrainingLoad")]
    public double? ActivityTrainingLoad { get; init; }

    [JsonPropertyName("avgFlow")]
    public double? AvgFlow { get; init; }

    [JsonPropertyName("avgGrit")]
    public double? AvgGrit { get; init; }

    [JsonPropertyName("minActivityLapDuration")]
    public double? MinActivityLapDuration { get; init; }

    [JsonPropertyName("startStress")]
    public double? StartStress { get; init; }

    [JsonPropertyName("endStress")]
    public double? EndStress { get; init; }

    [JsonPropertyName("differenceStress")]
    public double? DifferenceStress { get; init; }

    [JsonPropertyName("directWorkoutFeel")]
    public int? DirectWorkoutFeel { get; init; }

    [JsonPropertyName("directWorkoutRpe")]
    public int? DirectWorkoutRpe { get; init; }

    [JsonPropertyName("directWorkoutComplianceScore")]
    public int? DirectWorkoutComplianceScore { get; init; }

    [JsonPropertyName("targetDuration")]
    public double? TargetDuration { get; init; }

    [JsonPropertyName("targetDistance")]
    public double? TargetDistance { get; init; }

    [JsonPropertyName("targetAverageSpeed")]
    public double? TargetAverageSpeed { get; init; }

    [JsonPropertyName("moderateIntensityMinutes")]
    public int? ModerateIntensityMinutes { get; init; }

    [JsonPropertyName("vigorousIntensityMinutes")]
    public int? VigorousIntensityMinutes { get; init; }

    [JsonPropertyName("steps")]
    public int? Steps { get; init; }

    [JsonPropertyName("avgStress")]
    public double? AvgStress { get; init; }

    [JsonPropertyName("maxStress")]
    public double? MaxStress { get; init; }

    [JsonPropertyName("recoveryHeartRate")]
    public int? RecoveryHeartRate { get; init; }

    [JsonPropertyName("beginPotentialStamina")]
    public double? BeginPotentialStamina { get; init; }

    [JsonPropertyName("endPotentialStamina")]
    public double? EndPotentialStamina { get; init; }

    [JsonPropertyName("minAvailableStamina")]
    public double? MinAvailableStamina { get; init; }

    [JsonPropertyName("gainSolarActivityTime")]
    public double? GainSolarActivityTime { get; init; }

    [JsonPropertyName("avgSolarChargePercent")]
    public double? AvgSolarChargePercent { get; init; }

    [JsonPropertyName("avgEbikeAssistLevelPercent")]
    public double? AvgEbikeAssistLevelPercent { get; init; }

    [JsonPropertyName("avgGradeAdjustedSpeed")]
    public double? AvgGradeAdjustedSpeed { get; init; }

    [JsonPropertyName("avgWheelchairCadence")]
    public double? AvgWheelchairCadence { get; init; }

    [JsonPropertyName("maxWheelchairCadence")]
    public double? MaxWheelchairCadence { get; init; }

    [JsonPropertyName("avgJumpRopeCadence")]
    public double? AvgJumpRopeCadence { get; init; }

    [JsonPropertyName("maxJumpRopeCadence")]
    public double? MaxJumpRopeCadence { get; init; }

    [JsonPropertyName("avgElapsedDurationVerticalSpeed")]
    public double? AvgElapsedDurationVerticalSpeed { get; init; }

    [JsonPropertyName("surfaceTypeUnpavedPercentage")]
    public double? SurfaceTypeUnpavedPercentage { get; init; }

    [JsonPropertyName("differenceBodyBattery")]
    public int? DifferenceBodyBattery { get; init; }

    [JsonPropertyName("beginPackWeight")]
    public double? BeginPackWeight { get; init; }

    [JsonPropertyName("impactLoad")]
    public double? ImpactLoad { get; init; }

    [JsonPropertyName("stepSpeedLoss")]
    public double? StepSpeedLoss { get; init; }

    [JsonPropertyName("stepSpeedLossPercent")]
    public double? StepSpeedLossPercent { get; init; }

    [JsonPropertyName("diveCount")]
    public int? DiveCount { get; init; }

    [JsonPropertyName("longestPoolApneaInterval")]
    public double? LongestPoolApneaInterval { get; init; }

    [JsonPropertyName("avgForce")]
    public double? AvgForce { get; init; }

    [JsonPropertyName("maxForce")]
    public double? MaxForce { get; init; }

    [JsonPropertyName("normalizedForce")]
    public double? NormalizedForce { get; init; }

    [JsonPropertyName("poolApneaBreathHoldDuration")]
    public double? PoolApneaBreathHoldDuration { get; init; }

    [JsonPropertyName("avgSpo2")]
    public int? AvgSpo2 { get; init; }

    [JsonPropertyName("minSpo2")]
    public int? MinSpo2 { get; init; }

    [JsonPropertyName("maxSpo2")]
    public int? MaxSpo2 { get; init; }

    [JsonPropertyName("carbonOffset")]
    public double? CarbonOffset { get; init; }

    [JsonPropertyName("packWeightCalories")]
    public int? PackWeightCalories { get; init; }

    [JsonPropertyName("decoDive")]
    public bool? DecoDive { get; init; }
}

public sealed record DiveInfo
{
    [JsonPropertyName("weight")]
    public double? Weight { get; init; }

    [JsonPropertyName("weightUnit")]
    public Unit? WeightUnit { get; init; }

    [JsonPropertyName("exposureSuit")]
    public string? ExposureSuit { get; init; }

    [JsonPropertyName("suitThickness")]
    public double? SuitThickness { get; init; }

    [JsonPropertyName("visibility")]
    public double? Visibility { get; init; }

    [JsonPropertyName("visibilityUnit")]
    public Unit? VisibilityUnit { get; init; }

    [JsonPropertyName("surfaceCondition")]
    public string? SurfaceCondition { get; init; }

    [JsonPropertyName("current")]
    public string? Current { get; init; }

    [JsonPropertyName("entryType")]
    public string? EntryType { get; init; }

    [JsonPropertyName("equipments")]
    public string? Equipments { get; init; }

    [JsonPropertyName("buddy")]
    public string? Buddy { get; init; }

    [JsonPropertyName("diveSettings")]
    public DiveSettings? DiveSettings { get; init; }

    [JsonPropertyName("diveGases")]
    public IReadOnlyList<DiveGas>? DiveGases { get; init; }

    [JsonPropertyName("totalSurfaceTime")]
    public long? TotalSurfaceTime { get; init; }
}

public sealed record SplitSummary
{
    [JsonPropertyName("startTimeLocal")]
    public string? StartTimeLocal { get; init; }

    [JsonPropertyName("startTimeGMT")]
    public string? StartTimeGmt { get; init; }

    [JsonPropertyName("startLatitude")]
    public double? StartLatitude { get; init; }

    [JsonPropertyName("startLongitude")]
    public double? StartLongitude { get; init; }

    [JsonPropertyName("distance")]
    public double? Distance { get; init; }

    [JsonPropertyName("duration")]
    public double? Duration { get; init; }

    [JsonPropertyName("movingDuration")]
    public double? MovingDuration { get; init; }

    [JsonPropertyName("elapsedDuration")]
    public double? ElapsedDuration { get; init; }

    [JsonPropertyName("elevationGain")]
    public double? ElevationGain { get; init; }

    [JsonPropertyName("elevationLoss")]
    public double? ElevationLoss { get; init; }

    [JsonPropertyName("maxElevation")]
    public double? MaxElevation { get; init; }

    [JsonPropertyName("minElevation")]
    public double? MinElevation { get; init; }

    [JsonPropertyName("avgElevation")]
    public double? AvgElevation { get; init; }

    [JsonPropertyName("averageSpeed")]
    public double? AverageSpeed { get; init; }

    [JsonPropertyName("averageMovingSpeed")]
    public double? AverageMovingSpeed { get; init; }

    [JsonPropertyName("maxSpeed")]
    public double? MaxSpeed { get; init; }

    [JsonPropertyName("calories")]
    public double? Calories { get; init; }

    [JsonPropertyName("bmrCalories")]
    public double? BmrCalories { get; init; }

    [JsonPropertyName("averageHR")]
    public double? AverageHr { get; init; }

    [JsonPropertyName("maxHR")]
    public double? MaxHr { get; init; }

    [JsonPropertyName("minHR")]
    public double? MinHr { get; init; }

    [JsonPropertyName("averageRunCadence")]
    public double? AverageRunCadence { get; init; }

    [JsonPropertyName("maxRunCadence")]
    public double? MaxRunCadence { get; init; }

    [JsonPropertyName("maxLapAvgRunCadence")]
    public double? MaxLapAvgRunCadence { get; init; }

    [JsonPropertyName("averageBikeCadence")]
    public double? AverageBikeCadence { get; init; }

    [JsonPropertyName("maxBikeCadence")]
    public double? MaxBikeCadence { get; init; }

    [JsonPropertyName("averageSwimCadence")]
    public double? AverageSwimCadence { get; init; }

    [JsonPropertyName("maxSwimCadence")]
    public double? MaxSwimCadence { get; init; }

    [JsonPropertyName("averageTemperature")]
    public double? AverageTemperature { get; init; }

    [JsonPropertyName("maxTemperature")]
    public double? MaxTemperature { get; init; }

    [JsonPropertyName("minTemperature")]
    public double? MinTemperature { get; init; }

    [JsonPropertyName("averagePower")]
    public double? AveragePower { get; init; }

    [JsonPropertyName("maxPower")]
    public double? MaxPower { get; init; }

    [JsonPropertyName("maxPowerTwentyMinutes")]
    public double? MaxPowerTwentyMinutes { get; init; }

    [JsonPropertyName("minPower")]
    public double? MinPower { get; init; }

    [JsonPropertyName("normalizedPower")]
    public double? NormalizedPower { get; init; }

    [JsonPropertyName("functionalThresholdPower")]
    public double? FunctionalThresholdPower { get; init; }

    [JsonPropertyName("totalWork")]
    public double? TotalWork { get; init; }

    [JsonPropertyName("leftBalance")]
    public double? LeftBalance { get; init; }

    [JsonPropertyName("rightBalance")]
    public double? RightBalance { get; init; }

    [JsonPropertyName("leftTorqueEffectiveness")]
    public double? LeftTorqueEffectiveness { get; init; }

    [JsonPropertyName("rightTorqueEffectiveness")]
    public double? RightTorqueEffectiveness { get; init; }

    [JsonPropertyName("leftPedalSmoothness")]
    public double? LeftPedalSmoothness { get; init; }

    [JsonPropertyName("rightPedalSmoothness")]
    public double? RightPedalSmoothness { get; init; }

    [JsonPropertyName("groundContactTime")]
    public double? GroundContactTime { get; init; }

    [JsonPropertyName("groundContactBalanceLeft")]
    public double? GroundContactBalanceLeft { get; init; }

    [JsonPropertyName("strideLength")]
    public double? StrideLength { get; init; }

    [JsonPropertyName("verticalOscillation")]
    public double? VerticalOscillation { get; init; }

    [JsonPropertyName("trainingEffect")]
    public double? TrainingEffect { get; init; }

    [JsonPropertyName("anaerobicTrainingEffect")]
    public double? AnaerobicTrainingEffect { get; init; }

    [JsonPropertyName("aerobicTrainingEffectMessage")]
    public string? AerobicTrainingEffectMessage { get; init; }

    [JsonPropertyName("anaerobicTrainingEffectMessage")]
    public string? AnaerobicTrainingEffectMessage { get; init; }

    [JsonPropertyName("trainingStressScore")]
    public double? TrainingStressScore { get; init; }

    [JsonPropertyName("intensityFactor")]
    public double? IntensityFactor { get; init; }

    [JsonPropertyName("poolLength")]
    public double? PoolLength { get; init; }

    [JsonPropertyName("numberOfActiveLengths")]
    public int? NumberOfActiveLengths { get; init; }

    [JsonPropertyName("unitOfPoolLength")]
    public Unit? UnitOfPoolLength { get; init; }

    [JsonPropertyName("totalNumberOfStrokes")]
    public int? TotalNumberOfStrokes { get; init; }

    [JsonPropertyName("averageStrokes")]
    public double? AverageStrokes { get; init; }

    [JsonPropertyName("minimumStrokes")]
    public double? MinimumStrokes { get; init; }

    [JsonPropertyName("averageSWOLF")]
    public double? AverageSwolf { get; init; }

    [JsonPropertyName("minSWOLF")]
    public double? MinSwolf { get; init; }

    [JsonPropertyName("strokeDistance")]
    public double? StrokeDistance { get; init; }

    [JsonPropertyName("standingCount")]
    public int? StandingCount { get; init; }

    [JsonPropertyName("seatedTime")]
    public double? SeatedTime { get; init; }

    [JsonPropertyName("standingTime")]
    public double? StandingTime { get; init; }

    [JsonPropertyName("maxSeatedPower")]
    public double? MaxSeatedPower { get; init; }

    [JsonPropertyName("maxStandingPower")]
    public double? MaxStandingPower { get; init; }

    [JsonPropertyName("averageSeatedPower")]
    public double? AverageSeatedPower { get; init; }

    [JsonPropertyName("averageStandingPower")]
    public double? AverageStandingPower { get; init; }

    [JsonPropertyName("maxSeatedCadence")]
    public double? MaxSeatedCadence { get; init; }

    [JsonPropertyName("maxStandingCadence")]
    public double? MaxStandingCadence { get; init; }

    [JsonPropertyName("averageSeatedCadence")]
    public double? AverageSeatedCadence { get; init; }

    [JsonPropertyName("averageStandingCadence")]
    public double? AverageStandingCadence { get; init; }

    [JsonPropertyName("leftPowerPhaseStart")]
    public double? LeftPowerPhaseStart { get; init; }

    [JsonPropertyName("leftPowerPhaseEnd")]
    public double? LeftPowerPhaseEnd { get; init; }

    [JsonPropertyName("leftPowerPhaseArcLength")]
    public double? LeftPowerPhaseArcLength { get; init; }

    [JsonPropertyName("leftPowerPhaseArcCenter")]
    public double? LeftPowerPhaseArcCenter { get; init; }

    [JsonPropertyName("leftPowerPhasePeakStart")]
    public double? LeftPowerPhasePeakStart { get; init; }

    [JsonPropertyName("leftPowerPhasePeakEnd")]
    public double? LeftPowerPhasePeakEnd { get; init; }

    [JsonPropertyName("leftPowerPhasePeakArcLength")]
    public double? LeftPowerPhasePeakArcLength { get; init; }

    [JsonPropertyName("leftPowerPhasePeakArcCenter")]
    public double? LeftPowerPhasePeakArcCenter { get; init; }

    [JsonPropertyName("leftPlatformCenterOffset")]
    public double? LeftPlatformCenterOffset { get; init; }

    [JsonPropertyName("rightPowerPhaseStart")]
    public double? RightPowerPhaseStart { get; init; }

    [JsonPropertyName("rightPowerPhaseEnd")]
    public double? RightPowerPhaseEnd { get; init; }

    [JsonPropertyName("rightPowerPhaseArcLength")]
    public double? RightPowerPhaseArcLength { get; init; }

    [JsonPropertyName("rightPowerPhaseArcCenter")]
    public double? RightPowerPhaseArcCenter { get; init; }

    [JsonPropertyName("rightPowerPhasePeakStart")]
    public double? RightPowerPhasePeakStart { get; init; }

    [JsonPropertyName("rightPowerPhasePeakEnd")]
    public double? RightPowerPhasePeakEnd { get; init; }

    [JsonPropertyName("rightPowerPhasePeakArcLength")]
    public double? RightPowerPhasePeakArcLength { get; init; }

    [JsonPropertyName("rightPowerPhasePeakArcCenter")]
    public double? RightPowerPhasePeakArcCenter { get; init; }

    [JsonPropertyName("rightPlatformCenterOffset")]
    public double? RightPlatformCenterOffset { get; init; }

    [JsonPropertyName("lactateThresholdHeartRate")]
    public double? LactateThresholdHeartRate { get; init; }

    [JsonPropertyName("averageGforce")]
    public double? AverageGforce { get; init; }

    [JsonPropertyName("maxGforce")]
    public double? MaxGforce { get; init; }

    [JsonPropertyName("verticalRatio")]
    public double? VerticalRatio { get; init; }

    [JsonPropertyName("lactateThresholdSpeed")]
    public double? LactateThresholdSpeed { get; init; }

    [JsonPropertyName("directFunctionalThresholdPower")]
    public double? DirectFunctionalThresholdPower { get; init; }

    [JsonPropertyName("distancePerStroke")]
    public double? DistancePerStroke { get; init; }

    [JsonPropertyName("strokeCadence")]
    public double? StrokeCadence { get; init; }

    [JsonPropertyName("averageStrokeDistance")]
    public double? AverageStrokeDistance { get; init; }

    [JsonPropertyName("averageStrokeCadence")]
    public double? AverageStrokeCadence { get; init; }

    [JsonPropertyName("maxStrokeCadence")]
    public double? MaxStrokeCadence { get; init; }

    [JsonPropertyName("riderPosition")]
    public int? RiderPosition { get; init; }

    [JsonPropertyName("startTimeGMTDoubleValue")]
    public double? StartTimeGmtDoubleValue { get; init; }

    [JsonPropertyName("totalExerciseReps")]
    public int? TotalExerciseReps { get; init; }

    [JsonPropertyName("totalReps")]
    public int? TotalReps { get; init; }

    [JsonPropertyName("totalSets")]
    public int? TotalSets { get; init; }

    [JsonPropertyName("activeSets")]
    public int? ActiveSets { get; init; }

    [JsonPropertyName("maxLapRepCount")]
    public int? MaxLapRepCount { get; init; }

    [JsonPropertyName("maxDepth")]
    public double? MaxDepth { get; init; }

    [JsonPropertyName("averageDepth")]
    public double? AverageDepth { get; init; }

    [JsonPropertyName("surfaceInterval")]
    public double? SurfaceInterval { get; init; }

    [JsonPropertyName("startCns")]
    public double? StartCns { get; init; }

    [JsonPropertyName("endCns")]
    public double? EndCns { get; init; }

    [JsonPropertyName("startN2")]
    public double? StartN2 { get; init; }

    [JsonPropertyName("endN2")]
    public double? EndN2 { get; init; }

    [JsonPropertyName("bottomTime")]
    public double? BottomTime { get; init; }

    [JsonPropertyName("maxBottomTime")]
    public double? MaxBottomTime { get; init; }

    [JsonPropertyName("diveAlert")]
    public string? DiveAlert { get; init; }

    [JsonPropertyName("endLatitude")]
    public double? EndLatitude { get; init; }

    [JsonPropertyName("endLongitude")]
    public double? EndLongitude { get; init; }

    [JsonPropertyName("isDecoDive")]
    public bool? IsDecoDive { get; init; }

    [JsonPropertyName("floorsClimbed")]
    public double? FloorsClimbed { get; init; }

    [JsonPropertyName("floorsDescended")]
    public double? FloorsDescended { get; init; }

    [JsonPropertyName("avgVerticalSpeed")]
    public double? AvgVerticalSpeed { get; init; }

    [JsonPropertyName("maxVerticalSpeed")]
    public double? MaxVerticalSpeed { get; init; }

    [JsonPropertyName("perceivedWorkoutEffort")]
    public int? PerceivedWorkoutEffort { get; init; }

    [JsonPropertyName("flow")]
    public double? Flow { get; init; }

    [JsonPropertyName("grit")]
    public double? Grit { get; init; }

    [JsonPropertyName("jumpCount")]
    public int? JumpCount { get; init; }

    [JsonPropertyName("caloriesEstimated")]
    public double? CaloriesEstimated { get; init; }

    [JsonPropertyName("caloriesConsumed")]
    public double? CaloriesConsumed { get; init; }

    [JsonPropertyName("waterEstimated")]
    public double? WaterEstimated { get; init; }

    [JsonPropertyName("waterConsumed")]
    public double? WaterConsumed { get; init; }

    [JsonPropertyName("minRespirationRate")]
    public double? MinRespirationRate { get; init; }

    [JsonPropertyName("maxRespirationRate")]
    public double? MaxRespirationRate { get; init; }

    [JsonPropertyName("avgRespirationRate")]
    public double? AvgRespirationRate { get; init; }

    [JsonPropertyName("trainingEffectLabel")]
    public string? TrainingEffectLabel { get; init; }

    [JsonPropertyName("activityTrainingLoad")]
    public double? ActivityTrainingLoad { get; init; }

    [JsonPropertyName("avgFlow")]
    public double? AvgFlow { get; init; }

    [JsonPropertyName("avgGrit")]
    public double? AvgGrit { get; init; }

    [JsonPropertyName("minActivityLapDuration")]
    public double? MinActivityLapDuration { get; init; }

    [JsonPropertyName("startStress")]
    public double? StartStress { get; init; }

    [JsonPropertyName("endStress")]
    public double? EndStress { get; init; }

    [JsonPropertyName("differenceStress")]
    public double? DifferenceStress { get; init; }

    [JsonPropertyName("directWorkoutFeel")]
    public int? DirectWorkoutFeel { get; init; }

    [JsonPropertyName("directWorkoutRpe")]
    public int? DirectWorkoutRpe { get; init; }

    [JsonPropertyName("directWorkoutComplianceScore")]
    public int? DirectWorkoutComplianceScore { get; init; }

    [JsonPropertyName("targetDuration")]
    public double? TargetDuration { get; init; }

    [JsonPropertyName("targetDistance")]
    public double? TargetDistance { get; init; }

    [JsonPropertyName("targetAverageSpeed")]
    public double? TargetAverageSpeed { get; init; }

    [JsonPropertyName("moderateIntensityMinutes")]
    public int? ModerateIntensityMinutes { get; init; }

    [JsonPropertyName("vigorousIntensityMinutes")]
    public int? VigorousIntensityMinutes { get; init; }

    [JsonPropertyName("steps")]
    public int? Steps { get; init; }

    [JsonPropertyName("avgStress")]
    public double? AvgStress { get; init; }

    [JsonPropertyName("maxStress")]
    public double? MaxStress { get; init; }

    [JsonPropertyName("recoveryHeartRate")]
    public int? RecoveryHeartRate { get; init; }

    [JsonPropertyName("beginPotentialStamina")]
    public double? BeginPotentialStamina { get; init; }

    [JsonPropertyName("endPotentialStamina")]
    public double? EndPotentialStamina { get; init; }

    [JsonPropertyName("minAvailableStamina")]
    public double? MinAvailableStamina { get; init; }

    [JsonPropertyName("gainSolarActivityTime")]
    public double? GainSolarActivityTime { get; init; }

    [JsonPropertyName("avgSolarChargePercent")]
    public double? AvgSolarChargePercent { get; init; }

    [JsonPropertyName("avgEbikeAssistLevelPercent")]
    public double? AvgEbikeAssistLevelPercent { get; init; }

    [JsonPropertyName("avgGradeAdjustedSpeed")]
    public double? AvgGradeAdjustedSpeed { get; init; }

    [JsonPropertyName("avgWheelchairCadence")]
    public double? AvgWheelchairCadence { get; init; }

    [JsonPropertyName("maxWheelchairCadence")]
    public double? MaxWheelchairCadence { get; init; }

    [JsonPropertyName("avgJumpRopeCadence")]
    public double? AvgJumpRopeCadence { get; init; }

    [JsonPropertyName("maxJumpRopeCadence")]
    public double? MaxJumpRopeCadence { get; init; }

    [JsonPropertyName("avgElapsedDurationVerticalSpeed")]
    public double? AvgElapsedDurationVerticalSpeed { get; init; }

    [JsonPropertyName("surfaceTypeUnpavedPercentage")]
    public double? SurfaceTypeUnpavedPercentage { get; init; }

    [JsonPropertyName("differenceBodyBattery")]
    public int? DifferenceBodyBattery { get; init; }

    [JsonPropertyName("beginPackWeight")]
    public double? BeginPackWeight { get; init; }

    [JsonPropertyName("impactLoad")]
    public double? ImpactLoad { get; init; }

    [JsonPropertyName("stepSpeedLoss")]
    public double? StepSpeedLoss { get; init; }

    [JsonPropertyName("stepSpeedLossPercent")]
    public double? StepSpeedLossPercent { get; init; }

    [JsonPropertyName("diveCount")]
    public int? DiveCount { get; init; }

    [JsonPropertyName("longestPoolApneaInterval")]
    public double? LongestPoolApneaInterval { get; init; }

    [JsonPropertyName("avgForce")]
    public double? AvgForce { get; init; }

    [JsonPropertyName("maxForce")]
    public double? MaxForce { get; init; }

    [JsonPropertyName("normalizedForce")]
    public double? NormalizedForce { get; init; }

    [JsonPropertyName("poolApneaBreathHoldDuration")]
    public double? PoolApneaBreathHoldDuration { get; init; }

    [JsonPropertyName("avgSpo2")]
    public int? AvgSpo2 { get; init; }

    [JsonPropertyName("minSpo2")]
    public int? MinSpo2 { get; init; }

    [JsonPropertyName("maxSpo2")]
    public int? MaxSpo2 { get; init; }

    [JsonPropertyName("carbonOffset")]
    public double? CarbonOffset { get; init; }

    [JsonPropertyName("packWeightCalories")]
    public int? PackWeightCalories { get; init; }

    [JsonPropertyName("messageIndex")]
    public int? MessageIndex { get; init; }

    [JsonPropertyName("splitType")]
    public string? SplitType { get; init; }

    [JsonPropertyName("noOfSplits")]
    public int? NoOfSplits { get; init; }

    [JsonPropertyName("averagePowerTarget")]
    public double? AveragePowerTarget { get; init; }

    [JsonPropertyName("numFalls")]
    public int? NumFalls { get; init; }

    [JsonPropertyName("numClimbSends")]
    public int? NumClimbSends { get; init; }

    [JsonPropertyName("numClimbsAttempted")]
    public int? NumClimbsAttempted { get; init; }

    [JsonPropertyName("numClimbsCompleted")]
    public int? NumClimbsCompleted { get; init; }

    [JsonPropertyName("maxElevationGain")]
    public double? MaxElevationGain { get; init; }

    [JsonPropertyName("averageElevationGain")]
    public double? AverageElevationGain { get; init; }

    [JsonPropertyName("maxDistance")]
    public int? MaxDistance { get; init; }

    [JsonPropertyName("maxDistanceWithPrecision")]
    public double? MaxDistanceWithPrecision { get; init; }

    [JsonPropertyName("maxGradeValue")]
    public GradeValue? MaxGradeValue { get; init; }

    [JsonPropertyName("mode")]
    public string? Mode { get; init; }

    [JsonPropertyName("gamesWon")]
    public int? GamesWon { get; init; }

    [JsonPropertyName("swimStraightnessScore")]
    public int? SwimStraightnessScore { get; init; }

    [JsonPropertyName("swimStraightnessExtraDistance")]
    public double? SwimStraightnessExtraDistance { get; init; }

    [JsonPropertyName("weightedMeanBestFiveMaxSpeedOverTenSeconds")]
    public double? WeightedMeanBestFiveMaxSpeedOverTenSeconds { get; init; }

    [JsonPropertyName("maxPisteDifficulty")]
    public string? MaxPisteDifficulty { get; init; }

    [JsonPropertyName("avgReactionTime")]
    public double? AvgReactionTime { get; init; }

    [JsonPropertyName("minReactionTime")]
    public double? MinReactionTime { get; init; }

    [JsonPropertyName("avgStepFrequency")]
    public double? AvgStepFrequency { get; init; }

    [JsonPropertyName("maxStepFrequency")]
    public double? MaxStepFrequency { get; init; }

    [JsonPropertyName("gctAirTimeRatio")]
    public double? GctAirTimeRatio { get; init; }

    [JsonPropertyName("maxAcceleration")]
    public double? MaxAcceleration { get; init; }

    [JsonPropertyName("avgMaxAcceleration")]
    public double? AvgMaxAcceleration { get; init; }

    [JsonPropertyName("avgMaxSpeed")]
    public double? AvgMaxSpeed { get; init; }

    [JsonPropertyName("minStanceTime")]
    public double? MinStanceTime { get; init; }

    [JsonPropertyName("avgStanceTime")]
    public double? AvgStanceTime { get; init; }

    [JsonPropertyName("avgStanceTimePercent")]
    public double? AvgStanceTimePercent { get; init; }

    [JsonPropertyName("avgStepLength")]
    public double? AvgStepLength { get; init; }

    [JsonPropertyName("maxStepLength")]
    public double? MaxStepLength { get; init; }

    [JsonPropertyName("avgDistanceToMaxSpeed")]
    public double? AvgDistanceToMaxSpeed { get; init; }

    [JsonPropertyName("avgPackWeight")]
    public int? AvgPackWeight { get; init; }

    [JsonPropertyName("maxPackWeight")]
    public int? MaxPackWeight { get; init; }

    [JsonPropertyName("maxDuration")]
    public double? MaxDuration { get; init; }

    [JsonPropertyName("decoDive")]
    public bool? DecoDive { get; init; }
}

public sealed record VideoGameInfo
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }
}

public sealed record DeviceDisplayUnits
{
    [JsonPropertyName("distanceDisplayMeasure")]
    public string? DistanceDisplayMeasure { get; init; }

    [JsonPropertyName("elevationDisplayMeasure")]
    public string? ElevationDisplayMeasure { get; init; }

    [JsonPropertyName("speedDisplayMeasure")]
    public string? SpeedDisplayMeasure { get; init; }

    [JsonPropertyName("verticalSpeedDisplayMeasure")]
    public string? VerticalSpeedDisplayMeasure { get; init; }
}

public sealed record ApplicationFormat
{
    [JsonPropertyName("formatId")]
    public long? FormatId { get; init; }

    [JsonPropertyName("formatKey")]
    public string? FormatKey { get; init; }
}

public sealed record UserInfoDto
{
    [JsonPropertyName("userProfilePk")]
    public long? UserProfilePk { get; init; }

    [JsonPropertyName("displayname")]
    public string? DisplayName { get; init; }

    [JsonPropertyName("fullname")]
    public string? FullName { get; init; }

    [JsonPropertyName("profileImageUrlLarge")]
    public string? ProfileImageUrlLarge { get; init; }

    [JsonPropertyName("profileImageUrlMedium")]
    public string? ProfileImageUrlMedium { get; init; }

    [JsonPropertyName("profileImageUrlSmall")]
    public string? ProfileImageUrlSmall { get; init; }
}

public sealed record SensorInfo
{
    [JsonPropertyName("manufacturer")]
    public string? Manufacturer { get; init; }

    [JsonPropertyName("serialNumber")]
    public long? SerialNumber { get; init; }

    [JsonPropertyName("sku")]
    public string? Sku { get; init; }

    [JsonPropertyName("fitProductNumber")]
    public int? FitProductNumber { get; init; }

    [JsonPropertyName("sourceType")]
    public string? SourceType { get; init; }

    [JsonPropertyName("antplusDeviceType")]
    public string? AntplusDeviceType { get; init; }

    [JsonPropertyName("localDeviceType")]
    public string? LocalDeviceType { get; init; }

    [JsonPropertyName("bodyLocation")]
    public string? BodyLocation { get; init; }

    [JsonPropertyName("softwareVersion")]
    public float? SoftwareVersion { get; init; }

    [JsonPropertyName("batteryStatus")]
    public string? BatteryStatus { get; init; }

    [JsonPropertyName("bleDeviceType")]
    public string? BleDeviceType { get; init; }

    [JsonPropertyName("productName")]
    public string? ProductName { get; init; }

    [JsonPropertyName("batteryLevel")]
    public int? BatteryLevel { get; init; }
}

public sealed record ActivityImage
{
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("smallUrl")]
    public string? SmallUrl { get; init; }

    [JsonPropertyName("mediumUrl")]
    public string? MediumUrl { get; init; }

    [JsonPropertyName("expirationTimestamp")]
    public long? ExpirationTimestamp { get; init; }
}

public sealed record EBikeAssistModeInfo
{
    [JsonPropertyName("ebikeAssistMode")]
    public int? EbikeAssistMode { get; init; }

    [JsonPropertyName("ebikeAssistModeName")]
    public string? EbikeAssistModeName { get; init; }
}

public sealed record CalendarEventInfo
{
    [JsonPropertyName("completionTargetValue")]
    public float? CompletionTargetValue { get; init; }

    [JsonPropertyName("completionTargetUnitType")]
    public string? CompletionTargetUnitType { get; init; }

    [JsonPropertyName("customGoalValue")]
    public float? CustomGoalValue { get; init; }

    [JsonPropertyName("customGoalUnitType")]
    public string? CustomGoalUnitType { get; init; }
}

public sealed record Unit
{
    [JsonPropertyName("unitKey")]
    public string? UnitKey { get; init; }
}

public sealed record DiveSettings
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("model")]
    public int? Model { get; init; }

    [JsonPropertyName("gfLow")]
    public int? GfLow { get; init; }

    [JsonPropertyName("gfHigh")]
    public int? GfHigh { get; init; }

    [JsonPropertyName("waterType")]
    public int? WaterType { get; init; }

    [JsonPropertyName("waterDensity")]
    public float? WaterDensity { get; init; }

    [JsonPropertyName("ccrLowSetpointSwitchMode")]
    public int? CcrLowSetpointSwitchMode { get; init; }

    [JsonPropertyName("ccrLowSetpoint")]
    public float? CcrLowSetpoint { get; init; }

    [JsonPropertyName("ccrLowSetpointDepth")]
    public float? CcrLowSetpointDepth { get; init; }

    [JsonPropertyName("ccrHighSetpointSwitchMode")]
    public int? CcrHighSetpointSwitchMode { get; init; }

    [JsonPropertyName("ccrHighSetpoint")]
    public float? CcrHighSetpoint { get; init; }

    [JsonPropertyName("ccrHighSetpointDepth")]
    public float? CcrHighSetpointDepth { get; init; }
}

public sealed record DiveGas
{
    [JsonPropertyName("heliumContent")]
    public int? HeliumContent { get; init; }

    [JsonPropertyName("oxygenContent")]
    public int? OxygenContent { get; init; }

    [JsonPropertyName("status")]
    public int? Status { get; init; }

    [JsonPropertyName("gasIndex")]
    public int? GasIndex { get; init; }

    [JsonPropertyName("volume")]
    public double? Volume { get; init; }

    [JsonPropertyName("volumeUnit")]
    public Unit? VolumeUnit { get; init; }

    [JsonPropertyName("tankType")]
    public string? TankType { get; init; }

    [JsonPropertyName("tankStartingPressure")]
    public double? TankStartingPressure { get; init; }

    [JsonPropertyName("tankStartingPressureUnit")]
    public Unit? TankStartingPressureUnit { get; init; }

    [JsonPropertyName("tankEndingPressure")]
    public double? TankEndingPressure { get; init; }

    [JsonPropertyName("tankEndingPressureUnit")]
    public Unit? TankEndingPressureUnit { get; init; }

    [JsonPropertyName("tankSize")]
    public double? TankSize { get; init; }

    [JsonPropertyName("tankSizeUnit")]
    public Unit? TankSizeUnit { get; init; }

    [JsonPropertyName("sacRate")]
    public double? SacRate { get; init; }

    [JsonPropertyName("gasMode")]
    public int? GasMode { get; init; }
}

public sealed record GradeValue
{
    [JsonPropertyName("valueKey")]
    public string? ValueKey { get; init; }

    [JsonPropertyName("scale")]
    public string? Scale { get; init; }
}

public sealed record SummarizedActivity
{
    [JsonPropertyName("activityId")]
    public long? ActivityId { get; init; }

    [JsonPropertyName("activityName")]
    public string? ActivityName { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("startTimeLocal")]
    public string? StartTimeLocal { get; init; }

    [JsonPropertyName("startTimeGMT")]
    public string? StartTimeGmt { get; init; }

    [JsonPropertyName("activityType")]
    public ActivityType? ActivityType { get; init; }

    [JsonPropertyName("eventType")]
    public EventType? EventType { get; init; }

    [JsonPropertyName("comments")]
    public IReadOnlyList<ActivityComment>? Comments { get; init; }

    [JsonPropertyName("isFavorite")]
    public bool? IsFavorite { get; init; }

    [JsonPropertyName("isPR")]
    public bool? IsPr { get; init; }

    [JsonPropertyName("isAutoCalcCalories")]
    public bool? IsAutoCalcCalories { get; init; }

    [JsonPropertyName("isParent")]
    public bool? IsParent { get; init; }

    [JsonPropertyName("parentId")]
    public long? ParentId { get; init; }

    [JsonPropertyName("distance")]
    public double? Distance { get; init; }

    [JsonPropertyName("duration")]
    public double? Duration { get; init; }

    [JsonPropertyName("elapsedDuration")]
    public double? ElapsedDuration { get; init; }

    [JsonPropertyName("movingDuration")]
    public double? MovingDuration { get; init; }

    [JsonPropertyName("elevationGain")]
    public double? ElevationGain { get; init; }

    [JsonPropertyName("elevationLoss")]
    public double? ElevationLoss { get; init; }

    [JsonPropertyName("averageSpeed")]
    public double? AverageSpeed { get; init; }

    [JsonPropertyName("maxSpeed")]
    public double? MaxSpeed { get; init; }

    [JsonPropertyName("startLatitude")]
    public double? StartLatitude { get; init; }

    [JsonPropertyName("startLongitude")]
    public double? StartLongitude { get; init; }

    [JsonPropertyName("hasPolyline")]
    public bool? HasPolyline { get; init; }

    [JsonPropertyName("hasImages")]
    public bool? HasImages { get; init; }

    [JsonPropertyName("ownerId")]
    public long? OwnerId { get; init; }

    [JsonPropertyName("ownerDisplayName")]
    public string? OwnerDisplayName { get; init; }

    [JsonPropertyName("ownerFullName")]
    public string? OwnerFullName { get; init; }

    [JsonPropertyName("ownerProfileImageUrlSmall")]
    public string? OwnerProfileImageUrlSmall { get; init; }

    [JsonPropertyName("ownerProfileImageUrlMedium")]
    public string? OwnerProfileImageUrlMedium { get; init; }

    [JsonPropertyName("ownerProfileImageUrlLarge")]
    public string? OwnerProfileImageUrlLarge { get; init; }

    [JsonPropertyName("calories")]
    public double? Calories { get; init; }

    [JsonPropertyName("bmrCalories")]
    public double? BmrCalories { get; init; }

    [JsonPropertyName("averageHR")]
    public double? AverageHr { get; init; }

    [JsonPropertyName("maxHR")]
    public double? MaxHr { get; init; }

    [JsonPropertyName("averageRunningCadenceInStepsPerMinute")]
    public double? AverageRunningCadenceInStepsPerMinute { get; init; }

    [JsonPropertyName("maxRunningCadenceInStepsPerMinute")]
    public double? MaxRunningCadenceInStepsPerMinute { get; init; }

    [JsonPropertyName("maxLapAvgRunCadence")]
    public double? MaxLapAvgRunCadence { get; init; }

    [JsonPropertyName("averageBikingCadenceInRevPerMinute")]
    public double? AverageBikingCadenceInRevPerMinute { get; init; }

    [JsonPropertyName("maxBikingCadenceInRevPerMinute")]
    public double? MaxBikingCadenceInRevPerMinute { get; init; }

    [JsonPropertyName("averageSwimCadenceInStrokesPerMinute")]
    public double? AverageSwimCadenceInStrokesPerMinute { get; init; }

    [JsonPropertyName("maxSwimCadenceInStrokesPerMinute")]
    public double? MaxSwimCadenceInStrokesPerMinute { get; init; }

    [JsonPropertyName("averageSwolf")]
    public double? AverageSwolf { get; init; }

    [JsonPropertyName("activeLengths")]
    public long? ActiveLengths { get; init; }

    [JsonPropertyName("steps")]
    public long? Steps { get; init; }

    [JsonPropertyName("numberOfActivityLikes")]
    public int? NumberOfActivityLikes { get; init; }

    [JsonPropertyName("numberOfActivityComments")]
    public int? NumberOfActivityComments { get; init; }

    [JsonPropertyName("likedByUser")]
    public bool? LikedByUser { get; init; }

    [JsonPropertyName("commentedByUser")]
    public bool? CommentedByUser { get; init; }

    [JsonPropertyName("activityLikeDisplayNames")]
    public IReadOnlyList<string>? ActivityLikeDisplayNames { get; init; }

    [JsonPropertyName("activityLikeFullNames")]
    public IReadOnlyList<string>? ActivityLikeFullNames { get; init; }

    [JsonPropertyName("activityLikeProfileImageUrls")]
    public IReadOnlyList<string>? ActivityLikeProfileImageUrls { get; init; }

    [JsonPropertyName("requestorRelationship")]
    public string? RequestorRelationship { get; init; }

    [JsonPropertyName("privacy")]
    public AccessControlRule? Privacy { get; init; }

    [JsonPropertyName("poolLength")]
    public double? PoolLength { get; init; }

    [JsonPropertyName("unitOfPoolLength")]
    public Unit? UnitOfPoolLength { get; init; }

    [JsonPropertyName("hasVideo")]
    public bool? HasVideo { get; init; }

    [JsonPropertyName("videoUrl")]
    public string? VideoUrl { get; init; }

    [JsonPropertyName("beginTimestamp")]
    public long? BeginTimestamp { get; init; }

    [JsonPropertyName("sportTypeId")]
    public int? SportTypeId { get; init; }

    [JsonPropertyName("avgPower")]
    public double? AvgPower { get; init; }

    [JsonPropertyName("maxPower")]
    public double? MaxPower { get; init; }

    [JsonPropertyName("aerobicTrainingEffect")]
    public double? AerobicTrainingEffect { get; init; }

    [JsonPropertyName("anaerobicTrainingEffect")]
    public double? AnaerobicTrainingEffect { get; init; }

    [JsonPropertyName("strokes")]
    public double? Strokes { get; init; }

    [JsonPropertyName("normPower")]
    public double? NormPower { get; init; }

    [JsonPropertyName("leftBalance")]
    public double? LeftBalance { get; init; }

    [JsonPropertyName("rightBalance")]
    public double? RightBalance { get; init; }

    [JsonPropertyName("avgLeftBalance")]
    public double? AvgLeftBalance { get; init; }

    [JsonPropertyName("max20MinPower")]
    public double? Max20MinPower { get; init; }

    [JsonPropertyName("avgVerticalOscillation")]
    public double? AvgVerticalOscillation { get; init; }

    [JsonPropertyName("avgGroundContactTime")]
    public double? AvgGroundContactTime { get; init; }

    [JsonPropertyName("avgStrideLength")]
    public double? AvgStrideLength { get; init; }

    [JsonPropertyName("avgFractionalCadence")]
    public double? AvgFractionalCadence { get; init; }

    [JsonPropertyName("maxFractionalCadence")]
    public double? MaxFractionalCadence { get; init; }

    [JsonPropertyName("trainingStressScore")]
    public double? TrainingStressScore { get; init; }

    [JsonPropertyName("intensityFactor")]
    public double? IntensityFactor { get; init; }

    [JsonPropertyName("vO2MaxValue")]
    public double? VO2MaxValue { get; init; }

    [JsonPropertyName("avgVerticalRatio")]
    public double? AvgVerticalRatio { get; init; }

    [JsonPropertyName("avgGroundContactBalance")]
    public double? AvgGroundContactBalance { get; init; }

    [JsonPropertyName("lactateThresholdBpm")]
    public double? LactateThresholdBpm { get; init; }

    [JsonPropertyName("getlactateThresholdSpeed")]
    public double? GetlactateThresholdSpeed { get; init; }

    [JsonPropertyName("maxFtp")]
    public double? MaxFtp { get; init; }

    [JsonPropertyName("avgStrokeDistance")]
    public double? AvgStrokeDistance { get; init; }

    [JsonPropertyName("avgStrokeCadence")]
    public double? AvgStrokeCadence { get; init; }

    [JsonPropertyName("maxStrokeCadence")]
    public double? MaxStrokeCadence { get; init; }

    [JsonPropertyName("avgStrokes")]
    public double? AvgStrokes { get; init; }

    [JsonPropertyName("minStrokes")]
    public double? MinStrokes { get; init; }

    [JsonPropertyName("minTemperature")]
    public double? MinTemperature { get; init; }

    [JsonPropertyName("maxTemperature")]
    public double? MaxTemperature { get; init; }

    [JsonPropertyName("minElevation")]
    public double? MinElevation { get; init; }

    [JsonPropertyName("maxElevation")]
    public double? MaxElevation { get; init; }

    [JsonPropertyName("avgElevation")]
    public double? AvgElevation { get; init; }

    [JsonPropertyName("avgDoubleCadence")]
    public double? AvgDoubleCadence { get; init; }

    [JsonPropertyName("maxDoubleCadence")]
    public double? MaxDoubleCadence { get; init; }

    [JsonPropertyName("isElevationCorrected")]
    public bool? IsElevationCorrected { get; init; }

    [JsonPropertyName("summarizedExerciseSets")]
    public IReadOnlyList<SummarizedExerciseSet>? SummarizedExerciseSets { get; init; }

    [JsonPropertyName("maxDepth")]
    public double? MaxDepth { get; init; }

    [JsonPropertyName("avgDepth")]
    public double? AvgDepth { get; init; }

    [JsonPropertyName("surfaceInterval")]
    public double? SurfaceInterval { get; init; }

    [JsonPropertyName("startN2")]
    public double? StartN2 { get; init; }

    [JsonPropertyName("endN2")]
    public double? EndN2 { get; init; }

    [JsonPropertyName("startCns")]
    public double? StartCns { get; init; }

    [JsonPropertyName("endCns")]
    public double? EndCns { get; init; }

    [JsonPropertyName("isDecoDive")]
    public bool? IsDecoDive { get; init; }

    [JsonPropertyName("summarizedDiveInfo")]
    public SummarizedDiveInfo? SummarizedDiveInfo { get; init; }

    [JsonPropertyName("diveCount")]
    public int? DiveCount { get; init; }

    [JsonPropertyName("activityLikeAuthors")]
    public IReadOnlyList<UserInfoDto>? ActivityLikeAuthors { get; init; }

    [JsonPropertyName("avgVerticalSpeed")]
    public double? AvgVerticalSpeed { get; init; }

    [JsonPropertyName("maxVerticalSpeed")]
    public double? MaxVerticalSpeed { get; init; }

    [JsonPropertyName("floorsClimbed")]
    public double? FloorsClimbed { get; init; }

    [JsonPropertyName("floorsDescended")]
    public double? FloorsDescended { get; init; }

    [JsonPropertyName("manufacturer")]
    public string? Manufacturer { get; init; }

    [JsonPropertyName("diveNumber")]
    public long? DiveNumber { get; init; }

    [JsonPropertyName("locationName")]
    public string? LocationName { get; init; }

    [JsonPropertyName("bottomTime")]
    public double? BottomTime { get; init; }

    [JsonPropertyName("lapCount")]
    public int? LapCount { get; init; }

    [JsonPropertyName("endLatitude")]
    public double? EndLatitude { get; init; }

    [JsonPropertyName("endLongitude")]
    public double? EndLongitude { get; init; }

    [JsonPropertyName("flow")]
    public double? Flow { get; init; }

    [JsonPropertyName("grit")]
    public double? Grit { get; init; }

    [JsonPropertyName("jumpCount")]
    public int? JumpCount { get; init; }

    [JsonPropertyName("caloriesEstimated")]
    public double? CaloriesEstimated { get; init; }

    [JsonPropertyName("caloriesConsumed")]
    public double? CaloriesConsumed { get; init; }

    [JsonPropertyName("waterEstimated")]
    public double? WaterEstimated { get; init; }

    [JsonPropertyName("waterConsumed")]
    public double? WaterConsumed { get; init; }

    [JsonPropertyName("maxAvgPower_1")]
    public int? MaxAvgPower_1 { get; init; }

    [JsonPropertyName("maxAvgPower_2")]
    public int? MaxAvgPower_2 { get; init; }

    [JsonPropertyName("maxAvgPower_5")]
    public int? MaxAvgPower_5 { get; init; }

    [JsonPropertyName("maxAvgPower_10")]
    public int? MaxAvgPower_10 { get; init; }

    [JsonPropertyName("maxAvgPower_20")]
    public int? MaxAvgPower_20 { get; init; }

    [JsonPropertyName("maxAvgPower_30")]
    public int? MaxAvgPower_30 { get; init; }

    [JsonPropertyName("maxAvgPower_60")]
    public int? MaxAvgPower_60 { get; init; }

    [JsonPropertyName("maxAvgPower_120")]
    public int? MaxAvgPower_120 { get; init; }

    [JsonPropertyName("maxAvgPower_300")]
    public int? MaxAvgPower_300 { get; init; }

    [JsonPropertyName("maxAvgPower_600")]
    public int? MaxAvgPower_600 { get; init; }

    [JsonPropertyName("maxAvgPower_1200")]
    public int? MaxAvgPower_1200 { get; init; }

    [JsonPropertyName("maxAvgPower_1800")]
    public int? MaxAvgPower_1800 { get; init; }

    [JsonPropertyName("maxAvgPower_3600")]
    public int? MaxAvgPower_3600 { get; init; }

    [JsonPropertyName("maxAvgPower_7200")]
    public int? MaxAvgPower_7200 { get; init; }

    [JsonPropertyName("maxAvgPower_18000")]
    public int? MaxAvgPower_18000 { get; init; }

    [JsonPropertyName("excludeFromPowerCurveReports")]
    public bool? ExcludeFromPowerCurveReports { get; init; }

    [JsonPropertyName("totalSets")]
    public int? TotalSets { get; init; }

    [JsonPropertyName("activeSets")]
    public int? ActiveSets { get; init; }

    [JsonPropertyName("totalReps")]
    public int? TotalReps { get; init; }

    [JsonPropertyName("minRespirationRate")]
    public double? MinRespirationRate { get; init; }

    [JsonPropertyName("maxRespirationRate")]
    public double? MaxRespirationRate { get; init; }

    [JsonPropertyName("avgRespirationRate")]
    public double? AvgRespirationRate { get; init; }

    [JsonPropertyName("trainingEffectLabel")]
    public string? TrainingEffectLabel { get; init; }

    [JsonPropertyName("activityTrainingLoad")]
    public double? ActivityTrainingLoad { get; init; }

    [JsonPropertyName("avgFlow")]
    public double? AvgFlow { get; init; }

    [JsonPropertyName("avgGrit")]
    public double? AvgGrit { get; init; }

    [JsonPropertyName("minActivityLapDuration")]
    public double? MinActivityLapDuration { get; init; }

    [JsonPropertyName("avgStress")]
    public double? AvgStress { get; init; }

    [JsonPropertyName("startStress")]
    public double? StartStress { get; init; }

    [JsonPropertyName("endStress")]
    public double? EndStress { get; init; }

    [JsonPropertyName("differenceStress")]
    public double? DifferenceStress { get; init; }

    [JsonPropertyName("maxStress")]
    public double? MaxStress { get; init; }

    [JsonPropertyName("aerobicTrainingEffectMessage")]
    public string? AerobicTrainingEffectMessage { get; init; }

    [JsonPropertyName("anaerobicTrainingEffectMessage")]
    public string? AnaerobicTrainingEffectMessage { get; init; }

    [JsonPropertyName("splitSummaries")]
    public IReadOnlyList<MinimalSplitSummary>? SplitSummaries { get; init; }

    [JsonPropertyName("isManualActivity")]
    public bool? IsManualActivity { get; init; }

    [JsonPropertyName("moderateIntensityMinutes")]
    public int? ModerateIntensityMinutes { get; init; }

    [JsonPropertyName("vigorousIntensityMinutes")]
    public int? VigorousIntensityMinutes { get; init; }

    [JsonPropertyName("maxBottomTime")]
    public double? MaxBottomTime { get; init; }

    [JsonPropertyName("hasSeedFirstbeatProfile")]
    public bool? HasSeedFirstbeatProfile { get; init; }

    [JsonPropertyName("avgGradeAdjustedSpeed")]
    public double? AvgGradeAdjustedSpeed { get; init; }

    [JsonPropertyName("avgWheelchairCadence")]
    public double? AvgWheelchairCadence { get; init; }

    [JsonPropertyName("maxWheelchairCadence")]
    public double? MaxWheelchairCadence { get; init; }

    [JsonPropertyName("avgJumpRopeCadence")]
    public double? AvgJumpRopeCadence { get; init; }

    [JsonPropertyName("maxJumpRopeCadence")]
    public double? MaxJumpRopeCadence { get; init; }

    [JsonPropertyName("gameName")]
    public string? GameName { get; init; }

    [JsonPropertyName("differenceBodyBattery")]
    public int? DifferenceBodyBattery { get; init; }

    [JsonPropertyName("gameType")]
    public string? GameType { get; init; }

    [JsonPropertyName("beginPackWeight")]
    public double? BeginPackWeight { get; init; }

    [JsonPropertyName("fastestSplit_1000")]
    public double? FastestSplit_1000 { get; init; }

    [JsonPropertyName("fastestSplit_1609")]
    public double? FastestSplit_1609 { get; init; }

    [JsonPropertyName("fastestSplit_5000")]
    public double? FastestSplit_5000 { get; init; }

    [JsonPropertyName("fastestSplit_10000")]
    public double? FastestSplit_10000 { get; init; }

    [JsonPropertyName("fastestSplit_21098")]
    public double? FastestSplit_21098 { get; init; }

    [JsonPropertyName("fastestSplit_42195")]
    public double? FastestSplit_42195 { get; init; }

    [JsonPropertyName("fastestSplit_40000")]
    public double? FastestSplit_40000 { get; init; }

    [JsonPropertyName("fastestSplit_100")]
    public double? FastestSplit_100 { get; init; }

    [JsonPropertyName("fastestSplit_400")]
    public double? FastestSplit_400 { get; init; }

    [JsonPropertyName("fastestSplit_750")]
    public double? FastestSplit_750 { get; init; }

    [JsonPropertyName("fastestSplit_1500")]
    public double? FastestSplit_1500 { get; init; }

    [JsonPropertyName("fastestSplit_91")]
    public double? FastestSplit_91 { get; init; }

    [JsonPropertyName("fastestSplit_457")]
    public double? FastestSplit_457 { get; init; }

    [JsonPropertyName("fastestSplit_914")]
    public double? FastestSplit_914 { get; init; }

    [JsonPropertyName("fastestSplit_1508")]
    public double? FastestSplit_1508 { get; init; }

    [JsonPropertyName("impactLoad")]
    public double? ImpactLoad { get; init; }

    [JsonPropertyName("avgStepSpeedLoss")]
    public double? AvgStepSpeedLoss { get; init; }

    [JsonPropertyName("avgStepSpeedLossPercent")]
    public double? AvgStepSpeedLossPercent { get; init; }

    [JsonPropertyName("hrTimeInZone_1")]
    public double? HrTimeInZone_1 { get; init; }

    [JsonPropertyName("hrTimeInZone_2")]
    public double? HrTimeInZone_2 { get; init; }

    [JsonPropertyName("hrTimeInZone_3")]
    public double? HrTimeInZone_3 { get; init; }

    [JsonPropertyName("hrTimeInZone_4")]
    public double? HrTimeInZone_4 { get; init; }

    [JsonPropertyName("hrTimeInZone_5")]
    public double? HrTimeInZone_5 { get; init; }

    [JsonPropertyName("powerTimeInZone_1")]
    public double? PowerTimeInZone_1 { get; init; }

    [JsonPropertyName("powerTimeInZone_2")]
    public double? PowerTimeInZone_2 { get; init; }

    [JsonPropertyName("powerTimeInZone_3")]
    public double? PowerTimeInZone_3 { get; init; }

    [JsonPropertyName("powerTimeInZone_4")]
    public double? PowerTimeInZone_4 { get; init; }

    [JsonPropertyName("powerTimeInZone_5")]
    public double? PowerTimeInZone_5 { get; init; }

    [JsonPropertyName("powerTimeInZone_6")]
    public double? PowerTimeInZone_6 { get; init; }

    [JsonPropertyName("powerTimeInZone_7")]
    public double? PowerTimeInZone_7 { get; init; }

    [JsonPropertyName("longestPoolApneaInterval")]
    public double? LongestPoolApneaInterval { get; init; }

    [JsonPropertyName("avgForce")]
    public double? AvgForce { get; init; }

    [JsonPropertyName("maxForce")]
    public double? MaxForce { get; init; }

    [JsonPropertyName("normalizedForce")]
    public double? NormalizedForce { get; init; }

    [JsonPropertyName("poolApneaBreathHoldDuration")]
    public double? PoolApneaBreathHoldDuration { get; init; }

    [JsonPropertyName("deviceDisplayUnitsDTO")]
    public DeviceDisplayUnits? DeviceDisplayUnitsDto { get; init; }

    [JsonPropertyName("endTimeGMT")]
    public string? EndTimeGmt { get; init; }

    [JsonPropertyName("qualifyingDive")]
    public bool? QualifyingDive { get; init; }

    [JsonPropertyName("multiDayActivityUUIDs")]
    public IReadOnlyList<Guid>? MultiDayActivityUuids { get; init; }

    [JsonPropertyName("activityUUID")]
    public Guid? ActivityUuid { get; init; }

    [JsonPropertyName("carbonOffset")]
    public double? CarbonOffset { get; init; }

    [JsonPropertyName("packWeightCalories")]
    public int? PackWeightCalories { get; init; }

    [JsonPropertyName("standingTime")]
    public double? StandingTime { get; init; }

    [JsonPropertyName("seatedTime")]
    public double? SeatedTime { get; init; }

    [JsonPropertyName("maxStandingPower")]
    public double? MaxStandingPower { get; init; }

    [JsonPropertyName("maxSeatedPower")]
    public double? MaxSeatedPower { get; init; }

    [JsonPropertyName("avgStandingPower")]
    public double? AvgStandingPower { get; init; }

    [JsonPropertyName("avgSeatedPower")]
    public double? AvgSeatedPower { get; init; }

    [JsonPropertyName("parent")]
    public bool? Parent { get; init; }

    [JsonPropertyName("decoDive")]
    public bool? DecoDive { get; init; }

    [JsonPropertyName("elevationCorrected")]
    public bool? ElevationCorrected { get; init; }

    [JsonPropertyName("pr")]
    public bool? Pr { get; init; }

    [JsonPropertyName("manualActivity")]
    public bool? ManualActivity { get; init; }

    [JsonPropertyName("favorite")]
    public bool? Favorite { get; init; }

    [JsonPropertyName("autoCalcCalories")]
    public bool? AutoCalcCalories { get; init; }
}

public sealed record ActivityComment
{
    [JsonPropertyName("conversationCommentUuid")]
    public string? ConversationCommentUuid { get; init; }

    [JsonPropertyName("conversationCommentPk")]
    public long? ConversationCommentPk { get; init; }

    [JsonPropertyName("conversationUuid")]
    public string? ConversationUuid { get; init; }

    [JsonPropertyName("activityCommentPk")]
    public long? ActivityCommentPk { get; init; }

    [JsonPropertyName("authorSocProfilePk")]
    public long? AuthorSocProfilePk { get; init; }

    [JsonPropertyName("authorDisplayName")]
    public string? AuthorDisplayName { get; init; }

    [JsonPropertyName("authorFullName")]
    public string? AuthorFullName { get; init; }

    [JsonPropertyName("authorUserProfilePk")]
    public long? AuthorUserProfilePk { get; init; }

    [JsonPropertyName("authorImageUrl")]
    public string? AuthorImageUrl { get; init; }

    [JsonPropertyName("body")]
    public string? Body { get; init; }

    [JsonPropertyName("activityId")]
    public long? ActivityId { get; init; }

    [JsonPropertyName("activityCommentLikeCount")]
    public int? ActivityCommentLikeCount { get; init; }

    [JsonPropertyName("requestorCanEdit")]
    public bool? RequestorCanEdit { get; init; }

    [JsonPropertyName("requestorCanDelete")]
    public bool? RequestorCanDelete { get; init; }

    [JsonPropertyName("authorPro")]
    public bool? AuthorPro { get; init; }

    [JsonPropertyName("createDate")]
    public DateTimeOffset? CreateDate { get; init; }

    [JsonPropertyName("lastUpdatedDate")]
    public DateTimeOffset? LastUpdatedDate { get; init; }

    [JsonPropertyName("activityCommentLikedByUser")]
    public bool? ActivityCommentLikedByUser { get; init; }

    [JsonPropertyName("activityCommentLikeDisplayNames")]
    public IReadOnlyList<string>? ActivityCommentLikeDisplayNames { get; init; }

    [JsonPropertyName("activityCommentLikeFullNames")]
    public IReadOnlyList<string>? ActivityCommentLikeFullNames { get; init; }

    [JsonPropertyName("groupPk")]
    public long? GroupPk { get; init; }

    [JsonPropertyName("activityCommentLikeAuthors")]
    public IReadOnlyList<UserInfoDto>? ActivityCommentLikeAuthors { get; init; }
}

public sealed record SummarizedExerciseSet
{
    [JsonPropertyName("category")]
    public string? Category { get; init; }

    [JsonPropertyName("subCategory")]
    public string? SubCategory { get; init; }

    [JsonPropertyName("reps")]
    public int? Reps { get; init; }

    [JsonPropertyName("volume")]
    public int? Volume { get; init; }

    [JsonPropertyName("duration")]
    public double? Duration { get; init; }

    [JsonPropertyName("sets")]
    public int? Sets { get; init; }

    [JsonPropertyName("maxWeight")]
    public int? MaxWeight { get; init; }

    [JsonPropertyName("peakPower")]
    public double? PeakPower { get; init; }

    [JsonPropertyName("concentricMeanVelocity")]
    public double? ConcentricMeanVelocity { get; init; }
}

public sealed record SummarizedDiveInfo
{
    [JsonPropertyName("weight")]
    public double? Weight { get; init; }

    [JsonPropertyName("weightUnit")]
    public Unit? WeightUnit { get; init; }

    [JsonPropertyName("visibility")]
    public double? Visibility { get; init; }

    [JsonPropertyName("visibilityUnit")]
    public Unit? VisibilityUnit { get; init; }

    [JsonPropertyName("surfaceCondition")]
    public string? SurfaceCondition { get; init; }

    [JsonPropertyName("current")]
    public string? Current { get; init; }

    [JsonPropertyName("waterType")]
    public int? WaterType { get; init; }

    [JsonPropertyName("waterDensity")]
    public float? WaterDensity { get; init; }

    [JsonPropertyName("summarizedDiveGases")]
    public IReadOnlyList<SummarizedDiveGas>? SummarizedDiveGases { get; init; }

    [JsonPropertyName("totalSurfaceTime")]
    public long? TotalSurfaceTime { get; init; }
}

public sealed record MinimalSplitSummary
{
    [JsonPropertyName("noOfSplits")]
    public int? NoOfSplits { get; init; }

    [JsonPropertyName("maxGradeValue")]
    public GradeValue? MaxGradeValue { get; init; }

    [JsonPropertyName("totalAscent")]
    public double? TotalAscent { get; init; }

    [JsonPropertyName("duration")]
    public double? Duration { get; init; }

    [JsonPropertyName("splitType")]
    public string? SplitType { get; init; }

    [JsonPropertyName("numClimbSends")]
    public int? NumClimbSends { get; init; }

    [JsonPropertyName("maxElevationGain")]
    public double? MaxElevationGain { get; init; }

    [JsonPropertyName("averageElevationGain")]
    public double? AverageElevationGain { get; init; }

    [JsonPropertyName("maxDistance")]
    public int? MaxDistance { get; init; }

    [JsonPropertyName("maxDistanceWithPrecision")]
    public double? MaxDistanceWithPrecision { get; init; }

    [JsonPropertyName("distance")]
    public double? Distance { get; init; }

    [JsonPropertyName("averageSpeed")]
    public double? AverageSpeed { get; init; }

    [JsonPropertyName("maxSpeed")]
    public double? MaxSpeed { get; init; }

    [JsonPropertyName("mode")]
    public string? Mode { get; init; }

    [JsonPropertyName("numFalls")]
    public int? NumFalls { get; init; }

    [JsonPropertyName("avgStress")]
    public double? AvgStress { get; init; }

    [JsonPropertyName("avgStressWin")]
    public double? AvgStressWin { get; init; }

    [JsonPropertyName("avgStressLoss")]
    public double? AvgStressLoss { get; init; }

    [JsonPropertyName("avgStressDraw")]
    public double? AvgStressDraw { get; init; }

    [JsonPropertyName("gamesWon")]
    public int? GamesWon { get; init; }

    [JsonPropertyName("gamesNotWon")]
    public int? GamesNotWon { get; init; }

    [JsonPropertyName("gamesAverageWon")]
    public double? GamesAverageWon { get; init; }

    [JsonPropertyName("elevationLoss")]
    public double? ElevationLoss { get; init; }

    [JsonPropertyName("maxPackWeight")]
    public int? MaxPackWeight { get; init; }

    [JsonPropertyName("avgPackWeight")]
    public int? AvgPackWeight { get; init; }

    [JsonPropertyName("maxDuration")]
    public double? MaxDuration { get; init; }

    [JsonPropertyName("avgReactionTime")]
    public double? AvgReactionTime { get; init; }

    [JsonPropertyName("minReactionTime")]
    public double? MinReactionTime { get; init; }

    [JsonPropertyName("avgDistanceToMaxSpeed")]
    public double? AvgDistanceToMaxSpeed { get; init; }

    [JsonPropertyName("avgStepFrequency")]
    public double? AvgStepFrequency { get; init; }

    [JsonPropertyName("maxStepFrequency")]
    public double? MaxStepFrequency { get; init; }

    [JsonPropertyName("avgStepLength")]
    public double? AvgStepLength { get; init; }

    [JsonPropertyName("verticalRatio")]
    public double? VerticalRatio { get; init; }

    [JsonPropertyName("verticalOscillation")]
    public double? VerticalOscillation { get; init; }

    [JsonPropertyName("avgGroundContactBalanceLeft")]
    public double? AvgGroundContactBalanceLeft { get; init; }

    [JsonPropertyName("avgGroundContactTime")]
    public double? AvgGroundContactTime { get; init; }

    [JsonPropertyName("avgStanceTimePercent")]
    public double? AvgStanceTimePercent { get; init; }
}

public sealed record SummarizedDiveGas
{
    [JsonPropertyName("heliumContent")]
    public int? HeliumContent { get; init; }

    [JsonPropertyName("oxygenContent")]
    public int? OxygenContent { get; init; }

    [JsonPropertyName("gasIndex")]
    public int? GasIndex { get; init; }

    [JsonPropertyName("gasMode")]
    public int? GasMode { get; init; }
}
