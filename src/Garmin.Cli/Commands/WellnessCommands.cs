using System.Globalization;
using Garmin.Cli.Output;
using Garmin.Core;
using Garmin.Core.Models;
using Spectre.Console.Cli;

namespace Garmin.Cli.Commands;

// The sleep/wellness, women's health and profile command surface (decision D014): the T004
// sleep/wellness/nutrition/fitnessage and T006 cycle/profile Core methods as `garmin` commands.
// Argument validation and human rendering reuse <see cref="ActivityCommandSupport"/> and
// <see cref="CommandOutput"/> so the D013 contract and the exit-code mapping stay in one place;
// every date is validated client-side before any network call (D006), and only the options that
// are set reach the query string.

/// <summary>
/// <c>garmin sleep day</c> — the daily sleep summary (T004 GetDailySleepAsync). <c>--date</c> is
/// optional and validated client-side; the date query parameter is only sent when the option is
/// set.
/// </summary>
internal sealed class SleepDayCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<OptionalDateCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        OptionalDateCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly? date = ActivityCommandSupport.ParseOptionalDate(settings.Date, "--date");
        DailySleepDTO sleep = await client.GetDailySleepAsync(date, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(sleep);
            return 0;
        }

        output.WriteField("date", ActivityCommandSupport.FormatText(sleep.CalendarDate));
        output.WriteField("sleep (s)", ActivityCommandSupport.FormatNumber(sleep.SleepTimeSeconds));
        output.WriteField("deep (s)", ActivityCommandSupport.FormatNumber(sleep.DeepSleepSeconds));
        output.WriteField("light (s)", ActivityCommandSupport.FormatNumber(sleep.LightSleepSeconds));
        output.WriteField("rem (s)", ActivityCommandSupport.FormatNumber(sleep.RemSleepSeconds));
        output.WriteField("awake (s)", ActivityCommandSupport.FormatNumber(sleep.AwakeSleepSeconds));
        output.WriteField("average spo2", ActivityCommandSupport.FormatNumber(sleep.AverageSpO2Value));
        return 0;
    }
}

