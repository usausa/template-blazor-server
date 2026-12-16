namespace Template.BlazorServer.Infrastructure.Holidays;

public sealed class FileHolidayProvider : IHolidayProvider
{
    private const string DateFormat = "yyyy/M/d";

    private readonly string path;

    private Holiday[]? holidays;

    public FileHolidayProvider(FileHolidayProviderOption options)
    {
        path = options.Path;
    }

    public async ValueTask<IReadOnlyList<Holiday>> QueryAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        if (String.IsNullOrEmpty(path))
        {
            return [];
        }

        holidays ??= await LoadAsync(path, cancellationToken);
        return holidays.Where(x => (x.Date >= startDate) && (x.Date < endDate)).ToArray();
    }

    private static async ValueTask<Holiday[]> LoadAsync(string path, CancellationToken cancellationToken)
    {
        var list = new List<Holiday>();
        var number = 0;
        await foreach (var line in File.ReadLinesAsync(path, cancellationToken))
        {
            number++;
            if ((number == 1) || String.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var index = line.IndexOf(',', StringComparison.Ordinal);
            var name = index < 0 ? string.Empty : line[(index + 1)..].Trim();
            if ((index < 0) ||
                !DateOnly.TryParseExact(line.AsSpan(0, index).Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                (name.Length == 0))
            {
                throw new FormatException(String.Create(CultureInfo.InvariantCulture, $"Invalid holiday. path=[{path}], line=[{number}]"));
            }

            list.Add(new Holiday(date, name));
        }

        return [.. list.OrderBy(static x => x.Date)];
    }
}
