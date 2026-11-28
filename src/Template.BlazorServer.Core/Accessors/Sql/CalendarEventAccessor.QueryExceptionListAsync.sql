SELECT
    *
FROM
    CalendarEvent
WHERE
    SeriesId = /*@ seriesId */0
ORDER BY
    OriginalStartAt
