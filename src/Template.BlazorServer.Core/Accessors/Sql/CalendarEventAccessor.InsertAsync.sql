INSERT INTO
    CalendarEvent (CalendarId, Color, Title, StartAt, EndAt, AllDay, Description, Version, CreatedAt)
VALUES
    (/*@ calendarId */0, /*@ color */'', /*@ title */'', /*@ startAt */'', /*@ endAt */'', /*@ allDay */0, /*@ description */'', 1, /*@ createdAt */'')
RETURNING
    Id
