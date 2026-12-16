namespace Template.BlazorServer.Host.Components;

public static class ViewHelper
{
    private static readonly Dictionary<string, string> CalendarColorNames = new(StringComparer.Ordinal)
    {
        [CalendarColors.Blue] = "青",
        [CalendarColors.Green] = "緑",
        [CalendarColors.Red] = "赤",
        [CalendarColors.Orange] = "橙",
        [CalendarColors.Yellow] = "黄",
        [CalendarColors.Purple] = "紫"
    };

    private static readonly string[] CalendarDayNames = ["日", "月", "火", "水", "木", "金", "土"];

    private static readonly DayOfWeek[] Weekdays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    //--------------------------------------------------------------------------------
    // Calendar
    //--------------------------------------------------------------------------------

    public static string CalendarColorName(string color) => CalendarColorNames.GetValueOrDefault(color, color);

    public static string CalendarDayName(DayOfWeek day) => CalendarDayNames[(int)day];

    public static IReadOnlyList<DayOfWeek> CalendarWeek(DayOfWeek first) =>
        [.. Enumerable.Range(0, 7).Select(x => (DayOfWeek)(((int)first + x) % 7))];

    public static string CalendarOffsetText(TimeSpan offset)
    {
        var value = offset.Duration();
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        return value.Minutes == 0
            ? String.Create(CultureInfo.InvariantCulture, $"UTC{sign}{value.Hours}")
            : String.Create(CultureInfo.InvariantCulture, $"UTC{sign}{value.Hours}:{value.Minutes:00}");
    }

    public static string CalendarZoneLabel(string name, TimeSpan offset)
    {
        var value = offset.Duration();
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        return String.Create(CultureInfo.InvariantCulture, $"(UTC{sign}{value.Hours:00}:{value.Minutes:00}) {name}");
    }

    public static string CalendarRecurrenceText(CalendarRecurrence recurrence, DateOnly reference, TimeZoneInfo zone, DayOfWeek firstDayOfWeek)
    {
        var culture = CultureInfo.CurrentCulture;
        var interval = recurrence.Interval.ToString(culture);
        var single = recurrence.Interval == 1;
        var text = recurrence.Frequency switch
        {
            CalendarFrequency.Daily => single ? "毎日" : $"{interval} 日ごと",
            CalendarFrequency.Weekly when single && recurrence.Days.Order().SequenceEqual(Weekdays) => "毎週平日 (月〜金)",
            CalendarFrequency.Weekly => $"{(single ? "毎週" : $"{interval} 週間ごと")} {CalendarDaysText(recurrence.Days, firstDayOfWeek)}",
            CalendarFrequency.Monthly => $"{(single ? "毎月" : $"{interval} か月ごと")} {CalendarMonthlyText(recurrence, reference)}",
            _ => $"{(single ? "毎年" : $"{interval} 年ごと")} {reference.ToString("M月d日", culture)}"
        };

        if (recurrence.Count is { } count)
        {
            return $"{text}、{count.ToString(culture)} 回";
        }

        var until = recurrence.UntilDate ?? (recurrence.UntilAt is { } at ? DateOnly.FromDateTime(CalendarTime.ToLocal(at, false, zone)) : null);
        return until is { } date ? $"{text}、{date.ToString("yyyy年M月d日", culture)}まで" : text;
    }

    private static string CalendarDaysText(IEnumerable<DayOfWeek> days, DayOfWeek firstDayOfWeek)
    {
        var week = CalendarWeek(firstDayOfWeek);
        return String.Join('・', week.Where(days.Contains).Select(CalendarDayName)) + "曜日";
    }

    private static string CalendarMonthlyText(CalendarRecurrence recurrence, DateOnly reference)
    {
        var culture = CultureInfo.CurrentCulture;
        if (recurrence.Days.Count == 0)
        {
            return $"{reference.Day.ToString(culture)}日";
        }

        var day = CalendarDayName(recurrence.Days[0]);
        return recurrence.Ordinal == -1 ? $"最終 {day}曜日" : $"第 {recurrence.Ordinal.ToString(culture)} {day}曜日";
    }

    //--------------------------------------------------------------------------------
    // Wizard
    //--------------------------------------------------------------------------------

    public static string WizardSummaryText(string? value) => String.IsNullOrEmpty(value) ? "(未入力)" : value;
}
