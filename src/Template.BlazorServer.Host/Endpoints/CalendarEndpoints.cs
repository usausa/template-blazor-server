namespace Template.BlazorServer.Host.Endpoints;

using Smart.Mapper;

using Template.BlazorServer.Host.Infrastructure.Http;

//--------------------------------------------------------------------------------
// Models
//--------------------------------------------------------------------------------

public sealed class CalendarListEntry
{
    public long Id { get; set; }

    public string Name { get; set; } = default!;

    public string Color { get; set; } = default!;

    public int Version { get; set; }
}

public sealed class CalendarListResponse
{
    public IReadOnlyList<CalendarListEntry> Items { get; set; } = default!;
}

public sealed class CalendarEventListEntry
{
    public long Id { get; set; }

    public long CalendarId { get; set; }

    public string? Color { get; set; }

    public string Title { get; set; } = default!;

    public bool AllDay { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public string? Description { get; set; }

    public string? Recurrence { get; set; }

    public string? TimeZone { get; set; }

    public DateTime? OriginalStartAt { get; set; }

    public DateOnly? OriginalStartDate { get; set; }

    public int Version { get; set; }
}

public sealed class CalendarEventListResponse
{
    public IReadOnlyList<CalendarEventListEntry> Items { get; set; } = default!;
}

public sealed class CalendarEventGetResponse
{
    public long Id { get; set; }

    public long CalendarId { get; set; }

    public string? Color { get; set; }

    public string Title { get; set; } = default!;

    public bool AllDay { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public string? Description { get; set; }

    public string? Recurrence { get; set; }

    public string? TimeZone { get; set; }

    public int Version { get; set; }
}

public sealed class CalendarEventCreateRequest
{
    public long CalendarId { get; set; }

    [AllowedValues(null, CalendarColors.Blue, CalendarColors.Green, CalendarColors.Red, CalendarColors.Orange, CalendarColors.Yellow, CalendarColors.Purple)]
    public string? Color { get; set; }

    [Required]
    [MaxLength(Length.CalendarEventTitle)]
    public string Title { get; set; } = default!;

    public bool AllDay { get; set; }

    public DateTimeOffset? StartAt { get; set; }

    public DateTimeOffset? EndAt { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    [MaxLength(Length.CalendarEventDescription)]
    public string? Description { get; set; }

    [MaxLength(CalendarRecurrence.MaxLength)]
    public string? Recurrence { get; set; }

    [MaxLength(Length.CalendarEventTimeZone)]
    public string? TimeZone { get; set; }
}

public sealed class CalendarEventCreateResponse
{
    public long Id { get; set; }
}

public sealed class CalendarEventUpdateRequest
{
    public long CalendarId { get; set; }

    [AllowedValues(null, CalendarColors.Blue, CalendarColors.Green, CalendarColors.Red, CalendarColors.Orange, CalendarColors.Yellow, CalendarColors.Purple)]
    public string? Color { get; set; }

    [Required]
    [MaxLength(Length.CalendarEventTitle)]
    public string Title { get; set; } = default!;

    public bool AllDay { get; set; }

    public DateTimeOffset? StartAt { get; set; }

    public DateTimeOffset? EndAt { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    [MaxLength(Length.CalendarEventDescription)]
    public string? Description { get; set; }

    [MaxLength(CalendarRecurrence.MaxLength)]
    public string? Recurrence { get; set; }

    [MaxLength(Length.CalendarEventTimeZone)]
    public string? TimeZone { get; set; }
}

//--------------------------------------------------------------------------------
// Mapper
//--------------------------------------------------------------------------------

public static partial class CalendarMapper
{
    [Mapper]
    public static partial CalendarListEntry ToListEntry(this CalendarEntity entity);

    public static CalendarEventListEntry ToListEntry(this CalendarOccurrence occurrence)
    {
        var allDaySeries = occurrence.TimeZone is null;
        return new CalendarEventListEntry
        {
            Id = occurrence.Id,
            CalendarId = occurrence.CalendarId,
            Color = occurrence.Color,
            Title = occurrence.Title,
            AllDay = occurrence.AllDay,
            StartAt = occurrence.AllDay ? null : occurrence.StartAt,
            EndAt = occurrence.AllDay ? null : occurrence.EndAt,
            StartDate = occurrence.AllDay ? DateOnly.FromDateTime(occurrence.StartAt) : null,
            EndDate = occurrence.AllDay ? DateOnly.FromDateTime(occurrence.EndAt) : null,
            Description = occurrence.Description,
            Recurrence = occurrence.Recurrence,
            TimeZone = occurrence.TimeZone,
            OriginalStartAt = allDaySeries ? null : occurrence.OriginalStartAt,
            OriginalStartDate = allDaySeries && (occurrence.OriginalStartAt is { } original) ? DateOnly.FromDateTime(original) : null,
            Version = occurrence.Version
        };
    }

