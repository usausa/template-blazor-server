namespace Template.BlazorServer.Components;

using Bunit;

using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

using MudBlazor;

using Template.BlazorServer.Host.Components;
using Template.BlazorServer.Models;

public sealed class AppPageBaseTests : MudBlazorTestBase
{
    public AppPageBaseTests()
    {
        AddAuthorization().SetAuthorized("user");
    }

    [Fact]
    public async Task RunIgnoresCallWhileBusy()
    {
        // Arrange
        var cut = Render<TestPage>();
        var source = new TaskCompletionSource();
        var calls = 0;
        var first = cut.InvokeAsync(() => cut.Instance.Run(() => source.Task));

        // Act
        await cut.InvokeAsync(() => cut.Instance.Run(() =>
        {
            calls++;
            return Task.CompletedTask;
        }));
        var guarded = cut.Instance.Guarded;
        var busy = cut.Instance.PageBusy;
        source.SetResult();
        await first;

        // Assert
        Assert.True(guarded);
        Assert.True(busy);
        Assert.Equal(0, calls);
        Assert.False(cut.Instance.PageBusy);
    }

    [Fact]
    public async Task RunResetsBusyWhenActionThrows()
    {
        // Arrange
        var cut = Render<TestPage>();
        var calls = 0;

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.Run(static () => throw new InvalidOperationException())));
        await cut.InvokeAsync(() => cut.Instance.Run(() =>
        {
            calls++;
            return Task.CompletedTask;
        }));

        // Assert
        Assert.False(cut.Instance.Guarded);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task RunRunsAgainRightAfterFinished()
    {
        // Arrange
        var cut = Render<TestPage>();
        var calls = 0;
        Task Action()
        {
            calls++;
            return Task.CompletedTask;
        }

        // Act
        await cut.InvokeAsync(() => cut.Instance.Run(Action));
        await cut.InvokeAsync(() => cut.Instance.Run(Action));

        // Assert
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task LoadShowsFixedMessageWhenFailed()
    {
        // Arrange
        var cut = Render<TestPage>();
        var source = new TaskCompletionSource();
        var loading = cut.InvokeAsync(() => cut.Instance.Load(() => source.Task));
        var busy = cut.Instance.PageBusy;

        // Act
        source.SetException(new InvalidOperationException("detail"));
        await loading;

        // Assert
        Assert.True(busy);
        Assert.False(cut.Instance.PageBusy);
        Assert.Equal("読み込めませんでした。", cut.Instance.Error);
    }

    [Fact]
    public async Task LoadPassesCancellationThrough()
    {
        // Arrange
        var cut = Render<TestPage>();

        // Act
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cut.InvokeAsync(() => cut.Instance.Load(static () => throw new OperationCanceledException())));

        // Assert
        Assert.Null(cut.Instance.Error);
        Assert.False(cut.Instance.PageBusy);
    }

    [Fact]
    public async Task LoadGridShowsFailureAndClearsOnlyItsOwn()
    {
        // Arrange
        var cut = Render<TestPage>();

        // Act
        var failed = await cut.InvokeAsync(() => cut.Instance.LoadGrid(static () => throw new InvalidOperationException()));
        var failedMarkup = cut.Markup;
        var loaded = await cut.InvokeAsync(() => cut.Instance.LoadGrid(static () => ValueTask.FromResult(new PagedResult<int>(2, 0, 10, [1, 2]))));
        var loadedMarkup = cut.Markup;
        await cut.InvokeAsync(() => cut.Instance.Load(static () => throw new InvalidOperationException()));
        await cut.InvokeAsync(() => cut.Instance.LoadGrid(static () => ValueTask.FromResult(new PagedResult<int>(0, 0, 10, []))));

        // Assert
        Assert.Equal(0, failed.TotalItems);
        Assert.Equal("読み込めませんでした。", failedMarkup);
        Assert.Equal(2, loaded.TotalItems);
        Assert.Empty(loadedMarkup);
        Assert.Equal("読み込めませんでした。", cut.Instance.Error);
    }

    [Fact]
    public async Task WriteShowsFixedMessageAndSnackbarWhenFailed()
    {
        // Arrange
        var cut = Render<TestPage>();
        var reloaded = false;

        // Act
        await cut.InvokeAsync(() => cut.Instance.Write(
            static () => throw new InvalidOperationException("detail"),
            () =>
            {
                reloaded = true;
                return Task.CompletedTask;
            }));

        // Assert
        Assert.Equal("処理できませんでした。", cut.Instance.Error);
        Assert.Contains(Services.GetRequiredService<ISnackbar>().ShownSnackbars, static x => x.Message == "処理できませんでした。");
        Assert.False(reloaded);
        Assert.False(cut.Instance.PageBusy);
    }

    [Fact]
    public async Task WriteReloadsAfterOperation()
    {
        // Arrange
        var cut = Render<TestPage>();
        var steps = new List<string>();

        // Act
        await cut.InvokeAsync(() => cut.Instance.Write(
            () =>
            {
                steps.Add("write");
                return Task.CompletedTask;
            },
            () =>
            {
                steps.Add("reload");
                return Task.CompletedTask;
            }));

        // Assert
        Assert.Equal(["write", "reload"], steps);
        Assert.Null(cut.Instance.Error);
    }

    [Fact]
    public void CancellationTokenIsCanceledWhenDisposed()
    {
        // Arrange
        var cut = Render<TestPage>();
        var token = cut.Instance.Token;

        // Act
        cut.Instance.Dispose();

        // Assert
        Assert.True(token.IsCancellationRequested);
    }

    public sealed class TestPage : AppPageBase
    {
        public bool Guarded => Busy;

        public bool PageBusy => IsBusy;

        public string? Error => ErrorMessage;

        public CancellationToken Token => CancellationToken;

        public Task Run(Func<Task> action) => RunAsync(action);

        public Task Load(Func<Task> load) => LoadAsync(load);

        public Task Write(Func<Task> operation, Func<Task> reload) => WriteAsync(operation, reload);

        public Task<GridData<int>> LoadGrid(Func<ValueTask<PagedResult<int>>> load) => LoadGridAsync(load);

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ErrorMessage);
    }
}
