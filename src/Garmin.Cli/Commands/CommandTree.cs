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
    }
}