    public static CalendarEventGetResponse ToGetResponse(this CalendarEventEntity entity) =>
        new()
        {
            Id = entity.Id,
            CalendarId = entity.CalendarId,
            Color = entity.Color,
            Title = entity.Title,
            AllDay = entity.AllDay,
            StartAt = entity.AllDay ? null : entity.StartAt,
            EndAt = entity.AllDay ? null : entity.EndAt,
            StartDate = entity.AllDay ? DateOnly.FromDateTime(entity.StartAt) : null,
            EndDate = entity.AllDay ? DateOnly.FromDateTime(entity.EndAt) : null,
            Description = entity.Description,
            Recurrence = entity.Recurrence,
            TimeZone = entity.TimeZone,
            Version = entity.Version
        };
}

//--------------------------------------------------------------------------------
// Endpoints
//--------------------------------------------------------------------------------

public static class CalendarEndpoints
{
    private static readonly TimeSpan MaxRange = TimeSpan.FromDays(366);

    //--------------------------------------------------------------------------------
    // Mapping
    //--------------------------------------------------------------------------------

    public static void MapCalendarEndpoints(this WebApplication app)
    {
        var group = app.MapApiGroup(ApiRoutes.Calendar)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/calendars", HandleCalendarListAsync)
            .WithName("CalendarList")
            .Produces<CalendarListResponse>();
        group.MapGet("/events", HandleEventListAsync)
            .WithName("CalendarEventList")
            .Produces<CalendarEventListResponse>()
            .ProducesValidationProblem();
        group.MapGet("/events/{id:long}", HandleEventGetAsync)
            .WithName("CalendarEventGet")
            .Produces<CalendarEventGetResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/events", HandleEventCreateAsync)
            .WithName("CalendarEventCreate")
            .Produces<CalendarEventCreateResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();
        group.MapPut("/events/{id:long}", HandleEventUpdateAsync)
            .WithName("CalendarEventUpdate")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);
        group.MapDelete("/events/{id:long}", HandleEventDeleteAsync)
            .WithName("CalendarEventDelete")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);
    }

    //--------------------------------------------------------------------------------
    // Calendar list
    //--------------------------------------------------------------------------------

    private static async ValueTask<IResult> HandleCalendarListAsync(
        CalendarService calendarService,
        CancellationToken cancellationToken)
    {
        var calendars = await calendarService.QueryCalendarListAsync(cancellationToken);
        return TypedResults.Ok(new CalendarListResponse
        {
            Items = calendars.Select(static x => x.ToListEntry()).ToList()
        });
    }

    //--------------------------------------------------------------------------------
    // Event list
    //--------------------------------------------------------------------------------

    private static async ValueTask<IResult> HandleEventListAsync(
        CalendarService calendarService,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        if ((end <= start) || (end - start > MaxRange))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["end"] = ["end must be after start and within 366 days."]
            });
        }

        var startDate = DateOnly.FromDateTime(start.DateTime);
        var endDate = DateOnly.FromDateTime(end.DateTime);
        if (end.TimeOfDay > TimeSpan.Zero)
        {
            endDate = endDate.AddDays(1);
        }

