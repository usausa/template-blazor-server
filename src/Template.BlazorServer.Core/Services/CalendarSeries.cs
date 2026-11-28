namespace Template.BlazorServer.Services;

using Template.BlazorServer.Models.Entity;

public static class CalendarSeries
{
    private static readonly TimeOnly EndOfDay = new(23, 59, 59);

    //--------------------------------------------------------------------------------
    // Occurrence
    //--------------------------------------------------------------------------------

    public static IEnumerable<(DateTime StartAt, DateTime EndAt)> Expand(CalendarEventEntity series, CalendarRecurrence recurrence)
    {
        if (series.AllDay)
        {
            var days = series.EndAt.Date - series.StartAt.Date;
            var last = recurrence.UntilDate?.ToDateTime(TimeOnly.MinValue);
            return recurrence.Enumerate(series.StartAt.Date, last).Select(x => (x, x + days));
        }

        var zone = CalendarTime.FindZone(series.TimeZone);
        var duration = series.EndAt - series.StartAt;
        var first = CalendarTime.ToLocal(series.StartAt, false, zone);
        DateTime? until = recurrence.UntilAt is { } at ? CalendarTime.ToLocal(at, false, zone) : null;
        return recurrence.Enumerate(first, until).Select(x => CalendarTime.ToUtc(x, zone)).Select(x => (x, x + duration));
    }

    public static IReadOnlyList<CalendarOccurrence> Build(IReadOnlyList<CalendarEventEntity> rows, DateTime startAt, DateTime endAt, DateOnly startDate, DateOnly endDate)
    {
        var from = startDate.ToDateTime(TimeOnly.MinValue);
        var to = endDate.ToDateTime(TimeOnly.MinValue);
        var series = rows.Where(static x => x.Recurrence is not null).ToDictionary(static x => x.Id);
        var replaced = rows.Where(static x => x.SeriesId is not null).ToLookup(static x => x.SeriesId!.Value, static x => x.OriginalStartAt!.Value.Ticks);
        var list = new List<CalendarOccurrence>();
        foreach (var row in rows.Where(static x => x.Recurrence is null))
        {
            if (row.Cancelled || !Overlaps(row.StartAt, row.EndAt, row.AllDay, startAt, endAt, from, to))
            {
                continue;
            }

            if (row.SeriesId is not { } seriesId)
            {
                list.Add(ToOccurrence(row, row, null, row.StartAt, row.EndAt, row.AllDay));
            }
            else if (series.TryGetValue(seriesId, out var owner))
            {
                list.Add(ToOccurrence(row, owner, row.OriginalStartAt, row.StartAt, row.EndAt, row.AllDay));
            }
        }

        foreach (var owner in series.Values)
        {
            if (!CalendarRecurrence.TryParse(owner.Recurrence, out var recurrence))
            {
                continue;
            }

            var skip = replaced[owner.Id].ToHashSet();
            var limit = owner.AllDay ? to : endAt;
            foreach (var (start, end) in Expand(owner, recurrence).TakeWhile(x => x.StartAt < limit))
            {
                if (!skip.Contains(start.Ticks) && Overlaps(start, end, owner.AllDay, startAt, endAt, from, to))
                {
                    list.Add(ToOccurrence(owner, owner, start, start, end, owner.AllDay));
                }
            }
        }

        return [.. list.OrderBy(static x => x.StartAt).ThenBy(static x => x.Id)];
    }

    public static bool IsOccurrence(CalendarEventEntity series, CalendarRecurrence recurrence, DateTime originalStartAt) =>
        Expand(series, recurrence).TakeWhile(x => x.StartAt <= originalStartAt).Any(x => x.StartAt.Ticks == originalStartAt.Ticks);

    //--------------------------------------------------------------------------------
    // Series
    //--------------------------------------------------------------------------------

    public static bool Prepare(CalendarEventEntity series, CalendarRecurrence recurrence)
    {
        var first = Expand(series, recurrence).Take(1).ToList();
        if (first.Count == 0)
        {
            return false;
        }

        series.StartAt = first[0].StartAt;
        series.EndAt = first[0].EndAt;
        series.Recurrence = recurrence.ToString();
        series.RecurrenceEndAt = EndOf(series, recurrence);
        return true;
    }

