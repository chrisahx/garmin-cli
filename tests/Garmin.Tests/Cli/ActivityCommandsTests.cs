using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Garmin.Cli;
using Garmin.Cli.Auth;

namespace Garmin.Tests.Cli;

/// <summary>
/// Command-level coverage for the activity command surface (T009-TC01…TC18): the D013 output
/// contract, exit codes, client-side validation and the download file contract. Every host seam
/// is faked through <see cref="AuthHarness"/> (fake env/clock/HTTP/stdout, temp data dirs); no
/// test performs real network I/O.
/// </summary>
public sealed class ActivityCommandsTests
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

    // T009-TC04: `get <id>` issues the activity-detail request and prints {"data":...} in JSON mode.
    [Fact]
    public async Task Get_JsonMode_FetchesActivityDetail()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-detail.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "get", "123456"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/activity-service/activity/123456", request.Uri!.AbsolutePath);
        Assert.Equal("Bearer tok-env", request.GetHeader("Authorization"));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(123456, data.GetProperty("activityId").GetInt64());
        Assert.Equal("Hill repeats", data.GetProperty("activityName").GetString());
    }

    // T009-TC03 (id part): a non-numeric id is rejected client-side before any network call.
    [Fact]
    public async Task Get_NonNumericId_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "get", "abc"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("abc", error.GetProperty("message").GetString());
    }

    // T009-TC11 (added case): non-positive and missing ids are rejected client-side with zero HTTP.
    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    public async Task Get_NonPositiveId_Exits2WithZeroHttp(string id)
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "get", id]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains(id, error.GetProperty("message").GetString());
    }

    // T009-TC11 (added case): a missing id is rejected with guidance and zero HTTP.
    [Fact]
    public async Task Get_MissingId_Exits2WithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "get"]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        Assert.Equal("invalid_argument", document.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    // T009-TC15 (added case): human-mode `get` renders recognizable fields without a JSON envelope.
    [Fact]
    public async Task Get_HumanMode_RendersFieldsWithoutJsonEnvelope()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-detail.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["activities", "get", "123456"]);

        Assert.Equal(0, exitCode);
        string stdout = harness.Output.ToString();
        Assert.DoesNotContain("\"data\"", stdout);
        Assert.Contains("Hill repeats", stdout);
        Assert.Contains("5200.7", stdout);
    }

    // T009-TC01: `list --json` sends exactly the set filters and prints {"data":[...]}.
    [Fact]
    public async Task List_JsonMode_SendsExactlySetFiltersAndPrintsData()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-search.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync([
            "--json",
            "activities",
            "list",
            "--type",
            "running",
            "--start-date",
            "2026-01-01",
            "--end-date",
            "2026-01-07",
            "--limit",
            "5",
        ]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/activitylist-service/activities/search/activities", request.Uri!.AbsolutePath);
        Assert.Equal(
            new[] { "activityType=running", "startDate=2026-01-01", "endDate=2026-01-07", "limit=5" }.Order(
                StringComparer.Ordinal
            ),
            QueryParameters(request).Order(StringComparer.Ordinal)
        );
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal(5000000000, data[0].GetProperty("activityId").GetInt64());
        Assert.Equal("City marathon", data[0].GetProperty("activityName").GetString());
    }

    // T009-TC02: human-mode `list` renders a table without the JSON envelope.
    [Fact]
    public async Task List_HumanMode_RendersTableWithoutJsonEnvelope()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-search.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync([
            "activities",
            "list",
            "--type",
            "running",
            "--start-date",
            "2026-01-01",
            "--end-date",
            "2026-01-07",
            "--limit",
            "5",
        ]);

        Assert.Equal(0, exitCode);
        string stdout = harness.Output.ToString();
        Assert.DoesNotContain("\"data\"", stdout);
        Assert.Contains("City marathon", stdout);
        Assert.Contains("running", stdout);
    }

    // T009-TC03 (date part): an invalid ISO date is rejected client-side before any network call.
    [Theory]
    [InlineData("--start-date", "2026-13-45")]
    [InlineData("--end-date", "01/07/2026")]
    public async Task List_InvalidDate_Exits2WithZeroHttp(string option, string value)
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "list", option, value]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        string message = error.GetProperty("message").GetString()!;
        Assert.Contains(option, message);
        Assert.Contains(value, message);
        Assert.Contains("yyyy-MM-dd", message);
    }

    // T009-TC12 (added case): `list` without options sends no query parameters at all (only set
    // filters are sent).
    [Fact]
    public async Task List_WithoutFilters_SendsNoQueryParameters()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-search.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "list"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/activitylist-service/activities/search/activities", request.Uri!.AbsolutePath);
        Assert.Empty(QueryParameters(request));
    }

    // T009-TC16 (added case): a non-integer filter value is rejected client-side before any
    // network call.
    [Theory]
    [InlineData("--limit", "abc")]
    [InlineData("--start", "1.5")]
    public async Task List_InvalidIntegerOption_Exits2WithZeroHttp(string option, string value)
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "list", option, value]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        string message = error.GetProperty("message").GetString()!;
        Assert.Contains(option, message);
        Assert.Contains(value, message);
    }

    // T009-TC05 (workouts): `workouts <id>` fetches the activity's workouts.
    [Fact]
    public async Task Workouts_JsonMode_FetchesWorkoutsForActivity()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-workouts.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "workouts", "123456"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/activity-service/activity/123456/workouts", request.Uri!.AbsolutePath);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("Tempo", data[0].GetProperty("workoutName").GetString());
    }

    // T009-TC05 (types): `types` fetches the activity type keys.
    [Fact]
    public async Task Types_JsonMode_FetchesActivityTypes()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-types.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "types"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/activity-service/activity/activityTypes/simple", request.Uri!.AbsolutePath);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("trail_running", data[0].GetProperty("key").GetString());
        Assert.Equal("running", data[0].GetProperty("parent").GetString());
    }

    // T009-TC05 (summary): `summary <from> <to>` fetches the wellness activity summaries for the range.
    [Fact]
    public async Task Summary_JsonMode_FetchesWellnessSummariesForRange()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-wellness.json"));
        CliApplication app = harness.CreateApp();

        int exitCode = await app.RunAsync(["--json", "activities", "summary", "2026-01-01", "2026-01-07"]);

        Assert.Equal(0, exitCode);
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal(
            "/wellnessactivity-service/activity/summary/range/2026-01-01/2026-01-07",
            request.Uri!.AbsolutePath
        );
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.Equal("Walk", data[0].GetProperty("activityName").GetString());
    }

    // T009-TC10: with no credentials and no env token, a data command exits 3 with the login
    // guidance and zero data requests. This is the full end-to-end auth path: command ->
    // GarminClient/transport -> LocalAuth.GetAccessTokenAsync -> LoginRequiredException -> exit 3
    // (discharges the end-to-end auth path deferred from the T008 review).
    [Fact]
    public async Task Types_WithoutCredentials_Exits3WithLoginGuidanceAndZeroRequests()
    {
        using AuthHarness harness = new();
        await harness.InitializeAsync();
        CliApplication app = harness.CreateApp(); // No GARMIN_ACCESS_TOKEN and no stored credentials.

        int exitCode = await app.RunAsync(["--json", "activities", "types"]);

        Assert.Equal(3, exitCode);
        Assert.Empty(harness.Handler.Requests);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("auth_required", error.GetProperty("code").GetString());
        Assert.Contains("garmin auth login", error.GetProperty("message").GetString());
    }

    // T009-TC17 (added case): human-mode `workouts`/`types`/`summary` render tables without the
    // JSON envelope.
    [Fact]
    public async Task WorkoutsTypesSummary_HumanMode_RendersTablesWithoutJsonEnvelope()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-workouts.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-types.json"));
        harness.Handler.EnqueueJson(await ReadFixtureAsync("activity-wellness.json"));
        CliApplication app = harness.CreateApp();

        Assert.Equal(0, await app.RunAsync(["activities", "workouts", "123456"]));
        string workoutsOutput = harness.Output.ToString();
        Assert.DoesNotContain("\"data\"", workoutsOutput);
        Assert.Contains("Tempo", workoutsOutput);

        harness.Output.GetStringBuilder().Clear();
        Assert.Equal(0, await app.RunAsync(["activities", "types"]));
        string typesOutput = harness.Output.ToString();
        Assert.DoesNotContain("\"data\"", typesOutput);
        Assert.Contains("trail_running", typesOutput);

        harness.Output.GetStringBuilder().Clear();
        Assert.Equal(0, await app.RunAsync(["activities", "summary", "2026-01-01", "2026-01-07"]));
        string summaryOutput = harness.Output.ToString();
        Assert.DoesNotContain("\"data\"", summaryOutput);
        Assert.Contains("Walk", summaryOutput);
    }

    // T009-TC06: `download --output` writes the exact bytes; the JSON data reports path and size.
    [Fact]
    public async Task Download_ExplicitOutput_WritesExactBytesAndReportsPathAndSize()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        byte[] payload = [0x50, 0x4B, 0x03, 0x04, 0x00, 0xFF, 0x42, 0x7F];
        using var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(payload)
            {
                Headers = { ContentType = new MediaTypeHeaderValue("application/x-zip-compressed") },
            },
        };
        harness.Handler.EnqueueResponse(response);
        CliApplication app = harness.CreateApp();
        string outputPath = harness.Temp.Combine("out.zip");

        int exitCode = await app.RunAsync(["--json", "activities", "download", "999", "--output", outputPath]);

        Assert.Equal(0, exitCode);
        Assert.Equal(payload, await File.ReadAllBytesAsync(outputPath));
        CapturedRequest request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("/download-service/files/activity/999", request.Uri!.AbsolutePath);
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement data = document.RootElement.GetProperty("data");
        Assert.EndsWith("out.zip", data.GetProperty("path").GetString());
        Assert.Equal(payload.Length, data.GetProperty("size").GetInt32());
    }

    // T009-TC07: without --output the default activity-<id>.zip is created in the current directory.
    [Fact]
    public async Task Download_DefaultOutput_WritesActivityIdZipInCurrentDirectory()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        byte[] payload = [1, 2, 3, 4, 5];
        harness.Handler.EnqueueBytes(payload);
        CliApplication app = harness.CreateApp();
        string previousDirectory = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(harness.Temp.Path);

            int exitCode = await app.RunAsync(["--json", "activities", "download", "999"]);

            Assert.Equal(0, exitCode);
            Assert.Equal(payload, await File.ReadAllBytesAsync(Path.Combine(harness.Temp.Path, "activity-999.zip")));
        }
        finally
        {
            Directory.SetCurrentDirectory(previousDirectory);
        }
    }

    // T009-TC08: an existing output file is not overwritten without --force: exit 2 with guidance,
    // zero HTTP requests and the existing file untouched.
    [Fact]
    public async Task Download_ExistingOutputWithoutForce_RefusesWithZeroHttp()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        CliApplication app = harness.CreateApp();
        string outputPath = harness.Temp.Combine("out.zip");
        await File.WriteAllTextAsync(outputPath, "existing content");

        int exitCode = await app.RunAsync(["--json", "activities", "download", "999", "--output", outputPath]);

        Assert.Equal(2, exitCode);
        Assert.Empty(harness.Handler.Requests);
        Assert.Equal("existing content", await File.ReadAllTextAsync(outputPath));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("invalid_argument", error.GetProperty("code").GetString());
        Assert.Contains("--force", error.GetProperty("message").GetString());
    }

    // T009-TC09: an API failure exits 1 with the JSON error envelope and leaves no output or
    // partial file behind.
    [Fact]
    public async Task Download_ApiFailure_Exits1WithNoOutputOrPartialFile()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson("""{"error":"not_found"}""", HttpStatusCode.NotFound);
        CliApplication app = harness.CreateApp();
        string outputPath = harness.Temp.Combine("out.zip");

        int exitCode = await app.RunAsync(["--json", "activities", "download", "123456", "--output", outputPath]);

        Assert.Equal(1, exitCode);
        Assert.False(File.Exists(outputPath));
        Assert.Empty(Directory.GetFiles(harness.Temp.Path, "out.zip*", SearchOption.TopDirectoryOnly));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        Assert.Equal("api_error", document.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    // T009-TC13 (added case): --force replaces an existing output file with the new bytes.
    [Fact]
    public async Task Download_Force_ReplacesExistingOutputFile()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        byte[] payload = [9, 8, 7];
        harness.Handler.EnqueueBytes(payload);
        CliApplication app = harness.CreateApp();
        string outputPath = harness.Temp.Combine("out.zip");
        await File.WriteAllTextAsync(outputPath, "old content");

        int exitCode = await app.RunAsync([
            "--json",
            "activities",
            "download",
            "999",
            "--output",
            outputPath,
            "--force",
        ]);

        Assert.Equal(0, exitCode);
        Assert.Equal(payload, await File.ReadAllBytesAsync(outputPath));
    }

    // T009-TC14 (added case): a 403 during download maps to exit 3 (auth_failed) and leaves no file.
    [Fact]
    public async Task Download_Forbidden_Exits3WithNoOutputFile()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        harness.Handler.EnqueueJson("""{"error":"forbidden"}""", HttpStatusCode.Forbidden);
        CliApplication app = harness.CreateApp();
        string outputPath = harness.Temp.Combine("out.zip");

        int exitCode = await app.RunAsync(["--json", "activities", "download", "999", "--output", outputPath]);

        Assert.Equal(3, exitCode);
        Assert.False(File.Exists(outputPath));
        using JsonDocument document = JsonDocument.Parse(harness.Output.ToString());
        Assert.Equal("auth_failed", document.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    // T009-TC18 (added case): human-mode download reports the saved path and size without a JSON
    // envelope.
    [Fact]
    public async Task Download_HumanMode_RendersSavedLineWithoutJsonEnvelope()
    {
        using AuthHarness harness = await CreateSignedInHarnessAsync();
        byte[] payload = [1, 2, 3];
        harness.Handler.EnqueueBytes(payload);
        CliApplication app = harness.CreateApp();
        string outputPath = harness.Temp.Combine("out.zip");

        int exitCode = await app.RunAsync(["activities", "download", "999", "--output", outputPath]);

        Assert.Equal(0, exitCode);
        string stdout = harness.Output.ToString();
        Assert.DoesNotContain("\"data\"", stdout);
        Assert.Contains("out.zip", stdout);
        Assert.Contains("3 bytes", stdout);
    }
}
