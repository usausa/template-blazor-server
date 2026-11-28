namespace Template.BlazorServer.Services;

public sealed record CalendarOccurrence
{
    public required long Id { get; init; }

    public required long CalendarId { get; init; }

    public string? Color { get; init; }

    public required string Title { get; init; }

    public required DateTime StartAt { get; init; }

    public required DateTime EndAt { get; init; }

    public required bool AllDay { get; init; }

    public string? Description { get; init; }

    public string? Recurrence { get; init; }

    public string? TimeZone { get; init; }

    public DateTime? OriginalStartAt { get; init; }

    public required int Version { get; init; }
}
