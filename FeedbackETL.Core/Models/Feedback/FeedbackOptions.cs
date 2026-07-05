namespace FeedbackETL.Core.Models.Feedback
{
    /// <summary>Opciones de configuración vinculadas desde la sección <c>FeedBackOptions</c> de appsettings.</summary>
    public class FeedbackOptions
    {
        /// <summary>Nombre de la sección de configuración en appsettings.json.</summary>
        public const string SectionName = "FeedBackOptions";

        /// <summary>Cadena de conexión a SQL Server para la base de datos OLTP.</summary>
        public string ConnectionString { get; set; }
        /// <summary>Diccionario de nombres lógicos de origen a rutas de archivo CSV.</summary>
        public Dictionary<string, string> CSVPaths { get; init; }
    }
}
