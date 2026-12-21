using Garmin.Core.Models;

namespace Garmin.Core;

public partial class GarminClient
{
    /// <summary>Gets all weight measurements in the inclusive date range.</summary>
    public Task<IReadOnlyList<DateWeightDTO>> GetWeightMeasurementsAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = FormattableString.Invariant($"/weight-service/weight/all/{startDate:O}/{endDate:O}");
        return _transport.GetAsync<IReadOnlyList<DateWeightDTO>>(path, cancellationToken);
    }

    /// <summary>Gets daily weight summaries, averages and adjacent measurements.</summary>
    public Task<WeightRangeDTO> GetWeightRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        bool? includeAll = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = FormattableString.Invariant($"/weight-service/weight/range/{startDate:O}/{endDate:O}");
        if (includeAll is bool include)
        {
            path += include ? "?includeAll=true" : "?includeAll=false";
        }

        return _transport.GetAsync<WeightRangeDTO>(path, cancellationToken);
    }

    /// <summary>Gets effective weight goals and goal ranges in grams.</summary>
    public Task<UserGoalsRangeDTO> GetEffectiveWeightGoalsAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = FormattableString.Invariant(
            $"/goal-service/goal/user/effective/weightgoal/{startDate:O}/{endDate:O}"
        );
        return _transport.GetAsync<UserGoalsRangeDTO>(path, cancellationToken);
    }

    /// <summary>Gets the user's heart rate zones by sport.</summary>
    public Task<IReadOnlyList<HeartRateZonesDTO>> GetHeartRateZonesAsync(
        bool? generateDefaults = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = "/biometric-service/heartRateZones/v2";
        if (generateDefaults is bool generate)
        {
            path += generate ? "?generateDefaults=true" : "?generateDefaults=false";
        }

        return _transport.GetAsync<IReadOnlyList<HeartRateZonesDTO>>(path, cancellationToken);
    }

    /// <summary>Gets daily MaxMet data, repeating the sport query parameter once per supplied value.</summary>
    public Task<IReadOnlyList<MaxMetDTO>> GetMaxMetDailyAsync(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<string>? sport = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = FormattableString.Invariant($"/metrics-service/metrics/maxmet/daily/{startDate:O}/{endDate:O}");
        if (sport is { Count: > 0 })
        {
            path += "?sport=" + string.Join("&sport=", sport.Select(Uri.EscapeDataString));
        }

        return _transport.GetAsync<IReadOnlyList<MaxMetDTO>>(path, cancellationToken);
    }
}
