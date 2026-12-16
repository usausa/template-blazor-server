namespace Template.BlazorServer.Infrastructure.Holidays;

public sealed class FileHolidayProviderTests : IDisposable
{
    private const string Header = "国民の祝日・休日月日,国民の祝日・休日名称";

    private readonly string root = Path.Combine(Path.GetTempPath(), "template-holiday-tests", Guid.NewGuid().ToString("N"));

    public FileHolidayProviderTests()
    {
        Directory.CreateDirectory(root);
    }

    public void Dispose()
    {
        Directory.Delete(root, true);
    }

    [Fact]
    public async Task QueryReturnsHolidaysInRangeOrderedByDate()
    {
        // Arrange
        var path = await WriteAsync("2026/5/6,休日", "2026/5/4,みどりの日", string.Empty, "2026/5/3,憲法記念日", "2026/5/5,こどもの日");
        var provider = new FileHolidayProvider(new FileHolidayProviderOption { Path = path });

        // Act
        var holidays = await provider.QueryAsync(new DateOnly(2026, 5, 4), new DateOnly(2026, 5, 6), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new Holiday(new DateOnly(2026, 5, 4), "みどりの日"), new Holiday(new DateOnly(2026, 5, 5), "こどもの日")], holidays);
    }

    [Fact]
    public async Task QueryReturnsEmptyWhenPathIsEmpty()
    {
        // Arrange
        var provider = new FileHolidayProvider(new FileHolidayProviderOption());

        // Act
        var holidays = await provider.QueryAsync(new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(holidays);
    }

    [Theory]
    [InlineData("2026-01-01,元日")]
    [InlineData("2026/2/30,休日")]
    [InlineData("2026/1/1,")]
    [InlineData("2026/1/1")]
    public async Task QueryThrowsWithLineNumberWhenLineIsInvalid(string line)
    {
        // Arrange
        var path = await WriteAsync("2026/1/1,元日", line);
        var provider = new FileHolidayProvider(new FileHolidayProviderOption { Path = path });

        // Act
        var exception = await Assert.ThrowsAsync<FormatException>(async () => await provider.QueryAsync(new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("line=[3]", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BundledFileContainsHolidays()
    {
        // Arrange
        var provider = new FileHolidayProvider(new FileHolidayProviderOption { Path = Path.Combine(AppContext.BaseDirectory, "Assets", "Data", "Holidays.csv") });

        // Act
        var holidays = await provider.QueryAsync(new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(18, holidays.Count);
        Assert.Contains(new Holiday(new DateOnly(2026, 9, 22), "休日"), holidays);
    }

    private async Task<string> WriteAsync(params string[] lines)
    {
        var path = Path.Combine(root, "holidays.csv");
        await File.WriteAllLinesAsync(path, [Header, .. lines], TestContext.Current.CancellationToken);
        return path;
    }
}
