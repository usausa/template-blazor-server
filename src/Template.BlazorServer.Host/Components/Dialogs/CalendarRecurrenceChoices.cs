namespace Template.BlazorServer.Host.Components.Dialogs;

public static class CalendarRecurrenceChoices
{
    private static readonly DayOfWeek[] Weekdays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    public static IReadOnlyList<CalendarRecurrenceKind> KindsOf(DateOnly start)
    {
        var list = new List<CalendarRecurrenceKind> { CalendarRecurrenceKind.None, CalendarRecurrenceKind.Daily, CalendarRecurrenceKind.Weekly };
        if (CalendarRecurrence.OrdinalOf(start) <= 4)
        {
            list.Add(CalendarRecurrenceKind.MonthlyOrdinal);
        }

        if (CalendarRecurrence.IsLastWeek(start))
        {
            list.Add(CalendarRecurrenceKind.MonthlyLast);
        }

        list.Add(CalendarRecurrenceKind.Yearly);
        list.Add(CalendarRecurrenceKind.Weekdays);
        return list;
    }

    public static CalendarRecurrence? Create(CalendarRecurrenceKind kind, DateOnly start) =>
        kind switch
        {
            CalendarRecurrenceKind.Daily => new CalendarRecurrence { Frequency = CalendarFrequency.Daily },
            CalendarRecurrenceKind.Weekly => new CalendarRecurrence { Frequency = CalendarFrequency.Weekly, Days = [start.DayOfWeek] },
            CalendarRecurrenceKind.MonthlyOrdinal => new CalendarRecurrence { Frequency = CalendarFrequency.Monthly, Days = [start.DayOfWeek], Ordinal = CalendarRecurrence.OrdinalOf(start) },
            CalendarRecurrenceKind.MonthlyLast => new CalendarRecurrence { Frequency = CalendarFrequency.Monthly, Days = [start.DayOfWeek], Ordinal = -1 },
            CalendarRecurrenceKind.Yearly => new CalendarRecurrence { Frequency = CalendarFrequency.Yearly },
            CalendarRecurrenceKind.Weekdays => new CalendarRecurrence { Frequency = CalendarFrequency.Weekly, Days = Weekdays },
            _ => null
        };

    public static CalendarRecurrenceKind Find(CalendarRecurrence? recurrence, DateOnly start)
    {
        if (recurrence is null)
        {
            return CalendarRecurrenceKind.None;
        }

        foreach (var kind in KindsOf(start))
        {
            if (recurrence.Equals(Create(kind, start)))
            {
                return kind;
            }
        }

        return CalendarRecurrenceKind.Custom;
    }

    public static CalendarRecurrenceKind Adjust(CalendarRecurrenceKind kind, DateOnly start) =>
        kind switch
        {
            CalendarRecurrenceKind.MonthlyOrdinal when CalendarRecurrence.OrdinalOf(start) > 4 => CalendarRecurrenceKind.MonthlyLast,
            CalendarRecurrenceKind.MonthlyLast when !CalendarRecurrence.IsLastWeek(start) => CalendarRecurrenceKind.MonthlyOrdinal,
            _ => kind
        };
}
