namespace Template.BlazorServer.Infrastructure.Holidays;

public interface IHolidayProvider
{
    ValueTask<IReadOnlyList<Holiday>> QueryAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
}
