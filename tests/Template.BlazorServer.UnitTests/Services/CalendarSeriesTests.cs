namespace Template.BlazorServer.Services;

using Template.BlazorServer.Domain;
using Template.BlazorServer.Models.Entity;

public sealed class CalendarSeriesTests
{
    private const string Tokyo = "Asia/Tokyo";

    private const string NewYork = "America/New_York";

    [Fact]
    public void ExpandKeepsLocalTimeAcrossDaylightSaving()
    {
        // Arrange
        var series = Timed(1, Utc(2026, 10, 26, 13), Utc(2026, 10, 26, 14), "FREQ=WEEKLY;BYDAY=MO", NewYork);

        // Act
        var starts = CalendarSeries.Expand(series, Rule(series)).Take(2).Select(static x => x.StartAt).ToList();

        // Assert
        Assert.Equal([Utc(2026, 10, 26, 13), Utc(2026, 11, 2, 14)], starts);
    }

    [Fact]
    public void ExpandKeepsAllDayLength()
    {
        // Arrange
        var series = AllDay(1, new DateTime(2026, 11, 2), new DateTime(2026, 11, 4), "FREQ=WEEKLY;BYDAY=MO;COUNT=2");

        // Act
        var spans = CalendarSeries.Expand(series, Rule(series)).ToList();

        // Assert
        Assert.Equal([(new DateTime(2026, 11, 2), new DateTime(2026, 11, 4)), (new DateTime(2026, 11, 9), new DateTime(2026, 11, 11))], spans);
    }

    [Fact]
    public void BuildReplacesAndCancelsOccurrences()
    {
        // Arrange
        var series = Timed(1, Utc(2026, 11, 2, 0), Utc(2026, 11, 2, 1), "FREQ=WEEKLY;BYDAY=MO", Tokyo);
        var moved = Timed(2, Utc(2026, 11, 10, 1), Utc(2026, 11, 10, 2), null, null);
        moved.SeriesId = 1;
        moved.OriginalStartAt = Utc(2026, 11, 9, 0);
        moved.Title = "Moved";
        var cancelled = Timed(3, Utc(2026, 11, 16, 0), Utc(2026, 11, 16, 1), null, null);
        cancelled.SeriesId = 1;
        cancelled.OriginalStartAt = Utc(2026, 11, 16, 0);
        cancelled.Cancelled = true;
        var single = Timed(4, Utc(2026, 11, 20, 0), Utc(2026, 11, 20, 1), null, null);

        // Act
        var list = CalendarSeries.Build([series, moved, cancelled, single], Utc(2026, 10, 31, 15), Utc(2026, 11, 30, 15), new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 1));

