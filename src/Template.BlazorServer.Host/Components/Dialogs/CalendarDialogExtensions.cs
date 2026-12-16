namespace Template.BlazorServer.Host.Components.Dialogs;

using MudBlazor;

public static class CalendarDialogExtensions
{
    public static async ValueTask<CalendarEventInput?> ShowCalendarEventDialog(this IDialogService dialog, string title, CalendarEventInput input, IReadOnlyList<CalendarEntity> calendars, string displayTimeZone, IReadOnlyList<CalendarZoneOption> zones, DayOfWeek firstDayOfWeek)
    {
        var reference = await dialog.ShowAsync<CalendarEventDialog>(
            string.Empty,
            new DialogParameters
            {
                { nameof(CalendarEventDialog.Title), title },
                { nameof(CalendarEventDialog.Input), input },
                { nameof(CalendarEventDialog.Calendars), calendars },
                { nameof(CalendarEventDialog.DisplayTimeZone), displayTimeZone },
                { nameof(CalendarEventDialog.Zones), zones },
                { nameof(CalendarEventDialog.FirstDayOfWeek), firstDayOfWeek }
            });
        var result = await reference.Result;
        return (result is { Canceled: false }) ? (CalendarEventInput)result.Data! : null;
    }

    public static async ValueTask<CalendarRecurrence?> ShowCalendarRecurrenceDialog(this IDialogService dialog, CalendarRecurrence? recurrence, DateOnly start, bool allDay, TimeZoneInfo zone, DayOfWeek firstDayOfWeek)
    {
        var reference = await dialog.ShowAsync<CalendarRecurrenceDialog>(
            string.Empty,
            new DialogParameters
            {
                { nameof(CalendarRecurrenceDialog.Recurrence), recurrence },
                { nameof(CalendarRecurrenceDialog.Start), start },
                { nameof(CalendarRecurrenceDialog.AllDay), allDay },
                { nameof(CalendarRecurrenceDialog.Zone), zone },
                { nameof(CalendarRecurrenceDialog.FirstDayOfWeek), firstDayOfWeek }
            });
        var result = await reference.Result;
        return (result is { Canceled: false }) ? (CalendarRecurrence)result.Data! : null;
    }

    public static async ValueTask<CalendarEditScope?> ShowCalendarScopeDialog(this IDialogService dialog, string title, bool allowThis)
    {
        var reference = await dialog.ShowAsync<CalendarScopeDialog>(
            string.Empty,
            new DialogParameters
            {
                { nameof(CalendarScopeDialog.Title), title },
                { nameof(CalendarScopeDialog.AllowThis), allowThis }
            });
        var result = await reference.Result;
        return (result is { Canceled: false }) ? (CalendarEditScope)result.Data! : null;
    }

    public static async ValueTask<CalendarDisplaySetting?> ShowCalendarSettingsDialog(this IDialogService dialog, CalendarDisplaySetting setting, string browserTimeZone, IReadOnlyList<CalendarZoneOption> zones)
    {
        var reference = await dialog.ShowAsync<CalendarSettingsDialog>(
            string.Empty,
            new DialogParameters
            {
                { nameof(CalendarSettingsDialog.Setting), setting },
                { nameof(CalendarSettingsDialog.BrowserTimeZone), browserTimeZone },
                { nameof(CalendarSettingsDialog.Zones), zones }
            },
            new DialogOptions
            {
                MaxWidth = MaxWidth.ExtraSmall,
                FullWidth = true
            });
        var result = await reference.Result;
        return (result is { Canceled: false }) ? (CalendarDisplaySetting)result.Data! : null;
    }

    public static async ValueTask<CalendarEntity?> ShowCalendarEditDialog(this IDialogService dialog, string title, CalendarEntity? entity)
    {
        var reference = await dialog.ShowAsync<CalendarEditDialog>(
            string.Empty,
            new DialogParameters
            {
                { nameof(CalendarEditDialog.Title), title },
                { nameof(CalendarEditDialog.Entity), entity }
            });
        var result = await reference.Result;
        return (result is { Canceled: false }) ? (CalendarEntity)result.Data! : null;
    }
}
