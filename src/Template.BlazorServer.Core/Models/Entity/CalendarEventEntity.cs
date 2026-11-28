namespace Template.BlazorServer.Models.Entity;

public sealed class CalendarEventEntity
{
    public long Id { get; set; }

    public long CalendarId { get; set; }

    public string? Color { get; set; }

    public string Title { get; set; } = default!;

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public bool AllDay { get; set; }

    public string? Description { get; set; }

    public string? Recurrence { get; set; }

    public string? TimeZone { get; set; }

    public DateTime? RecurrenceEndAt { get; set; }

    public long? SeriesId { get; set; }

    public DateTime? OriginalStartAt { get; set; }

    public bool Cancelled { get; set; }

    public int Version { get; set; }

    public DateTime CreatedAt { get; set; }
}
