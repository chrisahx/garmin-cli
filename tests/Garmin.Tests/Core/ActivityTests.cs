using System.Globalization;
using System.Net;
using Garmin.Core;
using Garmin.Core.Models;

namespace Garmin.Tests.Core;

public class ActivityTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 1, 7);

    private static Task<string> ReadFixtureAsync(string name)
    {
        return File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", $"activity-{name}.json"));
    }

    private static void AssertRequest(FakeHttpMessageHandler handler, string path, params string[] query)
    {
        CapturedRequest request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.NotNull(request.Uri);
        Assert.Equal(path, request.Uri.AbsolutePath);
        string[] actual = request.Uri.Query.Length == 0 ? [] : request.Uri.Query[1..].Split('&');
        Assert.Equal(query.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
        Assert.Equal("Bearer test-token", request.GetHeader("Authorization"));
        Assert.Equal("application/json", request.GetHeader("Accept"));
    }

    // T005-TC01
    [Fact]
    public async Task GetActivityTypesAsync_ReadsParentAndIgnoresUnknownFields()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("types"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        SimpleActivityType type = Assert.Single(await client.GetActivityTypesAsync());

        AssertRequest(handler, "/activity-service/activity/activityTypes/simple");
        Assert.Equal("trail_running", type.Key);
        Assert.Equal("running", type.Parent);
    }

    // T005-TC03
    [Fact]
    public async Task GetActivityWorkoutsAsync_ReadsWorkoutSteps()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("workouts"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        ActivityWorkout workout = Assert.Single(await client.GetActivityWorkoutsAsync(123456));

        AssertRequest(handler, "/activity-service/activity/123456/workouts");
        Assert.Equal("Tempo", workout.WorkoutName);
        Assert.NotNull(workout.Steps);
        Assert.Equal(600.5, Assert.Single(workout.Steps).DurationValue);
    }

    // T005-TC08
    [Fact]
    public async Task GetWellnessActivitySummaryAsync_ReadsRangeAndNestedMetrics()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("wellness"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        WellnessActivitySummary summary = Assert.Single(await client.GetWellnessActivitySummaryAsync(Start, End));

        AssertRequest(handler, "/wellnessactivity-service/activity/summary/range/2026-01-01/2026-01-07");
        Assert.Equal(new DateOnly(2026, 1, 3), summary.CalendarDate?.LocalDate);
        Assert.Equal(new DateTimeOffset(2026, 1, 3, 8, 30, 0, TimeSpan.Zero), summary.StartTimestampGmt?.Date);
        Assert.NotNull(summary.SummaryTypeDataList);
        Assert.Equal(93.5, Assert.Single(summary.SummaryTypeDataList).AvgValue);
        Assert.NotNull(summary.TimeInZoneList);
        Assert.Empty(summary.TimeInZoneList);
    }

    // T005-TC02, T005-TC09: the detail schema carries user information in metadata, not comments.
    [Fact]
    public async Task GetActivityAsync_ReadsMetadataAndSplits()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("detail"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        Activity activity = await client.GetActivityAsync(123456);

        AssertRequest(handler, "/activity-service/activity/123456");
        Assert.Equal(123456, activity.ActivityId);
        Assert.Equal("Hill repeats", activity.ActivityName);
        Assert.NotNull(activity.MetadataDto);
        Assert.True(activity.MetadataDto.Favorite);
        Assert.Equal("sam", activity.MetadataDto.UserInfoDto?.DisplayName);
        Assert.Equal("Sam Lee", activity.MetadataDto.UserInfoDto?.FullName);
        Assert.NotNull(activity.MetadataDto.ChildIds);
        Assert.Equal(5000000000L, Assert.Single(activity.MetadataDto.ChildIds));
        Assert.Equal(5200.7, activity.SummaryDto?.Distance);
        Assert.NotNull(activity.SplitSummaries);
        Assert.Equal(1050.5, Assert.Single(activity.SplitSummaries).Distance);
        Assert.Null(activity.Description);
    }

    // T005-TC06
    [Theory]
    [InlineData("application/x-zip-compressed")]
    [InlineData("application/octet-stream")]
    public async Task DownloadActivityFileAsync_ReturnsExactBytes(string mediaType)
    {
        byte[] bytes = [0x50, 0x4B, 0x03, 0x04, 0x00, 0xFF, 0x80];
        using var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) };
        response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType);
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueResponse(response);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        byte[] result = await client.DownloadActivityFileAsync(999);

        AssertRequest(handler, "/download-service/files/activity/999");
        Assert.Equal(bytes, result);
    }

    // T005-TC07, T005-TC10: both raw and JSON errors preserve 404 and 401.
    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task ActivityDetailAndDownload_ErrorsPreserveStatusCode(HttpStatusCode status)
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("{}", status);
        handler.EnqueueJson("{}", status);
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        GarminApiException detail = await Assert.ThrowsAsync<GarminApiException>(() => client.GetActivityAsync(1));
        GarminApiException download = await Assert.ThrowsAsync<GarminApiException>(() =>
            client.DownloadActivityFileAsync(1)
        );

        Assert.Equal((int)status, detail.StatusCode);
        Assert.Equal((int)status, download.StatusCode);
    }

    // T005-TC04, T005-TC09: the search schema carries comments and their like authors.
    [Fact]
    public async Task SearchActivitiesAsync_SendsOnlySuppliedFiltersAndReadsComments()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson(await ReadFixtureAsync("search"));
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));
        var filter = new ActivitySearchFilter
        {
            Search = "marathon",
            ActivityType = "running",
            StartDate = Start,
            EndDate = End,
            Limit = 10,
            Start = 0,
            ExcludeChildren = true,
        };

        SummarizedActivity activity = Assert.Single(await client.SearchActivitiesAsync(filter));

        AssertRequest(
            handler,
            "/activitylist-service/activities/search/activities",
            "search=marathon",
            "activityType=running",
            "startDate=2026-01-01",
            "endDate=2026-01-07",
            "limit=10",
            "start=0",
            "excludeChildren=true"
        );
        Assert.Equal(5000000000L, activity.ActivityId);
        Assert.Equal("running", activity.ActivityType?.TypeKey);
        Assert.NotNull(activity.Comments);
        ActivityComment comment = Assert.Single(activity.Comments);
        Assert.Equal(new DateTimeOffset(2026, 1, 2, 15, 0, 0, TimeSpan.Zero), comment.CreateDate);
        Assert.NotNull(comment.ActivityCommentLikeAuthors);
        UserInfoDto author = Assert.Single(comment.ActivityCommentLikeAuthors);
        Assert.Equal("pat", author.DisplayName);
        Assert.Equal("Pat Smith", author.FullName);
    }

    // T005-TC11
    [Fact]
    public async Task SearchActivitiesAsync_EmptyFilterOmitsQueryAndReadsEmptyArray()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("[]");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));

        Assert.Empty(await client.SearchActivitiesAsync(new ActivitySearchFilter()));

        AssertRequest(handler, "/activitylist-service/activities/search/activities");
    }

    // T005-TC05
    [Fact]
    public async Task SearchActivitiesAsync_RepeatsArrayParameters()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("[]");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));
        var filter = new ActivitySearchFilter
        {
            ExcludedActivitySubType = ["treadmill", "indoor_cycling"],
            RequiredField = ["distance"],
        };

        await client.SearchActivitiesAsync(filter);

        AssertRequest(
            handler,
            "/activitylist-service/activities/search/activities",
            "excludedActivitySubType=treadmill",
            "excludedActivitySubType=indoor_cycling",
            "requiredField=distance"
        );
    }

    // T005-TC12: cover remaining parameters, invariant decimals, false, 64-bit bounds and escaping.
    [Fact]
    public async Task SearchActivitiesAsync_FormatsBoundsAndEscapesValues()
    {
        using var handler = new FakeHttpMessageHandler();
        handler.EnqueueJson("[]");
        using var httpClient = handler.CreateClient();
        var client = new GarminClient(httpClient, new MockTokenProvider("test-token"));
        var filter = new ActivitySearchFilter
        {
            Favorite = -1,
            SortOrder = "asc",
            SortBy = "distance",
            Search = "A & B+#",
            ActivitySubType = "trail_running",
            EventType = "race",
            MinDistance = 1,
            MaxDistance = 5000000000L,
            MinDuration = 3,
            MaxDuration = 4,
            MinElevation = 5,
            MaxElevation = 6,
            UpperLatitude = 48.5,
            RightLongitude = 1.25,
            LowerLatitude = 47.75,
            LeftLongitude = -1.5,
            LowerMaxDepth = 7,
            UpperMaxDepth = 8,
            DecoDive = false,
            MinElapsedDuration = 9,
            MaxElapsedDuration = 10,
            MinBottomTime = 11,
            MaxBottomTime = 12,
            MinAvgPower = 13,
            ExcludedActivitySubType = [],
            RequiredField = ["distance", "duration"],
        };

        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            await client.SearchActivitiesAsync(filter);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }

        AssertRequest(
            handler,
            "/activitylist-service/activities/search/activities",
            "favorite=-1",
            "sortOrder=asc",
            "sortBy=distance",
            "search=A%20%26%20B%2B%23",
            "activitySubType=trail_running",
            "eventType=race",
            "minDistance=1",
            "maxDistance=5000000000",
            "minDuration=3",
            "maxDuration=4",
            "minElevation=5",
            "maxElevation=6",
            "upperLatitude=48.5",
            "rightLongitude=1.25",
            "lowerLatitude=47.75",
            "leftLongitude=-1.5",
            "lowerMaxDepth=7",
            "upperMaxDepth=8",
            "decoDive=false",
            "minElapsedDuration=9",
            "maxElapsedDuration=10",
            "minBottomTime=11",
            "maxBottomTime=12",
            "minAvgPower=13",
            "requiredField=distance",
            "requiredField=duration"
        );
    }
}
