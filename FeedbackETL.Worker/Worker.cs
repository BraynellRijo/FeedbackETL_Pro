using FeedbackETL.Application.Interfaces;

namespace FeedbackETL.Worker
{
    /// <summary>Servicio en segundo plano que ejecuta el pipeline ETL al iniciar la aplicación.</summary>
    public class Worker(
        ILogger<Worker> logger, 
        IServiceScopeFactory serviceScopeFactory) : BackgroundService
    {

        /// <summary>Ejecuta el pipeline ETL una vez dentro de un proveedor de servicios con ámbito (scoped).</summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Inicio del worker a las: {time}", DateTimeOffset.UtcNow);
            
            try
            {
                using var scope = serviceScopeFactory.CreateScope();
                var orchestrator = scope.ServiceProvider.GetRequiredService<IFeedbackETLOrchestrator>();

                await orchestrator.RunPipelineAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "El Worker capturó una falla catastrófica en el Orquestador.");
                Environment.Exit(1);
            }

            logger.LogInformation("Finalización del worker a las: {time}", DateTimeOffset.UtcNow);
        }
    }
}
