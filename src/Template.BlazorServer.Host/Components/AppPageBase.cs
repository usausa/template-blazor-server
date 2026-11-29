namespace Template.BlazorServer.Host.Components;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using MudBlazor;

using Template.BlazorServer.Host.Application.Context;
using Template.BlazorServer.Models;

public abstract class AppPageBase : AppComponentBase, IHandleEvent
{
    private const string LoadFailedMessage = "読み込めませんでした。";

    private const string WriteFailedMessage = "処理できませんでした。";

    private CancellationTokenSource? cancellation;

    private bool gridFailed;

    [Inject]
    private BlazorServiceScope ServiceScope { get; set; } = default!;

    [Inject]
    public required ILogger<AppPageBase> Logger { get; set; }

    [Inject]
    public required ISnackbar Snackbar { get; set; }

    [CascadingParameter]
    protected Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    protected bool Busy { get; private set; }

    protected bool IsLoading { get; private set; }

    protected bool IsRunning { get; private set; }

    protected bool IsBusy => IsLoading || IsRunning || Busy;

    protected string? ErrorMessage { get; set; }

    protected CancellationToken CancellationToken => (cancellation ??= new CancellationTokenSource()).Token;

    Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem item, object? arg) => HandleEventAsync(item, arg);

    protected async Task HandleEventAsync(EventCallbackWorkItem callback, object? arg)
    {
        using var scope = ServiceScope.Begin(await ServiceScope.PrepareAsync(AuthenticationState));

        var task = callback.InvokeAsync(arg);
        var shouldAwait = task.Status != TaskStatus.RanToCompletion && task.Status != TaskStatus.Canceled;
        StateHasChanged();
        if (shouldAwait)
        {
            try
            {
                await task;
            }
            catch
            {
                if (task.IsCanceled)
                {
                    return;
                }

                throw;
            }

            StateHasChanged();
        }
    }

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        var authenticationState = parameters.GetValueOrDefault(nameof(AuthenticationState), AuthenticationState);
        using var scope = ServiceScope.Begin(await ServiceScope.PrepareAsync(authenticationState));
        await base.SetParametersAsync(parameters);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && (cancellation is not null))
        {
            cancellation.Cancel();
            cancellation.Dispose();
            cancellation = null;
        }

        base.Dispose(disposing);
    }

    protected async Task RunAsync(Func<Task> action)
    {
        if (Busy)
        {
            return;
        }

        Busy = true;
        try
        {
            await action();
        }
        finally
        {
            Busy = false;
        }
    }

    protected async Task LoadAsync(Func<Task> load)
    {
        IsLoading = true;
        ErrorMessage = null;
        gridFailed = false;
        try
        {
            await load();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.ErrorPageLoadFailed(ex);
            ErrorMessage = LoadFailedMessage;
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task<GridData<T>> LoadGridAsync<T>(Func<ValueTask<PagedResult<T>>> load)
    {
        try
        {
            var result = await load();
            if (gridFailed)
            {
                gridFailed = false;
                ErrorMessage = null;
                StateHasChanged();
            }

            return new GridData<T> { TotalItems = result.Total, Items = result.Items };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.ErrorPageLoadFailed(ex);
            gridFailed = true;
            ErrorMessage = LoadFailedMessage;
            StateHasChanged();
            return new GridData<T> { Items = [] };
        }
    }

    protected async Task WriteAsync(Func<Task> operation, Func<Task>? reload = null)
    {
        IsRunning = true;
        ErrorMessage = null;
        gridFailed = false;
        try
        {
            await operation();
            if (reload is not null)
            {
                await reload();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.ErrorPageWriteFailed(ex);
            ErrorMessage = WriteFailedMessage;
            Snackbar.AddError(WriteFailedMessage);
        }
        finally
        {
            IsRunning = false;
        }
    }
}
