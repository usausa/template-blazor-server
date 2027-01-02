namespace Template.BlazorServer.Host.Application.Context;

using Microsoft.AspNetCore.Components.Authorization;

public sealed class BlazorServiceScope
{
    private readonly TimeProvider timeProvider;

    private readonly ApplicationServiceContextProvider provider;

    public BlazorServiceScope(
        TimeProvider timeProvider,
        ApplicationServiceContextProvider provider)
    {
        this.timeProvider = timeProvider;
        this.provider = provider;
    }

    public async ValueTask<Func<ServiceContext>> PrepareAsync(Task<AuthenticationState> authenticationState)
    {
        var state = await authenticationState;
        var userId = HttpServiceContext.GetUserId(state.User);
        return () => new ServiceContext(timeProvider.GetLocalNow(), userId);
    }

    public IDisposable Begin(Func<ServiceContext> factory) => provider.Begin(factory);
}
