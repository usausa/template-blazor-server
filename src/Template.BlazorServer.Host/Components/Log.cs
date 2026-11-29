namespace Template.BlazorServer.Host.Components;

internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled component exception.")]
    public static partial void ErrorComponentException(this ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Error, Message = "Refresh failed.")]
    public static partial void ErrorRefreshFailed(this ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Error, Message = "Page load failed.")]
    public static partial void ErrorPageLoadFailed(this ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Error, Message = "Page write failed.")]
    public static partial void ErrorPageWriteFailed(this ILogger logger, Exception ex);
}
