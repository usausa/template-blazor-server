namespace Template.BlazorServer;

using System.Globalization;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using Template.BlazorServer.Infrastructure.Holidays;

public sealed class E2EApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string databaseFile = $"e2e-{Guid.NewGuid():N}.db";

    private readonly string storageRoot = Path.Combine(Path.GetTempPath(), "template-blazor-server-e2e", Guid.NewGuid().ToString("N"));

    private readonly string holidayFile = Path.Combine(Path.GetTempPath(), $"template-blazor-server-e2e-{Guid.NewGuid():N}.csv");

    public IReadOnlyList<Holiday> Holidays { get; init; } = [];

    public string ServerAddress
    {
        get
        {
            var server = Services.GetRequiredService<IServer>();
            return server.Features.Get<IServerAddressesFeature>()!.Addresses.First();
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("http_ports", string.Empty);
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={databaseFile};Pooling=False;Foreign Keys=True");
        builder.UseSetting("Storage:Root", storageRoot);
        builder.UseSetting("Holiday:Path", WriteHolidays());
        builder.UseSetting("Prometheus:Uri", string.Empty);
        builder.UseSetting("Notification:Enable", "false");
        builder.UseSetting("Profiler:SqlLog:Enable", "false");
        builder.UseSetting("Profiler:SqlTelemetry:Enable", "false");
        builder.UseSetting("Log:HttpLog", "false");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && File.Exists(databaseFile))
        {
            try
            {
                File.Delete(databaseFile);
            }
            catch (IOException)
            {
                // Ignore
            }
        }

        if (disposing && Directory.Exists(storageRoot))
        {
            try
            {
                Directory.Delete(storageRoot, true);
            }
            catch (IOException)
            {
                // Ignore
            }
        }

        if (disposing && File.Exists(holidayFile))
        {
            try
            {
                File.Delete(holidayFile);
            }
            catch (IOException)
            {
                // Ignore
            }
        }
    }

    private string WriteHolidays()
    {
        if (Holidays.Count == 0)
        {
            return string.Empty;
        }

        File.WriteAllLines(holidayFile, ["月日,名前", .. Holidays.Select(static x => String.Create(CultureInfo.InvariantCulture, $"{x.Date:yyyy/M/d},{x.Name}"))]);
        return holidayFile;
    }
}
