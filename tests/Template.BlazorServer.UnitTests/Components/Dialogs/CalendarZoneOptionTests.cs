namespace Template.BlazorServer.Components.Dialogs;

using Template.BlazorServer.Host.Components.Dialogs;

public sealed class CalendarZoneOptionTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CreateSortsByOffsetAndSkipsUnknownZone()
    {
        // Act
        var list = CalendarZoneOption.Create(["Asia/Tokyo", "America/New_York", "Unknown/Zone", "Asia/Seoul", "Asia/Tokyo"], Now);

        // Assert
        Assert.Equal(["America/New_York", "Asia/Seoul", "Asia/Tokyo"], list.Select(static x => x.Name));
        Assert.Equal("(UTC-05:00) America/New_York", list[0].Label);
    }

    [Fact]
    public void SearchMatchesNameOrOffset()
    {
        // Arrange
        var list = CalendarZoneOption.Create(["Asia/Tokyo", "America/New_York", "UTC"], Now);

        // Act
        var name = CalendarZoneOption.Search(list, "new_york").ToList();
        var offset = CalendarZoneOption.Search(list, "+09").ToList();
        var utc = CalendarZoneOption.Search(list, "utc").ToList();
        var all = CalendarZoneOption.Search(list, " ").ToList();

        // Assert
        Assert.Equal(["America/New_York"], name);
        Assert.Equal(["Asia/Tokyo"], offset);
        Assert.Equal(["UTC"], utc);
        Assert.Equal(3, all.Count);
        Assert.Equal("(UTC+09:00) Asia/Tokyo", CalendarZoneOption.LabelOf(list, "Asia/Tokyo"));
        Assert.Equal("Europe/Paris", CalendarZoneOption.LabelOf(list, "Europe/Paris"));
    }
}