/// <summary>
/// <c>garmin sleep summaries</c> — nightly sleep summaries for an optional date range (T004
/// GetDailySleepSummariesAsync). Only the range options that are set are sent; both are
/// validated client-side before any network call.
/// </summary>
internal sealed class SleepSummariesCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<OptionalDateRangeCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        OptionalDateRangeCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly? startDate = ActivityCommandSupport.ParseOptionalDate(settings.StartDate, "--start-date");
        DateOnly? endDate = ActivityCommandSupport.ParseOptionalDate(settings.EndDate, "--end-date");
        IReadOnlyList<DailySleepDTO> summaries = await client.GetDailySleepSummariesAsync(
            startDate,
            endDate,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(summaries);
            return 0;
        }

        if (summaries.Count == 0)
        {
            output.WriteLine("no sleep summaries found");
            return 0;
        }

        string[][] rows = summaries
            .Select(night =>
                new[]
                {
                    ActivityCommandSupport.FormatText(night.CalendarDate),
                    ActivityCommandSupport.FormatNumber(night.SleepTimeSeconds),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "sleep (s)" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin body-battery</c> — daily body battery reports for an optional date range (T004
/// GetBodyBatteryDailyReportAsync). Only the range and chunks options that are set are sent;
/// all are validated client-side before any network call.
/// </summary>
internal sealed class BodyBatteryCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<BodyBatteryCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        BodyBatteryCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly? startDate = ActivityCommandSupport.ParseOptionalDate(settings.StartDate, "--start-date");
        DateOnly? endDate = ActivityCommandSupport.ParseOptionalDate(settings.EndDate, "--end-date");
        int? chunks = ActivityCommandSupport.ParseOptionalInt(settings.Chunks, "--chunks");
        IReadOnlyList<BodyBatteryDailyReportDTO> reports = await client.GetBodyBatteryDailyReportAsync(
            startDate,
            endDate,
            chunks,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(reports);
            return 0;
        }

        if (reports.Count == 0)
        {
            output.WriteLine("no body battery data found");
            return 0;
        }

        string[][] rows = reports
            .Select(report =>
                new[]
                {
                    ActivityCommandSupport.FormatText(
                        report.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    ),
                    ActivityCommandSupport.FormatNumber(report.Charged),
                    ActivityCommandSupport.FormatNumber(report.Drained),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "charged", "drained" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin spo2</c> — the SpO2 acclimation summary for a single calendar date (T004
/// GetSpo2AcclimationAsync). The date is validated client-side before any network call.
/// </summary>
internal sealed class Spo2Command(GarminClient client, CommandOutput output) : AsyncCommand<SingleDateCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        SingleDateCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly calendarDate = ActivityCommandSupport.ParseRequiredDate(settings.Date, "<date>");
        DailySpO2AndAcclimationDTO spo2 = await client.GetSpo2AcclimationAsync(calendarDate, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(spo2);
            return 0;
        }

        output.WriteField("date", ActivityCommandSupport.FormatText(spo2.CalendarDate));
        output.WriteField("average spo2", ActivityCommandSupport.FormatNumber(spo2.AverageSpO2));
        output.WriteField("lowest spo2", ActivityCommandSupport.FormatNumber(spo2.LowestSpO2));
        output.WriteField("latest spo2", ActivityCommandSupport.FormatNumber(spo2.LatestSpO2));
        output.WriteField("last 7 days avg", ActivityCommandSupport.FormatNumber(spo2.LastSevenDaysAvgSpO2));
        return 0;
    }
}

/// <summary>
/// <c>garmin heart-rate</c> — the daily heart rate summary (T004 GetDailyHeartRateAsync).
/// <c>--date</c> is optional and validated client-side; the date query parameter is only sent
/// when the option is set.
/// </summary>
internal sealed class HeartRateCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<OptionalDateCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        OptionalDateCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly? date = ActivityCommandSupport.ParseOptionalDate(settings.Date, "--date");
        DailyHeartRateDTO heartRate = await client.GetDailyHeartRateAsync(date, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(heartRate);
            return 0;
        }

        output.WriteField(
            "date",
            ActivityCommandSupport.FormatText(
                heartRate.CalendarDate?.LocalDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            )
        );
        output.WriteField("min heart rate", ActivityCommandSupport.FormatNumber(heartRate.MinHeartRate));
        output.WriteField("max heart rate", ActivityCommandSupport.FormatNumber(heartRate.MaxHeartRate));
        output.WriteField("resting heart rate", ActivityCommandSupport.FormatNumber(heartRate.RestingHeartRate));
        output.WriteField(
            "last 7 days avg resting",
            ActivityCommandSupport.FormatNumber(heartRate.LastSevenDaysAvgRestingHeartRate)
        );
        return 0;
    }
}

/// <summary>
/// <c>garmin nutrition</c> — nutrition logs for a calendar date (T004 GetFoodLogsAsync). Only
/// the flags and meal id that are set are sent; the date and meal id are validated client-side
/// before any network call.
/// </summary>
internal sealed class NutritionCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<NutritionCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        NutritionCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly date = ActivityCommandSupport.ParseRequiredDate(settings.Date, "<date>");
        long? mealId = ParseOptionalMealId(settings.MealId);
        DailyNutritionSummaryDTO logs = await client.GetFoodLogsAsync(
            date,
            settings.IncludeGoals ? true : null,
            settings.IncludeNutrition ? true : null,
            settings.IncludeMedia ? true : null,
            mealId,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(logs);
            return 0;
        }

        WriteLogs(logs);
        return 0;
    }

    /// <summary>Renders the nutrition logs as human fields plus a logged-foods table.</summary>
    private void WriteLogs(DailyNutritionSummaryDTO logs)
    {
        output.WriteField("meal date", ActivityCommandSupport.FormatText(logs.MealDate));
        output.WriteField("goal calories", ActivityCommandSupport.FormatNumber(logs.DailyNutritionGoals?.Calories));
        output.WriteField("logged foods", ActivityCommandSupport.FormatNumber(logs.LoggedFoodsWithServingSizes.Count));
        output.WriteField("meals", ActivityCommandSupport.FormatNumber(logs.MealDetails.Count));

        if (logs.LoggedFoodsWithServingSizes.Count == 0)
        {
            return;
        }

        string[][] rows = logs
            .LoggedFoodsWithServingSizes.Select(food =>
                new[]
                {
                    ActivityCommandSupport.FormatText(food.FoodMetaData.FoodName),
                    ActivityCommandSupport.FormatNumber(food.NutritionContents.Sum(content => content.Calories)),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "food", "calories" }, rows);
    }

    /// <summary>
    /// Parses the optional <c>--meal-id</c> option as the int64 the Core method expects; the
    /// shared support helper only covers int, and the meal id is only sent when set.
    /// </summary>
    /// <exception cref="InvalidArgumentsException">The value is not a plain integer.</exception>
    private static long? ParseOptionalMealId(string? value)
    {
        if (value is null)
        {
            return null;
        }

        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long mealId)
            ? mealId
            : throw new InvalidArgumentsException($"--meal-id must be an integer; got '{value}'.");
    }
}

