using FeedbackETL.Data.Shared.Models.Feedback;

namespace FeedbackETL.Data.OperationalStore.Oltp.Interfaces
{
    /// <summary>Persiste un registro de feedback transformado en el almacén de datos destino.</summary>
    public interface ILoader
    {
        /// <summary>Carga un único registro de feedback procesado (inserta o actualiza mediante procedimiento almacenado upsert).</summary>
        /// <param name="feedback">El feedback transformado a persistir.</param>
        /// <param name="cancellationToken">Token para cancelar la operación.</param>
        Task LoadBatchAsync(IReadOnlyCollection<ProcessedFeedback> feedback, CancellationToken cancellationToken);
    }
}
