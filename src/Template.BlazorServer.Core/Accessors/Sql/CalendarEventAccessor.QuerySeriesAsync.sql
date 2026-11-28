SELECT
    *
FROM
    CalendarEvent
WHERE
    Id = /*@ id */0
    AND Recurrence IS NOT NULL