/// <summary>
/// <c>garmin fitnessage</c> — fitness age for a calendar date (T004 GetFitNessageAsync).
/// <c>--full-history-scan</c> maps to the optional fullHistoryScan parameter and is only sent
/// when the flag is set; the date is validated client-side before any network call.
/// </summary>
internal sealed class FitNessageCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<FitNessageCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        FitNessageCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly calendarDate = ActivityCommandSupport.ParseRequiredDate(settings.Date, "<date>");
        IReadOnlyList<FitnessAgeDTO> fitnessAge = await client.GetFitNessageAsync(
            calendarDate,
            settings.FullHistoryScan ? true : null,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(fitnessAge);
            return 0;
        }

        if (fitnessAge.Count == 0)
        {
            output.WriteLine("no fitness age data found");
            return 0;
        }

        string[][] rows = fitnessAge
            .Select(entry =>
                new[]
                {
                    ActivityCommandSupport.FormatNumber(entry.ChronologicalAge),
                    ActivityCommandSupport.FormatNumber(entry.FitnessAge),
                    ActivityCommandSupport.FormatNumber(entry.AchievableFitnessAge),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "chronological age", "fitness age", "achievable" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin cycle dayview</c> — the detailed menstrual cycle view for a calendar date (T006
/// GetMenstrualCycleDayViewAsync). Only the flags and today date that are set are sent; the
/// dates are validated client-side before any network call.
/// </summary>
internal sealed class CycleDayViewCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<CycleDayViewCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CycleDayViewCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly calendarDate = ActivityCommandSupport.ParseRequiredDate(settings.Date, "<date>");
        DateOnly? todayDate = ActivityCommandSupport.ParseOptionalDate(settings.TodayDate, "--today-date");
        DetailedMenstrualCycleDayDTO dayView = await client.GetMenstrualCycleDayViewAsync(
            calendarDate,
            todayDate,
            settings.ReducedResponse ? true : null,
            settings.SkipBm ? true : null,
            settings.IncludeAnalysis ? true : null,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(dayView);
            return 0;
        }

        WriteDayView(dayView);
        return 0;
    }

    /// <summary>Renders the cycle day view as human fields from the day log and day summary.</summary>
    private void WriteDayView(DetailedMenstrualCycleDayDTO dayView)
    {
        DailyMenstrualCycleLogDTO? dayLog = dayView.DayLog;
        output.WriteField(
            "date",
            ActivityCommandSupport.FormatText(
                dayLog?.CalendarDate?.LocalDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            )
        );
        output.WriteField("flow", ActivityCommandSupport.FormatText(dayLog?.Flow));
        output.WriteField(
            "moods",
            ActivityCommandSupport.FormatText(dayLog?.Moods is { Count: > 0 } moods ? string.Join(", ", moods) : null)
        );
        output.WriteField("notes", ActivityCommandSupport.FormatText(dayLog?.Notes));
        output.WriteField("day in cycle", ActivityCommandSupport.FormatNumber(dayView.DaySummary?.DayInCycle));
        output.WriteField("cycle type", ActivityCommandSupport.FormatText(dayView.DaySummary?.CycleType));
    }
}

/// <summary>
/// <c>garmin cycle summary</c> — the menstrual cycle summary for a calendar date (T006
/// GetMenstrualCycleSummaryAsync). The date is validated client-side before any network call.
/// </summary>
internal sealed class CycleSummaryCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<SingleDateCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        SingleDateCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly calendarDate = ActivityCommandSupport.ParseRequiredDate(settings.Date, "<date>");
        MenstrualCycleSummaryDTO summary = await client.GetMenstrualCycleSummaryAsync(calendarDate, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(summary);
            return 0;
        }

        output.WriteField("day in cycle", ActivityCommandSupport.FormatNumber(summary.DayInCycle));
        output.WriteField("cycle type", ActivityCommandSupport.FormatText(summary.CycleType));
        output.WriteField("current phase", ActivityCommandSupport.FormatNumber(summary.CurrentPhase));
        output.WriteField("period length", ActivityCommandSupport.FormatNumber(summary.PeriodLength));
        output.WriteField("predicted cycle length", ActivityCommandSupport.FormatNumber(summary.PredictedCycleLength));
        return 0;
    }
}

