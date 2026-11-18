using Portail3R.Data;

namespace Portail3R.Services;

public sealed class ExpirationReservationsService(
    IServiceScopeFactory scopeFactory,
    ILogger<ExpirationReservationsService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var inscriptions = scope.ServiceProvider
                        .GetRequiredService<InscriptionRepository>();

                    await inscriptions.ExpirerReservationsAsync();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Échec de l'expiration des réservations.");
                }
            }
        }
        catch (OperationCanceledException)
        {

        }
    }
}
