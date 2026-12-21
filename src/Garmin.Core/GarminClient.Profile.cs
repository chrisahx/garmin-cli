using Garmin.Core.Models;

namespace Garmin.Core;

public partial class GarminClient
{
    /// <summary>Gets the detailed menstrual cycle view for a calendar date.</summary>
    public Task<DetailedMenstrualCycleDayDTO> GetMenstrualCycleDayViewAsync(
        DateOnly calendarDate,
        DateOnly? todayDate = null,
        bool? reducedResponse = null,
        bool? skipbm = null,
        bool? includeAnalysis = null,
        CancellationToken cancellationToken = default
    )
    {
        string path = FormattableString.Invariant(
            $"/periodichealth-service/menstrualcycle/dayview/{calendarDate:yyyy-MM-dd}"
        );
        List<string> query = new();
        if (todayDate.HasValue)
        {
            query.Add(FormattableString.Invariant($"todayDate={todayDate:yyyy-MM-dd}"));
        }

        AddQueryParameter(query, "reducedResponse", reducedResponse);
        AddQueryParameter(query, "skipbm", skipbm);
        AddQueryParameter(query, "includeAnalysis", includeAnalysis);
        if (query.Count > 0)
        {
            path += "?" + string.Join("&", query);
        }

        return _transport.GetAsync<DetailedMenstrualCycleDayDTO>(path, cancellationToken);
    }

    private static void AddQueryParameter(List<string> query, string name, bool? value)
    {
        if (value is bool present)
        {
            query.Add(present ? $"{name}=true" : $"{name}=false");
        }
    }

    /// <summary>Gets the menstrual cycle summary for a calendar date.</summary>
    public Task<MenstrualCycleSummaryDTO> GetMenstrualCycleSummaryAsync(
        DateOnly calendarDate,
        CancellationToken cancellationToken = default
    )
    {
        string path = FormattableString.Invariant(
            $"/periodichealth-service/menstrualcycle/summary/{calendarDate:yyyy-MM-dd}"
        );
        return _transport.GetAsync<MenstrualCycleSummaryDTO>(path, cancellationToken);
    }

    /// <summary>Gets the user's profile settings.</summary>
    public Task<UserSettingsDTO> GetUserProfileSettingsAsync(CancellationToken cancellationToken = default)
    {
        return _transport.GetAsync<UserSettingsDTO>("/userprofile-service/userprofile/settings", cancellationToken);
    }
}