/// <summary>
/// <c>garmin profile</c> — the user's profile settings (T006 GetUserProfileSettingsAsync).
/// </summary>
internal sealed class ProfileCommand(GarminClient client, CommandOutput output) : AsyncCommand<EmptyCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        EmptyCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        UserSettingsDTO profile = await client.GetUserProfileSettingsAsync(cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(profile);
            return 0;
        }

        output.WriteField("display name", ActivityCommandSupport.FormatText(profile.DisplayName));
        output.WriteField("locale", ActivityCommandSupport.FormatText(profile.PreferredLocale));
        output.WriteField("measurement system", ActivityCommandSupport.FormatText(profile.MeasurementSystem));
        output.WriteField("time zone", ActivityCommandSupport.FormatText(profile.TimeZone));
        return 0;
    }
}

/// <summary>The optional <c>--date</c> option shared by <c>garmin sleep day</c> and <c>garmin heart-rate</c>.</summary>
internal sealed class OptionalDateCommandSettings : CommandSettings
{
    [CommandOption("--date")]
    public string? Date { get; set; }
}

/// <summary>
/// The options for <c>garmin body-battery</c>: the optional range dates plus the single-valued
/// <c>--chunks</c> option; unset values are never sent.
/// </summary>
internal sealed class BodyBatteryCommandSettings : OptionalDateRangeCommandSettings
{
    [CommandOption("--chunks")]
    public string? Chunks { get; set; }
}

/// <summary>
/// The options for <c>garmin nutrition</c>: the positional calendar date plus the include flags
/// and meal id; unset options are never sent.
/// </summary>
internal sealed class NutritionCommandSettings : CommandSettings
{
    [CommandArgument(0, "<date>")]
    public string? Date { get; set; }

    [CommandOption("--include-goals")]
    public bool IncludeGoals { get; set; }

    [CommandOption("--include-nutrition")]
    public bool IncludeNutrition { get; set; }

    [CommandOption("--include-media")]
    public bool IncludeMedia { get; set; }

    [CommandOption("--meal-id")]
    public string? MealId { get; set; }
}

/// <summary>
/// The options for <c>garmin fitnessage</c>: the positional calendar date plus the
/// <c>--full-history-scan</c> flag.
/// </summary>
internal sealed class FitNessageCommandSettings : CommandSettings
{
    [CommandArgument(0, "<date>")]
    public string? Date { get; set; }

    [CommandOption("--full-history-scan")]
    public bool FullHistoryScan { get; set; }
}

/// <summary>
/// The options for <c>garmin cycle dayview</c>: the positional calendar date, the optional
/// <c>--today-date</c> and the response flags; unset options are never sent.
/// </summary>
internal sealed class CycleDayViewCommandSettings : CommandSettings
{
    [CommandArgument(0, "<date>")]
    public string? Date { get; set; }

    [CommandOption("--today-date")]
    public string? TodayDate { get; set; }

    [CommandOption("--reduced-response")]
    public bool ReducedResponse { get; set; }

    [CommandOption("--skip-bm")]
    public bool SkipBm { get; set; }

    [CommandOption("--include-analysis")]
    public bool IncludeAnalysis { get; set; }
}

/// <summary>
/// The optional <c>--start-date</c>/<c>--end-date</c> options shared by the wellness range
/// commands (<c>garmin sleep summaries</c>, <c>garmin body-battery</c>).</summary>
internal class OptionalDateRangeCommandSettings : CommandSettings
{
    [CommandOption("--start-date")]
    public string? StartDate { get; set; }

    [CommandOption("--end-date")]
    public string? EndDate { get; set; }
}
