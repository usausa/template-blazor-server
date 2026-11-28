namespace Template.BlazorServer.Services;

using Template.BlazorServer.Accessors;
using Template.BlazorServer.Models.Entity;

public sealed class CalendarService
{
    private readonly IDbProvider provider;

    private readonly IDialect dialect;

    private readonly CalendarAccessor calendarAccessor;

    private readonly CalendarEventAccessor eventAccessor;

    private readonly ServiceContextProvider contextProvider;

    private readonly CalendarChangeNotifier changeNotifier;

    public CalendarService(
        IDbProvider provider,
        IDialect dialect,
        CalendarAccessor calendarAccessor,
        CalendarEventAccessor eventAccessor,
        ServiceContextProvider contextProvider,
        CalendarChangeNotifier changeNotifier)
    {
        this.provider = provider;
        this.dialect = dialect;
        this.calendarAccessor = calendarAccessor;
        this.eventAccessor = eventAccessor;
        this.contextProvider = contextProvider;
        this.changeNotifier = changeNotifier;
    }

    public async ValueTask InitializeAsync(IEnumerable<CalendarEntity> calendars)
    {
        if (await calendarAccessor.CountAsync() > 0)
        {
            return;
        }

        var context = contextProvider.Current;
        foreach (var calendar in calendars)
        {
            await calendarAccessor.InsertAsync(calendar.Name, calendar.Color, context.Now.UtcDateTime);
        }
    }

    public ValueTask<List<CalendarEntity>> QueryCalendarListAsync(CancellationToken cancellationToken = default) =>
        calendarAccessor.QueryAllAsync(cancellationToken);

    public async ValueTask<CalendarWriteStatus> InsertCalendarAsync(CalendarEntity entity)
    {
        var context = contextProvider.Current;

        try
        {
            entity.CreatedAt = context.Now.UtcDateTime;
            entity.Version = 1;
            entity.Id = await calendarAccessor.InsertAsync(entity.Name, entity.Color, entity.CreatedAt);
        }
        catch (DbException ex) when (dialect.IsDuplicate(ex))
        {
            return CalendarWriteStatus.Duplicate;
        }

        changeNotifier.Notify();
        return CalendarWriteStatus.Success;
    }

    public async ValueTask<CalendarUpdateResult> UpdateCalendarAsync(long id, string name, string color, int? version = null)
    {
        int? updated;
        try
        {
            updated = await calendarAccessor.UpdateAsync(id, name, color, version);
        }
        catch (DbException ex) when (dialect.IsDuplicate(ex))
        {
            return new CalendarUpdateResult(CalendarWriteStatus.Duplicate, 0);
        }

        if (updated.HasValue)
        {
            changeNotifier.Notify();
            return new CalendarUpdateResult(CalendarWriteStatus.Success, updated.Value);
        }

        var exists = version.HasValue && (await calendarAccessor.QueryAsync(id) is not null);
        return new CalendarUpdateResult(exists ? CalendarWriteStatus.VersionMismatch : CalendarWriteStatus.NotFound, 0);
    }

    public async ValueTask<CalendarWriteStatus> DeleteCalendarAsync(long id)
    {
        if (await calendarAccessor.DeleteAsync(id) == 0)
        {
            return CalendarWriteStatus.NotFound;
        }

        changeNotifier.Notify();
        return CalendarWriteStatus.Success;
    }

    public async ValueTask<IReadOnlyList<CalendarOccurrence>> QueryEventListAsync(DateTime startAt, DateTime endAt, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        var rows = await eventAccessor.QueryRangeAsync(startAt, endAt, startDate.ToDateTime(TimeOnly.MinValue), endDate.ToDateTime(TimeOnly.MinValue), cancellationToken);
        return CalendarSeries.Build(rows, startAt, endAt, startDate, endDate);
    }

    public async ValueTask<CalendarEventEntity?> QueryEventAsync(long id)
    {
        var entity = await eventAccessor.QueryAsync(id);
        return entity?.SeriesId is null ? entity : null;
    }

