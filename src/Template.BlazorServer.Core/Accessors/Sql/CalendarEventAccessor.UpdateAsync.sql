UPDATE
    CalendarEvent
SET
    CalendarId = /*@ calendarId */0,
    Color = /*@ color */'',
    Title = /*@ title */'',
    StartAt = /*@ startAt */'',
    EndAt = /*@ endAt */'',
    AllDay = /*@ allDay */0,
    Description = /*@ description */'',
    Recurrence = /*@ recurrence */'',
    TimeZone = /*@ timeZone */'',
    RecurrenceEndAt = /*@ recurrenceEndAt */'',
    Cancelled = /*@ cancelled */0,
    Version = Version + 1
WHERE
    Id = /*@ id */0
/*% if (IsNotNull(version)) { */
    AND Version = /*@ version */0
/*% } */
RETURNING
    Version