        // Assert
        Assert.Equal([Utc(2026, 11, 2, 0), Utc(2026, 11, 10, 1), Utc(2026, 11, 20, 0), Utc(2026, 11, 23, 0), Utc(2026, 11, 30, 0)], list.Select(static x => x.StartAt));
        Assert.Equal([1L, 1L, 4L, 1L, 1L], list.Select(static x => x.Id));
        var exception = list[1];
        Assert.Equal("Moved", exception.Title);
        Assert.Equal(Utc(2026, 11, 9, 0), exception.OriginalStartAt);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO", exception.Recurrence);
        Assert.Null(list[2].OriginalStartAt);
    }

    [Fact]
    public void PrepareMovesFirstOccurrenceAndSetsEnd()
    {
        // Arrange
        var series = AllDay(1, new DateTime(2026, 11, 3), new DateTime(2026, 11, 4), "FREQ=WEEKLY;BYDAY=TH;COUNT=3");

        // Act
        var prepared = CalendarSeries.Prepare(series, Rule(series));

        // Assert
        Assert.True(prepared);
        Assert.Equal(new DateTime(2026, 11, 5), series.StartAt);
        Assert.Equal(new DateTime(2026, 11, 6), series.EndAt);
        Assert.Equal(new DateTime(2026, 11, 20), series.RecurrenceEndAt);
    }

    [Fact]
    public void PrepareRejectsRuleWithoutOccurrence()
    {
        // Arrange
        var series = AllDay(1, new DateTime(2026, 11, 3), new DateTime(2026, 11, 4), "FREQ=WEEKLY;BYDAY=TH;UNTIL=20261104");

        // Act
        var prepared = CalendarSeries.Prepare(series, Rule(series));

        // Assert
        Assert.False(prepared);
    }

    [Fact]
    public void SplitFollowingEndsSeriesAndKeepsRemainingCount()
    {
        // Arrange
        var series = Timed(1, Utc(2026, 11, 2, 0), Utc(2026, 11, 2, 1), "FREQ=WEEKLY;BYDAY=MO;COUNT=5", Tokyo);
        var changed = Timed(1, Utc(2026, 11, 16, 1), Utc(2026, 11, 16, 2), "FREQ=WEEKLY;BYDAY=MO;COUNT=5", null);

        // Act
        var (next, before) = CalendarSeries.SplitFollowing(series, Utc(2026, 11, 16, 0), changed);

        // Assert
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO;UNTIL=20261115T235959Z", before.ToString());
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=3", next.Recurrence);
        Assert.Equal(Utc(2026, 11, 16, 1), next.StartAt);
        Assert.Equal(Tokyo, next.TimeZone);
    }

    [Fact]
    public void ApplyToAllShiftsWeekday()
    {
        // Arrange
        var series = Timed(1, Utc(2026, 11, 2, 0), Utc(2026, 11, 2, 1), "FREQ=WEEKLY;BYDAY=MO", Tokyo);
        var changed = Timed(1, Utc(2026, 11, 10, 1), Utc(2026, 11, 10, 2), "FREQ=WEEKLY;BYDAY=MO", Tokyo);

        // Act
        var next = CalendarSeries.ApplyToAll(series, Utc(2026, 11, 9, 0), changed);

        // Assert
        Assert.Equal(Utc(2026, 11, 3, 1), next.StartAt);
        Assert.Equal(Utc(2026, 11, 3, 2), next.EndAt);
        Assert.Equal("FREQ=WEEKLY;BYDAY=TU", next.Recurrence);
    }

    [Fact]
    public void ApplyToAllAnchorsNewRuleOnReferenceDate()
    {
        // Arrange
        var series = AllDay(1, new DateTime(2026, 11, 2), new DateTime(2026, 11, 3), "FREQ=WEEKLY;BYDAY=MO");
        var changed = AllDay(1, new DateTime(2026, 12, 7), new DateTime(2026, 12, 8), "FREQ=YEARLY");

        // Act
        var next = CalendarSeries.ApplyToAll(series, new DateTime(2026, 12, 7), changed);

        // Assert
        Assert.Equal(new DateTime(2026, 12, 7), next.StartAt);
        Assert.Equal("FREQ=YEARLY", next.Recurrence);
    }

    [Fact]
    public void EndBeforeUsesPreviousDayForAllDay()
    {
        // Arrange
        var recurrence = new CalendarRecurrence { Frequency = CalendarFrequency.Daily, Count = 10 };

        // Act
        var before = CalendarSeries.EndBefore(recurrence, true, new DateTime(2026, 11, 10));

        // Assert
        Assert.Equal("FREQ=DAILY;UNTIL=20261109", before.ToString());
    }

    [Fact]
    public void SameRuleIgnoresOrder()
    {
        // Assert
        Assert.True(CalendarSeries.IsSameRule("FREQ=WEEKLY;BYDAY=WE,MO", "FREQ=WEEKLY;BYDAY=MO,WE"));
        Assert.True(CalendarSeries.IsSameRule(null, null));
        Assert.False(CalendarSeries.IsSameRule("FREQ=DAILY", null));
        Assert.False(CalendarSeries.IsSameRule("FREQ=DAILY", "FREQ=DAILY;COUNT=2"));
    }

    private static DateTime Utc(int year, int month, int day, int hour) => new(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    private static CalendarRecurrence Rule(CalendarEventEntity series) =>
        CalendarRecurrence.TryParse(series.Recurrence, out var recurrence) ? recurrence : throw new InvalidOperationException();

    private static CalendarEventEntity Timed(long id, DateTime startAt, DateTime endAt, string? recurrence, string? timeZone) =>
        new()
        {
            Id = id,
            CalendarId = 1,
            Title = "Series",
            StartAt = startAt,
            EndAt = endAt,
            Recurrence = recurrence,
            TimeZone = timeZone,
            Version = 1
        };

    private static CalendarEventEntity AllDay(long id, DateTime startAt, DateTime endAt, string recurrence) =>
        new()
        {
            Id = id,
            CalendarId = 1,
            Title = "Series",
            StartAt = startAt,
            EndAt = endAt,
            AllDay = true,
            Recurrence = recurrence,
            Version = 1
        };
}
