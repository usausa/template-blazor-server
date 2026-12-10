namespace Template.BlazorServer.Host.Components.Pages.MusselChart;

using global::MusselChart;

public sealed partial class ChartsPage
{
    private static readonly DateTime Start = new(2026, 7, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static readonly ChartThreshold[] TemperatureThresholds =
    [
        new() { Level = ChartThresholdLevel.Good },
        new() { Value = 28, Level = ChartThresholdLevel.Warning, Label = "28 °C" },
        new() { Value = 32, Level = ChartThresholdLevel.Critical, Label = "32 °C" }
    ];

    private static readonly ChartThreshold[] HumidityThresholds =
    [
        new() { Value = 80, Level = ChartThresholdLevel.Warning, Label = "80%", YAxis = ChartAxisTarget.Secondary }
    ];

    private static readonly WeatherPoint[] Weather = Enumerable.Range(0, 48)
        .Select(static i => new WeatherPoint(
            Start.AddHours(i),
            24 + (7 * Math.Sin((i - 9) * Math.PI / 12)) + ((i % 5) * 0.3),
            23 + (8 * Math.Sin((i - 8) * Math.PI / 12)) - ((i % 3) * 0.4),
            65 - (20 * Math.Sin((i - 9) * Math.PI / 12))))
        .ToArray();

    private static readonly ValuePoint[] Setpoints =
    [
        new(Start, 18),
        new(Start.AddHours(6), 22),
        new(Start.AddHours(9), 19),
        new(Start.AddHours(17), 22),
        new(Start.AddHours(23), 18),
        new(Start.AddDays(1), 18)
    ];

    private static readonly ValuePoint[] Room = CreateRoom();

    private static readonly SensorPoint[] Sensors = Enumerable.Range(0, 13)
        .Select(static i => new SensorPoint(
            Start.AddHours(i * 2),
            Math.Round(62 + (16 * Math.Sin(i * 0.7)), 1),
            Math.Round(40 + (12 * Math.Cos(i * 0.55)), 1),
            Math.Round(18 + ((i % 4) * 5) + (3 * Math.Sin(i)), 1)))
        .ToArray();

    private static readonly LatencyPoint[] Latency = Enumerable.Range(0, 48)
        .Select(static i => new LatencyPoint(
            Start.AddHours(i),
            ((i % 11) == 7) ? 0 : Math.Round(0.002 * Math.Pow(10, 1.4 * (0.5 + (0.5 * Math.Sin(i * 0.45)))), 5),
            Math.Round(0.05 * Math.Pow(10, 2.2 * (0.5 + (0.5 * Math.Sin((i * 0.3) + 1)))), 4)))
        .ToArray();

    private static readonly ValuePoint[] Profits = Enumerable.Range(0, 14)
        .Select(static i => new ValuePoint(Start.AddDays(i), Math.Round((Math.Sin(i * 0.9) * 120) + (i * 8) - 30)))
        .ToArray();

    private static readonly ValuePoint[] Empty = [];

    private static ValuePoint[] CreateRoom()
    {
        var room = new ValuePoint[49];
        var value = 18.5;
        for (var i = 0; i < room.Length; i++)
        {
            var time = Start.AddMinutes(i * 30);
            var target = Setpoints.Last(x => x.Time <= time).Value;
            value += ((target - value) * 0.35) + (((i % 3) - 1) * 0.1);
            room[i] = new ValuePoint(time, Math.Round(value, 2));
        }

        return room;
    }
}

internal sealed record WeatherPoint(DateTime Time, double Tokyo, double Osaka, double Humidity);

internal sealed record ValuePoint(DateTime Time, double Value);

internal sealed record SensorPoint(DateTime Time, double First, double Second, double Third);

internal sealed record LatencyPoint(DateTime Time, double Median, double Tail);
