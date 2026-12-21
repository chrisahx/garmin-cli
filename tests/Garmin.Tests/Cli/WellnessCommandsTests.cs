using System.Net;
using System.Text.Json;
using Garmin.Cli;
using Garmin.Cli.Auth;

namespace Garmin.Tests.Cli;

/// <summary>
/// Command-level coverage for the sleep/wellness, women's health and profile command surface
/// (T011-TC01…TC08): the D013 output contract, exit codes, client-side date validation and
/// optional-flag mapping for the T004 sleep/wellness/nutrition/fitnessage and T006
/// cycle/profile Core methods. Every host seam is faked through <see cref="AuthHarness"/>
/// (fake env/clock/HTTP/stdout, temp data dirs); no test performs real network I/O.
/// </summary>
public sealed class WellnessCommandsTests
{
    private static async Task<string> ReadFixtureAsync(string name)
    {
        return await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
    }

    /// <summary>
    /// A harness signed in through the stateless <c>GARMIN_ACCESS_TOKEN</c> seam, so data
    /// commands authenticate without any auth-endpoint HTTP traffic.
    /// </summary>
    private static async Task<AuthHarness> CreateSignedInHarnessAsync()
    {
        AuthHarness harness = new();
        await harness.InitializeAsync();
        harness.Env.Set(LocalAuth.AccessTokenVariable, "tok-env");
        return harness;
    }

    private static string[] QueryParameters(CapturedRequest request)
    {
        return request.Uri!.Query.Length == 0 ? [] : request.Uri.Query[1..].Split('&');
    }

    // T011-TC01: `sleep day --date <date>` sends the date query parameter and the {"data":...}
    // contract in JSON mode.
    [Fact]
    public async Task SleepDay_WithDate_SendsDateQuery()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-sleep.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "sleep", "day", "--date", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/sleep-service/sleep/dailySleep", request.Uri!.AbsolutePath);
        Assert.Equal("Bearer tok-env", request.GetHeader("Authorization"));
        Assert.Equal(new[] { "date=2026-01-05" }, QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-05", data.GetProperty("calendarDate").GetString());
        Assert.Equal(27000, data.GetProperty("sleepTimeSeconds").GetInt32());
    }

