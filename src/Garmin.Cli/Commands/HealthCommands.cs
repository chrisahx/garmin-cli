using System.Globalization;
using Garmin.Cli.Output;
using Garmin.Core;
using Garmin.Core.Models;
using Spectre.Console.Cli;

namespace Garmin.Cli.Commands;

// The health-stats command surface (decision D014): the T002 usersummary, T003 body-metrics and
// T004 HRV Core methods as `garmin` commands. Argument validation and human rendering reuse
// <see cref="ActivityCommandSupport"/> and <see cref="CommandOutput"/> so the D013 contract and
// the exit-code mapping stay in one place; every date is validated client-side before any
// network call (D006).

/// <summary>
/// <c>garmin stats steps</c> — daily step totals, distances and goals for a date range (T002
/// GetDailyStepsAsync). Both dates are validated client-side before any network call.
/// </summary>
internal sealed class StatsStepsCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<DateRangeCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        DateRangeCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly startDate = ActivityCommandSupport.ParseRequiredDate(settings.Start, "<start>");
        DateOnly endDate = ActivityCommandSupport.ParseRequiredDate(settings.End, "<end>");
        IReadOnlyList<StepsDailyStat> steps = await client.GetDailyStepsAsync(startDate, endDate, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(steps);
            return 0;
        }

        if (steps.Count == 0)
        {
            output.WriteLine("no step data found");
            return 0;
        }

        string[][] rows = steps
            .Select(day =>
                new[]
                {
                    ActivityCommandSupport.FormatText(
                        day.CalendarDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    ),
                    ActivityCommandSupport.FormatNumber(day.TotalSteps),
                    ActivityCommandSupport.FormatNumber(day.TotalDistance),
                    ActivityCommandSupport.FormatNumber(day.StepGoal),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "steps", "distance", "goal" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin stats stress</c> — daily stress levels and durations for a date range (T002
/// GetDailyStressAsync). Both dates are validated client-side before any network call.
/// </summary>
internal sealed class StatsStressCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<DateRangeCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        DateRangeCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly startDate = ActivityCommandSupport.ParseRequiredDate(settings.Start, "<start>");
        DateOnly endDate = ActivityCommandSupport.ParseRequiredDate(settings.End, "<end>");
        IReadOnlyList<MultiValueWellnessChartItem> stress = await client.GetDailyStressAsync(
            startDate,
            endDate,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(stress);
            return 0;
        }

        if (stress.Count == 0)
        {
            output.WriteLine("no stress data found");
            return 0;
        }

        string[][] rows = stress
            .Select(day =>
                new[]
                {
                    ActivityCommandSupport.FormatText(
                        day.CalendarDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    ),
                    FormatValues(day.Values),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "values" }, rows);
        return 0;
    }

    /// <summary>Renders the metric dictionary as comma-separated <c>key=value</c> pairs.</summary>
    private static string FormatValues(IReadOnlyDictionary<string, double>? values)
    {
        return values is null
            ? "-"
            : string.Join(", ", values.Select(pair => $"{pair.Key}={ActivityCommandSupport.FormatNumber(pair.Value)}"));
    }
}

/// <summary>
/// <c>garmin stats hydration</c> — daily hydration totals and goals for a date range (T002
/// GetDailyHydrationAsync). Both dates are validated client-side before any network call.
/// </summary>
internal sealed class StatsHydrationCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<DateRangeCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        DateRangeCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly startDate = ActivityCommandSupport.ParseRequiredDate(settings.Start, "<start>");
        DateOnly endDate = ActivityCommandSupport.ParseRequiredDate(settings.End, "<end>");
        IReadOnlyList<UserDailyHydration> hydration = await client.GetDailyHydrationAsync(
            startDate,
            endDate,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(hydration);
            return 0;
        }

        if (hydration.Count == 0)
        {
            output.WriteLine("no hydration data found");
            return 0;
        }

        string[][] rows = hydration
            .Select(day =>
                new[]
                {
                    ActivityCommandSupport.FormatText(
                        day.CalendarDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    ),
                    ActivityCommandSupport.FormatNumber(day.ValueInMl),
                    ActivityCommandSupport.FormatNumber(day.GoalInMl),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "value (ml)", "goal (ml)" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin stats daily</c> — the usersummary daily wellness summary (T002 GetDailySummaryAsync,
/// v1 endpoint). <c>--date</c> is optional and validated client-side; the calendarDate query
/// parameter is only sent when the option is set.
/// </summary>
internal sealed class StatsDailyCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<StatsDailyCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        StatsDailyCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly? calendarDate = ActivityCommandSupport.ParseOptionalDate(settings.Date, "--date");
        UserDailySummary summary = await client.GetDailySummaryAsync(calendarDate, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(summary);
            return 0;
        }

        output.WriteField(
            "date",
            ActivityCommandSupport.FormatText(
                summary.CalendarDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            )
        );
        output.WriteField("steps", ActivityCommandSupport.FormatNumber(summary.TotalSteps));
        output.WriteField("calories", ActivityCommandSupport.FormatNumber(summary.TotalKilocalories));
        output.WriteField("active calories", ActivityCommandSupport.FormatNumber(summary.ActiveKilocalories));
        output.WriteField("hydration (ml)", ActivityCommandSupport.FormatNumber(summary.HydrationValueInMl));
        output.WriteField("resting heart rate", ActivityCommandSupport.FormatNumber(summary.RestingHeartRate));
        return 0;
    }
}

/// <summary>
/// <c>garmin stats dailies</c> — V2 daily wellness summaries (T002 GetDailySummariesV2Async).
/// Only the range options that are set are sent; both are validated client-side before any
/// network call.
/// </summary>
internal sealed class StatsDailiesCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<StatsDailiesCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        StatsDailiesCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly? startDate = ActivityCommandSupport.ParseOptionalDate(settings.StartDate, "--start-date");
        DateOnly? endDate = ActivityCommandSupport.ParseOptionalDate(settings.EndDate, "--end-date");
        UserDailySummariesV2 summaries = await client.GetDailySummariesV2Async(startDate, endDate, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(summaries);
            return 0;
        }

        IReadOnlyList<UserDailySummaryV2> days = summaries.Data ?? [];
        if (days.Count == 0)
        {
            output.WriteLine("no daily summaries found");
            return 0;
        }

        string[][] rows = days.Select(day =>
                new[]
                {
                    ActivityCommandSupport.FormatText(
                        day.CalendarDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    ),
                    ActivityCommandSupport.FormatNumber(day.Movement?.Steps?.Value),
                    ActivityCommandSupport.FormatNumber(day.Calories?.BurnedTotal),
                    ActivityCommandSupport.FormatNumber(day.HeartRate?.RestingValue),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "steps", "calories", "resting hr" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin weight all</c> — all weight measurements in the inclusive date range (T003
/// GetWeightMeasurementsAsync). Both dates are validated client-side before any network call.
/// </summary>
internal sealed class WeightAllCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<DateRangeCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        DateRangeCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly startDate = ActivityCommandSupport.ParseRequiredDate(settings.Start, "<start>");
        DateOnly endDate = ActivityCommandSupport.ParseRequiredDate(settings.End, "<end>");
        IReadOnlyList<DateWeightDTO> weights = await client.GetWeightMeasurementsAsync(
            startDate,
            endDate,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(weights);
            return 0;
        }

        if (weights.Count == 0)
        {
            output.WriteLine("no weight measurements found");
            return 0;
        }

        string[][] rows = weights
            .Select(measurement =>
                new[]
                {
                    ActivityCommandSupport.FormatText(measurement.CalendarDate),
                    ActivityCommandSupport.FormatNumber(measurement.Weight),
                    ActivityCommandSupport.FormatNumber(measurement.Bmi),
                    ActivityCommandSupport.FormatNumber(measurement.BodyFat),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "weight", "bmi", "body fat" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin weight range</c> — daily weight summaries, averages and adjacent measurements
/// (T003 GetWeightRangeAsync). <c>--include-all</c> maps to the optional includeAll parameter
/// and is only sent when the flag is set. Both dates are validated client-side before any
/// network call.
/// </summary>
internal sealed class WeightRangeCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<WeightRangeCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        WeightRangeCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly startDate = ActivityCommandSupport.ParseRequiredDate(settings.Start, "<start>");
        DateOnly endDate = ActivityCommandSupport.ParseRequiredDate(settings.End, "<end>");
        WeightRangeDTO range = await client.GetWeightRangeAsync(
            startDate,
            endDate,
            settings.IncludeAll ? true : null,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(range);
            return 0;
        }

        output.WriteField("average weight", ActivityCommandSupport.FormatNumber(range.TotalAverage?.Weight));
        output.WriteField("average bmi", ActivityCommandSupport.FormatNumber(range.TotalAverage?.Bmi));

        IReadOnlyList<DailyWeightSummary> summaries = range.DailyWeightSummaries ?? [];
        if (summaries.Count == 0)
        {
            output.WriteLine("no daily weight summaries found");
            return 0;
        }

        string[][] rows = summaries
            .Select(summary =>
                new[]
                {
                    ActivityCommandSupport.FormatText(summary.SummaryDate),
                    ActivityCommandSupport.FormatNumber(summary.NumOfWeightEntries),
                    ActivityCommandSupport.FormatNumber(summary.MinWeight),
                    ActivityCommandSupport.FormatNumber(summary.MaxWeight),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "entries", "min", "max" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin goals</c> — effective weight goals and goal ranges (T003 GetEffectiveWeightGoalsAsync).
/// Both dates are validated client-side before any network call.
/// </summary>
internal sealed class GoalsCommand(GarminClient client, CommandOutput output) : AsyncCommand<DateRangeCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        DateRangeCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly startDate = ActivityCommandSupport.ParseRequiredDate(settings.Start, "<start>");
        DateOnly endDate = ActivityCommandSupport.ParseRequiredDate(settings.End, "<end>");
        UserGoalsRangeDTO goals = await client.GetEffectiveWeightGoalsAsync(startDate, endDate, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(goals);
            return 0;
        }

        IReadOnlyList<UserGoalDTO> userGoals = goals.UserGoals ?? [];
        if (userGoals.Count == 0)
        {
            output.WriteLine("no weight goals found");
            return 0;
        }

        string[][] rows = userGoals
            .Select(goal =>
                new[]
                {
                    ActivityCommandSupport.FormatText(goal.UserGoalCategory),
                    ActivityCommandSupport.FormatText(goal.UserGoalType),
                    ActivityCommandSupport.FormatText(goal.GoalName),
                    ActivityCommandSupport.FormatNumber(goal.GoalValue),
                    ActivityCommandSupport.FormatText(
                        goal.StartDate?.LocalDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    ),
                    ActivityCommandSupport.FormatText(
                        goal.EndDate?.LocalDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    ),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(
            output,
            new[] { "category", "type", "name", "value (g)", "start", "end" },
            rows
        );
        return 0;
    }
}

/// <summary>
/// <c>garmin hr-zones</c> — the user's heart rate zones by sport (T003 GetHeartRateZonesAsync).
/// <c>--generate-defaults</c> maps to the optional generateDefaults parameter and is only sent
/// when the flag is set.
/// </summary>
internal sealed class HrZonesCommand(GarminClient client, CommandOutput output) : AsyncCommand<HrZonesCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        HrZonesCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        IReadOnlyList<HeartRateZonesDTO> zones = await client.GetHeartRateZonesAsync(
            settings.GenerateDefaults ? true : null,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(zones);
            return 0;
        }

        if (zones.Count == 0)
        {
            output.WriteLine("no heart rate zones found");
            return 0;
        }

        string[][] rows = zones
            .Select(zone =>
                new[]
                {
                    ActivityCommandSupport.FormatText(zone.Sport),
                    ActivityCommandSupport.FormatText(zone.TrainingMethod),
                    ActivityCommandSupport.FormatNumber(zone.RestingHeartRateUsed),
                    ActivityCommandSupport.FormatNumber(zone.MaxHeartRateUsed),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "sport", "method", "resting hr", "max hr" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin maxmet</c> — daily MaxMet data for a date range (T003 GetMaxMetDailyAsync).
/// <c>--sport</c> is repeatable and maps to the repeated sport query parameter; it is only sent
/// when at least one value is given. Both dates are validated client-side before any network
/// call.
/// </summary>
internal sealed class MaxMetCommand(GarminClient client, CommandOutput output) : AsyncCommand<MaxMetCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        MaxMetCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly startDate = ActivityCommandSupport.ParseRequiredDate(settings.Start, "<start>");
        DateOnly endDate = ActivityCommandSupport.ParseRequiredDate(settings.End, "<end>");
        IReadOnlyList<MaxMetDTO> maxMet = await client.GetMaxMetDailyAsync(
            startDate,
            endDate,
            settings.Sport,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(maxMet);
            return 0;
        }

        if (maxMet.Count == 0)
        {
            output.WriteLine("no MaxMet data found");
            return 0;
        }

        List<string[]> rows = [];
        foreach (MaxMetDTO day in maxMet)
        {
            AddVo2MaxRows(rows, "generic", day.Generic);
            AddVo2MaxRows(rows, "cycling", day.Cycling);
            AddVo2MaxRows(rows, "rowing", day.Rowing);
        }

        ActivityCommandSupport.WriteTable(output, new[] { "sport", "date", "vo2max", "precise" }, rows);
        return 0;
    }

    /// <summary>Appends one table row for a non-null VO2max value, labelled with its sport.</summary>
    private static void AddVo2MaxRows(List<string[]> rows, string sport, VO2MaxDTO? value)
    {
        if (value is not null)
        {
            rows.Add([
                sport,
                ActivityCommandSupport.FormatText(value.CalendarDate),
                ActivityCommandSupport.FormatNumber(value.Vo2MaxValue),
                ActivityCommandSupport.FormatNumber(value.Vo2MaxPreciseValue),
            ]);
        }
    }
}

/// <summary>
/// <c>garmin hrv range</c> — daily HRV summaries for a date range (T004 GetHrvDailyAsync).
/// Both dates are validated client-side before any network call. When the service reports no
/// data (HTTP 204, D028), the command succeeds with the D031 no-data contract.
/// </summary>
internal sealed class HrvRangeCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<DateRangeCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        DateRangeCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly fromDate = ActivityCommandSupport.ParseRequiredDate(settings.Start, "<start>");
        DateOnly toDate = ActivityCommandSupport.ParseRequiredDate(settings.End, "<end>");
        HrvDailySummaryDTO? hrv = await client.GetHrvDailyAsync(fromDate, toDate, cancellationToken);

        if (output.IsJson)
        {
            if (hrv is null)
            {
                output.WriteNoData();
                return 0;
            }

            output.WriteSuccess(hrv);
            return 0;
        }

        if (hrv is null)
        {
            output.WriteLine("no HRV data reported");
            return 0;
        }

        WriteSummaryTable(hrv);
        return 0;
    }

    /// <summary>Renders the daily HRV summaries as a human table; reports the empty case.</summary>
    private void WriteSummaryTable(HrvDailySummaryDTO hrv)
    {
        if (hrv.HrvSummaries.Count == 0)
        {
            output.WriteLine("no HRV summaries found");
            return;
        }

        string[][] rows = hrv
            .HrvSummaries.Select(summary =>
                new[]
                {
                    ActivityCommandSupport.FormatText(summary.CalendarDate),
                    ActivityCommandSupport.FormatNumber(summary.WeeklyAvg),
                    ActivityCommandSupport.FormatNumber(summary.LastNightAvg),
                    ActivityCommandSupport.FormatText(summary.Status),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "weekly avg", "last night", "status" }, rows);
    }
}

/// <summary>
/// <c>garmin hrv day</c> — the overnight HRV readings for a single calendar day (T004
/// GetHrvAsync). The date is validated client-side before any network call; the 204 no-data
/// handling follows D028/D031 as above.
/// </summary>
internal sealed class HrvDayCommand(GarminClient client, CommandOutput output) : AsyncCommand<SingleDateCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        SingleDateCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly calendarDate = ActivityCommandSupport.ParseRequiredDate(settings.Date, "<date>");
        HrvChartDTO? hrv = await client.GetHrvAsync(calendarDate, cancellationToken);

        if (output.IsJson)
        {
            if (hrv is null)
            {
                output.WriteNoData();
                return 0;
            }

            output.WriteSuccess(hrv);
            return 0;
        }

        if (hrv is null)
        {
            output.WriteLine("no HRV data reported");
            return 0;
        }

        WriteReadings(hrv);
        return 0;
    }

    /// <summary>Renders the HRV window fields and readings table; reports the empty case.</summary>
    private void WriteReadings(HrvChartDTO hrv)
    {
        output.WriteField("start", ActivityCommandSupport.FormatText(hrv.StartTimestampLocal));
        output.WriteField("end", ActivityCommandSupport.FormatText(hrv.EndTimestampLocal));
        output.WriteField("readings", ActivityCommandSupport.FormatNumber(hrv.HrvReadings.Count));

        if (hrv.HrvReadings.Count == 0)
        {
            output.WriteLine("no HRV readings found");
            return;
        }

        string[][] rows = hrv
            .HrvReadings.Select(reading =>
                new[]
                {
                    ActivityCommandSupport.FormatText(reading.ReadingTimeLocal),
                    ActivityCommandSupport.FormatNumber(reading.HrvValue),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "time", "hrv" }, rows);
    }
}

/// <summary>The optional <c>--date</c> option for <c>garmin stats daily</c> (usersummary v1).</summary>
internal sealed class StatsDailyCommandSettings : CommandSettings
{
    [CommandOption("--date")]
    public string? Date { get; set; }
}

/// <summary>The optional range options for <c>garmin stats dailies</c> (usersummary v2).</summary>
internal sealed class StatsDailiesCommandSettings : CommandSettings
{
    [CommandOption("--start-date")]
    public string? StartDate { get; set; }

    [CommandOption("--end-date")]
    public string? EndDate { get; set; }
}

/// <summary>The positional <c>&lt;start&gt; &lt;end&gt;</c> date-range arguments shared by the health range commands.</summary>
internal class DateRangeCommandSettings : CommandSettings
{
    [CommandArgument(0, "<start>")]
    public string? Start { get; set; }

    [CommandArgument(1, "<end>")]
    public string? End { get; set; }
}

/// <summary>The <c>--include-all</c> flag for <c>garmin weight range</c> on top of the range dates.</summary>
internal sealed class WeightRangeCommandSettings : DateRangeCommandSettings
{
    [CommandOption("--include-all")]
    public bool IncludeAll { get; set; }
}

/// <summary>The optional <c>--generate-defaults</c> flag for <c>garmin hr-zones</c>.</summary>
internal sealed class HrZonesCommandSettings : CommandSettings
{
    [CommandOption("--generate-defaults")]
    public bool GenerateDefaults { get; set; }
}

/// <summary>
/// The range dates plus the repeatable <c>--sport</c> option for <c>garmin maxmet</c>; unset
/// sport values are never sent.
/// </summary>
internal sealed class MaxMetCommandSettings : DateRangeCommandSettings
{
    [CommandOption("--sport")]
    public string[]? Sport { get; set; }
}

/// <summary>The positional <c>&lt;date&gt;</c> argument shared by the single-day health commands.</summary>
internal sealed class SingleDateCommandSettings : CommandSettings
{
    [CommandArgument(0, "<date>")]
    public string? Date { get; set; }
}
