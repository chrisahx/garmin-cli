using System.Globalization;
using Garmin.Cli.Output;
using Garmin.Core;
using Garmin.Core.Models;
using Spectre.Console.Cli;

namespace Garmin.Cli.Commands;

/// <summary>
/// Shared argument-validation and rendering helpers for the activity commands: client-side
/// validation runs before any network call (D006/D013 exit 2), and human-mode rendering goes
/// through <see cref="CommandOutput"/> so the D013 contract stays in one place.
/// </summary>
internal static class ActivityCommandSupport
{
    /// <summary>Validates a positional activity id: it must parse as a positive int64.</summary>
    /// <exception cref="InvalidArgumentsException">The id is missing, non-numeric or not positive.</exception>
    internal static long ValidateActivityId(string? rawId)
    {
        if (
            string.IsNullOrWhiteSpace(rawId)
            || !long.TryParse(rawId, NumberStyles.None, CultureInfo.InvariantCulture, out long activityId)
            || activityId <= 0
        )
        {
            throw new InvalidArgumentsException($"Activity id must be a positive integer; got '{rawId}'.");
        }

        return activityId;
    }

    /// <summary>Parses an optional ISO yyyy-MM-dd date value before any network call.</summary>
    /// <exception cref="InvalidArgumentsException">The value is not an ISO date.</exception>
    internal static DateOnly? ParseOptionalDate(string? value, string argumentName)
    {
        if (value is null)
        {
            return null;
        }

        return DateOnly.TryParseExact(
            value,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly date
        )
            ? date
            : throw new InvalidArgumentsException($"{argumentName} must be an ISO date (yyyy-MM-dd); got '{value}'.");
    }

    /// <summary>Parses a required ISO yyyy-MM-dd date argument before any network call.</summary>
    /// <exception cref="InvalidArgumentsException">The value is missing or not an ISO date.</exception>
    internal static DateOnly ParseRequiredDate(string? value, string argumentName)
    {
        return ParseOptionalDate(value, argumentName)
            ?? throw new InvalidArgumentsException($"{argumentName} is required (ISO date, yyyy-MM-dd).");
    }

    /// <summary>Parses an optional integer option value before any network call.</summary>
    /// <exception cref="InvalidArgumentsException">The value is not a plain integer.</exception>
    internal static int? ParseOptionalInt(string? value, string argumentName)
    {
        if (value is null)
        {
            return null;
        }

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : throw new InvalidArgumentsException($"{argumentName} must be an integer; got '{value}'.");
    }

    /// <summary>Treats null/whitespace option values as unset so only set filters reach the query.</summary>
    internal static string? NormalizeOption(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// <summary>Formats a numeric value for human rendering; null renders as "-".</summary>
    internal static string FormatNumber(double? value)
    {
        return value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "-";
    }

    /// <summary>Formats text for human rendering; empty renders as "-".</summary>
    internal static string FormatText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "-" : value;
    }

    /// <summary>Writes one compact aligned plain-text table (D013 human mode; no ANSI).</summary>
    internal static void WriteTable(CommandOutput output, string[] headers, IReadOnlyList<string[]> rows)
    {
        int[] widths = new int[headers.Length];
        for (int index = 0; index < headers.Length; index++)
        {
            widths[index] = headers[index].Length;
        }

        foreach (string[] row in rows)
        {
            for (int index = 0; index < row.Length; index++)
            {
                widths[index] = Math.Max(widths[index], row[index].Length);
            }
        }

        output.WriteLine(FormatRow(headers, widths));
        foreach (string[] row in rows)
        {
            output.WriteLine(FormatRow(row, widths));
        }
    }

    private static string FormatRow(string[] cells, int[] widths)
    {
        string[] parts = new string[cells.Length];
        for (int index = 0; index < cells.Length; index++)
        {
            parts[index] = cells[index].PadRight(widths[index]);
        }

        return string.Join("  ", parts).TrimEnd();
    }
}

/// <summary>
/// <c>garmin activities get</c> — activity details (T005 GetActivityAsync). The id is validated
/// client-side before any network call; results render per the D013 output contract.
/// </summary>
internal sealed class ActivityGetCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<ActivityIdCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        ActivityIdCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        long activityId = ActivityCommandSupport.ValidateActivityId(settings.Id);
        Activity activity = await client.GetActivityAsync(activityId, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(activity);
            return 0;
        }

        Summary? summary = activity.SummaryDto;
        output.WriteField(
            "activity id",
            ActivityCommandSupport.FormatText(activity.ActivityId?.ToString(CultureInfo.InvariantCulture))
        );
        output.WriteField("name", ActivityCommandSupport.FormatText(activity.ActivityName));
        output.WriteField("type", ActivityCommandSupport.FormatText(activity.ActivityTypeDto?.TypeKey));
        output.WriteField("start", ActivityCommandSupport.FormatText(summary?.StartTimeLocal));
        output.WriteField("distance", ActivityCommandSupport.FormatNumber(summary?.Distance));
        output.WriteField("duration", ActivityCommandSupport.FormatNumber(summary?.Duration));
        output.WriteField("calories", ActivityCommandSupport.FormatNumber(summary?.Calories));
        return 0;
    }
}

