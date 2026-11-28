namespace Template.BlazorServer.Components.Dialogs;

using Template.BlazorServer.Domain;
using Template.BlazorServer.Host.Components.Dialogs;

public sealed class CalendarRecurrenceChoicesTests
{
    [Fact]
    public void KindsFollowStartDate()
    {
        // Act
        var second = CalendarRecurrenceChoices.KindsOf(new DateOnly(2026, 11, 10));
        var fourth = CalendarRecurrenceChoices.KindsOf(new DateOnly(2026, 11, 26));
        var fifth = CalendarRecurrenceChoices.KindsOf(new DateOnly(2026, 11, 30));

        // Assert
        Assert.Contains(CalendarRecurrenceKind.MonthlyOrdinal, second);
        Assert.DoesNotContain(CalendarRecurrenceKind.MonthlyLast, second);
        Assert.Contains(CalendarRecurrenceKind.MonthlyOrdinal, fourth);
        Assert.Contains(CalendarRecurrenceKind.MonthlyLast, fourth);
        Assert.DoesNotContain(CalendarRecurrenceKind.MonthlyOrdinal, fifth);
        Assert.Contains(CalendarRecurrenceKind.MonthlyLast, fifth);
    }

    [Fact]
    public void PresetIsCreatedFromStartDate()
    {
        // Arrange
        var start = new DateOnly(2026, 11, 26);

        // Act
        var weekly = CalendarRecurrenceChoices.Create(CalendarRecurrenceKind.Weekly, start);
        var monthly = CalendarRecurrenceChoices.Create(CalendarRecurrenceKind.MonthlyOrdinal, start);
        var none = CalendarRecurrenceChoices.Create(CalendarRecurrenceKind.None, start);

        // Assert
        Assert.Equal("FREQ=WEEKLY;BYDAY=TH", weekly!.ToString());
        Assert.Equal("FREQ=MONTHLY;BYDAY=4TH", monthly!.ToString());
        Assert.Null(none);
    }

    [Fact]
    public void FindReturnsPresetOrCustom()
    {
        // Arrange
        var start = new DateOnly(2026, 11, 26);
        Assert.True(CalendarRecurrence.TryParse("FREQ=WEEKLY;BYDAY=TH", out var weekly));
        Assert.True(CalendarRecurrence.TryParse("FREQ=WEEKLY;BYDAY=MO", out var other));
        Assert.True(CalendarRecurrence.TryParse("FREQ=WEEKLY;BYDAY=TH;COUNT=3", out var counted));

        // Act
        var found = CalendarRecurrenceChoices.Find(weekly, start);
        var otherDay = CalendarRecurrenceChoices.Find(other, start);
        var withEnd = CalendarRecurrenceChoices.Find(counted, start);
        var none = CalendarRecurrenceChoices.Find(null, start);

        // Assert
        Assert.Equal(CalendarRecurrenceKind.Weekly, found);
        Assert.Equal(CalendarRecurrenceKind.Custom, otherDay);
        Assert.Equal(CalendarRecurrenceKind.Custom, withEnd);
        Assert.Equal(CalendarRecurrenceKind.None, none);
    }

    [Fact]
    public void AdjustSwitchesMonthlyKind()
    {
        // Act
        var last = CalendarRecurrenceChoices.Adjust(CalendarRecurrenceKind.MonthlyOrdinal, new DateOnly(2026, 11, 30));
        var ordinal = CalendarRecurrenceChoices.Adjust(CalendarRecurrenceKind.MonthlyLast, new DateOnly(2026, 11, 10));
        var weekly = CalendarRecurrenceChoices.Adjust(CalendarRecurrenceKind.Weekly, new DateOnly(2026, 11, 30));

        // Assert
        Assert.Equal(CalendarRecurrenceKind.MonthlyLast, last);
        Assert.Equal(CalendarRecurrenceKind.MonthlyOrdinal, ordinal);
        Assert.Equal(CalendarRecurrenceKind.Weekly, weekly);
    }
}
