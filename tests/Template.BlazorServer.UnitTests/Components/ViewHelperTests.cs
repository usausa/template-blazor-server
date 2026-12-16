namespace Template.BlazorServer.Components;

using Template.BlazorServer.Domain;
using Template.BlazorServer.Host.Components;

public sealed class ViewHelperTests
{
    private static readonly TimeZoneInfo Tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");

    private static readonly DateOnly Reference = new(2026, 11, 27);

    [Theory]
    [InlineData("FREQ=DAILY", "毎日")]
    [InlineData("FREQ=DAILY;INTERVAL=2", "2 日ごと")]
    [InlineData("FREQ=WEEKLY;BYDAY=FR", "毎週 金曜日")]
    [InlineData("FREQ=WEEKLY;INTERVAL=2;BYDAY=MO,WE", "2 週間ごと 月・水曜日")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR", "毎週平日 (月〜金)")]
    [InlineData("FREQ=MONTHLY", "毎月 27日")]
    [InlineData("FREQ=MONTHLY;INTERVAL=3;BYDAY=4FR", "3 か月ごと 第 4 金曜日")]
    [InlineData("FREQ=MONTHLY;BYDAY=-1FR", "毎月 最終 金曜日")]
    [InlineData("FREQ=YEARLY", "毎年 11月27日")]
    [InlineData("FREQ=DAILY;COUNT=10", "毎日、10 回")]
    [InlineData("FREQ=DAILY;UNTIL=20270331", "毎日、2027年3月31日まで")]
    [InlineData("FREQ=DAILY;UNTIL=20270331T145959Z", "毎日、2027年3月31日まで")]
    public void RecurrenceTextDescribesRule(string value, string expected)
    {
        // Arrange
        Assert.True(CalendarRecurrence.TryParse(value, out var recurrence));

        // Act
        var text = ViewHelper.CalendarRecurrenceText(recurrence, Reference, Tokyo, DayOfWeek.Sunday);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData(DayOfWeek.Sunday, "毎週 日・月曜日")]
    [InlineData(DayOfWeek.Monday, "毎週 月・日曜日")]
    public void RecurrenceTextOrdersDaysFromFirstDay(DayOfWeek firstDayOfWeek, string expected)
    {
        // Arrange
        Assert.True(CalendarRecurrence.TryParse("FREQ=WEEKLY;BYDAY=MO,SU", out var recurrence));

        // Act
        var text = ViewHelper.CalendarRecurrenceText(recurrence, Reference, Tokyo, firstDayOfWeek);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData(9, 0, "UTC+9")]
    [InlineData(-3, -30, "UTC-3:30")]
    [InlineData(5, 45, "UTC+5:45")]
    [InlineData(0, 0, "UTC+0")]
    public void OffsetTextShowsHours(int hours, int minutes, string expected)
    {
        // Act
        var text = ViewHelper.CalendarOffsetText(new TimeSpan(hours, minutes, 0));

        // Assert
        Assert.Equal(expected, text);
    }

    [Fact]
    public void ZoneLabelShowsPaddedOffset()
    {
        // Act
        var tokyo = ViewHelper.CalendarZoneLabel("Asia/Tokyo", TimeSpan.FromHours(9));
        var newfoundland = ViewHelper.CalendarZoneLabel("America/St_Johns", new TimeSpan(-3, -30, 0));

        // Assert
        Assert.Equal("(UTC+09:00) Asia/Tokyo", tokyo);
        Assert.Equal("(UTC-03:30) America/St_Johns", newfoundland);
    }

    [Fact]
    public void WeekStartsFromGivenDay()
    {
        // Act
        var week = ViewHelper.CalendarWeek(DayOfWeek.Monday);

        // Assert
        Assert.Equal(DayOfWeek.Monday, week[0]);
        Assert.Equal(DayOfWeek.Sunday, week[6]);
        Assert.Equal("月", ViewHelper.CalendarDayName(week[0]));
    }

    [Theory]
    [InlineData(null, "(未入力)")]
    [InlineData("", "(未入力)")]
    [InlineData("Sample", "Sample")]
    public void WizardSummaryTextShowsNotEntered(string? value, string expected)
    {
        // Act
        var text = ViewHelper.WizardSummaryText(value);

        // Assert
        Assert.Equal(expected, text);
    }
}