/// <summary>
/// <c>garmin activities list</c> — activity search (T005 SearchActivitiesAsync). Only the set
/// filter options are sent; dates and integers are validated client-side before any network call.
/// </summary>
internal sealed class ActivityListCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<ActivityListCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        ActivityListCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        ActivitySearchFilter filter = BuildFilter(settings);
        IReadOnlyList<SummarizedActivity> activities = await client.SearchActivitiesAsync(filter, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(activities);
            return 0;
        }

        if (activities.Count == 0)
        {
            output.WriteLine("no activities found");
            return 0;
        }

        ActivityCommandSupport.WriteTable(
            output,
            new[] { "id", "name", "type", "start", "distance", "duration" },
            BuildRows(activities)
        );
        return 0;
    }

    /// <summary>Validates the option values client-side and maps them onto the Core search filter.</summary>
    private static ActivitySearchFilter BuildFilter(ActivityListCommandSettings settings)
    {
        return new ActivitySearchFilter
        {
            Start = ActivityCommandSupport.ParseOptionalInt(settings.Start, "--start"),
            Limit = ActivityCommandSupport.ParseOptionalInt(settings.Limit, "--limit"),
            Favorite = ActivityCommandSupport.ParseOptionalInt(settings.Favorite, "--favorite"),
            SortOrder = ActivityCommandSupport.NormalizeOption(settings.SortOrder),
            SortBy = ActivityCommandSupport.NormalizeOption(settings.SortBy),
            Search = ActivityCommandSupport.NormalizeOption(settings.Search),
            ActivityType = ActivityCommandSupport.NormalizeOption(settings.Type),
            ActivitySubType = ActivityCommandSupport.NormalizeOption(settings.Subtype),
            StartDate = ActivityCommandSupport.ParseOptionalDate(settings.StartDate, "--start-date"),
            EndDate = ActivityCommandSupport.ParseOptionalDate(settings.EndDate, "--end-date"),
        };
    }

    /// <summary>Projects the search results onto compact human-table rows.</summary>
    private static string[][] BuildRows(IReadOnlyList<SummarizedActivity> activities)
    {
        return activities
            .Select(activity =>
                new[]
                {
                    ActivityCommandSupport.FormatText(activity.ActivityId?.ToString(CultureInfo.InvariantCulture)),
                    ActivityCommandSupport.FormatText(activity.ActivityName),
                    ActivityCommandSupport.FormatText(activity.ActivityType?.TypeKey),
                    ActivityCommandSupport.FormatText(activity.StartTimeLocal),
                    ActivityCommandSupport.FormatNumber(activity.Distance),
                    ActivityCommandSupport.FormatNumber(activity.Duration),
                }
            )
            .ToArray();
    }
}

/// <summary>The filter options for <c>garmin activities list</c>; unset options are never sent.</summary>
internal sealed class ActivityListCommandSettings : CommandSettings
{
    [CommandOption("--type")]
    public string? Type { get; set; }

    [CommandOption("--subtype")]
    public string? Subtype { get; set; }

    [CommandOption("--search")]
    public string? Search { get; set; }

    [CommandOption("--start-date")]
    public string? StartDate { get; set; }

    [CommandOption("--end-date")]
    public string? EndDate { get; set; }

    [CommandOption("--start")]
    public string? Start { get; set; }

    [CommandOption("--limit")]
    public string? Limit { get; set; }

    [CommandOption("--sort-by")]
    public string? SortBy { get; set; }

    [CommandOption("--sort-order")]
    public string? SortOrder { get; set; }

    [CommandOption("--favorite")]
    public string? Favorite { get; set; }
}

/// <summary>
/// <c>garmin activities workouts</c> — workouts associated with an activity (T005
/// GetActivityWorkoutsAsync). The id is validated client-side before any network call.
/// </summary>
internal sealed class ActivityWorkoutsCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<ActivityIdCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        ActivityIdCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        long activityId = ActivityCommandSupport.ValidateActivityId(settings.Id);
        IReadOnlyList<ActivityWorkout> workouts = await client.GetActivityWorkoutsAsync(activityId, cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(workouts);
            return 0;
        }

        if (workouts.Count == 0)
        {
            output.WriteLine("no workouts found");
            return 0;
        }

        string[][] rows = workouts
            .Select(workout =>
                new[]
                {
                    ActivityCommandSupport.FormatNumber(workout.Index),
                    ActivityCommandSupport.FormatText(workout.WorkoutName),
                    ActivityCommandSupport.FormatText(workout.Sport),
                    ActivityCommandSupport.FormatNumber(workout.Steps?.Count),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "index", "name", "sport", "steps" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin activities types</c> — activity type keys and their parents (T005
/// GetActivityTypesAsync).
/// </summary>
internal sealed class ActivityTypesCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<EmptyCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        EmptyCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        IReadOnlyList<SimpleActivityType> types = await client.GetActivityTypesAsync(cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(types);
            return 0;
        }

        if (types.Count == 0)
        {
            output.WriteLine("no activity types found");
            return 0;
        }

        string[][] rows = types
            .Select(type =>
                new[] { ActivityCommandSupport.FormatText(type.Key), ActivityCommandSupport.FormatText(type.Parent) }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "key", "parent" }, rows);
        return 0;
    }
}

