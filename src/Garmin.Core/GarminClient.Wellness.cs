using System.Globalization;
using Garmin.Core.Models;

namespace Garmin.Core;

public partial class GarminClient
{
    /// <remarks>Returns null when the service reports no data (HTTP 204).</remarks>
    public Task<HrvDailySummaryDTO?> GetHrvDailyAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = $"/hrv-service/hrv/daily/{WellnessDate(fromDate)}/{WellnessDate(toDate)}";
        return Transport.GetOptionalAsync<HrvDailySummaryDTO>(path, cancellationToken);
    }

    /// <remarks>Returns null when the service reports no data (HTTP 204).</remarks>
    public Task<HrvChartDTO?> GetHrvAsync(DateOnly calendarDate, CancellationToken cancellationToken = default)
    {
        return Transport.GetOptionalAsync<HrvChartDTO>(
            $"/hrv-service/hrv/{WellnessDate(calendarDate)}",
            cancellationToken
        );
    }

    public Task<DailySleepDTO> GetDailySleepAsync(DateOnly? date = null, CancellationToken cancellationToken = default)
    {
        string path = WellnessPath("/sleep-service/sleep/dailySleep", ("date", WellnessDate(date)));
        return Transport.GetAsync<DailySleepDTO>(path, cancellationToken);
    }

    public Task<IReadOnlyList<DailySleepDTO>> GetDailySleepSummariesAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = WellnessPath(
            "/sleep-service/sleep/dailySleepSummariesByDate",
            ("startDate", WellnessDate(startDate)),
            ("endDate", WellnessDate(endDate))
        );
        return GetWellnessListAsync<DailySleepDTO>(path, cancellationToken);
    }

    public Task<IReadOnlyList<BodyBatteryDailyReportDTO>> GetBodyBatteryDailyReportAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? chunks = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = WellnessPath(
            "/wellness-service/wellness/bodyBattery/reports/daily",
            ("startDate", WellnessDate(startDate)),
            ("endDate", WellnessDate(endDate)),
            ("chunks", chunks?.ToString(CultureInfo.InvariantCulture))
        );
        return GetWellnessListAsync<BodyBatteryDailyReportDTO>(path, cancellationToken);
    }

    public Task<DailySpO2AndAcclimationDTO> GetSpo2AcclimationAsync(
        DateOnly calendarDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = $"/wellness-service/wellness/daily/spo2acclimation/{WellnessDate(calendarDate)}";
        return Transport.GetAsync<DailySpO2AndAcclimationDTO>(path, cancellationToken);
    }

    public Task<DailyHeartRateDTO> GetDailyHeartRateAsync(
        DateOnly? date = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = WellnessPath("/wellness-service/wellness/dailyHeartRate", ("date", WellnessDate(date)));
        return Transport.GetAsync<DailyHeartRateDTO>(path, cancellationToken);
    }

    public Task<DailyNutritionSummaryDTO> GetFoodLogsAsync(
        DateOnly date,
        bool? includeGoals = null,
        bool? includeNutrition = null,
        bool? includeMedia = null,
        long? mealId = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = WellnessPath(
            $"/nutrition-service/food/logs/{WellnessDate(date)}",
            ("includeGoals", includeGoals?.ToString().ToLowerInvariant()),
            ("includeNutrition", includeNutrition?.ToString().ToLowerInvariant()),
            ("includeMedia", includeMedia?.ToString().ToLowerInvariant()),
            ("mealId", mealId?.ToString(CultureInfo.InvariantCulture))
        );
        return Transport.GetAsync<DailyNutritionSummaryDTO>(path, cancellationToken);
    }

    public Task<IReadOnlyList<FitnessAgeDTO>> GetFitNessageAsync(
        DateOnly calendarDate,
        bool? fullHistoryScan = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = WellnessPath(
            $"/fitnessage-service/fitnessage/v2/{WellnessDate(calendarDate)}",
            ("fullHistoryScan", fullHistoryScan?.ToString().ToLowerInvariant())
        );
        return GetWellnessListAsync<FitnessAgeDTO>(path, cancellationToken);
    }

    private static string? WellnessDate(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string WellnessPath(string path, params (string Key, string? Value)[] parameters)
    {
        string query = string.Join('&', parameters.Where(p => p.Value is not null).Select(p => $"{p.Key}={p.Value}"));
        return query.Length == 0 ? path : $"{path}?{query}";
    }

    private async Task<IReadOnlyList<T>> GetWellnessListAsync<T>(string path, CancellationToken cancellationToken)
    {
        return await Transport.GetAsync<IReadOnlyList<T>?>(path, cancellationToken) ?? Array.Empty<T>();
    }
}
