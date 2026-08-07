namespace FeedbackETL.Data.Shared.Interfaces.Helpers
{
    /// <summary>Provee utilidades de normalización para identificadores en crudo y valores de cadena extraídos de archivos fuente.</summary>
    public interface IIdNormalizationHelper
    {
        /// <summary>Extrae solo los dígitos numéricos de un identificador en crudo.</summary>
        /// <param name="rawId">Identificador en crudo que puede contener caracteres no numéricos.</param>
        /// <returns>Porción numérica como cadena, o vacío si no se encuentran dígitos.</returns>
        string ExtractNumericId(string? rawId);

        /// <summary>Limpia una cadena de tipo de fuente en crudo eliminando espacios en blanco.</summary>
        /// <param name="rawSource">Etiqueta de tipo de fuente en crudo.</param>
        /// <returns>Cadena no vacía recortada, o <see cref="string.Empty"/> si es nula o solo espacios.</returns>
        string CleanSourceString(string? rawSource);
    }
}
