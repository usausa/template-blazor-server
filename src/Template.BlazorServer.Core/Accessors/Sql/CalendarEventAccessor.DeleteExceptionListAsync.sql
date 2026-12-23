DELETE FROM
    CalendarEvent
WHERE
    SeriesId = /*@ seriesId */0
/*% if (IsNotNull(originalStartAt)) { */
    AND OriginalStartAt >= /*@ originalStartAt */''
/*% } */
