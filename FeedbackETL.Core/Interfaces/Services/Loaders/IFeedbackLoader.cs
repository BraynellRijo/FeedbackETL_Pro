using FeedbackETL.Core.Models.Feedback;

namespace FeedbackETL.Core.Interfaces.Services.Loaders
{
    /// <summary>Persiste un registro de feedback transformado en el almacén de datos destino.</summary>
    public interface IFeedbackLoader
    {
        /// <summary>Carga un único registro de feedback procesado (inserta o actualiza mediante procedimiento almacenado upsert).</summary>
        /// <param name="feedback">El feedback transformado a persistir.</param>
        /// <param name="cancellationToken">Token para cancelar la operación.</param>
        Task LoadFeedbackAsync(ProcessedFeedback feedback, CancellationToken cancellationToken);
    }
}
