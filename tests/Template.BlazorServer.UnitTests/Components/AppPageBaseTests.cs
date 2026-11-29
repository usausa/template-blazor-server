namespace Template.BlazorServer.Components;

using Template.BlazorServer.Host.Components;

public sealed class AppPageBaseTests
{
    [Fact]
    public async Task RunIgnoresCallWhileBusy()
    {
        // Arrange
        using var page = new TestPage();
        var source = new TaskCompletionSource();
        var calls = 0;
        var first = page.CallAsync(() => source.Task);

        // Act
        await page.CallAsync(() =>
        {
            calls++;
            return Task.CompletedTask;
        });
        var busy = page.IsBusy;
        source.SetResult();
        await first;

        // Assert
        Assert.True(busy);
        Assert.Equal(0, calls);
        Assert.False(page.IsBusy);
    }

    [Fact]
    public async Task RunResetsBusyWhenActionThrows()
    {
        // Arrange
        using var page = new TestPage();
        var calls = 0;

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => page.CallAsync(static () => throw new InvalidOperationException()));
        await page.CallAsync(() =>
        {
            calls++;
            return Task.CompletedTask;
        });

        // Assert
        Assert.False(page.IsBusy);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task RunRunsAgainRightAfterFinished()
    {
        // Arrange
        using var page = new TestPage();
        var calls = 0;
        Task Action()
        {
            calls++;
            return Task.CompletedTask;
        }

        // Act
        await page.CallAsync(Action);
        await page.CallAsync(Action);

        // Assert
        Assert.Equal(2, calls);
    }

    private sealed class TestPage : AppPageBase
    {
        public bool IsBusy => Busy;

        public Task CallAsync(Func<Task> action) => RunAsync(action);
    }
}