    public async ValueTask<CalendarWriteStatus> InsertEventAsync(CalendarEventEntity entity)
    {
        if (await calendarAccessor.QueryAsync(entity.CalendarId) is null)
        {
            return CalendarWriteStatus.CalendarNotFound;
        }

        var status = Normalize(entity);
        if (status != CalendarWriteStatus.Success)
        {
            return status;
        }

        var context = contextProvider.Current;
        entity.CreatedAt = context.Now.UtcDateTime;
        entity.Version = 1;
        entity.Id = await provider.UsingTxAsync(async (_, tx) =>
        {
            var id = await InsertAsync(tx, entity, null, null, false);
            await tx.CommitAsync();
            return id;
        });

        changeNotifier.Notify();
        return CalendarWriteStatus.Success;
    }

    public async ValueTask<CalendarUpdateResult> UpdateEventAsync(CalendarEventEntity entity, int? version = null, CalendarEditScope? scope = null, DateTime? originalStartAt = null)
    {
        if (await calendarAccessor.QueryAsync(entity.CalendarId) is null)
        {
            return new CalendarUpdateResult(CalendarWriteStatus.CalendarNotFound, 0);
        }

        if ((entity.Recurrence is not null) && !CalendarRecurrence.TryParse(entity.Recurrence, out _))
        {
            return new CalendarUpdateResult(CalendarWriteStatus.InvalidRecurrence, 0);
        }

        var current = await eventAccessor.QueryAsync(entity.Id);
        if ((current is null) || (current.SeriesId is not null))
        {
            return new CalendarUpdateResult(CalendarWriteStatus.NotFound, 0);
        }

        if (current.Recurrence is null)
        {
            return await UpdateSingleAsync(entity, version);
        }

        if ((scope is not { } value) || (originalStartAt is not { } original))
        {
            return new CalendarUpdateResult(CalendarWriteStatus.InvalidScope, 0);
        }

        var result = await provider.UsingTxAsync(async (_, tx) =>
        {
            var series = await eventAccessor.QuerySeriesAsync(tx, entity.Id);
            if ((series is null) || !CalendarRecurrence.TryParse(series.Recurrence, out var recurrence) || !CalendarSeries.IsOccurrence(series, recurrence, original))
            {
                return new CalendarUpdateResult(CalendarWriteStatus.NotFound, 0);
            }

            var updated = value switch
            {
                CalendarEditScope.This => await UpdateThisAsync(tx, series, original, entity, version),
                CalendarEditScope.Following when original.Ticks != series.StartAt.Ticks => await UpdateFollowingAsync(tx, series, original, entity, version),
                _ => await UpdateAllAsync(tx, series, original, entity, version)
            };
            if (updated.Status == CalendarWriteStatus.Success)
            {
                await tx.CommitAsync();
            }

            return updated;
        });

        if (result.Status == CalendarWriteStatus.Success)
        {
            changeNotifier.Notify();
        }

        return result;
    }

    public async ValueTask<CalendarWriteStatus> DeleteEventAsync(long id, CalendarEditScope? scope = null, DateTime? originalStartAt = null, int? version = null)
    {
        var current = await eventAccessor.QueryAsync(id);
        if ((current is null) || (current.SeriesId is not null))
        {
            return CalendarWriteStatus.NotFound;
        }

        if (current.Recurrence is not null)
        {
            if ((scope is not { } value) || (originalStartAt is not { } original))
            {
                return CalendarWriteStatus.InvalidScope;
            }

            if ((value == CalendarEditScope.This) || ((value == CalendarEditScope.Following) && (original.Ticks != current.StartAt.Ticks)))
            {
                return await DeleteOccurrenceAsync(id, value, original, version);
            }
        }

        if (await eventAccessor.DeleteAsync(id) == 0)
        {
            return CalendarWriteStatus.NotFound;
        }

        changeNotifier.Notify();
        return CalendarWriteStatus.Success;
    }

