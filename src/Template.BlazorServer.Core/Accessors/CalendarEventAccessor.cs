namespace Template.BlazorServer.Accessors;

[DataAccessor]
[ExecuteConfig(typeof(DataProfile))]
public sealed partial class CalendarEventAccessor
{
    [Query]
    public partial ValueTask<List<CalendarEventEntity>> QueryRangeAsync(DateTime startAt, DateTime endAt, DateTime startDate, DateTime endDate, CancellationToken cancellationToken);

    [QueryFirstOrDefault]
    public partial ValueTask<CalendarEventEntity?> QueryAsync(long id);

    [QueryFirstOrDefault]
    public partial ValueTask<CalendarEventEntity?> QuerySeriesAsync(DbTransaction tx, long id);

    [Query]
    public partial ValueTask<List<CalendarEventEntity>> QueryExceptionListAsync(DbTransaction tx, long seriesId);

    [ExecuteScalar]
    public partial ValueTask<long> InsertAsync(DbTransaction tx, long calendarId, string? color, string title, DateTime startAt, DateTime endAt, bool allDay, string? description, string? recurrence, string? timeZone, DateTime? recurrenceEndAt, long? seriesId, DateTime? originalStartAt, bool cancelled, DateTime createdAt);

    [ExecuteScalar]
    public partial ValueTask<int?> UpdateAsync(DbTransaction tx, long id, long calendarId, string? color, string title, DateTime startAt, DateTime endAt, bool allDay, string? description, string? recurrence, string? timeZone, DateTime? recurrenceEndAt, bool cancelled, int? version);

    [ExecuteScalar]
    public partial ValueTask<int?> UpdateVersionAsync(DbTransaction tx, long id, int? version);

    [Execute]
    public partial ValueTask<int> DeleteAsync(long id);

    [Execute]
    public partial ValueTask<int> DeleteExceptionListAsync(DbTransaction tx, long seriesId, DateTime? originalStartAt);
}