        var events = await calendarService.QueryEventListAsync(start.UtcDateTime, end.UtcDateTime, startDate, endDate, cancellationToken);
        return TypedResults.Ok(new CalendarEventListResponse
        {
            Items = events.Select(static x => x.ToListEntry()).ToList()
        });
    }

    //--------------------------------------------------------------------------------
    // Event get
    //--------------------------------------------------------------------------------

    private static async ValueTask<IResult> HandleEventGetAsync(
        CalendarService calendarService,
        HttpResponse response,
        long id)
    {
        var entity = await calendarService.QueryEventAsync(id);
        if (entity is null)
        {
            return TypedResults.NotFound();
        }

        response.Headers.ETag = EntityTag.From(entity.Version);
        return TypedResults.Ok(entity.ToGetResponse());
    }

    //--------------------------------------------------------------------------------
    // Event create
    //--------------------------------------------------------------------------------

    private static async ValueTask<IResult> HandleEventCreateAsync(
        CalendarService calendarService,
        CalendarEventCreateRequest request)
    {
        if (!TryReadTimes(request.AllDay, request.StartAt, request.EndAt, request.StartDate, request.EndDate, out var start, out var end))
        {
            return TimeProblem(request.AllDay);
        }

        var entity = new CalendarEventEntity
        {
            CalendarId = request.CalendarId,
            Color = request.Color,
            Title = request.Title,
            StartAt = start,
            EndAt = end,
            AllDay = request.AllDay,
            Description = request.Description,
            Recurrence = request.Recurrence,
            TimeZone = request.TimeZone
        };
        var status = await calendarService.InsertEventAsync(entity);
        return status == CalendarWriteStatus.Success
            ? TypedResults.Created($"{ApiRoutes.Calendar}/events/{entity.Id}", new CalendarEventCreateResponse { Id = entity.Id })
            : WriteProblem(status);
    }

    //--------------------------------------------------------------------------------
    // Event update
    //--------------------------------------------------------------------------------

    private static async ValueTask<IResult> HandleEventUpdateAsync(
        CalendarService calendarService,
        HttpResponse response,
        long id,
        CalendarEventUpdateRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        string? scope,
        DateTimeOffset? originalStartAt,
        DateOnly? originalStartDate)
    {
        if (!EntityTag.TryParseIfMatch(ifMatch, out var version))
        {
            return VersionProblem();
        }

        if (!TryReadScope(scope, out var value))
        {
            return WriteProblem(CalendarWriteStatus.InvalidScope);
        }

        if (!TryReadTimes(request.AllDay, request.StartAt, request.EndAt, request.StartDate, request.EndDate, out var start, out var end))
        {
            return TimeProblem(request.AllDay);
        }

        var entity = new CalendarEventEntity
        {
            Id = id,
            CalendarId = request.CalendarId,
            Color = request.Color,
            Title = request.Title,
            StartAt = start,
            EndAt = end,
            AllDay = request.AllDay,
            Description = request.Description,
            Recurrence = request.Recurrence,
            TimeZone = request.TimeZone
        };
        var result = await calendarService.UpdateEventAsync(entity, version, value, ReadOriginal(originalStartAt, originalStartDate));
        switch (result.Status)
        {
            case CalendarWriteStatus.Success:
                response.Headers.ETag = EntityTag.From(result.Version);
                return TypedResults.NoContent();
            case CalendarWriteStatus.VersionMismatch:
                return VersionProblem();
            case CalendarWriteStatus.NotFound:
                return TypedResults.NotFound();
            default:
                return WriteProblem(result.Status);
        }
    }

    //--------------------------------------------------------------------------------
    // Event delete
    //--------------------------------------------------------------------------------

    private static async ValueTask<IResult> HandleEventDeleteAsync(
        CalendarService calendarService,
        long id,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        string? scope,
        DateTimeOffset? originalStartAt,
        DateOnly? originalStartDate)
    {
        if (!EntityTag.TryParseIfMatch(ifMatch, out var version))
        {
            return VersionProblem();
        }

        if (!TryReadScope(scope, out var value))
        {
            return WriteProblem(CalendarWriteStatus.InvalidScope);
        }

        var result = await calendarService.DeleteEventAsync(id, value, ReadOriginal(originalStartAt, originalStartDate), version);
        return result switch
        {
            CalendarWriteStatus.Success => TypedResults.NoContent(),
            CalendarWriteStatus.VersionMismatch => VersionProblem(),
            CalendarWriteStatus.NotFound => TypedResults.NotFound(),
            _ => WriteProblem(result)
        };
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private static bool TryReadTimes(bool allDay, DateTimeOffset? startAt, DateTimeOffset? endAt, DateOnly? startDate, DateOnly? endDate, out DateTime start, out DateTime end)
    {
        if (allDay)
        {
            start = startDate?.ToDateTime(TimeOnly.MinValue) ?? default;
            end = endDate?.ToDateTime(TimeOnly.MinValue) ?? default;
            return endDate > startDate;
        }

        start = startAt?.UtcDateTime ?? default;
        end = endAt?.UtcDateTime ?? default;
        return endAt > startAt;
    }

    private static ValidationProblem TimeProblem(bool allDay) =>
        allDay
            ? TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["endDate"] = ["startDate and endDate are required, and endDate must be after startDate."]
            })
            : TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["endAt"] = ["startAt and endAt are required, and endAt must be after startAt."]
            });

    private static bool TryReadScope(string? value, out CalendarEditScope? scope)
    {
        if (value is null)
        {
            scope = null;
            return true;
        }

        scope = value switch
        {
            "this" => CalendarEditScope.This,
            "following" => CalendarEditScope.Following,
            "all" => CalendarEditScope.All,
            _ => null
        };
        return scope.HasValue;
    }

    private static DateTime? ReadOriginal(DateTimeOffset? originalStartAt, DateOnly? originalStartDate) =>
        originalStartDate?.ToDateTime(TimeOnly.MinValue) ?? originalStartAt?.UtcDateTime;

    private static ProblemHttpResult VersionProblem() =>
        TypedResults.Problem(statusCode: StatusCodes.Status412PreconditionFailed, title: "Version mismatch.");

    private static ValidationProblem WriteProblem(CalendarWriteStatus status) =>
        TypedResults.ValidationProblem(status switch
        {
            CalendarWriteStatus.InvalidRecurrence => new Dictionary<string, string[]>
            {
                ["recurrence"] = ["The recurrence rule is invalid, or it has no occurrence."]
            },
            CalendarWriteStatus.InvalidTimeZone => new Dictionary<string, string[]>
            {
                ["timeZone"] = ["An IANA time zone name is required for a timed recurring event."]
            },
            CalendarWriteStatus.InvalidScope => new Dictionary<string, string[]>
            {
                ["scope"] = ["A recurring event requires scope (this, following or all) and originalStartAt or originalStartDate, and scope this cannot change the recurrence or the calendar."]
            },
            _ => new Dictionary<string, string[]>
            {
                ["calendarId"] = ["The calendar does not exist."]
            }
        });
}
