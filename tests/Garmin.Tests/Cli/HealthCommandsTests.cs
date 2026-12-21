using System.Net;
using System.Text.Json;
using Garmin.Cli;
using Garmin.Cli.Auth;

namespace Garmin.Tests.Cli;

/// <summary>
/// Command-level coverage for the health-stats command surface (T010-TC01…TC08): the D013
/// output contract, exit codes, client-side date validation and optional-flag mapping for the
/// T002 usersummary, T003 body-metrics and T004 HRV Core methods. Every host seam is faked
/// through <see cref="AuthHarness"/> (fake env/clock/HTTP/stdout, temp data dirs); no test
/// performs real network I/O.
/// </summary>
public sealed class HealthCommandsTests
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

    /// <summary>Scripts the HTTP 204 no-content response (D028 no-data convention).</summary>
    private static void EnqueueNoContent(FakeHttpMessageHandler handler)
    {
#pragma warning disable CA2000 // Queued responses are handed to HttpClient, which disposes them (same convention as FakeHttpMessageHandler).
        handler.EnqueueResponse(new HttpResponseMessage(HttpStatusCode.NoContent));
#pragma warning restore CA2000
    }

    // T010-TC01: `stats steps <start> <end>` issues the daily-steps request and prints the
    // {"data":[...]} contract in JSON mode.
    [Fact]
    public async Task Steps_JsonMode_FetchesDailyStepsForRange()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-steps-daily.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "steps", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/usersummary-service/stats/steps/daily/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        Assert.Equal("Bearer tok-env", request.GetHeader("Authorization"));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-01", data[0].GetProperty("calendarDate").GetString());
        Assert.Equal(8201, data[0].GetProperty("totalSteps").GetInt32());
        Assert.Equal(8000, data[0].GetProperty("stepGoal").GetInt32());
    }

    // T010-TC02: `stats stress <start> <end>` issues the daily-stress request.
    [Fact]
    public async Task Stress_JsonMode_FetchesDailyStressForRange()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-stress-daily.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "stress", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/usersummary-service/stats/stress/daily/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(32.5, data[0].GetProperty("values").GetProperty("overallStressLevel").GetDouble());
    }

    // T010-TC02: `stats hydration <start> <end>` issues the daily-hydration request.
    [Fact]
    public async Task Hydration_JsonMode_FetchesDailyHydrationForRange()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-hydration-daily.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "hydration", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/usersummary-service/stats/hydration/daily/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(1725.5, data[0].GetProperty("valueInML").GetDouble());
    }

    // T010-TC02: `stats daily --date <date>` sends the calendarDate query; the v1 payload renders.
    [Fact]
    public async Task DailyV1_WithDate_SendsCalendarDateQuery()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-summary-daily.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "daily", "--date", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/usersummary-service/usersummary/daily", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "calendarDate=2026-01-05" }, QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(7030, data.GetProperty("totalSteps").GetInt32());
    }

    // T010-TC02: `stats daily` without --date sends no query parameters (calendarDate only when set).
    [Fact]
    public async Task DailyV1_WithoutDate_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-summary-daily.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "daily"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/usersummary-service/usersummary/daily", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T010-TC02: `stats dailies --start-date ... --end-date ...` sends exactly the set range params.
    [Fact]
    public async Task DailiesV2_WithRange_SendsStartDateAndEndDate()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-summary-v2.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync([
            "--json",
            "stats",
            "dailies",
            "--start-date",
            "2026-01-01",
            "--end-date",
            "2026-01-07",
        ]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/usersummary-service/v2/dailysummaries", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "startDate=2026-01-01", "endDate=2026-01-07" }, QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-01", data.GetProperty("data")[0].GetProperty("calendarDate").GetString());
    }

    // T010-TC02: only the SET range parameters are sent (start-date alone sends startDate only).
    [Fact]
    public async Task DailiesV2_WithStartDateOnly_SendsOnlyStartDate()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-summary-v2.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "dailies", "--start-date", "2026-01-01"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/usersummary-service/v2/dailysummaries", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "startDate=2026-01-01" }, QueryParameters(request));
    }

    // T010-TC02: `stats dailies` without a range sends no query parameters.
    [Fact]
    public async Task DailiesV2_WithoutRange_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-summary-v2.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "dailies"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/usersummary-service/v2/dailysummaries", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T010-TC05: an invalid ISO date is rejected client-side before any network call.
    [Fact]
    public async Task Steps_InvalidEndDate_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "steps", "2026-01-01", "bad-date"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        string message = error.GetProperty("message").GetString()!;
        Assert.Contains("bad-date", message);
        Assert.Contains("yyyy-MM-dd", message);
    }

    // T010-TC06: with no credentials and no env token, a health command exits 3 with the login
    // guidance and zero data requests (full end-to-end auth path through LocalAuth).
    [Fact]
    public async Task Steps_WithoutCredentials_Exits3WithLoginGuidanceAndZeroRequests()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        CliApplication app = harness.CreateApp(); // No GARMIN_ACCESS_TOKEN and no stored credentials.

        int exitCode = await app.RunAsync(["--json", "stats", "steps", "2026-01-01", "2026-01-07"]);

        Assert.Equal(3, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("auth_required", error.GetProperty("code").GetString());
        Assert.Contains("garmin auth login", error.GetProperty("message").GetString());
    }

    // T010-TC07: an API 500 exits 1 with the JSON error envelope.
    [Fact]
    public async Task Steps_ApiError_Exits1WithErrorEnvelope()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson("""{"error":"server_error"}""", HttpStatusCode.InternalServerError);
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "stats", "steps", "2026-01-01", "2026-01-07"]);

        Assert.Equal(1, exitCode);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("api_error", error.GetProperty("code").GetString());
    }

    // T010-TC07 companion (added case, AC2 401/403 clause): a 403 on a health command exits 3
    // with the auth_failed code through the centralized CommandOutput mapping.
    [Fact]
    public async Task HrZones_Forbidden_Exits3WithAuthFailedCode()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson("""{"error":"forbidden"}""", HttpStatusCode.Forbidden);
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "hr-zones"]);

        Assert.Equal(3, exitCode);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("auth_failed", error.GetProperty("code").GetString());
    }

    // T010-TC08: human-mode `stats daily` renders recognizable fields without the JSON envelope.
    [Fact]
    public async Task StatsDaily_HumanMode_RendersFieldsWithoutJsonEnvelope()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-summary-daily.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["stats", "daily", "--date", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        string stdout = harness.Output.ToString();
        Assert.DoesNotContain("\"data\"", stdout);
        Assert.Contains("2026-01-05", stdout);
        Assert.Contains("7030", stdout);
    }

    // T010-TC03: `weight all <start> <end>` issues the all-weights request with no query.
    [Fact]
    public async Task WeightAll_JsonMode_FetchesWeightMeasurementsForRange()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-weights.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "weight", "all", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/weight-service/weight/all/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-01", data[0].GetProperty("calendarDate").GetString());
        Assert.Equal(72.5, data[0].GetProperty("weight").GetDouble());
    }

    // T010-TC03: `weight range --include-all` maps to includeAll=true.
    [Fact]
    public async Task WeightRange_IncludeAll_SendsIncludeAllTrue()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-range.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "weight", "range", "2026-01-01", "2026-01-07", "--include-all"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/weight-service/weight/range/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "includeAll=true" }, QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-01", data.GetProperty("dailyWeightSummaries")[0].GetProperty("summaryDate").GetString());
        Assert.Equal(72.5, data.GetProperty("totalAverage").GetProperty("weight").GetDouble());
    }

    // T010-TC03 (AC3 unset-omitted): `weight range` without --include-all sends no query.
    [Fact]
    public async Task WeightRange_WithoutFlag_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-range.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "weight", "range", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/weight-service/weight/range/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T010-TC03: `goals <start> <end>` issues the effective weight-goals request.
    [Fact]
    public async Task Goals_JsonMode_FetchesEffectiveWeightGoalsForRange()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-goals.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "goals", "2026-01-01", "2026-03-31"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/goal-service/goal/user/effective/weightgoal/2026-01-01/2026-03-31", request.Uri!.AbsolutePath);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("Spring target", data.GetProperty("userGoals")[0].GetProperty("goalName").GetString());
        Assert.Equal(71000, data.GetProperty("userGoals")[0].GetProperty("goalValue").GetInt32());
    }

    // T010-TC03: `hr-zones --generate-defaults` maps to generateDefaults=true.
    [Fact]
    public async Task HrZones_GenerateDefaults_SendsGenerateDefaultsTrue()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-zones.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "hr-zones", "--generate-defaults"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/biometric-service/heartRateZones/v2", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "generateDefaults=true" }, QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("RUNNING", data[0].GetProperty("sport").GetString());
        Assert.Equal(190, data[0].GetProperty("maxHeartRateUsed").GetInt32());
    }

    // T010-TC03 (AC3 unset-omitted): `hr-zones` without --generate-defaults sends no query.
    [Fact]
    public async Task HrZones_WithoutFlag_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-zones.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "hr-zones"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/biometric-service/heartRateZones/v2", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T010-TC03: `maxmet --sport running --sport cycling` sends the repeated sport parameters
    // in the given order.
    [Fact]
    public async Task MaxMet_RepeatableSport_SendsRepeatedSportParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-maxmet.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync([
            "--json",
            "maxmet",
            "2026-01-01",
            "2026-01-07",
            "--sport",
            "running",
            "--sport",
            "cycling",
        ]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/metrics-service/metrics/maxmet/daily/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        Assert.Equal(new[] { "sport=running", "sport=cycling" }, QueryParameters(request));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(48, data[0].GetProperty("generic").GetProperty("vo2MaxValue").GetInt32());
    }

    // T010-TC03 (AC3 unset-omitted): `maxmet` without --sport sends no query.
    [Fact]
    public async Task MaxMet_WithoutSport_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-maxmet.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "maxmet", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/metrics-service/metrics/maxmet/daily/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T010-TC04: `hrv range <from> <to>` issues the HRV daily-range request.
    [Fact]
    public async Task HrvRange_JsonMode_FetchesDailyHrvSummariesForRange()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-hrv-daily.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "hrv", "range", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/hrv-service/hrv/daily/2026-01-01/2026-01-07", request.Uri!.AbsolutePath);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("2026-01-05", data.GetProperty("hrvSummaries")[0].GetProperty("calendarDate").GetString());
        Assert.Equal(56, data.GetProperty("hrvSummaries")[0].GetProperty("weeklyAvg").GetInt32());
    }

    // T010-TC04: `hrv day <date>` issues the single-day HRV request.
    [Fact]
    public async Task HrvDay_JsonMode_FetchesHrvForSingleDay()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-hrv.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "hrv", "day", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/hrv-service/hrv/2026-01-05", request.Uri!.AbsolutePath);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(55, data.GetProperty("hrvReadings")[0].GetProperty("hrvValue").GetInt32());
    }

    // T010-TC09 (added case, decision D031): an HTTP 204 no-data response is a successful
    // result — JSON mode writes the exact {"data":null} token and exits 0 (Core returns null
    // per D028; no crash, no fabricated payload).
    [Fact]
    public async Task HrvRange_NoData204_JsonMode_WritesExactNullDataToken()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        EnqueueNoContent(harness.Handler);
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "hrv", "range", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        Assert.Equal("{\"data\":null}" + Environment.NewLine, harness.Output.ToString());
    }

    // T010-TC09 (added case, decision D031): the single-day HRV command follows the same
    // 204 no-data convention.
    [Fact]
    public async Task HrvDay_NoData204_JsonMode_WritesExactNullDataToken()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        EnqueueNoContent(harness.Handler);
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "hrv", "day", "2026-01-05"]);

        Assert.Equal(0, exitCode);
        Assert.Equal("{\"data\":null}" + Environment.NewLine, harness.Output.ToString());
    }

    // T010-TC09 (added case, decision D031): in human mode the 204 no-data response renders a
    // plain line without the JSON envelope and exits 0.
    [Fact]
    public async Task HrvRange_NoData204_HumanMode_RendersNoDataRow()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        EnqueueNoContent(harness.Handler);
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["hrv", "range", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        string stdout = harness.Output.ToString();
        Assert.DoesNotContain("\"data\"", stdout);
        Assert.Contains("no HRV data reported", stdout);
    }

    // T010-TC10 (added case, AC1 human rendering): every health command renders recognizable
    // human output without the JSON envelope (TC08 covers `stats daily`; this covers the rest).
    [Fact]
    public async Task AllHealthCommands_HumanMode_RendersWithoutJsonEnvelope()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-steps-daily.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-stress-daily.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-hydration-daily.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("usersummary-summary-v2.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-weights.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-range.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-goals.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-zones.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("bodymetrics-maxmet.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-hrv-daily.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("wellness-hrv.json"));
        CliApplication app = harness.CreateApp();

        async Task RunAssertingHumanLine(string[] args, string expected)
        {
            Assert.Equal(0, await app.RunAsync(args));
            string stdout = harness.Output.ToString();
            Assert.DoesNotContain("\"data\"", stdout);
            Assert.Contains(expected, stdout);
            harness.Output.GetStringBuilder().Clear();
        }

        await RunAssertingHumanLine(["stats", "steps", "2026-01-01", "2026-01-07"], "8201");
        await RunAssertingHumanLine(["stats", "stress", "2026-01-01", "2026-01-07"], "32.5");
        await RunAssertingHumanLine(["stats", "hydration", "2026-01-01", "2026-01-07"], "1725.5");
        await RunAssertingHumanLine(["stats", "dailies"], "8201");
        await RunAssertingHumanLine(["weight", "all", "2026-01-01", "2026-01-07"], "72.5");
        await RunAssertingHumanLine(["weight", "range", "2026-01-01", "2026-01-07"], "average weight: 72.5");
        await RunAssertingHumanLine(["goals", "2026-01-01", "2026-03-31"], "Spring target");
        await RunAssertingHumanLine(["hr-zones"], "RUNNING");
        await RunAssertingHumanLine(["maxmet", "2026-01-01", "2026-01-07"], "generic");
        await RunAssertingHumanLine(["hrv", "range", "2026-01-01", "2026-01-07"], "2026-01-05");
        await RunAssertingHumanLine(["hrv", "day", "2026-01-05"], "2026-01-05T01:00:00.000");
    }

    // T010-TC11 (added case, AC4): help exits 0 for the root and every new health command group
    // (full rendering of the command tree is verified by running the built executable — task
    // verification step; same convention as the T008 help test).
    [Fact]
    public async Task Help_ExitsZeroForRootAndHealthCommandGroups()
    {
        using AuthHarness harness = new();
        CliApplication app = harness.CreateApp();

        Assert.Equal(0, await app.RunAsync(["--help"]));
        Assert.Equal(0, await app.RunAsync(["stats", "--help"]));
        Assert.Equal(0, await app.RunAsync(["weight", "--help"]));
        Assert.Equal(0, await app.RunAsync(["goals", "--help"]));
        Assert.Equal(0, await app.RunAsync(["hr-zones", "--help"]));
        Assert.Equal(0, await app.RunAsync(["maxmet", "--help"]));
        Assert.Equal(0, await app.RunAsync(["hrv", "--help"]));
    }
}
