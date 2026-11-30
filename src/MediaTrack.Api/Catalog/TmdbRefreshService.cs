namespace MediaTrack.Api.Catalog;

public sealed partial class TmdbRefreshService(
    IServiceScopeFactory scopes,
    ILogger<TmdbRefreshService> logger
) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var refreshed = await scope
                    .ServiceProvider.GetRequiredService<TmdbRefresher>()
                    .RefreshStaleAsync(stoppingToken);
                LogRefreshed(refreshed);
            }
            // A failed run must not stop the API; the next run retries.
            catch (Exception e) when (e is not OperationCanceledException)
            {
                LogRunFailed(e);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Refreshed {Count} TMDB items")]
    private partial void LogRefreshed(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "TMDB refresh run failed")]
    private partial void LogRunFailed(Exception exception);
}
