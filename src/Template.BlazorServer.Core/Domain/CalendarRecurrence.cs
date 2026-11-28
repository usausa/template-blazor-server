namespace Template.BlazorServer.Domain;

public sealed record CalendarRecurrence
{
    public const int MaxLength = 200;

    public const int MaxInterval = 99;

    public const int MaxCount = 999;

    private const string DateFormat = "yyyyMMdd";

    private const string TimeFormat = "yyyyMMdd'T'HHmmss'Z'";

    private static readonly DateOnly LastDate = new(9900, 1, 1);

    private static readonly string[] DayCodes = ["SU", "MO", "TU", "WE", "TH", "FR", "SA"];

    //--------------------------------------------------------------------------------
    // Property
    //--------------------------------------------------------------------------------

    public required CalendarFrequency Frequency { get; init; }

    public int Interval { get; init; } = 1;

    public IReadOnlyList<DayOfWeek> Days { get; init; } = [];

    public int Ordinal { get; init; }

    public int? Count { get; init; }

    public DateOnly? UntilDate { get; init; }

    public DateTime? UntilAt { get; init; }

    public bool HasEnd => Count.HasValue || UntilDate.HasValue || UntilAt.HasValue;

    //--------------------------------------------------------------------------------
    // Equality
    //--------------------------------------------------------------------------------

    public bool Equals(CalendarRecurrence? other) =>
        (other is not null) && String.Equals(ToString(), other.ToString(), StringComparison.Ordinal);

    public override int GetHashCode() => ToString().GetHashCode(StringComparison.Ordinal);

    //--------------------------------------------------------------------------------
    // Text
    //--------------------------------------------------------------------------------

    public override string ToString()
    {
        var parts = new List<string>
        {
            "FREQ=" + Frequency switch
            {
                CalendarFrequency.Daily => "DAILY",
                CalendarFrequency.Weekly => "WEEKLY",
                CalendarFrequency.Monthly => "MONTHLY",
                _ => "YEARLY"
            }
        };
        if (Interval > 1)
        {
            parts.Add("INTERVAL=" + Interval.ToString(CultureInfo.InvariantCulture));
        }

        if (Days.Count > 0)
        {
            var prefix = Ordinal != 0 ? Ordinal.ToString(CultureInfo.InvariantCulture) : string.Empty;
            parts.Add("BYDAY=" + prefix + String.Join(',', Days.OrderBy(WeekIndex).Select(static x => DayCodes[(int)x])));
        }

        if (Count is { } count)
        {
            parts.Add("COUNT=" + count.ToString(CultureInfo.InvariantCulture));
        }
        else if (UntilDate is { } date)
        {
            parts.Add("UNTIL=" + date.ToString(DateFormat, CultureInfo.InvariantCulture));
        }
        else if (UntilAt is { } at)
        {
            parts.Add("UNTIL=" + at.ToString(TimeFormat, CultureInfo.InvariantCulture));
        }

        return String.Join(';', parts);
    }

    public static bool TryParse(string? value, [NotNullWhen(true)] out CalendarRecurrence? recurrence)
    {
        recurrence = null;
        if (String.IsNullOrEmpty(value) || (value.Length > MaxLength))
        {
            return false;
        }

        CalendarFrequency? frequency = null;
        var interval = 1;
        DayOfWeek[] days = [];
        var ordinal = 0;
        int? count = null;
        DateOnly? untilDate = null;
        DateTime? untilAt = null;
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in value.Split(';'))
        {
            var index = part.IndexOf('=', StringComparison.Ordinal);
            if ((index <= 0) || !keys.Add(part[..index]))
            {
                return false;
            }

            var text = part[(index + 1)..];
            var valid = part[..index] switch
            {
                "FREQ" => TryParseFrequency(text, out frequency),
                "INTERVAL" => TryParseNumber(text, MaxInterval, out interval),
                "COUNT" => TryParseCount(text, out count),
                "UNTIL" => TryParseUntil(text, out untilDate, out untilAt),
                "BYDAY" => TryParseDays(text, out days, out ordinal),
                _ => false
            };
            if (!valid)
            {
                return false;
            }
        }

