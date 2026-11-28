namespace Template.BlazorServer;

using System.Globalization;
using System.Net.Http.Json;

using Template.BlazorServer.Domain;
using Template.BlazorServer.Host.Endpoints;

public sealed class CalendarTests : IClassFixture<TestApplicationFactory>
{
    private readonly TestApplicationFactory factory;

    public CalendarTests(TestApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task InitialCalendarsAreCreated()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();

        // Act
        var response = await client.GetFromJsonAsync<CalendarListResponse>(new Uri("/api/calendar/calendars", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(response);
        Assert.Equal(["仕事", "個人"], response.Items.Select(static x => x.Name));
        Assert.All(response.Items, static x => Assert.Equal(1, x.Version));
    }

    [Fact]
    public async Task ListReturnsEventsInRange()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var timed = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Range timed",
            StartAt = DateTimeOffset.Parse("2030-01-10T10:00:00+09:00", CultureInfo.InvariantCulture),
            EndAt = DateTimeOffset.Parse("2030-01-10T11:00:00+09:00", CultureInfo.InvariantCulture)
        });
        var allDay = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Range all day",
            AllDay = true,
            StartDate = new DateOnly(2030, 1, 12),
            EndDate = new DateOnly(2030, 1, 14)
        });
        var outside = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Range outside",
            StartAt = DateTimeOffset.Parse("2030-01-13T00:00:00+09:00", CultureInfo.InvariantCulture),
            EndAt = DateTimeOffset.Parse("2030-01-13T01:00:00+09:00", CultureInfo.InvariantCulture)
        });
        var query = $"/api/calendar/events?start={Uri.EscapeDataString("2030-01-06T00:00:00+09:00")}&end={Uri.EscapeDataString("2030-01-13T00:00:00+09:00")}";

        // Act
        var response = await client.GetFromJsonAsync<CalendarEventListResponse>(new Uri(query, UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(response);
        var ids = response.Items.Select(static x => x.Id).ToList();
        Assert.Contains(timed, ids);
        Assert.Contains(allDay, ids);
        Assert.DoesNotContain(outside, ids);
        var timedEntry = response.Items.Single(x => x.Id == timed);
        Assert.Equal(new DateTime(2030, 1, 10, 1, 0, 0, DateTimeKind.Utc), timedEntry.StartAt);
        Assert.Equal(DateTimeKind.Utc, timedEntry.StartAt!.Value.Kind);
        Assert.Null(timedEntry.StartDate);
        var allDayEntry = response.Items.Single(x => x.Id == allDay);
        Assert.True(allDayEntry.AllDay);
        Assert.Equal(new DateOnly(2030, 1, 12), allDayEntry.StartDate);
        Assert.Equal(new DateOnly(2030, 1, 14), allDayEntry.EndDate);
        Assert.Null(allDayEntry.StartAt);
    }

    [Fact]
    public async Task UpdateRejectsStaleVersion()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Version",
            StartAt = DateTimeOffset.Parse("2030-02-01T09:00:00+09:00", CultureInfo.InvariantCulture),
            EndAt = DateTimeOffset.Parse("2030-02-01T10:00:00+09:00", CultureInfo.InvariantCulture)
        });
        var path = new Uri($"/api/calendar/events/{id}", UriKind.Relative);
        var get = await client.GetAsync(path, TestContext.Current.CancellationToken);
        var etag = get.Headers.ETag!.Tag;
        var request = new CalendarEventUpdateRequest
        {
            CalendarId = calendarId,
            Title = "Version moved",
            AllDay = true,
            StartDate = new DateOnly(2030, 2, 2),
            EndDate = new DateOnly(2030, 2, 3)
        };

        // Act
        using var matched = new HttpRequestMessage(HttpMethod.Put, path);
        matched.Headers.IfMatch.ParseAdd(etag);
        matched.Content = JsonContent.Create(request);
        var updated = await client.SendAsync(matched, TestContext.Current.CancellationToken);

        using var stale = new HttpRequestMessage(HttpMethod.Put, path);
        stale.Headers.IfMatch.ParseAdd(etag);
        stale.Content = JsonContent.Create(request);
        var rejected = await client.SendAsync(stale, TestContext.Current.CancellationToken);

        var latest = await client.GetFromJsonAsync<CalendarEventGetResponse>(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal("\"2\"", updated.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, rejected.StatusCode);
        Assert.NotNull(latest);
        Assert.Equal("Version moved", latest.Title);
        Assert.True(latest.AllDay);
        Assert.Equal(new DateOnly(2030, 2, 2), latest.StartDate);
        Assert.Equal(2, latest.Version);
    }

    [Fact]
    public async Task CreateRejectsInvalidInput()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var path = new Uri("/api/calendar/events", UriKind.Relative);

        // Act
        var unknownCalendar = await client.PostAsJsonAsync(path, new CalendarEventCreateRequest
        {
            CalendarId = 9999,
            Title = "Unknown",
            StartAt = DateTimeOffset.Parse("2030-03-01T09:00:00+09:00", CultureInfo.InvariantCulture),
            EndAt = DateTimeOffset.Parse("2030-03-01T10:00:00+09:00", CultureInfo.InvariantCulture)
        }, TestContext.Current.CancellationToken);
        var reversed = await client.PostAsJsonAsync(path, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Reversed",
            StartAt = DateTimeOffset.Parse("2030-03-01T10:00:00+09:00", CultureInfo.InvariantCulture),
            EndAt = DateTimeOffset.Parse("2030-03-01T09:00:00+09:00", CultureInfo.InvariantCulture)
        }, TestContext.Current.CancellationToken);
        var allDayWithoutDates = await client.PostAsJsonAsync(path, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "No dates",
            AllDay = true
        }, TestContext.Current.CancellationToken);
        var untitled = await client.PostAsJsonAsync(path, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = string.Empty,
            AllDay = true,
            StartDate = new DateOnly(2030, 3, 1),
            EndDate = new DateOnly(2030, 3, 2)
        }, TestContext.Current.CancellationToken);
        var unknownColor = await client.PostAsJsonAsync(path, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Color = "#123456",
            Title = "Unknown color",
            AllDay = true,
            StartDate = new DateOnly(2030, 3, 1),
            EndDate = new DateOnly(2030, 3, 2)
        }, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, unknownCalendar.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reversed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, allDayWithoutDates.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, untitled.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownColor.StatusCode);
        Assert.Equal("application/problem+json", unknownCalendar.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ColorIsSavedAndUpdated()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Color = CalendarColors.Red,
            Title = "Color",
            StartAt = DateTimeOffset.Parse("2030-05-01T09:00:00+09:00", CultureInfo.InvariantCulture),
            EndAt = DateTimeOffset.Parse("2030-05-01T10:00:00+09:00", CultureInfo.InvariantCulture)
        });
        var path = new Uri($"/api/calendar/events/{id}", UriKind.Relative);
        var query = $"/api/calendar/events?start={Uri.EscapeDataString("2030-05-01T00:00:00+09:00")}&end={Uri.EscapeDataString("2030-05-02T00:00:00+09:00")}";

        // Act
        var created = await client.GetFromJsonAsync<CalendarEventGetResponse>(path, TestContext.Current.CancellationToken);
        var list = await client.GetFromJsonAsync<CalendarEventListResponse>(new Uri(query, UriKind.Relative), TestContext.Current.CancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Put, path);
        request.Content = JsonContent.Create(new CalendarEventUpdateRequest
        {
            CalendarId = calendarId,
            Title = "Color",
            StartAt = DateTimeOffset.Parse("2030-05-01T09:00:00+09:00", CultureInfo.InvariantCulture),
            EndAt = DateTimeOffset.Parse("2030-05-01T10:00:00+09:00", CultureInfo.InvariantCulture)
        });
        var updated = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var latest = await client.GetFromJsonAsync<CalendarEventGetResponse>(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(CalendarColors.Red, created!.Color);
        Assert.Equal(CalendarColors.Red, list!.Items.Single(x => x.Id == id).Color);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Null(latest!.Color);
    }

    [Fact]
    public async Task DeleteRemovesEvent()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Delete",
            AllDay = true,
            StartDate = new DateOnly(2030, 4, 1),
            EndDate = new DateOnly(2030, 4, 2)
        });
        var path = new Uri($"/api/calendar/events/{id}", UriKind.Relative);

        // Act
        var deleted = await client.DeleteAsync(path, TestContext.Current.CancellationToken);
        var get = await client.GetAsync(path, TestContext.Current.CancellationToken);
        var again = await client.DeleteAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [Fact]
    public async Task RecurringEventIsExpandedInList()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Weekly",
            StartAt = Offset("2031-01-06T10:00:00+09:00"),
            EndAt = Offset("2031-01-06T11:00:00+09:00"),
            Recurrence = "FREQ=WEEKLY;BYDAY=MO;COUNT=3",
            TimeZone = "Asia/Tokyo"
        });

        // Act
        var list = await ListAsync(client, "2031-01-01T00:00:00+09:00", "2031-02-01T00:00:00+09:00");
        var get = await client.GetFromJsonAsync<CalendarEventGetResponse>(EventPath(id), TestContext.Current.CancellationToken);

        // Assert
        var entries = list.Where(x => x.Id == id).ToList();
        Assert.Equal([Utc(2031, 1, 6, 1), Utc(2031, 1, 13, 1), Utc(2031, 1, 20, 1)], entries.Select(static x => x.StartAt));
        Assert.Equal(entries.Select(static x => x.StartAt), entries.Select(static x => x.OriginalStartAt));
        Assert.All(entries, static x => Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=3", x.Recurrence));
        Assert.NotNull(get);
        Assert.Equal("Asia/Tokyo", get.TimeZone);
        Assert.Equal(Utc(2031, 1, 6, 1), get.StartAt);
    }

    [Fact]
    public async Task RecurringEventKeepsLocalTimeAcrossDaylightSaving()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Daylight",
            StartAt = Offset("2031-10-27T09:00:00-04:00"),
            EndAt = Offset("2031-10-27T10:00:00-04:00"),
            Recurrence = "FREQ=WEEKLY;BYDAY=MO;COUNT=2",
            TimeZone = "America/New_York"
        });

        // Act
        var list = await ListAsync(client, "2031-10-20T00:00:00Z", "2031-11-10T00:00:00Z");

        // Assert
        Assert.Equal([Utc(2031, 10, 27, 13), Utc(2031, 11, 3, 14)], list.Where(x => x.Id == id).Select(static x => x.StartAt));
    }

    [Fact]
    public async Task RecurrenceAndTimeZoneAreValidated()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var path = new Uri("/api/calendar/events", UriKind.Relative);
        CalendarEventCreateRequest Timed(string recurrence, string? timeZone) => new()
        {
            CalendarId = calendarId,
            Title = "Invalid",
            StartAt = Offset("2031-03-03T09:00:00+09:00"),
            EndAt = Offset("2031-03-03T10:00:00+09:00"),
            Recurrence = recurrence,
            TimeZone = timeZone
        };
        CalendarEventCreateRequest AllDay(string recurrence) => new()
        {
            CalendarId = calendarId,
            Title = "Invalid",
            AllDay = true,
            StartDate = new DateOnly(2031, 3, 4),
            EndDate = new DateOnly(2031, 3, 5),
            Recurrence = recurrence
        };

        // Act
        var unsupported = await client.PostAsJsonAsync(path, Timed("FREQ=WEEKLY", "Asia/Tokyo"), TestContext.Current.CancellationToken);
        var noZone = await client.PostAsJsonAsync(path, Timed("FREQ=DAILY", null), TestContext.Current.CancellationToken);
        var unknownZone = await client.PostAsJsonAsync(path, Timed("FREQ=DAILY", "Unknown/Zone"), TestContext.Current.CancellationToken);
        var untilTime = await client.PostAsJsonAsync(path, AllDay("FREQ=DAILY;UNTIL=20310310T000000Z"), TestContext.Current.CancellationToken);
        var noOccurrence = await client.PostAsJsonAsync(path, AllDay("FREQ=WEEKLY;BYDAY=MO;UNTIL=20310305"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, unsupported.StatusCode);
        Assert.Contains("\"recurrence\"", await unsupported.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, noZone.StatusCode);
        Assert.Contains("\"timeZone\"", await noZone.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, unknownZone.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, untilTime.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noOccurrence.StatusCode);
    }

    [Fact]
    public async Task ScopeChangesThisFollowingAndAllOccurrences()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, AllDayRequest(calendarId, "Daily", new DateOnly(2031, 4, 1), "FREQ=DAILY;COUNT=5"));
        const string start = "2031-04-01T00:00:00Z";
        const string end = "2031-04-10T00:00:00Z";

        // Act
        var renamed = await SendAsync(client, HttpMethod.Put, EventPath(id, "this", "2031-04-02"), AllDayUpdate(calendarId, "Changed", new DateOnly(2031, 4, 2), "FREQ=DAILY;COUNT=5"));
        var afterThis = await ListAsync(client, start, end);
        var split = await SendAsync(client, HttpMethod.Put, EventPath(id, "following", "2031-04-04"), AllDayUpdate(calendarId, "Later", new DateOnly(2031, 4, 4), "FREQ=DAILY;COUNT=5"));
        var afterFollowing = await ListAsync(client, start, end);
        var rule = afterFollowing.First(x => x.Id == id).Recurrence;
        var moved = await SendAsync(client, HttpMethod.Put, EventPath(id, "all", "2031-04-01"), AllDayUpdate(calendarId, "Moved", new DateOnly(2031, 4, 2), rule));
        var afterAll = await ListAsync(client, start, end);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        Assert.Equal(["Daily", "Changed", "Daily", "Daily", "Daily"], Titles(afterThis, "Daily", "Changed"));
        Assert.Equal(HttpStatusCode.NoContent, split.StatusCode);
        Assert.Equal(["Daily", "Changed", "Daily", "Later", "Later"], Titles(afterFollowing, "Daily", "Changed", "Later"));
        Assert.Equal("FREQ=DAILY;UNTIL=20310403", rule);
        Assert.Equal("FREQ=DAILY;COUNT=2", afterFollowing.First(x => x.Title == "Later").Recurrence);
        Assert.NotEqual(id, afterFollowing.First(x => x.Title == "Later").Id);
        Assert.Equal(HttpStatusCode.NoContent, moved.StatusCode);
        Assert.Equal(["Moved", "Moved", "Later", "Later"], Titles(afterAll, "Moved", "Changed", "Later"));
        Assert.Equal(new DateOnly(2031, 4, 2), afterAll.First(x => x.Title == "Moved").StartDate);
    }

    [Fact]
    public async Task ScopeDeletesThisFollowingAndAllOccurrences()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Delete weekly",
            StartAt = Offset("2031-05-05T09:00:00+09:00"),
            EndAt = Offset("2031-05-05T10:00:00+09:00"),
            Recurrence = "FREQ=WEEKLY;BYDAY=MO;COUNT=4",
            TimeZone = "Asia/Tokyo"
        });
        const string start = "2031-05-01T00:00:00Z";
        const string end = "2031-06-01T00:00:00Z";

        // Act
        var single = await client.DeleteAsync(EventPath(id, "this", null, "2031-05-12T00:00:00Z"), TestContext.Current.CancellationToken);
        var afterThis = await ListAsync(client, start, end);
        var following = await client.DeleteAsync(EventPath(id, "following", null, "2031-05-19T00:00:00Z"), TestContext.Current.CancellationToken);
        var afterFollowing = await ListAsync(client, start, end);
        var all = await client.DeleteAsync(EventPath(id, "all", null, "2031-05-05T00:00:00Z"), TestContext.Current.CancellationToken);
        var get = await client.GetAsync(EventPath(id), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, single.StatusCode);
        Assert.Equal([Utc(2031, 5, 5, 0), Utc(2031, 5, 19, 0), Utc(2031, 5, 26, 0)], afterThis.Where(x => x.Id == id).Select(static x => x.StartAt));
        Assert.Equal(HttpStatusCode.NoContent, following.StatusCode);
        Assert.Equal([Utc(2031, 5, 5, 0)], afterFollowing.Where(x => x.Id == id).Select(static x => x.StartAt));
        Assert.Equal(HttpStatusCode.NoContent, all.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task RecurringEventRequiresScopeAndVersion()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, AllDayRequest(calendarId, "Scope", new DateOnly(2031, 6, 2), "FREQ=WEEKLY;BYDAY=MO"));
        var request = AllDayUpdate(calendarId, "Scope changed", new DateOnly(2031, 6, 9), "FREQ=WEEKLY;BYDAY=MO");

        // Act
        var noScope = await SendAsync(client, HttpMethod.Put, EventPath(id), request);
        var deleteWithoutScope = await client.DeleteAsync(EventPath(id), TestContext.Current.CancellationToken);
        var ruleChanged = await SendAsync(client, HttpMethod.Put, EventPath(id, "this", "2031-06-09"), AllDayUpdate(calendarId, "Scope changed", new DateOnly(2031, 6, 9), "FREQ=DAILY"));
        var notOccurrence = await SendAsync(client, HttpMethod.Put, EventPath(id, "this", "2031-06-10"), request);
        var updated = await SendAsync(client, HttpMethod.Put, EventPath(id, "this", "2031-06-09"), request, "\"1\"");
        var stale = await SendAsync(client, HttpMethod.Put, EventPath(id, "this", "2031-06-09"), request, "\"1\"");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, noScope.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, deleteWithoutScope.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, ruleChanged.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, notOccurrence.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Equal("\"2\"", updated.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
    }

    [Fact]
    public async Task SingleEventKeepsTimeZone()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        CalendarEventCreateRequest Timed(string title, string? timeZone) => new()
        {
            CalendarId = calendarId,
            Title = title,
            StartAt = Offset("2031-07-01T09:00:00-04:00"),
            EndAt = Offset("2031-07-01T10:00:00-04:00"),
            TimeZone = timeZone
        };

        // Act
        var zoned = await CreateAsync(client, Timed("Zoned", "America/New_York"));
        var plain = await CreateAsync(client, Timed("Plain", null));
        var allDay = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "All day zone",
            AllDay = true,
            StartDate = new DateOnly(2031, 7, 2),
            EndDate = new DateOnly(2031, 7, 3),
            TimeZone = "Asia/Tokyo"
        });
        var invalid = await client.PostAsJsonAsync(new Uri("/api/calendar/events", UriKind.Relative), Timed("Invalid", "Unknown/Zone"), TestContext.Current.CancellationToken);
        var list = await ListAsync(client, "2031-07-01T00:00:00Z", "2031-07-04T00:00:00Z");
        var get = await client.GetFromJsonAsync<CalendarEventGetResponse>(EventPath(zoned), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("America/New_York", get!.TimeZone);
        Assert.Equal("America/New_York", list.Single(x => x.Id == zoned).TimeZone);
        Assert.Null(list.Single(x => x.Id == plain).TimeZone);
        Assert.Null(list.Single(x => x.Id == allDay).TimeZone);
        Assert.Null(list.Single(x => x.Id == zoned).OriginalStartAt);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task ThisScopeKeepsSeriesTimeZone()
    {
        // Arrange
        var client = await factory.CreateAuthenticatedClientAsync();
        var calendarId = await FirstCalendarIdAsync(client);
        var id = await CreateAsync(client, new CalendarEventCreateRequest
        {
            CalendarId = calendarId,
            Title = "Zone series",
            StartAt = Offset("2031-08-04T09:00:00+09:00"),
            EndAt = Offset("2031-08-04T10:00:00+09:00"),
            Recurrence = "FREQ=WEEKLY;BYDAY=MO",
            TimeZone = "Asia/Tokyo"
        });
        CalendarEventUpdateRequest Moved(string timeZone) => new()
        {
            CalendarId = calendarId,
            Title = "Zone series",
            StartAt = Offset("2031-08-11T10:00:00+09:00"),
            EndAt = Offset("2031-08-11T11:00:00+09:00"),
            Recurrence = "FREQ=WEEKLY;BYDAY=MO",
            TimeZone = timeZone
        };

        // Act
        var otherZone = await SendAsync(client, HttpMethod.Put, EventPath(id, "this", null, "2031-08-11T00:00:00Z"), Moved("America/New_York"));
        var sameZone = await SendAsync(client, HttpMethod.Put, EventPath(id, "this", null, "2031-08-11T00:00:00Z"), Moved("Asia/Tokyo"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, otherZone.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, sameZone.StatusCode);
    }

    private static DateTimeOffset Offset(string value) => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);

    private static DateTime Utc(int year, int month, int day, int hour) => new(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    private static Uri EventPath(long id, string? scope = null, string? originalStartDate = null, string? originalStartAt = null)
    {
        var query = new List<string>();
        if (scope is not null)
        {
            query.Add($"scope={scope}");
        }

        if (originalStartDate is not null)
        {
            query.Add($"originalStartDate={originalStartDate}");
        }

        if (originalStartAt is not null)
        {
            query.Add($"originalStartAt={Uri.EscapeDataString(originalStartAt)}");
        }

        return new Uri(query.Count == 0 ? $"/api/calendar/events/{id}" : $"/api/calendar/events/{id}?{String.Join('&', query)}", UriKind.Relative);
    }

    private static CalendarEventCreateRequest AllDayRequest(long calendarId, string title, DateOnly date, string recurrence) =>
        new()
        {
            CalendarId = calendarId,
            Title = title,
            AllDay = true,
            StartDate = date,
            EndDate = date.AddDays(1),
            Recurrence = recurrence
        };

    private static CalendarEventUpdateRequest AllDayUpdate(long calendarId, string title, DateOnly date, string? recurrence) =>
        new()
        {
            CalendarId = calendarId,
            Title = title,
            AllDay = true,
            StartDate = date,
            EndDate = date.AddDays(1),
            Recurrence = recurrence
        };

    private static List<string> Titles(IEnumerable<CalendarEventListEntry> list, params string[] titles) =>
        [.. list.Where(x => titles.Contains(x.Title)).OrderBy(static x => x.StartDate).Select(static x => x.Title)];

    private static async Task<IReadOnlyList<CalendarEventListEntry>> ListAsync(HttpClient client, string start, string end)
    {
        var query = $"/api/calendar/events?start={Uri.EscapeDataString(start)}&end={Uri.EscapeDataString(end)}";
        var response = await client.GetFromJsonAsync<CalendarEventListResponse>(new Uri(query, UriKind.Relative), TestContext.Current.CancellationToken);
        return response!.Items;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, Uri path, CalendarEventUpdateRequest request, string? etag = null)
    {
        using var message = new HttpRequestMessage(method, path);
        if (etag is not null)
        {
            message.Headers.IfMatch.ParseAdd(etag);
        }

        message.Content = JsonContent.Create(request);
        return await client.SendAsync(message, TestContext.Current.CancellationToken);
    }

    private static async Task<long> FirstCalendarIdAsync(HttpClient client)
    {
        var response = await client.GetFromJsonAsync<CalendarListResponse>(new Uri("/api/calendar/calendars", UriKind.Relative), TestContext.Current.CancellationToken);
        return response!.Items[0].Id;
    }

    private static async Task<long> CreateAsync(HttpClient client, CalendarEventCreateRequest request)
    {
        var response = await client.PostAsJsonAsync(new Uri("/api/calendar/events", UriKind.Relative), request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CalendarEventCreateResponse>(TestContext.Current.CancellationToken))!.Id;
    }
}
