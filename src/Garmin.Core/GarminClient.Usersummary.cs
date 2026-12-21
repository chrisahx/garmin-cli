using Garmin.Core.Models;

namespace Garmin.Core;

public partial class GarminClient
{
    /// <summary>Gets daily step totals, distances and goals for the date range.</summary>
    public Task<IReadOnlyList<StepsDailyStat>> GetDailyStepsAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = DailyStatsPath("steps", startDate, endDate);
        return _transport.GetAsync<IReadOnlyList<StepsDailyStat>>(path, cancellationToken);
    }

    /// <summary>Gets daily stress levels and durations for the date range.</summary>
    public Task<IReadOnlyList<MultiValueWellnessChartItem>> GetDailyStressAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = DailyStatsPath("stress", startDate, endDate);
        return _transport.GetAsync<IReadOnlyList<MultiValueWellnessChartItem>>(path, cancellationToken);
    }

    /// <summary>Gets daily hydration totals and goals for the date range.</summary>
    public Task<IReadOnlyList<UserDailyHydration>> GetDailyHydrationAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = DailyStatsPath("hydration", startDate, endDate);
        return _transport.GetAsync<IReadOnlyList<UserDailyHydration>>(path, cancellationToken);
    }

    private static string DailyStatsPath(string metric, DateOnly startDate, DateOnly endDate)
    {
        return FormattableString.Invariant(
            $"/usersummary-service/stats/{metric}/daily/{startDate:yyyy-MM-dd}/{endDate:yyyy-MM-dd}"
        );
    }

    /// <summary>Gets the daily wellness summary, optionally for a specific calendar date.</summary>
    public Task<UserDailySummary> GetDailySummaryAsync(
        DateOnly? calendarDate = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = "/usersummary-service/usersummary/daily";
        if (calendarDate.HasValue)
        {
            path += FormattableString.Invariant($"?calendarDate={calendarDate:yyyy-MM-dd}");
        }

        return _transport.GetAsync<UserDailySummary>(path, cancellationToken);
    }

    /// <summary>Gets V2 daily wellness summaries with optional date bounds.</summary>
    public Task<UserDailySummariesV2> GetDailySummariesV2Async(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = "/usersummary-service/v2/dailysummaries";
        if (startDate.HasValue)
        {
            path += FormattableString.Invariant($"?startDate={startDate:yyyy-MM-dd}");
        }

        if (endDate.HasValue)
        {
            char separator = startDate.HasValue ? '&' : '?';
            path += FormattableString.Invariant($"{separator}endDate={endDate:yyyy-MM-dd}");
        }

        return _transport.GetAsync<UserDailySummariesV2>(path, cancellationToken);
    }
}
