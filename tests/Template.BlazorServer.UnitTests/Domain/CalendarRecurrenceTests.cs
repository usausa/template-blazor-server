namespace Template.BlazorServer.Domain;

public sealed class CalendarRecurrenceTests
{
    [Theory]
    [InlineData("FREQ=DAILY")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO")]
    [InlineData("FREQ=WEEKLY;INTERVAL=2;BYDAY=MO,WE;COUNT=10")]
    [InlineData("FREQ=MONTHLY")]
    [InlineData("FREQ=MONTHLY;BYDAY=2TU")]
    [InlineData("FREQ=MONTHLY;BYDAY=-1FR;UNTIL=20271231")]
    [InlineData("FREQ=YEARLY;UNTIL=20271231T145959Z")]
    public void TextRoundTrips(string value)
    {
        // Act
        var parsed = CalendarRecurrence.TryParse(value, out var recurrence);

        // Assert
        Assert.True(parsed);
        Assert.Equal(value, recurrence!.ToString());
    }

    [Fact]
    public void TextIsNormalized()
    {
        // Act
        var parsed = CalendarRecurrence.TryParse("FREQ=WEEKLY;INTERVAL=1;BYDAY=WE,MO", out var recurrence);

        // Assert
        Assert.True(parsed);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO,WE", recurrence!.ToString());
        Assert.Equal(new CalendarRecurrence { Frequency = CalendarFrequency.Weekly, Days = [DayOfWeek.Monday, DayOfWeek.Wednesday] }, recurrence);
    }

    [Theory]
    [InlineData("")]
    [InlineData("RRULE:FREQ=DAILY")]
    [InlineData("freq=daily")]
    [InlineData("FREQ=HOURLY")]
    [InlineData("FREQ=WEEKLY")]
    [InlineData("FREQ=WEEKLY;BYDAY=1MO")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO,MO")]
    [InlineData("FREQ=DAILY;BYDAY=MO")]
    [InlineData("FREQ=MONTHLY;BYDAY=MO,TU")]
    [InlineData("FREQ=MONTHLY;BYDAY=5MO")]
    [InlineData("FREQ=DAILY;INTERVAL=0")]
    [InlineData("FREQ=DAILY;INTERVAL=100")]
    [InlineData("FREQ=DAILY;COUNT=1000")]
    [InlineData("FREQ=DAILY;COUNT=2;UNTIL=20270101")]
    [InlineData("FREQ=DAILY;FREQ=WEEKLY")]
    [InlineData("FREQ=DAILY;BYMONTH=1")]
    [InlineData("FREQ=DAILY;UNTIL=2027-01-01")]
    public void TextOutsideSupportedFormIsRejected(string value)
    {
        // Act
        var parsed = CalendarRecurrence.TryParse(value, out var recurrence);

        // Assert
        Assert.False(parsed);
        Assert.Null(recurrence);
    }

    [Fact]
    public void UntilFormMustMatchAllDay()
    {
        // Act
        var dateParsed = CalendarRecurrence.TryParse("FREQ=DAILY;UNTIL=20271231", out var date);
        var timeParsed = CalendarRecurrence.TryParse("FREQ=DAILY;UNTIL=20271231T145959Z", out var time);

        // Assert
        Assert.True(dateParsed);
        Assert.True(timeParsed);
        Assert.True(date!.IsValidFor(true));
        Assert.False(date.IsValidFor(false));
        Assert.True(time!.IsValidFor(false));
        Assert.False(time.IsValidFor(true));
    }

    [Fact]
    public void DailyStopsAtCount()
    {
        // Arrange
        var recurrence = new CalendarRecurrence { Frequency = CalendarFrequency.Daily, Interval = 2, Count = 3 };

        // Act
        var starts = recurrence.Enumerate(new DateTime(2026, 11, 2, 9, 0, 0), null).ToList();

        // Assert
        Assert.Equal([new DateTime(2026, 11, 2, 9, 0, 0), new DateTime(2026, 11, 4, 9, 0, 0), new DateTime(2026, 11, 6, 9, 0, 0)], starts);
    }

    [Fact]
    public void WeeklySkipsWeeksByInterval()
    {
        // Arrange
        var recurrence = new CalendarRecurrence { Frequency = CalendarFrequency.Weekly, Interval = 2, Days = [DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Wednesday] };

        // Act
        var starts = recurrence.Enumerate(new DateTime(2026, 11, 4, 10, 0, 0), null).Take(5).Select(static x => x.Day).ToList();

        // Assert
        Assert.Equal([4, 6, 16, 18, 20], starts);
    }

    [Fact]
    public void WeeklyStartsFromFirstMatchingDay()
    {
        // Arrange
        var recurrence = new CalendarRecurrence { Frequency = CalendarFrequency.Weekly, Days = [DayOfWeek.Monday, DayOfWeek.Thursday] };

        // Act
        var starts = recurrence.Enumerate(new DateTime(2026, 11, 3), null).Take(2).ToList();

        // Assert
        Assert.Equal([new DateTime(2026, 11, 5), new DateTime(2026, 11, 9)], starts);
    }

    [Fact]
    public void MonthlyByDaySkipsShortMonths()
    {
        // Arrange
        var recurrence = new CalendarRecurrence { Frequency = CalendarFrequency.Monthly };

        // Act
        var starts = recurrence.Enumerate(new DateTime(2027, 1, 31), null).Take(3).ToList();

        // Assert
        Assert.Equal([new DateTime(2027, 1, 31), new DateTime(2027, 3, 31), new DateTime(2027, 5, 31)], starts);
    }

    [Fact]
    public void MonthlyByWeekdayUsesOrdinal()
    {
        // Arrange
        var second = new CalendarRecurrence { Frequency = CalendarFrequency.Monthly, Days = [DayOfWeek.Tuesday], Ordinal = 2 };
        var last = new CalendarRecurrence { Frequency = CalendarFrequency.Monthly, Days = [DayOfWeek.Friday], Ordinal = -1 };

        // Act
        var seconds = second.Enumerate(new DateTime(2026, 11, 10), null).Take(3).ToList();
        var lasts = last.Enumerate(new DateTime(2026, 11, 27), null).Take(3).ToList();

        // Assert
        Assert.Equal([new DateTime(2026, 11, 10), new DateTime(2026, 12, 8), new DateTime(2027, 1, 12)], seconds);
        Assert.Equal([new DateTime(2026, 11, 27), new DateTime(2026, 12, 25), new DateTime(2027, 1, 29)], lasts);
    }

    [Fact]
    public void YearlyOnLeapDaySkipsCommonYears()
    {
        // Arrange
        var recurrence = new CalendarRecurrence { Frequency = CalendarFrequency.Yearly };

        // Act
        var starts = recurrence.Enumerate(new DateTime(2028, 2, 29), null).Take(3).Select(static x => x.Year).ToList();

        // Assert
        Assert.Equal([2028, 2032, 2036], starts);
    }

    [Fact]
    public void LastIncludesOccurrenceOnUntil()
    {
        // Arrange
        var recurrence = new CalendarRecurrence { Frequency = CalendarFrequency.Daily, UntilDate = new DateOnly(2026, 11, 4) };

        // Act
        var starts = recurrence.Enumerate(new DateTime(2026, 11, 2), new DateTime(2026, 11, 4)).ToList();

        // Assert
        Assert.Equal(3, starts.Count);
    }

    [Fact]
    public void ShiftMovesWeekdaysAndOrdinal()
    {
        // Arrange
        var weekly = new CalendarRecurrence { Frequency = CalendarFrequency.Weekly, Days = [DayOfWeek.Sunday, DayOfWeek.Wednesday] };
        var monthly = new CalendarRecurrence { Frequency = CalendarFrequency.Monthly, Days = [DayOfWeek.Tuesday], Ordinal = 2 };
        var daily = new CalendarRecurrence { Frequency = CalendarFrequency.Daily };

        // Act
        var back = weekly.Shift(-1, new DateOnly(2026, 11, 7));
        var next = monthly.Shift(16, new DateOnly(2026, 11, 26));
        var same = daily.Shift(3, new DateOnly(2026, 11, 5));

        // Assert
        Assert.Equal("FREQ=WEEKLY;BYDAY=TU,SA", back.ToString());
        Assert.Equal("FREQ=MONTHLY;BYDAY=4TH", next.ToString());
        Assert.Same(daily, same);
    }
}
