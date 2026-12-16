namespace Template.BlazorServer.Host.Components.Dialogs;

public sealed record CalendarDisplaySetting(string? TimeZone, string? SecondTimeZone, string? SecondName, DayOfWeek FirstDayOfWeek);
