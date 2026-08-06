namespace FeedbackETL.Data.Application.Contracts;

public interface IDimensionLoadOrchestrator
{
    Task RunAsync(CancellationToken cancellationToken);
}
