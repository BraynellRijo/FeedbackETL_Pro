namespace FeedbackETL.Data.Shared.Interfaces.Helpers;

/// <summary>Fábrica que proporciona instancias de ClassMap de CsvHelper para un tipo de fila CSV dado, abstrayendo los registros de mapeo de la lógica del lector.</summary>
public interface ICsvMapperFactory
{
    /// <summary>Retorna un ClassMap de CsvHelper para el tipo de fila especificado.</summary>
    /// <param name="rowType">El tipo del modelo de fila CSV (ej. <c>CSVProductRow</c>).</param>
    /// <returns>Una instancia de <c>ClassMap</c> (encapsulada como <see cref="object"/>).</returns>
    object GetMap(Type rowType);
}
