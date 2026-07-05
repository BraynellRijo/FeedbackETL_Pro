namespace FeedbackETL.Infrastructure.Features.Models.CSV;

/// <summary>Representa una fila del archivo CSV de Clientes.</summary>
public record CSVCustomerRow
{
    /// <summary>ID del cliente.</summary>
    public int Id { get; init; }
    /// <summary>Nombre completo del cliente.</summary>
    public string Name { get; init; }
    /// <summary>Correo electrónico del cliente.</summary>
    public string Email { get; init; }
}