    // T011-TC01 (only-set-params): `sleep day` without --date sends no query parameters.
    [Fact]
    public async Task SleepDay_WithoutDate_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-sleep.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "sleep", "day"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/sleep-service/sleep/dailySleep", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T011-TC01: `sleep summaries --start-date ... --end-date ...` sends exactly the set range
    // parameters.
    [Fact]
    public async Task SleepSummaries_WithRange_SendsStartDateAndEndDate()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-sleep-summaries.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync([
            "--json",
            "sleep",
            "summaries",
            "--start-date",
            "2026-01-01",
            "--end-date",
            "2026-01-07",
        ]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/sleep-service/sleep/dailySleepSummariesByDate", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "startDate=2026-01-01", "endDate=2026-01-07" }, QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-01", data[0].GetProperty("calendarDate").GetString());
        Assert.Equal(28800, data[0].GetProperty("sleepTimeSeconds").GetInt32());
    }

    // T011-TC01 (only-set-params): `sleep summaries` without range options sends no query
    // parameters.
    [Fact]
    public async Task SleepSummaries_WithoutRange_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-sleep-summaries.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "sleep", "summaries"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/sleep-service/sleep/dailySleepSummariesByDate", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T011-TC05 (sleep): an invalid ISO date is rejected client-side before any network call.
    [Fact]
    public async Task SleepDay_InvalidDate_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "sleep", "day", "--date", "not-a-date"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        string message = error.GetProperty("message").GetString()!;
        Assert.Contains("not-a-date", message);
        Assert.Contains("yyyy-MM-dd", message);
    }

    // T011-TC02: `body-battery` without options sends no query parameters (only set flags sent).
    [Fact]
    public async Task BodyBattery_Default_JsonMode_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-battery.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "body-battery"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/wellness-service/wellness/bodyBattery/reports/daily", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-05", data[0].GetProperty("date").GetString());
        Assert.Equal(42, data[0].GetProperty("charged").GetInt32());
    }

    // T011-TC02: `body-battery --start-date ... --end-date ... --chunks ...` sends exactly the
    // set range and chunks parameters.
    [Fact]
    public async Task BodyBattery_WithOptions_SendsSetParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-battery.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync([
            "--json",
            "body-battery",
            "--start-date",
            "2026-01-01",
            "--end-date",
            "2026-01-07",
            "--chunks",
            "3",
        ]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/wellness-service/wellness/bodyBattery/reports/daily", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "startDate=2026-01-01", "endDate=2026-01-07", "chunks=3" }, QueryParameters(request));
    }

    // T011-TC05 (body battery): a non-integer --chunks value is rejected client-side before any
    // network call.
    [Fact]
    public async Task BodyBattery_InvalidChunks_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "body-battery", "--chunks", "abc"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("abc", error.GetProperty("message").GetString()!);
    }

    // T011-TC02: `spo2 <date>` issues the SpO2 acclimation request for the calendar date.
    [Fact]
    public async Task Spo2_JsonMode_FetchesAcclimationForDate()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-spo2.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "spo2", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/wellness-service/wellness/daily/spo2acclimation/2026-01-05", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(97.5, data.GetProperty("averageSpO2").GetDouble());
    }

    // T011-TC05 (spo2): an invalid ISO date argument is rejected client-side before any network
    // call.
    [Fact]
    public async Task Spo2_InvalidDate_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "spo2", "05/01/2026"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("05/01/2026", error.GetProperty("message").GetString()!);
    }

    // T011-TC02: `heart-rate --date <date>` sends the date query parameter.
    [Fact]
    public async Task HeartRate_WithDate_SendsDateQuery()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-heart-rate.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "heart-rate", "--date", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/wellness-service/wellness/dailyHeartRate", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "date=2026-01-05" }, QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(59, data.GetProperty("restingHeartRate").GetInt32());
    }

    // T011-TC02 (only-set-params): `heart-rate` without --date sends no query parameters.
    [Fact]
    public async Task HeartRate_WithoutDate_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-heart-rate.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "heart-rate"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/wellness-service/wellness/dailyHeartRate", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T011-TC03: `nutrition <date>` without options sends no query parameters (only set flags
    // are sent).
    [Fact]
    public async Task Nutrition_Default_JsonMode_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-food.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "nutrition", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/nutrition-service/food/logs/2026-01-05", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-05", data.GetProperty("mealDate").GetString());
    }

    // T011-TC03: `nutrition <date> --include-goals --include-media --meal-id 42` sends exactly
    // the set flags and the meal id.
    [Fact]
    public async Task Nutrition_WithOptionalFlags_SendsSetParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-food.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync([
            "--json",
            "nutrition",
            "2026-01-05",
            "--include-goals",
            "--include-media",
            "--meal-id",
            "42",
        ]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/nutrition-service/food/logs/2026-01-05", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "includeGoals=true", "includeMedia=true", "mealId=42" }, QueryParameters(request));
    }

    // T011-TC05 (nutrition): a non-integer --meal-id value is rejected client-side before any
    // network call.
    [Fact]
    public async Task Nutrition_InvalidMealId_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "nutrition", "2026-01-05", "--meal-id", "abc"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("abc", error.GetProperty("message").GetString()!);
    }

    // T011-TC05 (nutrition): an invalid ISO date argument is rejected client-side before any
    // network call.
    [Fact]
    public async Task Nutrition_InvalidDate_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "nutrition", "yesterday"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("yesterday", error.GetProperty("message").GetString()!);
    }

    // T011-TC03: `fitnessage <date>` without options sends no query parameters.
    [Fact]
    public async Task FitNessage_Default_JsonMode_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-fitness-age.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "fitnessage", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/fitnessage-service/fitnessage/v2/2026-01-05", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(37.5, data[0].GetProperty("fitnessAge").GetDouble());
    }

    // T011-TC03: `fitnessage <date> --full-history-scan` maps to fullHistoryScan=true.
    [Fact]
    public async Task FitNessage_FullHistoryScan_SendsParameterTrue()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-fitness-age.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "fitnessage", "2026-01-05", "--full-history-scan"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/fitnessage-service/fitnessage/v2/2026-01-05", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "fullHistoryScan=true" }, QueryParameters(request));
    }

    // T011-TC05 (fitnessage): an invalid ISO date argument is rejected client-side before any
    // network call.
    [Fact]
    public async Task FitNessage_InvalidDate_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "fitnessage", "2026-13-45"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("2026-13-45", error.GetProperty("message").GetString()!);
    }

    // T011-TC04: `cycle dayview <date>` without options sends no query parameters.
    [Fact]
    public async Task CycleDayView_Default_JsonMode_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("profile-dayview.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "cycle", "dayview", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/periodichealth-service/menstrualcycle/dayview/2026-01-05", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("medium", data.GetProperty("dayLog").GetProperty("flow").GetString());
    }

    // T011-TC04: `cycle dayview <date> --today-date ... --reduced-response --skip-bm
    // --include-analysis` sends exactly the set parameters.
    [Fact]
    public async Task CycleDayView_WithOptionalFlags_SendsSetParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("profile-dayview.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync([
            "--json",
            "cycle",
            "dayview",
            "2026-01-05",
            "--today-date",
            "2026-01-06",
            "--reduced-response",
            "--skip-bm",
            "--include-analysis",
        ]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/periodichealth-service/menstrualcycle/dayview/2026-01-05", request.Uri!.AbsolutePath);
        Assert.Equal(
            new[] { "todayDate=2026-01-06", "reducedResponse=true", "skipbm=true", "includeAnalysis=true" },
            QueryParameters(request)
        );
    }

    // T011-TC05 (cycle dayview): an invalid ISO date argument is rejected client-side before any
    // network call.
    [Fact]
    public async Task CycleDayView_InvalidDate_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "cycle", "dayview", "not-a-date"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("not-a-date", error.GetProperty("message").GetString()!);
    }

    // T011-TC05 (cycle dayview): an invalid --today-date option is rejected client-side before
    // any network call.
    [Fact]
    public async Task CycleDayView_InvalidTodayDate_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "cycle", "dayview", "2026-01-05", "--today-date", "bad-date"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("bad-date", error.GetProperty("message").GetString()!);
    }

    // T011-TC04: `cycle summary <date>` issues the menstrual cycle summary request.
    [Fact]
    public async Task CycleSummary_JsonMode_FetchesSummaryForDate()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("profile-summary.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "cycle", "summary", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/periodichealth-service/menstrualcycle/summary/2026-01-05", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("regular", data.GetProperty("cycleType").GetString());
        Assert.Equal(5, data.GetProperty("dayInCycle").GetInt32());
    }

    // T011-TC04: `profile` issues the user profile settings request.
    [Fact]
    public async Task Profile_JsonMode_FetchesSettings()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("profile-settings.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "profile"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/userprofile-service/userprofile/settings", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("Alex Mercer", data.GetProperty("displayName").GetString());
        Assert.Equal("metric", data.GetProperty("measurementSystem").GetString());
    }

    // T011-TC06: with no credentials and no env token, a wellness command exits 3 with the
    // login guidance and zero data requests (full end-to-end auth path through LocalAuth).
    [Fact]
    public async Task BodyBattery_WithoutCredentials_Exits3WithLoginGuidanceAndZeroRequests()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        CliApplication app = harness.CreateApp(); // No GARMIN_ACCESS_TOKEN and no stored credentials.

        int exitCode = await app.RunAsync(["--json", "body-battery"]);

        Assert.Equal(3, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("auth_required", error.GetProperty("code").GetString());
        Assert.Contains("garmin auth login", error.GetProperty("message").GetString());
    }

    // T011-TC09 (added case, AC2 401/403 clause): a 401 on a new wellness command exits 3 with
    // the auth_failed code through the centralized CommandOutput mapping.
    [Fact]
    public async Task Nutrition_Unauthorized_Exits3WithAuthFailedCode()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson("""{"error":"unauthorized"}""", HttpStatusCode.Unauthorized);
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "nutrition", "2026-01-05"]);

        Assert.Equal(3, exitCode);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("auth_failed", error.GetProperty("code").GetString());
    }

    // T011-TC08: every wellness/profile command renders recognizable human output without the
    // JSON envelope.
    [Fact]
    public async Task AllWellnessCommands_HumanMode_RendersWithoutJsonEnvelope()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-sleep.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-sleep-summaries.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-battery.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-spo2.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-heart-rate.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-food.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-fitness-age.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("profile-dayview.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("profile-summary.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("profile-settings.json"));
        CliApplication app = harness.CreateApp();

        async Task RunAssertingHumanLine(string[] args, string expected)
        {
            Assert.Equal(0, await app.RunAsync(args));
            string stdout = harness.Output.ToString();
            Assert.DoesNotContain("\"data\"", stdout);
            Assert.Contains(expected, stdout);
            harness.Output.GetStringBuilder().Clear();
        }

        await RunAssertingHumanLine(["sleep", "day"], "27000");
        await RunAssertingHumanLine(["sleep", "summaries"], "28800");
        await RunAssertingHumanLine(["body-battery"], "42");
        await RunAssertingHumanLine(["spo2", "2026-01-05"], "97.5");
        await RunAssertingHumanLine(["heart-rate"], "59");
        await RunAssertingHumanLine(["nutrition", "2026-01-05"], "Toast");
        await RunAssertingHumanLine(["fitnessage", "2026-01-05"], "37.5");
        await RunAssertingHumanLine(["cycle", "dayview", "2026-01-05"], "medium");
        await RunAssertingHumanLine(["cycle", "summary", "2026-01-05"], "regular");
        await RunAssertingHumanLine(["profile"], "Alex Mercer");
    }

    // T011-TC10 (added case, AC4): help exits 0 for the root and every new wellness/profile
    // command (full rendering of the command tree is verified by running the built executable —
    // task verification step; same convention as the T008/T010 help tests).
    [Fact]
    public async Task Help_ExitsZeroForRootAndWellnessCommands()
    {
        using AuthHarness harness = new();
        CliApplication app = harness.CreateApp();

        Assert.Equal(0, await app.RunAsync(["--help"]));
        Assert.Equal(0, await app.RunAsync(["sleep", "--help"]));
        Assert.Equal(0, await app.RunAsync(["body-battery", "--help"]));
        Assert.Equal(0, await app.RunAsync(["spo2", "--help"]));
        Assert.Equal(0, await app.RunAsync(["heart-rate", "--help"]));
        Assert.Equal(0, await app.RunAsync(["nutrition", "--help"]));
        Assert.Equal(0, await app.RunAsync(["fitnessage", "--help"]));
        Assert.Equal(0, await app.RunAsync(["cycle", "--help"]));
        Assert.Equal(0, await app.RunAsync(["profile", "--help"]));
    }
}