    private static CalendarWriteStatus Normalize(CalendarEventEntity entity)
    {
        entity.SeriesId = null;
        entity.OriginalStartAt = null;
        entity.Cancelled = false;
        if (entity.Recurrence is null)
        {
            entity.RecurrenceEndAt = null;
            if (entity.AllDay)
            {
                entity.TimeZone = null;
            }

            return entity.AllDay || (entity.TimeZone is null) || CalendarTime.IsZoneName(entity.TimeZone) ? CalendarWriteStatus.Success : CalendarWriteStatus.InvalidTimeZone;
        }

        if (!CalendarRecurrence.TryParse(entity.Recurrence, out var recurrence) || !recurrence.IsValidFor(entity.AllDay))
        {
            return CalendarWriteStatus.InvalidRecurrence;
        }

        if (entity.AllDay)
        {
            entity.TimeZone = null;
        }
        else if (!CalendarTime.IsZoneName(entity.TimeZone))
        {
            return CalendarWriteStatus.InvalidTimeZone;
        }

        return CalendarSeries.Prepare(entity, recurrence) ? CalendarWriteStatus.Success : CalendarWriteStatus.InvalidRecurrence;
    }

    private async ValueTask<CalendarUpdateResult> UpdateSingleAsync(CalendarEventEntity entity, int? version)
    {
        var status = Normalize(entity);
        if (status != CalendarWriteStatus.Success)
        {
            return new CalendarUpdateResult(status, 0);
        }

        var updated = await provider.UsingTxAsync(async (_, tx) =>
        {
            var value = await UpdateAsync(tx, entity.Id, entity, version, false);
            if (value.HasValue)
            {
                await tx.CommitAsync();
            }

            return value;
        });
        if (updated.HasValue)
        {
            changeNotifier.Notify();
            return new CalendarUpdateResult(CalendarWriteStatus.Success, updated.Value);
        }

        var exists = version.HasValue && (await eventAccessor.QueryAsync(entity.Id) is not null);
        return new CalendarUpdateResult(exists ? CalendarWriteStatus.VersionMismatch : CalendarWriteStatus.NotFound, 0);
    }

    private async ValueTask<CalendarUpdateResult> UpdateThisAsync(DbTransaction tx, CalendarEventEntity series, DateTime original, CalendarEventEntity changed, int? version)
    {
        if (!CalendarSeries.IsSameRule(series.Recurrence, changed.Recurrence) || (changed.CalendarId != series.CalendarId) || CalendarSeries.IsZoneChanged(series.TimeZone, changed.TimeZone))
        {
            return new CalendarUpdateResult(CalendarWriteStatus.InvalidScope, 0);
        }

        var updated = await eventAccessor.UpdateVersionAsync(tx, series.Id, version);
        if (updated is null)
        {
            return new CalendarUpdateResult(CalendarWriteStatus.VersionMismatch, 0);
        }

        var values = CalendarSeries.ToException(changed, series, changed.StartAt, changed.EndAt, changed.AllDay);
        var exception = await FindExceptionAsync(tx, series.Id, original);
        if (exception is null)
        {
            await InsertAsync(tx, values, series.Id, original, false);
        }
        else
        {
            await UpdateAsync(tx, exception.Id, values, null, false);
        }

        return new CalendarUpdateResult(CalendarWriteStatus.Success, updated.Value);
    }

    private async ValueTask<CalendarUpdateResult> UpdateFollowingAsync(DbTransaction tx, CalendarEventEntity series, DateTime original, CalendarEventEntity changed, int? version)
    {
        var (next, before) = CalendarSeries.SplitFollowing(series, original, changed);
        var status = Normalize(next);
        if (status != CalendarWriteStatus.Success)
        {
            return new CalendarUpdateResult(status, 0);
        }

        if (await EndSeriesAsync(tx, series, before, version) is null)
        {
            return new CalendarUpdateResult(CalendarWriteStatus.VersionMismatch, 0);
        }

        await eventAccessor.DeleteExceptionListAsync(tx, series.Id, original);
        await InsertAsync(tx, next, null, null, false);
        return new CalendarUpdateResult(CalendarWriteStatus.Success, 1);
    }

    private async ValueTask<CalendarUpdateResult> UpdateAllAsync(DbTransaction tx, CalendarEventEntity series, DateTime original, CalendarEventEntity changed, int? version)
    {
        var next = CalendarSeries.ApplyToAll(series, original, changed);
        var status = Normalize(next);
        if (status != CalendarWriteStatus.Success)
        {
            return new CalendarUpdateResult(status, 0);
        }

        var updated = await UpdateAsync(tx, series.Id, next, version, false);
        if (updated is null)
        {
            return new CalendarUpdateResult(CalendarWriteStatus.VersionMismatch, 0);
        }

        if (CalendarSeries.IsTimeChanged(series, next))
        {
            await eventAccessor.DeleteExceptionListAsync(tx, series.Id, null);
        }

        return new CalendarUpdateResult(CalendarWriteStatus.Success, updated.Value);
    }

