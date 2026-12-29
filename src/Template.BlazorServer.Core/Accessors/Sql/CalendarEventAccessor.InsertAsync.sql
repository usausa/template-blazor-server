INSERT INTO CalendarEvent (
    CalendarId,
    Color,
    Title,
    StartAt,
    EndAt,
    AllDay,
    Description,
    Recurrence,
    TimeZone,
    RecurrenceEndAt,
    SeriesId,
    OriginalStartAt,
    Cancelled,
    Version,
    CreatedAt
) VALUES (
    /*@ calendarId */0,
    /*@ color */'',
    /*@ title */'',
    /*@ startAt */'',
    /*@ endAt */'',
    /*@ allDay */0,
    /*@ description */'',
    /*@ recurrence */'',
    /*@ timeZone */'',
    /*@ recurrenceEndAt */'',
    /*@ seriesId */0,
    /*@ originalStartAt */'',
    /*@ cancelled */0,
    1,
    /*@ createdAt */''
)
RETURNING
    Id