/// <summary>
/// <c>garmin activities summary</c> — wellness activity summaries for a date range (T005
/// GetWellnessActivitySummaryAsync). Both dates are validated client-side before any network call.
/// </summary>
internal sealed class ActivitySummaryCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<ActivitySummaryCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        ActivitySummaryCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        DateOnly fromDate = ActivityCommandSupport.ParseRequiredDate(settings.FromDate, "<from-date>");
        DateOnly untilDate = ActivityCommandSupport.ParseRequiredDate(settings.ToDate, "<to-date>");
        IReadOnlyList<WellnessActivitySummary> summaries = await client.GetWellnessActivitySummaryAsync(
            fromDate,
            untilDate,
            cancellationToken
        );

        if (output.IsJson)
        {
            output.WriteSuccess(summaries);
            return 0;
        }

        if (summaries.Count == 0)
        {
            output.WriteLine("no wellness activity summaries found");
            return 0;
        }

        string[][] rows = summaries
            .Select(summary =>
                new[]
                {
                    ActivityCommandSupport.FormatText(
                        summary.CalendarDate?.LocalDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    ),
                    ActivityCommandSupport.FormatText(summary.ActivityName),
                    ActivityCommandSupport.FormatText(summary.WellnessActivityType),
                }
            )
            .ToArray();
        ActivityCommandSupport.WriteTable(output, new[] { "date", "name", "type" }, rows);
        return 0;
    }
}

/// <summary>The positional date-range arguments for <c>garmin activities summary</c>.</summary>
internal sealed class ActivitySummaryCommandSettings : CommandSettings
{
    [CommandArgument(0, "<from-date>")]
    public string? FromDate { get; set; }

    [CommandArgument(1, "<to-date>")]
    public string? ToDate { get; set; }
}

/// <summary>
/// <c>garmin activities download</c> — downloads the original activity file as raw bytes (T005
/// DownloadActivityFileAsync, D008). The output path defaults to <c>activity-&lt;id&gt;.zip</c> in
/// the current directory; an existing file is only replaced with <c>--force</c>. Bytes are written
/// to a temporary file next to the target and then moved, so no failure leaves a partial file at
/// the output path.
/// </summary>
internal sealed class ActivityDownloadCommand(GarminClient client, CommandOutput output)
    : AsyncCommand<ActivityDownloadCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        ActivityDownloadCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        long activityId = ActivityCommandSupport.ValidateActivityId(settings.Id);
        string outputPath = Path.GetFullPath(settings.Output ?? $"activity-{activityId}.zip");

        // Overwrite guard: never replace an existing file silently; refuse before any network call.
        if (File.Exists(outputPath) && !settings.Force)
        {
            throw new InvalidArgumentsException($"'{outputPath}' already exists; use --force to overwrite it.");
        }

        byte[] content = await client.DownloadActivityFileAsync(activityId, cancellationToken);

        string temporaryPath = $"{outputPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllBytesAsync(temporaryPath, content, cancellationToken);
            File.Move(temporaryPath, outputPath, overwrite: settings.Force);
        }
        catch
        {
            TryDeleteTemporaryFile(temporaryPath);
            throw;
        }

        if (output.IsJson)
        {
            output.WriteSuccess(new { path = outputPath, size = content.Length });
            return 0;
        }

        output.WriteLine($"saved {outputPath} ({content.Length} bytes)");
        return 0;
    }

    private static void TryDeleteTemporaryFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Best effort: a leftover temporary file must not mask the original failure.
        }
    }
}

/// <summary>The options for <c>garmin activities download</c>.</summary>
internal sealed class ActivityDownloadCommandSettings : CommandSettings
{
    [CommandArgument(0, "<id>")]
    public string? Id { get; set; }

    [CommandOption("--output")]
    public string? Output { get; set; }

    [CommandOption("--force")]
    public bool Force { get; set; }
}

/// <summary>The positional <c>&lt;id&gt;</c> argument shared by the id-keyed activity commands.</summary>
internal sealed class ActivityIdCommandSettings : CommandSettings
{
    [CommandArgument(0, "<id>")]
    public string? Id { get; set; }
}
