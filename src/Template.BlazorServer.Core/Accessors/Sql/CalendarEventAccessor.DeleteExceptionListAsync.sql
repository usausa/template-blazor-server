DELETE FROM
    CalendarEvent
WHERE
    SeriesId = /*@ seriesId */0
    AND ((/*@ originalStartAt */'' IS NULL) OR (OriginalStartAt >= /*@ originalStartAt */''))
