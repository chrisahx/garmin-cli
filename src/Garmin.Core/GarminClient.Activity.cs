using System.Globalization;
using Garmin.Core.Models;

namespace Garmin.Core;

public partial class GarminClient
{
    /// <summary>Gets activity type keys and their parent keys.</summary>
    public Task<IReadOnlyList<SimpleActivityType>> GetActivityTypesAsync(CancellationToken cancellationToken = default)
    {
        const string Path = "/activity-service/activity/activityTypes/simple";
        return _transport.GetAsync<IReadOnlyList<SimpleActivityType>>(Path, cancellationToken);
    }

    /// <summary>Gets workouts associated with the activity.</summary>
    public Task<IReadOnlyList<ActivityWorkout>> GetActivityWorkoutsAsync(
        long activityId,
        CancellationToken cancellationToken = default
    )
    {
        string path = FormattableString.Invariant($"/activity-service/activity/{activityId}/workouts");
        return _transport.GetAsync<IReadOnlyList<ActivityWorkout>>(path, cancellationToken);
    }

    /// <summary>Gets wellness activity summaries for the date range.</summary>
    public Task<IReadOnlyList<WellnessActivitySummary>> GetWellnessActivitySummaryAsync(
        DateOnly fromDate,
        DateOnly untilDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = FormattableString.Invariant(
            $"/wellnessactivity-service/activity/summary/range/{fromDate:yyyy-MM-dd}/{untilDate:yyyy-MM-dd}"
        );
        return _transport.GetAsync<IReadOnlyList<WellnessActivitySummary>>(path, cancellationToken);
    }

    /// <summary>Gets the activity details, including metadata and split summaries.</summary>
    public Task<Activity> GetActivityAsync(long activityId, CancellationToken cancellationToken = default)
    {
        string path = FormattableString.Invariant($"/activity-service/activity/{activityId}");
        return _transport.GetAsync<Activity>(path, cancellationToken);
    }

    /// <summary>Downloads the original activity file without decoding or extracting its contents.</summary>
    public Task<byte[]> DownloadActivityFileAsync(long activityId, CancellationToken cancellationToken = default)
    {
        string path = FormattableString.Invariant($"/download-service/files/activity/{activityId}");
        return _transport.GetBytesAsync(path, cancellationToken);
    }

    /// <summary>Searches activities using only the supplied filter values.</summary>
    public Task<IReadOnlyList<SummarizedActivity>> SearchActivitiesAsync(
        ActivitySearchFilter filter,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(filter);
        string path = "/activitylist-service/activities/search/activities" + ActivitySearchQuery(filter);
        return _transport.GetAsync<IReadOnlyList<SummarizedActivity>>(path, cancellationToken);
    }

    private static string ActivitySearchQuery(ActivitySearchFilter filter)
    {
        var parameters = new List<string>();

        void Add(string name, object? value)
        {
            if (value is null)
            {
                return;
            }

            parameters.Add($"{name}={Uri.EscapeDataString(FormatSearchValue(value))}");
        }

        Add("start", filter.Start);
        Add("limit", filter.Limit);
        Add("favorite", filter.Favorite);
        Add("sortOrder", filter.SortOrder);
        Add("excludeChildren", filter.ExcludeChildren);
        Add("sortBy", filter.SortBy);
        Add("search", filter.Search);
        Add("activityType", filter.ActivityType);
        Add("activitySubType", filter.ActivitySubType);
        Add("eventType", filter.EventType);
        AddSearchBounds(filter, Add);

        foreach (string subtype in filter.ExcludedActivitySubType ?? Array.Empty<string>())
        {
            Add("excludedActivitySubType", subtype);
        }

        foreach (string field in filter.RequiredField ?? Array.Empty<string>())
        {
            Add("requiredField", field);
        }

        return parameters.Count == 0 ? string.Empty : "?" + string.Join('&', parameters);
    }

    private static void AddSearchBounds(ActivitySearchFilter filter, Action<string, object?> add)
    {
        add("minDistance", filter.MinDistance);
        add("maxDistance", filter.MaxDistance);
        add("minDuration", filter.MinDuration);
        add("maxDuration", filter.MaxDuration);
        add("minElevation", filter.MinElevation);
        add("maxElevation", filter.MaxElevation);
        add("startDate", filter.StartDate);
        add("endDate", filter.EndDate);
        add("upperLatitude", filter.UpperLatitude);
        add("rightLongitude", filter.RightLongitude);
        add("lowerLatitude", filter.LowerLatitude);
        add("leftLongitude", filter.LeftLongitude);
        add("lowerMaxDepth", filter.LowerMaxDepth);
        add("upperMaxDepth", filter.UpperMaxDepth);
        add("decoDive", filter.DecoDive);
        add("minElapsedDuration", filter.MinElapsedDuration);
        add("maxElapsedDuration", filter.MaxElapsedDuration);
        add("minBottomTime", filter.MinBottomTime);
        add("maxBottomTime", filter.MaxBottomTime);
        add("minAvgPower", filter.MinAvgPower);
    }

    private static string FormatSearchValue(object value)
    {
        return value switch
        {
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            bool flag => flag ? "true" : "false",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture)!,
        };
    }
}