    private async ValueTask<CalendarWriteStatus> DeleteOccurrenceAsync(long id, CalendarEditScope scope, DateTime original, int? version)
    {
        var status = await provider.UsingTxAsync(async (_, tx) =>
        {
            var series = await eventAccessor.QuerySeriesAsync(tx, id);
            if ((series is null) || !CalendarRecurrence.TryParse(series.Recurrence, out var recurrence) || !CalendarSeries.IsOccurrence(series, recurrence, original))
            {
                return CalendarWriteStatus.NotFound;
            }

            var deleted = scope == CalendarEditScope.This
                ? await CancelAsync(tx, series, original, version)
                : await DeleteFollowingAsync(tx, series, recurrence, original, version);
            if (deleted == CalendarWriteStatus.Success)
            {
                await tx.CommitAsync();
            }

            return deleted;
        });

        if (status == CalendarWriteStatus.Success)
        {
            changeNotifier.Notify();
        }

        return status;
    }

    private async ValueTask<CalendarWriteStatus> CancelAsync(DbTransaction tx, CalendarEventEntity series, DateTime original, int? version)
    {
        if (await eventAccessor.UpdateVersionAsync(tx, series.Id, version) is null)
        {
            return CalendarWriteStatus.VersionMismatch;
        }

        var exception = await FindExceptionAsync(tx, series.Id, original);
        if (exception is null)
        {
            var values = CalendarSeries.ToException(series, series, original, original + (series.EndAt - series.StartAt), series.AllDay);
            await InsertAsync(tx, values, series.Id, original, true);
        }
        else
        {
            await UpdateAsync(tx, exception.Id, exception, null, true);
        }

        return CalendarWriteStatus.Success;
    }

    private async ValueTask<CalendarWriteStatus> DeleteFollowingAsync(DbTransaction tx, CalendarEventEntity series, CalendarRecurrence recurrence, DateTime original, int? version)
    {
        if (await EndSeriesAsync(tx, series, CalendarSeries.EndBefore(recurrence, series.AllDay, original), version) is null)
        {
            return CalendarWriteStatus.VersionMismatch;
        }

        await eventAccessor.DeleteExceptionListAsync(tx, series.Id, original);
        return CalendarWriteStatus.Success;
    }

    private ValueTask<int?> EndSeriesAsync(DbTransaction tx, CalendarEventEntity series, CalendarRecurrence before, int? version)
    {
        series.Recurrence = before.ToString();
        series.RecurrenceEndAt = CalendarSeries.EndOf(series, before);
        return UpdateAsync(tx, series.Id, series, version, false);
    }

    private async ValueTask<CalendarEventEntity?> FindExceptionAsync(DbTransaction tx, long seriesId, DateTime original) =>
        (await eventAccessor.QueryExceptionListAsync(tx, seriesId)).Find(x => x.OriginalStartAt?.Ticks == original.Ticks);

    private ValueTask<long> InsertAsync(DbTransaction tx, CalendarEventEntity entity, long? seriesId, DateTime? originalStartAt, bool cancelled) =>
        eventAccessor.InsertAsync(tx, entity.CalendarId, entity.Color, entity.Title, entity.StartAt, entity.EndAt, entity.AllDay, entity.Description, entity.Recurrence, entity.TimeZone, entity.RecurrenceEndAt, seriesId, originalStartAt, cancelled, contextProvider.Current.Now.UtcDateTime);

    private ValueTask<int?> UpdateAsync(DbTransaction tx, long id, CalendarEventEntity entity, int? version, bool cancelled) =>
        eventAccessor.UpdateAsync(tx, id, entity.CalendarId, entity.Color, entity.Title, entity.StartAt, entity.EndAt, entity.AllDay, entity.Description, entity.Recurrence, entity.TimeZone, entity.RecurrenceEndAt, cancelled, version);
}
