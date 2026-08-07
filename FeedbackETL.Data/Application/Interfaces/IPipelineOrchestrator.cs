namespace FeedbackETL.Data.Application.Interfaces;

public interface IPipelineOrchestrator
{
    Task RunAsync(CancellationToken cancellationToken);
}
