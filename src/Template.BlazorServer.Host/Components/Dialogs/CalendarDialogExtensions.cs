namespace Template.BlazorServer.Host.Components.Dialogs;

using MudBlazor;

public static class CalendarDialogExtensions
{
    public static async ValueTask<CalendarEventInput?> ShowCalendarEventDialog(this IDialogService dialog, string title, CalendarEventInput input, IReadOnlyList<CalendarEntity> calendars, TimeZoneInfo zone)
    {
        var reference = await dialog.ShowAsync<CalendarEventDialog>(
            string.Empty,
            new DialogParameters
            {
                { nameof(CalendarEventDialog.Title), title },
                { nameof(CalendarEventDialog.Input), input },
                { nameof(CalendarEventDialog.Calendars), calendars },
                { nameof(CalendarEventDialog.Zone), zone }
            });
        var result = await reference.Result;
        return (result is { Canceled: false }) ? (CalendarEventInput)result.Data! : null;
    }

    public static async ValueTask<CalendarRecurrence?> ShowCalendarRecurrenceDialog(this IDialogService dialog, CalendarRecurrence? recurrence, DateOnly start, bool allDay, TimeZoneInfo zone)
    {
        var reference = await dialog.ShowAsync<CalendarRecurrenceDialog>(
            string.Empty,
            new DialogParameters
            {
                { nameof(CalendarRecurrenceDialog.Recurrence), recurrence },
                { nameof(CalendarRecurrenceDialog.Start), start },
                { nameof(CalendarRecurrenceDialog.AllDay), allDay },
                { nameof(CalendarRecurrenceDialog.Zone), zone }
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