    public static DateTime? EndOf(CalendarEventEntity series, CalendarRecurrence recurrence)
    {
        if (recurrence.Count.HasValue)
        {
            return Expand(series, recurrence).Last().EndAt;
        }

        var duration = series.EndAt - series.StartAt;
        if (recurrence.UntilDate is { } date)
        {
            return date.ToDateTime(TimeOnly.MinValue) + duration;
        }

        return recurrence.UntilAt + duration;
    }

    public static bool IsSameRule(string? left, string? right)
    {
        if ((left is null) || (right is null))
        {
            return (left is null) && (right is null);
        }

        return CalendarRecurrence.TryParse(left, out var x) && CalendarRecurrence.TryParse(right, out var y) && x.Equals(y);
    }

    public static bool IsZoneChanged(string? before, string? after) =>
        (before is not null) && (after is not null) && !String.Equals(before, after, StringComparison.Ordinal);

    public static bool IsTimeChanged(CalendarEventEntity before, CalendarEventEntity after) =>
        (before.StartAt.Ticks != after.StartAt.Ticks) ||
        (before.EndAt.Ticks != after.EndAt.Ticks) ||
        (before.AllDay != after.AllDay) ||
        !String.Equals(before.TimeZone, after.TimeZone, StringComparison.Ordinal) ||
        !String.Equals(before.Recurrence, after.Recurrence, StringComparison.Ordinal);

    //--------------------------------------------------------------------------------
    // Change
    //--------------------------------------------------------------------------------

    public static CalendarEventEntity ApplyToAll(CalendarEventEntity series, DateTime originalStartAt, CalendarEventEntity changed)
    {
        var seriesZone = CalendarTime.FindZone(series.TimeZone);
        var zone = CalendarTime.FindZone(changed.TimeZone ?? series.TimeZone);
        var original = DateOnly.FromDateTime(CalendarTime.ToLocal(originalStartAt, series.AllDay, seriesZone));
        var target = CalendarTime.ToLocal(changed.StartAt, changed.AllDay, zone);
        var shift = DateOnly.FromDateTime(target).DayNumber - original.DayNumber;
        var date = DateOnly.FromDateTime(CalendarTime.ToLocal(series.StartAt, series.AllDay, seriesZone)).AddDays(shift);

        CalendarRecurrence? recurrence;
        if (IsSameRule(series.Recurrence, changed.Recurrence))
        {
            recurrence = ConvertEnd(RuleOf(series).Shift(shift, date), changed.AllDay, seriesZone, zone);
        }
        else
        {
            recurrence = CalendarRecurrence.TryParse(changed.Recurrence, out var parsed) ? parsed : null;
            if (recurrence is not null)
            {
                date = Anchor(recurrence, date, DateOnly.FromDateTime(target));
            }
        }

        var start = changed.AllDay ? date.ToDateTime(TimeOnly.MinValue) : CalendarTime.ToUtc(date.ToDateTime(TimeOnly.FromDateTime(target)), zone);
        return Copy(changed, series, series.Id, start, start + (changed.EndAt - changed.StartAt), recurrence);
    }

    public static (CalendarEventEntity Next, CalendarRecurrence Before) SplitFollowing(CalendarEventEntity series, DateTime originalStartAt, CalendarEventEntity changed)
    {
        var rule = RuleOf(series);
        var before = EndBefore(rule, series.AllDay, originalStartAt);

        CalendarRecurrence? recurrence;
        if (IsSameRule(series.Recurrence, changed.Recurrence))
        {
            var seriesZone = CalendarTime.FindZone(series.TimeZone);
            var zone = CalendarTime.FindZone(changed.TimeZone ?? series.TimeZone);
            var original = DateOnly.FromDateTime(CalendarTime.ToLocal(originalStartAt, series.AllDay, seriesZone));
            var target = DateOnly.FromDateTime(CalendarTime.ToLocal(changed.StartAt, changed.AllDay, zone));
            recurrence = rule.Shift(target.DayNumber - original.DayNumber, target);
            if (rule.Count is { } count)
            {
                recurrence = recurrence with { Count = count - Expand(series, rule).TakeWhile(x => x.StartAt < originalStartAt).Count() };
            }

            recurrence = ConvertEnd(recurrence, changed.AllDay, seriesZone, zone);
        }
        else
        {
            recurrence = CalendarRecurrence.TryParse(changed.Recurrence, out var parsed) ? parsed : null;
        }

        return (Copy(changed, series, 0, changed.StartAt, changed.EndAt, recurrence), before);
    }

