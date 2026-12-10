namespace Template.BlazorServer.Host.Components.Pages.MusselChart;

using global::MusselChart;

public sealed class MonitorFeed : IDisposable
{
    private const int HistoryCount = 190;

    private const int TrendCount = 30;

    private const int AnnotationCycle = 90;

    private const int DeployAt = 30;

    private const int BackupAt = 60;

    private const int BackupLength = 20;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private static readonly double[] LoadTargets = [32, 24, 38, 20];

    private readonly Lock sync = new();

    private readonly TimeProvider timeProvider;

    private readonly double[] levels = [28, 21, 34, 17];

    private readonly double[] loads = new double[4];

    private EventHandler? updated;

    private CancellationTokenSource? cts;

    private bool disposed;

    private double receiveLevel = 220;

    private double sendLevel = 90;

    private double receive;

    private double send;

    private uint noise = 2463534242;

    private int count;

    public event EventHandler? Updated
    {
        add
        {
            lock (sync)
            {
                if ((updated is null) && !disposed)
                {
                    Fill();
                    cts = new CancellationTokenSource();
                    _ = RunAsync(cts.Token);
                }

                updated += value;
            }
        }
        remove
        {
            lock (sync)
            {
                updated -= value;
                if (updated is null)
                {
                    Stop();
                }
            }
        }
    }

    public ChartRingBuffer<MonitorSample> Samples { get; } = new(HistoryCount);

    public ChartRingBuffer<double> CpuTrend { get; } = new(TrendCount);

    public ChartRingBuffer<double> MemoryTrend { get; } = new(TrendCount);

    public ChartRingBuffer<double> TemperatureTrend { get; } = new(TrendCount);

    public ChartRingBuffer<double> NetworkTrend { get; } = new(TrendCount);

    public IReadOnlyList<ChartEntry> Disks { get; } =
    [
        new("C: System", 57, null, 100),
        new("D: Data", 23, null, 100),
        new("E: Work", 67, null, 100),
        new("F: Backup", 82, null, 100)
    ];

    public IReadOnlyList<ChartAnnotation> Annotations { get; private set; } = [];

    public double Cpu { get; private set; }

    public double Memory { get; private set; } = 53;

    public double Temperature { get; private set; } = 54;

    public double Network { get; private set; }

    public MonitorFeed(TimeProvider timeProvider)
    {
        this.timeProvider = timeProvider;
    }

    public void Dispose()
    {
        lock (sync)
        {
            disposed = true;
            updated = null;
            Stop();
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(Interval, timeProvider);
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                EventHandler? handlers;
                lock (sync)
                {
                    Add(timeProvider.GetUtcNow().UtcDateTime);
                    handlers = updated;
                }

                handlers?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped
        }
    }

    private void Stop()
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
    }

    private void Fill()
    {
        Annotations = [];
        count = 0;

        var time = timeProvider.GetUtcNow().UtcDateTime - (Interval * (HistoryCount - 1));
        for (var i = 0; i < HistoryCount; i++)
        {
            Add(time);
            time += Interval;
        }
    }

    private void Add(DateTime time)
    {
        for (var i = 0; i < loads.Length; i++)
        {
            levels[i] = Math.Clamp(levels[i] + (NextNoise() * 3) + ((LoadTargets[i] - levels[i]) * 0.05), 8, 75);
            loads[i] = Math.Clamp(levels[i] + (NextNoise() * 6) + ((NextNoise() > 0.9) ? 20 : 0), 1, 99);
        }

        Cpu = loads.Average();
        Memory = Math.Clamp(Memory + (NextNoise() * 0.4) + ((55 - Memory) * 0.02), 38, 72);
        Temperature = Math.Clamp(Temperature + ((36 + (Cpu * 0.5) - Temperature) * 0.2) + (NextNoise() * 0.8), 40, 92);
        receiveLevel = Math.Clamp(receiveLevel + (NextNoise() * 40) + ((260 - receiveLevel) * 0.08), 60, 900);
        sendLevel = Math.Clamp(sendLevel + (NextNoise() * 15) + ((100 - sendLevel) * 0.08), 20, 400);
        receive = Math.Clamp(receiveLevel + (NextNoise() * 80) + ((NextNoise() > 0.85) ? 350 : 0), 5, 1200);
        send = Math.Clamp(sendLevel + (NextNoise() * 30) + ((NextNoise() > 0.9) ? 120 : 0), 2, 600);
        Network = receive + send;

        var queue = Math.Round(Math.Max(0, (Cpu / 15) + (NextNoise() * 2)));
        Samples.Push(new MonitorSample(time, loads[0], loads[1], loads[2], loads[3], receive, send, queue));
        CpuTrend.Push(Cpu);
        MemoryTrend.Push(Memory);
        TemperatureTrend.Push(Temperature);
        NetworkTrend.Push(Network);
        Annotate(time);
    }

    private void Annotate(DateTime time)
    {
        count++;
        var phase = count % AnnotationCycle;
        ChartAnnotation? added = null;
        if (phase == DeployAt)
        {
            added = new ChartReferenceLine { Axis = ChartAnnotationAxis.X, Time = time, Label = "Deploy", Color = "#FF9830" };
        }
        else if (phase == BackupAt)
        {
            added = new ChartReferenceBand { Axis = ChartAnnotationAxis.X, StartTime = time, EndTime = time + (Interval * BackupLength), Label = "Backup" };
        }

        var oldest = time - (Interval * HistoryCount);
        var expired = Annotations.Any(x => EndOf(x) < oldest);
        if ((added is null) && !expired)
        {
            return;
        }

        var kept = Annotations.Where(x => EndOf(x) >= oldest);
        Annotations = added is null ? [.. kept] : [.. kept, added];
    }

    private double NextNoise()
    {
        noise ^= noise << 13;
        noise ^= noise >> 17;
        noise ^= noise << 5;
        return ((noise / (double)UInt32.MaxValue) * 2) - 1;
    }

    private static DateTime EndOf(ChartAnnotation annotation) => annotation switch
    {
        ChartReferenceBand band => band.EndTime ?? DateTime.MinValue,
        ChartReferenceLine line => line.Time ?? DateTime.MinValue,
        _ => DateTime.MinValue
    };
}
