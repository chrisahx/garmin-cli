using System.Text.Json.Serialization;

namespace Garmin.Core.Models;

/// <summary>Optional search parameters. Omitted values leave the service defaults in effect.</summary>
public sealed record ActivitySearchFilter
{
    [JsonPropertyName("start")]
    public int? Start { get; init; }

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }

    [JsonPropertyName("favorite")]
    public int? Favorite { get; init; }

    [JsonPropertyName("sortOrder")]
    public string? SortOrder { get; init; }

    [JsonPropertyName("excludeChildren")]
    public bool? ExcludeChildren { get; init; }

    [JsonPropertyName("sortBy")]
    public string? SortBy { get; init; }

    [JsonPropertyName("search")]
    public string? Search { get; init; }

    [JsonPropertyName("activityType")]
    public string? ActivityType { get; init; }

    [JsonPropertyName("activitySubType")]
    public string? ActivitySubType { get; init; }

    [JsonPropertyName("eventType")]
    public string? EventType { get; init; }

    [JsonPropertyName("minDistance")]
    public long? MinDistance { get; init; }

    [JsonPropertyName("maxDistance")]
    public long? MaxDistance { get; init; }

    [JsonPropertyName("minDuration")]
    public long? MinDuration { get; init; }

    [JsonPropertyName("maxDuration")]
    public long? MaxDuration { get; init; }

    [JsonPropertyName("minElevation")]
    public long? MinElevation { get; init; }

    [JsonPropertyName("maxElevation")]
    public long? MaxElevation { get; init; }

    [JsonPropertyName("startDate")]
    public DateOnly? StartDate { get; init; }

    [JsonPropertyName("endDate")]
    public DateOnly? EndDate { get; init; }

    [JsonPropertyName("upperLatitude")]
    public double? UpperLatitude { get; init; }

    [JsonPropertyName("rightLongitude")]
    public double? RightLongitude { get; init; }

    [JsonPropertyName("lowerLatitude")]
    public double? LowerLatitude { get; init; }

    [JsonPropertyName("leftLongitude")]
    public double? LeftLongitude { get; init; }

    [JsonPropertyName("lowerMaxDepth")]
    public long? LowerMaxDepth { get; init; }

    [JsonPropertyName("upperMaxDepth")]
    public long? UpperMaxDepth { get; init; }

    [JsonPropertyName("decoDive")]
    public bool? DecoDive { get; init; }

    [JsonPropertyName("minElapsedDuration")]
    public long? MinElapsedDuration { get; init; }

    [JsonPropertyName("maxElapsedDuration")]
    public long? MaxElapsedDuration { get; init; }

    [JsonPropertyName("minBottomTime")]
    public long? MinBottomTime { get; init; }

    [JsonPropertyName("maxBottomTime")]
    public long? MaxBottomTime { get; init; }

    [JsonPropertyName("minAvgPower")]
    public long? MinAvgPower { get; init; }

    [JsonPropertyName("excludedActivitySubType")]
    public IReadOnlyList<string>? ExcludedActivitySubType { get; init; }

    [JsonPropertyName("requiredField")]
    public IReadOnlyList<string>? RequiredField { get; init; }
}
