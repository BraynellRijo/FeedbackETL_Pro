namespace FeedbackETL.Infrastructure.Features.Models.CSV
{
    /// <summary>Representa una fila del archivo CSV de Productos.</summary>
    public record CSVProductRow
    {
        /// <summary>ID del producto.</summary>
        public int Id { get; init; }
        /// <summary>Nombre del producto.</summary>
        public string Name { get; init; }
        /// <summary>Nombre de la categoría a la que pertenece el producto.</summary>
        public string CategoryName { get; init; }
    }
}