        if (frequency is null)
        {
            return false;
        }

        var candidate = new CalendarRecurrence
        {
            Frequency = frequency.Value,
            Interval = interval,
            Days = days,
            Ordinal = ordinal,
            Count = count,
            UntilDate = untilDate,
            UntilAt = untilAt
        };
        if (!candidate.IsValid())
        {
            return false;
        }

        recurrence = candidate;
        return true;
    }

    //--------------------------------------------------------------------------------
    // Validation
    //--------------------------------------------------------------------------------

    public bool IsValid()
    {
        if ((Interval < 1) || (Interval > MaxInterval) || (Count is < 1 or > MaxCount))
        {
            return false;
        }

        if ((Count.HasValue ? 1 : 0) + (UntilDate.HasValue ? 1 : 0) + (UntilAt.HasValue ? 1 : 0) > 1)
        {
            return false;
        }

        if (!Days.All(static x => x is >= DayOfWeek.Sunday and <= DayOfWeek.Saturday) || (Days.Distinct().Count() != Days.Count))
        {
            return false;
        }

        return Frequency switch
        {
            CalendarFrequency.Weekly => (Days.Count > 0) && (Ordinal == 0),
            CalendarFrequency.Monthly => (Days.Count == 0) ? (Ordinal == 0) : ((Days.Count == 1) && ((Ordinal == -1) || ((Ordinal >= 1) && (Ordinal <= 4)))),
            _ => (Days.Count == 0) && (Ordinal == 0)
        };
    }

    public bool IsValidFor(bool allDay) => IsValid() && (allDay ? !UntilAt.HasValue : !UntilDate.HasValue);

    //--------------------------------------------------------------------------------
    // Change
    //--------------------------------------------------------------------------------

    public CalendarRecurrence Shift(int days, DateOnly first)
    {
        if (days == 0)
        {
            return this;
        }

        if (Frequency == CalendarFrequency.Weekly)
        {
            return this with { Days = Days.Select(x => (DayOfWeek)(((((int)x + days) % 7) + 7) % 7)).ToArray() };
        }

        if ((Frequency == CalendarFrequency.Monthly) && (Days.Count > 0))
        {
            var ordinal = ((Ordinal == -1) && IsLastWeek(first)) || (OrdinalOf(first) > 4) ? -1 : OrdinalOf(first);
            return this with { Days = [first.DayOfWeek], Ordinal = ordinal };
        }

        return this;
    }

    public static int OrdinalOf(DateOnly date) => ((date.Day - 1) / 7) + 1;

    public static bool IsLastWeek(DateOnly date) => date.Day + 7 > DateTime.DaysInMonth(date.Year, date.Month);

    //--------------------------------------------------------------------------------
    // Enumerate
    //--------------------------------------------------------------------------------

    public IEnumerable<DateTime> Enumerate(DateTime first, DateTime? last)
    {
        var time = TimeOnly.FromDateTime(first);
        var count = 0;
        foreach (var date in EnumerateDates(DateOnly.FromDateTime(first)))
        {
            var start = date.ToDateTime(time);
            if (((last is { } limit) && (start > limit)) || ((Count is { } max) && (count >= max)))
            {
                yield break;
            }

            count++;
            yield return start;
        }
    }

    private IEnumerable<DateOnly> EnumerateDates(DateOnly start) =>
        Frequency switch
        {
            CalendarFrequency.Daily => EnumerateDaily(start),
            CalendarFrequency.Weekly => EnumerateWeekly(start),
            CalendarFrequency.Monthly => Days.Count == 0 ? EnumerateMonthlyByDay(start) : EnumerateMonthlyByWeekday(start),
            _ => EnumerateYearly(start)
        };

    private IEnumerable<DateOnly> EnumerateDaily(DateOnly start)
    {
        for (var date = start; date < LastDate; date = date.AddDays(Interval))
        {
            yield return date;
        }
    }

    private IEnumerable<DateOnly> EnumerateWeekly(DateOnly start)
    {
        var offsets = Days.Select(WeekIndex).Order().ToArray();
        for (var week = start.AddDays(-WeekIndex(start.DayOfWeek)); week < LastDate; week = week.AddDays(7 * Interval))
        {
            foreach (var offset in offsets)
            {
                var date = week.AddDays(offset);
                if (date >= start)
                {
                    yield return date;
                }
            }
        }
    }

    private IEnumerable<DateOnly> EnumerateMonthlyByDay(DateOnly start)
    {
        for (var month = new DateOnly(start.Year, start.Month, 1); month < LastDate; month = month.AddMonths(Interval))
        {
            if (start.Day <= DateTime.DaysInMonth(month.Year, month.Month))
            {
                yield return new DateOnly(month.Year, month.Month, start.Day);
            }
        }
    }

    private IEnumerable<DateOnly> EnumerateMonthlyByWeekday(DateOnly start)
    {
        for (var month = new DateOnly(start.Year, start.Month, 1); month < LastDate; month = month.AddMonths(Interval))
        {
            var date = WeekdayOf(month, Days[0], Ordinal);
            if (date >= start)
            {
                yield return date;
            }
        }
    }

    private IEnumerable<DateOnly> EnumerateYearly(DateOnly start)
    {
        for (var year = start.Year; year < LastDate.Year; year += Interval)
        {
            if ((start.Month != 2) || (start.Day != 29) || DateTime.IsLeapYear(year))
            {
                yield return new DateOnly(year, start.Month, start.Day);
            }
        }
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private static int WeekIndex(DayOfWeek day) => ((int)day + 6) % 7;

    private static DateOnly WeekdayOf(DateOnly month, DayOfWeek day, int ordinal)
    {
        if (ordinal > 0)
        {
            return month.AddDays((((int)day - (int)month.DayOfWeek + 7) % 7) + ((ordinal - 1) * 7));
        }

        var last = month.AddMonths(1).AddDays(-1);
        return last.AddDays(-(((int)last.DayOfWeek - (int)day + 7) % 7));
    }

    private static bool TryParseFrequency(string text, out CalendarFrequency? frequency)
    {
        frequency = text switch
        {
            "DAILY" => CalendarFrequency.Daily,
            "WEEKLY" => CalendarFrequency.Weekly,
            "MONTHLY" => CalendarFrequency.Monthly,
            "YEARLY" => CalendarFrequency.Yearly,
            _ => null
        };
        return frequency.HasValue;
    }

    private static bool TryParseNumber(string text, int max, out int value) =>
        Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && (value >= 1) && (value <= max);

    private static bool TryParseCount(string text, out int? count)
    {
        count = TryParseNumber(text, MaxCount, out var value) ? value : null;
        return count.HasValue;
    }

    private static bool TryParseUntil(string text, out DateOnly? date, out DateTime? at)
    {
        date = null;
        at = null;
        if ((text.Length == DateFormat.Length) && DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
        {
            date = value;
            return true;
        }

        if (DateTime.TryParseExact(text, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time))
        {
            at = time;
            return true;
        }

        return false;
    }

    private static bool TryParseDays(string text, out DayOfWeek[] days, out int ordinal)
    {
        days = [];
        ordinal = 0;
        var items = text.Split(',');
        var list = new List<DayOfWeek>(items.Length);
        foreach (var item in items)
        {
            var index = item.Length >= 2 ? Array.IndexOf(DayCodes, item[^2..]) : -1;
            if (index < 0)
            {
                return false;
            }

            var prefix = item[..^2];
            if ((prefix.Length > 0) &&
                ((items.Length != 1) || !Int32.TryParse(prefix, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out ordinal) || (ordinal == 0)))
            {
                return false;
            }

            list.Add((DayOfWeek)index);
        }

        days = [.. list];
        return true;
    }
}
