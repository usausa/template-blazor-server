SELECT
    E.*
FROM
    CalendarEvent E
WHERE
    (
        (E.Recurrence IS NULL)
        AND (
            ((E.AllDay = 0) AND (E.StartAt < /*@ endAt */'') AND (E.EndAt > /*@ startAt */''))
            OR ((E.AllDay = 1) AND (E.StartAt < /*@ endDate */'') AND (E.EndAt > /*@ startDate */''))
        )
    )
    OR (
        (E.Recurrence IS NOT NULL)
        AND (
            (
                (E.AllDay = 0)
                AND (E.StartAt < /*@ endAt */'')
                AND ((E.RecurrenceEndAt IS NULL) OR (E.RecurrenceEndAt > /*@ startAt */''))
            )
            OR (
                (E.AllDay = 1)
                AND (E.StartAt < /*@ endDate */'')
                AND ((E.RecurrenceEndAt IS NULL) OR (E.RecurrenceEndAt > /*@ startDate */''))
            )
        )
    )
    OR (
        E.SeriesId IN (
            SELECT
                S.Id
            FROM
                CalendarEvent S
            WHERE
                (S.Recurrence IS NOT NULL)
                AND (
                    (
                        (S.AllDay = 0)
                        AND (S.StartAt < /*@ endAt */'')
                        AND ((S.RecurrenceEndAt IS NULL) OR (S.RecurrenceEndAt > /*@ startAt */''))
                    )
                    OR (
                        (S.AllDay = 1)
                        AND (S.StartAt < /*@ endDate */'')
                        AND ((S.RecurrenceEndAt IS NULL) OR (S.RecurrenceEndAt > /*@ startDate */''))
                    )
                )
        )
    )
    OR (
        E.Id IN (
            SELECT
                X.SeriesId
            FROM
                CalendarEvent X
            WHERE
                (X.SeriesId IS NOT NULL)
                AND (X.Cancelled = 0)
                AND (
                    ((X.AllDay = 0) AND (X.StartAt < /*@ endAt */'') AND (X.EndAt > /*@ startAt */''))
                    OR ((X.AllDay = 1) AND (X.StartAt < /*@ endDate */'') AND (X.EndAt > /*@ startDate */''))
                )
        )
    )
ORDER BY
    E.StartAt,
    E.Id
