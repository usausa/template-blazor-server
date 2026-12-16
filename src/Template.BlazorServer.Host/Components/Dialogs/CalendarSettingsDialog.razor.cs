namespace Template.BlazorServer.Host.Components.Dialogs;

using Microsoft.AspNetCore.Components;

using MudBlazor;

public sealed partial class CalendarSettingsDialog
{
    private const int NameLength = 20;

    private string? timeZone;

    private string? secondTimeZone;

    private string? secondName;

    private DayOfWeek firstDayOfWeek;

    //--------------------------------------------------------------------------------
    // Parameter
    //--------------------------------------------------------------------------------

    [Parameter]
    public required CalendarDisplaySetting Setting { get; set; }

    [Parameter]
    public required string BrowserTimeZone { get; set; }

    [Parameter]
    public required IReadOnlyList<CalendarZoneOption> Zones { get; set; }

    [CascadingParameter]
    public required IMudDialogInstance MudDialog { get; set; }

    //--------------------------------------------------------------------------------
    // Events
    //--------------------------------------------------------------------------------

    protected override void OnInitialized()
    {
        timeZone = Setting.TimeZone ?? string.Empty;
        secondTimeZone = Setting.SecondTimeZone ?? string.Empty;
        secondName = Setting.SecondName;
        firstDayOfWeek = Setting.FirstDayOfWeek;
    }

    private void OnOkClick()
    {
        var second = String.IsNullOrEmpty(secondTimeZone) ? null : secondTimeZone;
        var name = (second is null) || String.IsNullOrWhiteSpace(secondName) ? null : secondName.Trim();
        MudDialog.Close(DialogResult.Ok(new CalendarDisplaySetting(String.IsNullOrEmpty(timeZone) ? null : timeZone, second, name, firstDayOfWeek)));
    }

    private void OnCancelClick() => MudDialog.Cancel();

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private Task<IEnumerable<string>> SearchTimeZonesAsync(string? value, CancellationToken cancellationToken) =>
        Task.FromResult(Search(TimeZoneLabel(string.Empty), value));

    private Task<IEnumerable<string>> SearchSecondTimeZonesAsync(string? value, CancellationToken cancellationToken) =>
        Task.FromResult(Search(SecondTimeZoneLabel(string.Empty), value));

    private IEnumerable<string> Search(string emptyLabel, string? value)
    {
        var keyword = value?.Trim();
        var empty = String.IsNullOrEmpty(keyword) || emptyLabel.Contains(keyword, StringComparison.OrdinalIgnoreCase);
        var names = CalendarZoneOption.Search(Zones, value);
        return empty ? names.Prepend(string.Empty) : names;
    }

    private string TimeZoneLabel(string? name) =>
        String.IsNullOrEmpty(name) ? $"ブラウザーに合わせる ({BrowserTimeZone})" : CalendarZoneOption.LabelOf(Zones, name);

    private string SecondTimeZoneLabel(string? name) =>
        String.IsNullOrEmpty(name) ? "なし" : CalendarZoneOption.LabelOf(Zones, name);

    private static string DayLabel(DayOfWeek day) => $"{ViewHelper.CalendarDayName(day)}曜日";
}
