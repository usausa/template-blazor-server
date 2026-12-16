namespace Template.BlazorServer.Host.Components.Pages;

using BlazorComponents;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

using MudBlazor;

using MusselCalendar;

using Template.BlazorServer.Host.Components.Dialogs;
using Template.BlazorServer.Host.Components.Shared;
using Template.BlazorServer.Infrastructure.Holidays;

public sealed partial class CalendarPage : IAsyncDisposable
{
    private const string ModulePath = "./js/calendar.js";

    private const string ViewKey = "calendar.view";

    private const string HiddenKey = "calendar.hidden";

    private const string HolidayKey = "calendar.holidays";

    private const string ZoneKey = "calendar.zone";

    private const string SecondZoneKey = "calendar.secondZone";

    private const string SecondNameKey = "calendar.secondName";

    private const string FirstDayKey = "calendar.firstDay";

    private const string HiddenValue = "hidden";

    private const string HolidayIdPrefix = "holiday:";

    private const string UtcZone = "UTC";

    private const string Untitled = "(タイトルなし)";

    private const int DayCount = 4;

    private const int MiniMonthDays = 42;

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);

    private static readonly CalendarDayMark DayOff = new() { Off = true };

    private readonly Dictionary<string, CalendarOccurrence> events = new(StringComparer.Ordinal);

    private readonly HashSet<long> hidden = [];

    private readonly Dictionary<DateOnly, CalendarDayMark> holidayMarks = new();

    private ScriptModule? module;

    private RefreshTimer? refreshTimer;

    private TimeZoneInfo browserZone = TimeZoneInfo.Local;

    private TimeZoneInfo zone = TimeZoneInfo.Local;

    private CalendarDisplaySetting setting = new(null, null, null, CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek);

    private IReadOnlyList<CalendarZoneOption> zones = [];

    private ZoneTimeProvider clock = default!;

    private List<CalendarEntity> calendars = [];

    private List<CalendarItem> items = [];

    private IReadOnlyList<Holiday> holidays = [];

    private bool holidayVisible = true;

    private CalendarViewKind view = CalendarViewKind.Week;

    private DateOnly date;

    private DateOnly miniMonth;

    private bool ready;

    private bool dialogOpen;

    private CalendarSelectEventArgs? draft;

    private string draftTitle = string.Empty;

    private long draftCalendarId;

    private CalendarItemEventArgs? selected;

    private CalendarMoreEventArgs? more;

    //--------------------------------------------------------------------------------
    // Property
    //--------------------------------------------------------------------------------

    [Inject]
    public required IJSRuntime JSRuntime { get; set; }

    [Inject]
    public required TimeProvider TimeProvider { get; set; }

    [Inject]
    public required RefreshTimerFactory RefreshTimerFactory { get; set; }

    [Inject]
    public required CalendarService CalendarService { get; set; }

    [Inject]
    public required CalendarChangeNotifier CalendarChangeNotifier { get; set; }

    [Inject]
    public required IHolidayProvider HolidayProvider { get; set; }

    [Inject]
    public required IDialogService DialogService { get; set; }

    [Inject]
    public required ISnackbar Snackbar { get; set; }

    private DayOfWeek FirstDayOfWeek => setting.FirstDayOfWeek;

    private CalendarRange Range => CalendarRange.Of(view, date, FirstDayOfWeek, DayCount);

    private bool KeysDisabled => !ready || dialogOpen;

    private bool HasPopup => (draft is not null) || (selected is not null) || (more is not null);

    private CalendarOccurrence? SelectedOccurrence =>
        (selected is not null) && events.TryGetValue(selected.Item.Id, out var occurrence) ? occurrence : null;

    private CalendarItemEventArgs? SelectedHoliday => (selected is not null) && IsHoliday(selected.Item) ? selected : null;

    private string DisplayZoneName => CalendarTime.ZoneName(zone);

    private DateTime RangeStartAt => CalendarTime.ToUtc(Range.StartTime, zone);

    private TimeZoneInfo? SecondZone =>
        (setting.SecondTimeZone is { } name) && TimeZoneInfo.TryFindSystemTimeZoneById(name, out var second) ? second : null;

    private TimeSpan? SecondaryOffset => SecondZone is { } second ? second.GetUtcOffset(RangeStartAt) - zone.GetUtcOffset(RangeStartAt) : null;

    private string? PrimaryZoneText => SecondZone is null ? null : ViewHelper.CalendarOffsetText(zone.GetUtcOffset(RangeStartAt));

    private string? SecondaryZoneText =>
        SecondZone is { } second ? setting.SecondName ?? ViewHelper.CalendarOffsetText(second.GetUtcOffset(RangeStartAt)) : null;

    private string Title
    {
        get
        {
            var culture = CultureInfo.CurrentCulture;
            if (view == CalendarViewKind.Day)
            {
                return date.ToString("yyyy年M月d日 (ddd)", culture);
            }

            if (view == CalendarViewKind.Month)
            {
                return date.ToString("yyyy年M月", culture);
            }

            if (view == CalendarViewKind.Year)
            {
                return date.ToString("yyyy年", culture);
            }

            var range = Range;
            var first = range.Start;
            var last = range.End.AddDays(-1);
            if (view == CalendarViewKind.Schedule)
            {
                return $"{first.ToString("yyyy年M月d日", culture)} – {last.ToString(first.Year == last.Year ? "M月d日" : "yyyy年M月d日", culture)}";
            }

            if (first.Month == last.Month)
            {
                return first.ToString("yyyy年M月", culture);
            }

            return $"{first.ToString("yyyy年M月", culture)} – {last.ToString(first.Year == last.Year ? "M月" : "yyyy年M月", culture)}";
        }
    }

    //--------------------------------------------------------------------------------
    // Initialize
    //--------------------------------------------------------------------------------

    protected override void OnInitialized()
    {
        clock = new ZoneTimeProvider(TimeProvider, zone);
        date = Today();
        refreshTimer = RefreshTimerFactory.Create(RefreshInterval, RefreshAsync);
        CalendarChangeNotifier.Changed += OnCalendarChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        module = new ScriptModule(JSRuntime, ModulePath);
        browserZone = CalendarTime.FindZone(await module.InvokeAsync<string?>("timeZone"));
        setting = new CalendarDisplaySetting(await LoadSettingAsync(ZoneKey), await LoadSettingAsync(SecondZoneKey), await LoadSettingAsync(SecondNameKey), RequestHelper.Parse(await LoadSettingAsync(FirstDayKey), setting.FirstDayOfWeek));
        ApplyZone();
        var names = await module.InvokeAsync<string[]>("timeZones");
        zones = CalendarZoneOption.Create(names.Append(CalendarTime.ZoneName(browserZone)).Append(UtcZone), TimeProvider.GetUtcNow().UtcDateTime);
        date = Today();
        view = RequestHelper.Parse(await module.InvokeAsync<string?>("load", ViewKey), CalendarViewKind.Week);
        foreach (var value in (await module.InvokeAsync<string?>("load", HiddenKey) ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                hidden.Add(id);
            }
        }

        holidayVisible = await LoadSettingAsync(HolidayKey) != HiddenValue;
        miniMonth = new DateOnly(date.Year, date.Month, 1);
        await LoadAsync();
        ready = true;
        StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        if (module is not null)
        {
            await module.DisposeAsync();
        }

        Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CalendarChangeNotifier.Changed -= OnCalendarChanged;
            refreshTimer?.Dispose();
            refreshTimer = null;
        }

        base.Dispose(disposing);
    }

    //--------------------------------------------------------------------------------
    // Event
    //--------------------------------------------------------------------------------

    private void OnCalendarChanged(object? sender, EventArgs e) => refreshTimer?.Request();

    private Task RefreshAsync() =>
        InvokeAsync(async () =>
        {
            if (!ready)
            {
                return;
            }

            await LoadAsync();
            StateHasChanged();
        });

    //--------------------------------------------------------------------------------
    // Navigation
    //--------------------------------------------------------------------------------

    private async Task ChangeViewAsync(CalendarViewKind value)
    {
        Close();
        view = value;
        await SaveAsync(ViewKey, view.ToString());
        await LoadAsync();
    }

    private Task GoTodayAsync()
    {
        Close();
        date = Today();
        return LoadAsync();
    }

    private Task MoveAsync(int direction)
    {
        Close();
        date = CalendarRange.Move(view, date, direction, DayCount);
        return LoadAsync();
    }

    private Task ChangeDateAsync(DateOnly value)
    {
        Close();
        date = value;
        return LoadAsync();
    }

    private async Task OnMonthChangedAsync(DateOnly value)
    {
        miniMonth = value;
        await LoadHolidaysAsync();
        UpdateItems();
    }

    private Task OnDayClickedAsync(DateOnly day)
    {
        date = day;
        return ChangeViewAsync(CalendarViewKind.Day);
    }

    //--------------------------------------------------------------------------------
    // Calendar
    //--------------------------------------------------------------------------------

    private bool IsVisible(CalendarEntity calendar) => !hidden.Contains(calendar.Id);

    private async Task OpenSettingsAsync()
    {
        Close();
        var edited = await ShowDialogAsync(() => DialogService.ShowCalendarSettingsDialog(setting, CalendarTime.ZoneName(browserZone), zones));
        if (edited is null)
        {
            return;
        }

        setting = edited;
        await SaveAsync(ZoneKey, setting.TimeZone ?? string.Empty);
        await SaveAsync(SecondZoneKey, setting.SecondTimeZone ?? string.Empty);
        await SaveAsync(SecondNameKey, setting.SecondName ?? string.Empty);
        await SaveAsync(FirstDayKey, setting.FirstDayOfWeek.ToString());
        ApplyZone();
        await LoadAsync();
    }

    private async Task SetVisibleAsync(CalendarEntity calendar, bool visible)
    {
        if (visible)
        {
            hidden.Remove(calendar.Id);
        }
        else
        {
            hidden.Add(calendar.Id);
        }

        await SaveHiddenAsync();
        UpdateItems();
    }

    private async Task SetHolidayVisibleAsync(bool visible)
    {
        holidayVisible = visible;
        await SaveAsync(HolidayKey, visible ? string.Empty : HiddenValue);
        UpdateItems();
    }

    private Task AddCalendarAsync() =>
        RunAsync(async () =>
        {
            var entity = await ShowDialogAsync(() => DialogService.ShowCalendarEditDialog("カレンダーの追加", null));
            if (entity is null)
            {
                return;
            }

            var status = await CalendarService.InsertCalendarAsync(entity);
            if (status == CalendarWriteStatus.Success)
            {
                Snackbar.AddSuccess("追加しました。");
            }
            else
            {
                Snackbar.AddError(ErrorMessage(status));
            }

            await LoadAsync();
        });

    private Task EditCalendarAsync(CalendarEntity calendar) =>
        RunAsync(async () =>
        {
            var edited = await ShowDialogAsync(() => DialogService.ShowCalendarEditDialog("カレンダーの編集", calendar));
            if (edited is null)
            {
                return;
            }

            var result = await CalendarService.UpdateCalendarAsync(calendar.Id, edited.Name, edited.Color, calendar.Version);
            if (result.Status == CalendarWriteStatus.Success)
            {
                Snackbar.AddSuccess("更新しました。");
            }
            else
            {
                Snackbar.AddError(ErrorMessage(result.Status));
            }

            await LoadAsync();
        });

    private Task DeleteCalendarAsync(CalendarEntity calendar) =>
        RunAsync(async () =>
        {
            if (!await ShowDialogAsync(() => DialogService.ShowConfirm("カレンダーの削除", $"{calendar.Name} と予定を削除してよろしいですか？")))
            {
                return;
            }

            var status = await CalendarService.DeleteCalendarAsync(calendar.Id);
            if (status == CalendarWriteStatus.Success)
            {
                Snackbar.AddSuccess("削除しました。");
            }
            else
            {
                Snackbar.AddError(ErrorMessage(status));
            }

            if (hidden.Remove(calendar.Id))
            {
                await SaveHiddenAsync();
            }

            await LoadAsync();
        });

    //--------------------------------------------------------------------------------
    // Event of calendar
    //--------------------------------------------------------------------------------

    private void OnRangeSelected(CalendarSelectEventArgs e)
    {
        Close();
        draft = e;
        draftTitle = string.Empty;
        draftCalendarId = DefaultCalendarId();
    }

    private Task OnDraftKeyDownAsync(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
        {
            return SaveDraftAsync();
        }

        if (e.Key == "Escape")
        {
            Close();
        }

        return Task.CompletedTask;
    }

    private Task SaveDraftAsync() =>
        RunAsync(() =>
        {
            if (draft is null)
            {
                return Task.CompletedTask;
            }

            var title = String.IsNullOrWhiteSpace(draftTitle) ? Untitled : draftTitle.Trim();
            var input = new CalendarEventInput(title, draftCalendarId, draft.Start, draft.End, draft.AllDay, null, null, null, null);
            Close();
            return InsertAsync(input);
        });

    private Task MoreOptionsAsync() =>
        RunAsync(() =>
        {
            if (draft is null)
            {
                return Task.CompletedTask;
            }

            var input = new CalendarEventInput(draftTitle.Trim(), draftCalendarId, draft.Start, draft.End, draft.AllDay, null, null, null, null);
            Close();
            return CreateAsync(input);
        });

    private Task CreateAsync() =>
        RunAsync(() =>
        {
            Close();
            var now = clock.GetLocalNow().DateTime;
            var start = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Unspecified).AddHours(1);
            return CreateAsync(new CalendarEventInput(string.Empty, DefaultCalendarId(), start, start.AddHours(1), false, null, null, null, null));
        });

    private async Task CreateAsync(CalendarEventInput input)
    {
        var edited = await ShowDialogAsync(() => DialogService.ShowCalendarEventDialog("予定の作成", input, calendars, DisplayZoneName, zones, FirstDayOfWeek));
        if (edited is not null)
        {
            await InsertAsync(edited);
        }
    }

    private async Task InsertAsync(CalendarEventInput input)
    {
        var status = await CalendarService.InsertEventAsync(ToEntity(input, 0));
        if (status == CalendarWriteStatus.Success)
        {
            Snackbar.AddSuccess("予定を作成しました。");
        }
        else
        {
            Snackbar.AddError(ErrorMessage(status));
        }

        await LoadAsync();
    }

    private void OnItemClicked(CalendarItemEventArgs e)
    {
        Close();
        selected = e;
    }

    private Task EditSelectedAsync() =>
        RunAsync(async () =>
        {
            if ((selected is null) || (SelectedOccurrence is not { } occurrence))
            {
                return;
            }

            Close();
            var eventZone = ZoneOf(occurrence);
            var start = CalendarTime.ToLocal(occurrence.StartAt, occurrence.AllDay, eventZone);
            var end = CalendarTime.ToLocal(occurrence.EndAt, occurrence.AllDay, eventZone);
            var input = new CalendarEventInput(occurrence.Title, occurrence.CalendarId, start, end, occurrence.AllDay, occurrence.Description, occurrence.Color, occurrence.Recurrence, occurrence.TimeZone);
            var edited = await ShowDialogAsync(() => DialogService.ShowCalendarEventDialog("予定の編集", input, calendars, DisplayZoneName, zones, FirstDayOfWeek));
            if (edited is null)
            {
                return;
            }

            CalendarEditScope? scope = null;
            if (occurrence.OriginalStartAt.HasValue)
            {
                var allowThis = CalendarSeries.IsSameRule(occurrence.Recurrence, edited.Recurrence) &&
                    (edited.CalendarId == occurrence.CalendarId) &&
                    !CalendarSeries.IsZoneChanged(occurrence.TimeZone, edited.TimeZone);
                scope = await ShowDialogAsync(() => DialogService.ShowCalendarScopeDialog("繰り返しの予定の変更", allowThis));
                if (scope is null)
                {
                    return;
                }
            }

            var result = await CalendarService.UpdateEventAsync(ToEntity(edited, occurrence.Id), occurrence.Version, scope, occurrence.OriginalStartAt);
            if (result.Status == CalendarWriteStatus.Success)
            {
                Snackbar.AddSuccess("更新しました。");
            }
            else
            {
                Snackbar.AddError(ErrorMessage(result.Status));
            }

            await LoadAsync();
        });

    private Task DeleteSelectedAsync() =>
        RunAsync(async () =>
        {
            if (SelectedOccurrence is not { } occurrence)
            {
                return;
            }

            Close();
            CalendarWriteStatus status;
            if (occurrence.OriginalStartAt is { } original)
            {
                var scope = await ShowDialogAsync(() => DialogService.ShowCalendarScopeDialog("繰り返しの予定の削除", true));
                if (scope is null)
                {
                    return;
                }

                status = await CalendarService.DeleteEventAsync(occurrence.Id, scope, original, occurrence.Version);
            }
            else
            {
                if (!await ShowDialogAsync(() => DialogService.ShowConfirm("予定の削除", $"{occurrence.Title} を削除してよろしいですか？")))
                {
                    return;
                }

                status = await CalendarService.DeleteEventAsync(occurrence.Id);
            }

            if (status == CalendarWriteStatus.Success)
            {
                Snackbar.AddSuccess("削除しました。");
            }
            else
            {
                Snackbar.AddError(ErrorMessage(status));
            }

            await LoadAsync();
        });

    private async Task OnItemChangedAsync(CalendarItemChangeEventArgs e)
    {
        if (!events.TryGetValue(e.Item.Id, out var occurrence))
        {
            return;
        }

        var changed = new CalendarEventEntity
        {
            Id = occurrence.Id,
            CalendarId = occurrence.CalendarId,
            Color = occurrence.Color,
            Title = occurrence.Title,
            StartAt = CalendarTime.ToStore(e.Start, e.AllDay, zone),
            EndAt = CalendarTime.ToStore(e.End, e.AllDay, zone),
            AllDay = e.AllDay,
            Description = occurrence.Description,
            Recurrence = occurrence.Recurrence,
            TimeZone = e.AllDay ? null : occurrence.TimeZone ?? DisplayZoneName
        };
        if (occurrence.OriginalStartAt is { } original)
        {
            var scope = await ShowDialogAsync(() => DialogService.ShowCalendarScopeDialog("繰り返しの予定の変更", true));
            if (scope is null)
            {
                return;
            }

            var updated = await CalendarService.UpdateEventAsync(changed, occurrence.Version, scope, original);
            if (updated.Status != CalendarWriteStatus.Success)
            {
                Snackbar.AddError(ErrorMessage(updated.Status));
            }

            await LoadAsync();
            return;
        }

        var result = await CalendarService.UpdateEventAsync(changed, occurrence.Version);
        if (result.Status == CalendarWriteStatus.Success)
        {
            events[e.Item.Id] = occurrence with { StartAt = changed.StartAt, EndAt = changed.EndAt, AllDay = changed.AllDay, Version = result.Version };
            e.Item.Start = e.Start;
            e.Item.End = e.End;
            e.Item.AllDay = e.AllDay;
            return;
        }

        Snackbar.AddError(ErrorMessage(result.Status));
        await LoadAsync();
    }

    private void OnMoreClicked(CalendarMoreEventArgs e)
    {
        Close();
        more = e;
    }

    private void OpenFromMore(CalendarItem item)
    {
        var anchor = more?.Anchor ?? default;
        Close();
        selected = new CalendarItemEventArgs(item, anchor);
    }

    private void Close()
    {
        draft = null;
        selected = null;
        more = null;
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private long DefaultCalendarId() =>
        (calendars.FirstOrDefault(x => !hidden.Contains(x.Id)) ?? calendars.FirstOrDefault())?.Id ?? 0;

    private async Task LoadAsync()
    {
        calendars = await CalendarService.QueryCalendarListAsync();
        var range = Range;
        var list = await CalendarService.QueryEventListAsync(CalendarTime.ToUtc(range.StartTime, zone), CalendarTime.ToUtc(range.EndTime, zone), range.Start, range.End);
        events.Clear();
        foreach (var occurrence in list)
        {
            events[ItemId(occurrence)] = occurrence;
        }

        await LoadHolidaysAsync();
        UpdateItems();
    }

    private async Task LoadHolidaysAsync()
    {
        var range = Range;
        var start = CalendarRange.StartOfWeek(miniMonth, FirstDayOfWeek);
        var end = start.AddDays(MiniMonthDays);
        holidays = await HolidayProvider.QueryAsync(range.Start < start ? range.Start : start, range.End > end ? range.End : end);
        holidayMarks.Clear();
        foreach (var holiday in holidays)
        {
            holidayMarks[holiday.Date] = new CalendarDayMark { Label = holiday.Name, Off = true, Color = CalendarColors.Red };
        }
    }

    private void UpdateItems()
    {
        var colors = calendars.ToDictionary(static x => x.Id, static x => x.Color);
        items = (holidayVisible ? holidays : [])
            .Select(HolidayItem)
            .Concat(events.Values
                .Where(x => colors.ContainsKey(x.CalendarId) && !hidden.Contains(x.CalendarId))
                .Select(x => ToItem(x, colors[x.CalendarId])))
            .ToList();
    }

    private CalendarItem ToItem(CalendarOccurrence occurrence, string color) =>
        new()
        {
            Id = ItemId(occurrence),
            Title = occurrence.Title,
            Start = CalendarTime.ToLocal(occurrence.StartAt, occurrence.AllDay, zone),
            End = CalendarTime.ToLocal(occurrence.EndAt, occurrence.AllDay, zone),
            AllDay = occurrence.AllDay,
            Color = occurrence.Color ?? color
        };

    private CalendarEventEntity ToEntity(CalendarEventInput input, long id)
    {
        var timeZone = input.AllDay ? null : input.TimeZone ?? DisplayZoneName;
        var inputZone = timeZone is null ? zone : CalendarTime.FindZone(timeZone);
        return new CalendarEventEntity
        {
            Id = id,
            CalendarId = input.CalendarId,
            Color = input.Color,
            Title = input.Title,
            StartAt = CalendarTime.ToStore(input.Start, input.AllDay, inputZone),
            EndAt = CalendarTime.ToStore(input.End, input.AllDay, inputZone),
            AllDay = input.AllDay,
            Description = input.Description,
            Recurrence = input.Recurrence,
            TimeZone = timeZone
        };
    }

    private void ApplyZone()
    {
        zone = (setting.TimeZone is { } name) && TimeZoneInfo.TryFindSystemTimeZoneById(name, out var display) ? display : browserZone;
        clock = new ZoneTimeProvider(TimeProvider, zone);
    }

    private async Task<string?> LoadSettingAsync(string key)
    {
        var value = module is null ? null : await module.InvokeAsync<string?>("load", key);
        return String.IsNullOrEmpty(value) ? null : value;
    }

    private async Task<T> ShowDialogAsync<T>(Func<ValueTask<T>> show)
    {
        dialogOpen = true;
        try
        {
            return await show();
        }
        finally
        {
            dialogOpen = false;
        }
    }

    private async Task SaveAsync(string key, string value)
    {
        if (module is not null)
        {
            await module.InvokeVoidAsync("save", key, value);
        }
    }

    private Task SaveHiddenAsync() =>
        SaveAsync(HiddenKey, String.Join(',', hidden.Order().Select(static x => x.ToString(CultureInfo.InvariantCulture))));

    private string CalendarName(long id) => calendars.FirstOrDefault(x => x.Id == id)?.Name ?? string.Empty;

    private string CalendarColor(long id) => calendars.FirstOrDefault(x => x.Id == id)?.Color ?? CalendarColors.Blue;

    private string EventColor(CalendarOccurrence occurrence) => occurrence.Color ?? CalendarColor(occurrence.CalendarId);

    private TimeZoneInfo ZoneOf(CalendarOccurrence occurrence) => occurrence.TimeZone is null ? zone : CalendarTime.FindZone(occurrence.TimeZone);

    private CalendarDayMark? MarkOf(DateOnly day)
    {
        if (holidayVisible && holidayMarks.TryGetValue(day, out var mark))
        {
            return mark;
        }

        return day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? DayOff : null;
    }

    private string? EventZoneText(CalendarOccurrence occurrence)
    {
        if (occurrence.AllDay || (occurrence.TimeZone is null) || String.Equals(occurrence.TimeZone, DisplayZoneName, StringComparison.Ordinal))
        {
            return null;
        }

        var eventZone = CalendarTime.FindZone(occurrence.TimeZone);
        var text = RangeText(CalendarTime.ToLocal(occurrence.StartAt, false, eventZone), CalendarTime.ToLocal(occurrence.EndAt, false, eventZone), false);
        return $"{text} ({occurrence.TimeZone})";
    }

    private string RecurrenceText(CalendarOccurrence occurrence)
    {
        if (!CalendarRecurrence.TryParse(occurrence.Recurrence, out var recurrence) || (occurrence.OriginalStartAt is not { } original))
        {
            return string.Empty;
        }

        var seriesZone = ZoneOf(occurrence);
        var reference = DateOnly.FromDateTime(CalendarTime.ToLocal(original, occurrence.TimeZone is null, seriesZone));
        return ViewHelper.CalendarRecurrenceText(recurrence, reference, seriesZone, FirstDayOfWeek);
    }

    private static string ItemId(CalendarOccurrence occurrence) =>
        occurrence.OriginalStartAt is { } original
            ? String.Create(CultureInfo.InvariantCulture, $"{occurrence.Id}:{original.Ticks}")
            : occurrence.Id.ToString(CultureInfo.InvariantCulture);

    private static bool IsHoliday(CalendarItem item) => item.Id.StartsWith(HolidayIdPrefix, StringComparison.Ordinal);

    private static CalendarItem HolidayItem(Holiday holiday) =>
        new()
        {
            Id = String.Create(CultureInfo.InvariantCulture, $"{HolidayIdPrefix}{holiday.Date:yyyy-MM-dd}"),
            Title = holiday.Name,
            Start = holiday.Date.ToDateTime(TimeOnly.MinValue),
            End = holiday.Date.AddDays(1).ToDateTime(TimeOnly.MinValue),
            AllDay = true,
            Color = CalendarColors.Red,
            ReadOnly = true
        };

    private static string ErrorMessage(CalendarWriteStatus status) =>
        status switch
        {
            CalendarWriteStatus.NotFound => "対象が存在しません。",
            CalendarWriteStatus.Duplicate => "名前が重複しています。",
            CalendarWriteStatus.VersionMismatch => "ほかで更新されています。",
            CalendarWriteStatus.InvalidRecurrence => "繰り返しの指定が正しくありません。",
            CalendarWriteStatus.InvalidTimeZone => "タイムゾーンが正しくありません。",
            CalendarWriteStatus.InvalidScope => "この予定だけでは変更できません。",
            _ => "カレンダーが存在しません。"
        };

    private static string PopupStyle(CalendarAnchor anchor)
    {
        var left = anchor.Left + anchor.Width + 8;
        return String.Create(CultureInfo.InvariantCulture, $"left: clamp(8px, {left:0}px, calc(100vw - 336px)); top: clamp(8px, {anchor.Top:0}px, calc(100vh - 320px));");
    }

    private static string RangeText(DateTime start, DateTime end, bool allDay)
    {
        var culture = CultureInfo.CurrentCulture;
        if (allDay)
        {
            var last = end.AddDays(-1);
            return last.Date == start.Date
                ? start.ToString("M月d日 (ddd)", culture)
                : $"{start.ToString("M月d日 (ddd)", culture)} – {last.ToString("M月d日 (ddd)", culture)}";
        }

        return (start.Date == end.Date) || (end == start.Date.AddDays(1))
            ? $"{start.ToString("M月d日 (ddd)", culture)} {start.ToString("H:mm", culture)} – {end.ToString("H:mm", culture)}"
            : $"{start.ToString("M月d日 (ddd) H:mm", culture)} – {end.ToString("M月d日 (ddd) H:mm", culture)}";
    }

    //--------------------------------------------------------------------------------
    // View
    //--------------------------------------------------------------------------------

    private sealed class ZoneTimeProvider : TimeProvider
    {
        private readonly TimeProvider inner;

        public ZoneTimeProvider(TimeProvider inner, TimeZoneInfo zone)
        {
            this.inner = inner;
            LocalTimeZone = zone;
        }

        public override TimeZoneInfo LocalTimeZone { get; }

        public override long TimestampFrequency => inner.TimestampFrequency;

        public override DateTimeOffset GetUtcNow() => inner.GetUtcNow();

        public override long GetTimestamp() => inner.GetTimestamp();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            inner.CreateTimer(callback, state, dueTime, period);
    }
}
