namespace Template.BlazorServer.Services;

public enum CalendarWriteStatus
{
    Success,
    NotFound,
    Duplicate,
    VersionMismatch,
    CalendarNotFound,
    InvalidRecurrence,
    InvalidTimeZone,
    InvalidScope
}
