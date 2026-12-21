using System.Reflection;
using Garmin.Cli;
using Garmin.Core;

namespace Garmin.Tests.Cli;

/// <summary>
/// The 28/28 endpoint coverage audit (T011-TC07 / AC3): every documented Garmin Connect Personal
/// API endpoint path must map to exactly one public <see cref="GarminClient"/> method and one
/// registered CLI command, and the public Core surface must be exactly those 28 methods. The
/// canonical path list is bound to the RESEARCH.md R2 endpoint table — the 28 GET paths of the
/// OpenAPI 3.0.1 spec (evidence/openapi/garmin-personal-openapi-3.0.1.json). The audit fails if
/// any endpoint is unmapped, any mapped Core method is missing, any CLI command is not
/// registered, or the Core surface grows beyond the documented endpoints.
/// </summary>
/// <remarks>
/// Per-endpoint request paths and parameters are verified behaviorally by the command tests
/// (T009/T010/T011 command test suites); this audit binds the complete 28-path enumeration to
/// the Core method and CLI command surface in one place.
/// </remarks>
public sealed class EndpointCoverageAuditTests
{
    /// <summary>One documented endpoint: spec path → Core method → CLI command path.</summary>
    /// <param name="SpecPath">The endpoint path template from the RESEARCH.md R2 table.</param>
    /// <param name="CoreMethod">The public <see cref="GarminClient"/> method issuing the request.</param>
    /// <param name="CliCommand">The registered CLI command path tokens (command path only).</param>
    private sealed record EndpointMapping(string SpecPath, string CoreMethod, string[] CliCommand);

    // The canonical 28 endpoint paths, verbatim from the RESEARCH.md R2 endpoint table
    // (OpenAPI 3.0.1 spec; all GET).
    private static readonly string[] CanonicalSpecPaths =
    [
        "/activity-service/activity/activityTypes/simple",
        "/activity-service/activity/{activityId}",
        "/activity-service/activity/{activityId}/workouts",
        "/activitylist-service/activities/search/activities",
        "/biometric-service/heartRateZones/v2",
        "/download-service/files/activity/{activityId}",
        "/fitnessage-service/fitnessage/v2/{calendarDate}",
        "/goal-service/goal/user/effective/weightgoal/{startDate}/{endDate}",
        "/hrv-service/hrv/daily/{fromDate}/{toDate}",
        "/hrv-service/hrv/{calendarDate}",
        "/metrics-service/metrics/maxmet/daily/{startDate}/{endDate}",
        "/nutrition-service/food/logs/{date}",
        "/periodichealth-service/menstrualcycle/dayview/{calendarDate}",
        "/periodichealth-service/menstrualcycle/summary/{calendarDate}",
        "/sleep-service/sleep/dailySleep",
        "/sleep-service/sleep/dailySleepSummariesByDate",
        "/userprofile-service/userprofile/settings",
        "/usersummary-service/stats/hydration/daily/{startDate}/{endDate}",
        "/usersummary-service/stats/steps/daily/{startDate}/{endDate}",
        "/usersummary-service/stats/stress/daily/{startDate}/{endDate}",
        "/usersummary-service/usersummary/daily",
        "/usersummary-service/v2/dailysummaries",
        "/weight-service/weight/all/{startDate}/{endDate}",
        "/weight-service/weight/range/{startDate}/{endDate}",
        "/wellness-service/wellness/bodyBattery/reports/daily",
        "/wellness-service/wellness/daily/spo2acclimation/{calendarDate}",
        "/wellness-service/wellness/dailyHeartRate",
        "/wellnessactivity-service/activity/summary/range/{fromDate}/{untilDate}",
    ];

