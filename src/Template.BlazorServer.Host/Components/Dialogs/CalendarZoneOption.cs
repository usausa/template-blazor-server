namespace Template.BlazorServer.Host.Components.Dialogs;

public sealed record CalendarZoneOption(string Name, TimeSpan Offset)
{
    public string Label => ViewHelper.CalendarZoneLabel(Name, Offset);

    public static IReadOnlyList<CalendarZoneOption> Create(IEnumerable<string> names, DateTime utcNow)
    {
        var list = new List<CalendarZoneOption>();
        foreach (var name in names.Distinct(StringComparer.Ordinal))
        {
            if (CalendarTime.IsZoneName(name) && TimeZoneInfo.TryFindSystemTimeZoneById(name, out var zone))
            {
                list.Add(new CalendarZoneOption(name, zone.GetUtcOffset(utcNow)));
            }
        }

        return [.. list.OrderBy(static x => x.Offset).ThenBy(static x => x.Name, StringComparer.Ordinal)];
    }

    public static IEnumerable<string> Search(IEnumerable<CalendarZoneOption> options, string? text)
    {
        var keyword = text?.Trim();
        return options
            .Where(x => String.IsNullOrEmpty(keyword) ||
                        x.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                        OffsetText(x.Offset).Contains(keyword, StringComparison.Ordinal))
            .Select(static x => x.Name);
    }

    public static string LabelOf(IEnumerable<CalendarZoneOption> options, string? name) =>
        options.FirstOrDefault(x => String.Equals(x.Name, name, StringComparison.Ordinal))?.Label ?? name ?? string.Empty;

    private static string OffsetText(TimeSpan offset)
    {
        var value = offset.Duration();
        return String.Create(CultureInfo.InvariantCulture, $"{(offset < TimeSpan.Zero ? "-" : "+")}{value.Hours:00}:{value.Minutes:00}");
    }
}