    public static CalendarRecurrence EndBefore(CalendarRecurrence recurrence, bool allDay, DateTime originalStartAt) =>
        allDay
            ? recurrence with { Count = null, UntilAt = null, UntilDate = DateOnly.FromDateTime(originalStartAt).AddDays(-1) }
            : recurrence with { Count = null, UntilDate = null, UntilAt = DateTime.SpecifyKind(originalStartAt, DateTimeKind.Utc).AddSeconds(-1) };

    public static CalendarEventEntity ToException(CalendarEventEntity values, CalendarEventEntity series, DateTime startAt, DateTime endAt, bool allDay) =>
        new()
        {
            CalendarId = series.CalendarId,
            Color = values.Color,
            Title = values.Title,
            StartAt = startAt,
            EndAt = endAt,
            AllDay = allDay,
            Description = values.Description
        };

    public static DateOnly Anchor(CalendarRecurrence recurrence, DateOnly from, DateOnly reference)
    {
        if ((recurrence.Frequency == CalendarFrequency.Monthly) && (recurrence.Days.Count == 0))
        {
            for (var month = new DateOnly(from.Year, from.Month, 1); ; month = month.AddMonths(1))
            {
                if (reference.Day <= DateTime.DaysInMonth(month.Year, month.Month))
                {
                    var date = new DateOnly(month.Year, month.Month, reference.Day);
                    if (date >= from)
                    {
                        return date;
                    }
                }
            }
        }

        if (recurrence.Frequency == CalendarFrequency.Yearly)
        {
            for (var year = from.Year; ; year++)
            {
                if ((reference.Month != 2) || (reference.Day != 29) || DateTime.IsLeapYear(year))
                {
                    var date = new DateOnly(year, reference.Month, reference.Day);
                    if (date >= from)
                    {
                        return date;
                    }
                }
            }
        }

        return from;
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private static CalendarRecurrence RuleOf(CalendarEventEntity series) =>
        CalendarRecurrence.TryParse(series.Recurrence, out var recurrence) ? recurrence : throw new InvalidOperationException("The series has no valid recurrence.");

    public static CalendarRecurrence ConvertEnd(CalendarRecurrence recurrence, bool allDay, TimeZoneInfo from, TimeZoneInfo to)
    {
        if (allDay && (recurrence.UntilAt is { } at))
        {
            return recurrence with { UntilAt = null, UntilDate = DateOnly.FromDateTime(CalendarTime.ToLocal(at, false, from)) };
        }

        if (!allDay && (recurrence.UntilDate is { } date))
        {
            return recurrence with { UntilDate = null, UntilAt = CalendarTime.ToUtc(date.ToDateTime(EndOfDay), to) };
        }

        return recurrence;
    }

    private static CalendarEventEntity Copy(CalendarEventEntity changed, CalendarEventEntity series, long id, DateTime startAt, DateTime endAt, CalendarRecurrence? recurrence) =>
        new()
        {
            Id = id,
            CalendarId = changed.CalendarId,
            Color = changed.Color,
            Title = changed.Title,
            StartAt = startAt,
            EndAt = endAt,
            AllDay = changed.AllDay,
            Description = changed.Description,
            Recurrence = recurrence?.ToString(),
            TimeZone = (recurrence is null) || changed.AllDay ? null : changed.TimeZone ?? series.TimeZone,
            CreatedAt = series.CreatedAt
        };

    private static bool Overlaps(DateTime start, DateTime end, bool allDay, DateTime startAt, DateTime endAt, DateTime startDate, DateTime endDate) =>
        allDay ? (start < endDate) && (end > startDate) : (start < endAt) && (end > startAt);

    private static CalendarOccurrence ToOccurrence(CalendarEventEntity values, CalendarEventEntity owner, DateTime? originalStartAt, DateTime startAt, DateTime endAt, bool allDay) =>
        new()
        {
            Id = owner.Id,
            CalendarId = values.CalendarId,
            Color = values.Color,
            Title = values.Title,
            StartAt = startAt,
            EndAt = endAt,
            AllDay = allDay,
            Description = values.Description,
            Recurrence = owner.Recurrence,
            TimeZone = owner.TimeZone,
            OriginalStartAt = originalStartAt,
            Version = owner.Version
        };
}