    private static readonly EndpointMapping[] EndpointMap =
    [
        new("/activity-service/activity/activityTypes/simple", "GetActivityTypesAsync", ["activities", "types"]),
        new("/activity-service/activity/{activityId}", "GetActivityAsync", ["activities", "get"]),
        new("/activity-service/activity/{activityId}/workouts", "GetActivityWorkoutsAsync", ["activities", "workouts"]),
        new("/activitylist-service/activities/search/activities", "SearchActivitiesAsync", ["activities", "list"]),
        new("/biometric-service/heartRateZones/v2", "GetHeartRateZonesAsync", ["hr-zones"]),
        new("/download-service/files/activity/{activityId}", "DownloadActivityFileAsync", ["activities", "download"]),
        new("/fitnessage-service/fitnessage/v2/{calendarDate}", "GetFitNessageAsync", ["fitnessage"]),
        new(
            "/goal-service/goal/user/effective/weightgoal/{startDate}/{endDate}",
            "GetEffectiveWeightGoalsAsync",
            ["goals"]
        ),
        new("/hrv-service/hrv/daily/{fromDate}/{toDate}", "GetHrvDailyAsync", ["hrv", "range"]),
        new("/hrv-service/hrv/{calendarDate}", "GetHrvAsync", ["hrv", "day"]),
        new("/metrics-service/metrics/maxmet/daily/{startDate}/{endDate}", "GetMaxMetDailyAsync", ["maxmet"]),
        new("/nutrition-service/food/logs/{date}", "GetFoodLogsAsync", ["nutrition"]),
        new(
            "/periodichealth-service/menstrualcycle/dayview/{calendarDate}",
            "GetMenstrualCycleDayViewAsync",
            ["cycle", "dayview"]
        ),
        new(
            "/periodichealth-service/menstrualcycle/summary/{calendarDate}",
            "GetMenstrualCycleSummaryAsync",
            ["cycle", "summary"]
        ),
        new("/sleep-service/sleep/dailySleep", "GetDailySleepAsync", ["sleep", "day"]),
        new("/sleep-service/sleep/dailySleepSummariesByDate", "GetDailySleepSummariesAsync", ["sleep", "summaries"]),
        new("/userprofile-service/userprofile/settings", "GetUserProfileSettingsAsync", ["profile"]),
        new(
            "/usersummary-service/stats/hydration/daily/{startDate}/{endDate}",
            "GetDailyHydrationAsync",
            ["stats", "hydration"]
        ),
        new("/usersummary-service/stats/steps/daily/{startDate}/{endDate}", "GetDailyStepsAsync", ["stats", "steps"]),
        new(
            "/usersummary-service/stats/stress/daily/{startDate}/{endDate}",
            "GetDailyStressAsync",
            ["stats", "stress"]
        ),
        new("/usersummary-service/usersummary/daily", "GetDailySummaryAsync", ["stats", "daily"]),
        new("/usersummary-service/v2/dailysummaries", "GetDailySummariesV2Async", ["stats", "dailies"]),
        new("/weight-service/weight/all/{startDate}/{endDate}", "GetWeightMeasurementsAsync", ["weight", "all"]),
        new("/weight-service/weight/range/{startDate}/{endDate}", "GetWeightRangeAsync", ["weight", "range"]),
        new("/wellness-service/wellness/bodyBattery/reports/daily", "GetBodyBatteryDailyReportAsync", ["body-battery"]),
        new("/wellness-service/wellness/daily/spo2acclimation/{calendarDate}", "GetSpo2AcclimationAsync", ["spo2"]),
        new("/wellness-service/wellness/dailyHeartRate", "GetDailyHeartRateAsync", ["heart-rate"]),
        new(
            "/wellnessactivity-service/activity/summary/range/{fromDate}/{untilDate}",
            "GetWellnessActivitySummaryAsync",
            ["activities", "summary"]
        ),
    ];

    [Fact]
    public async Task EverySpecEndpoint_MapsToACoreMethodAndRegisteredCliCommand()
    {
        // 1. The mapping table covers exactly the canonical spec paths: no endpoint unmapped,
        //    none mapped that the spec does not document.
        Assert.Equal(
            CanonicalSpecPaths.Order(StringComparer.Ordinal),
            EndpointMap.Select(mapping => mapping.SpecPath).Order(StringComparer.Ordinal)
        );

        // 2. Every mapped Core method exists as a public instance method on GarminClient.
        foreach (EndpointMapping mapping in EndpointMap)
        {
            MethodInfo? method = typeof(GarminClient).GetMethod(
                mapping.CoreMethod,
                BindingFlags.Public | BindingFlags.Instance
            );
            Assert.True(
                method is not null,
                $"'{mapping.SpecPath}' maps to missing GarminClient method '{mapping.CoreMethod}'."
            );
        }

        // 3. The public Core surface is exactly the mapped methods: no orphan client methods
        //    beyond the documented 28 endpoints.
        string[] declaredCoreMethods = typeof(GarminClient)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(method => method.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            EndpointMap.Select(mapping => mapping.CoreMethod).Order(StringComparer.Ordinal),
            declaredCoreMethods
        );

        // 4. Every mapped CLI command is registered: its help renders with exit 0. An
        //    unregistered command path fails here (Spectre reports the unknown command).
        using AuthHarness harness = new();
        CliApplication app = harness.CreateApp();
        foreach (EndpointMapping mapping in EndpointMap)
        {
            string[] args = [.. mapping.CliCommand, "--help"];
            int exitCode = await app.RunAsync(args);
            Assert.True(
                exitCode == 0,
                $"garmin {string.Join(' ', mapping.CliCommand)} is not a registered command (help exit {exitCode})."
            );
        }
    }
}
