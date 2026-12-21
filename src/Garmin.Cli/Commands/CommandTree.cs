using Spectre.Console.Cli;

namespace Garmin.Cli.Commands;

/// <summary>
/// The single command-registration seam (decision D014). T008 registers the <c>auth</c> branch;
/// T009-T011 append their per-domain registration lines here, serialized through this file to
/// avoid shared-file conflicts.
/// </summary>
internal static class CommandTree
{
    /// <summary>Registers every command branch on the given Spectre configurator.</summary>
    internal static void Register(IConfigurator configurator)
    {
        configurator.AddBranch(
            "auth",
            auth =>
            {
                auth.AddCommand<AuthLoginCommand>("login")
                    .WithDescription("Log in by exchanging a Garmin personal API key for a bearer token.");
                auth.AddCommand<AuthStatusCommand>("status")
                    .WithDescription("Show the authentication state without calling the API.");
                auth.AddCommand<AuthLogoutCommand>("logout")
                    .WithDescription("Delete stored credentials and the CLI-managed encryption key.");
            });

        // T009-T011: append per-domain registration lines here (serialized through this file).
        configurator.AddBranch(
            "activities",
            activities =>
            {
                activities.AddCommand<ActivityListCommand>("list")
                    .WithDescription("Search activities; only the filter options you set are sent.");
                activities.AddCommand<ActivityGetCommand>("get")
                    .WithDescription("Show activity details.");
                activities.AddCommand<ActivityWorkoutsCommand>("workouts")
                    .WithDescription("Show the workouts associated with an activity.");
                activities.AddCommand<ActivityTypesCommand>("types")
                    .WithDescription("List activity type keys and their parents.");
                activities.AddCommand<ActivityDownloadCommand>("download")
                    .WithDescription(
                        "Download the original activity file; defaults to activity-<id>.zip in the "
                        + "current directory and refuses to overwrite an existing file without --force.");
                activities.AddCommand<ActivitySummaryCommand>("summary")
                    .WithDescription("Show wellness activity summaries for a date range.");
            });

        // T010: the health-stats surface (D014) — usersummary, body-metrics and HRV commands.
        configurator.AddBranch(
            "stats",
            stats =>
            {
                stats.AddCommand<StatsStepsCommand>("steps")
                    .WithDescription("Show daily step totals, distances and goals for a date range.");
                stats.AddCommand<StatsStressCommand>("stress")
                    .WithDescription("Show daily stress levels and durations for a date range.");
                stats.AddCommand<StatsHydrationCommand>("hydration")
                    .WithDescription("Show daily hydration totals and goals for a date range.");
                stats.AddCommand<StatsDailyCommand>("daily")
                    .WithDescription("Show the daily wellness summary; --date selects a calendar date.");
                stats.AddCommand<StatsDailiesCommand>("dailies")
                    .WithDescription("Show V2 daily wellness summaries; only the range options you set are sent.");
            });

        configurator.AddBranch(
            "weight",
            weight =>
            {
                weight.AddCommand<WeightAllCommand>("all")
                    .WithDescription("Show all weight measurements in a date range.");
                weight.AddCommand<WeightRangeCommand>("range")
                    .WithDescription(
                        "Show daily weight summaries and averages for a date range; "
                        + "--include-all also returns every individual measurement.");
            });

        configurator.AddCommand<GoalsCommand>("goals")
            .WithDescription("Show effective weight goals for a date range.");

        configurator.AddCommand<HrZonesCommand>("hr-zones")
            .WithDescription(
                "Show heart rate zones by sport; --generate-defaults asks the service to "
                + "generate default-based zones.");
        configurator.AddCommand<MaxMetCommand>("maxmet")
            .WithDescription("Show daily MaxMet data; --sport is repeatable to filter by sport.");

        configurator.AddBranch(
            "hrv",
            hrv =>
            {
                hrv.AddCommand<HrvRangeCommand>("range")
                    .WithDescription("Show daily HRV summaries for a date range.");
                hrv.AddCommand<HrvDayCommand>("day")
                    .WithDescription("Show the overnight HRV readings for a single day.");
            });

        // T011: the sleep/wellness, women's health and profile surface (D014).
        configurator.AddBranch(
            "sleep",
            sleep =>
            {
                sleep.AddCommand<SleepDayCommand>("day")
                    .WithDescription("Show the daily sleep summary; --date selects a calendar date.");
                sleep.AddCommand<SleepSummariesCommand>("summaries")
                    .WithDescription("Show nightly sleep summaries; only the range options you set are sent.");
            });

        configurator.AddCommand<BodyBatteryCommand>("body-battery")
            .WithDescription("Show daily body battery reports; only the range options you set are sent.");
        configurator.AddCommand<Spo2Command>("spo2")
            .WithDescription("Show the SpO2 acclimation summary for a calendar date.");
        configurator.AddCommand<HeartRateCommand>("heart-rate")
            .WithDescription("Show the daily heart rate summary; --date selects a calendar date.");
        configurator.AddCommand<NutritionCommand>("nutrition")
            .WithDescription("Show nutrition logs for a date; only the flags you set are sent.");
        configurator.AddCommand<FitNessageCommand>("fitnessage")
            .WithDescription("Show fitness age for a calendar date; --full-history-scan forces a full scan.");

        configurator.AddBranch(
            "cycle",
            cycle =>
            {
                cycle.AddCommand<CycleDayViewCommand>("dayview")
                    .WithDescription("Show the detailed menstrual cycle view for a calendar date.");
                cycle.AddCommand<CycleSummaryCommand>("summary")
                    .WithDescription("Show the menstrual cycle summary for a calendar date.");
            });

        configurator.AddCommand<ProfileCommand>("profile")
            .WithDescription("Show the user profile settings.");
    }
}
