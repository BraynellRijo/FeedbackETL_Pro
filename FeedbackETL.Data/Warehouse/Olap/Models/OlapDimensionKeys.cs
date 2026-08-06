namespace FeedbackETL.Data.Warehouse.Olap.Models
{
    /// <summary>Claves de dimensión OLAP resueltas para un feedback procesado, usadas para construir la tabla de hechos.</summary>
    public class OlapDimensionKeys
    {
        /// <summary>Clave de la dimensión de producto.</summary>
        public int ProductKey { get; set; }

        /// <summary>Clave de la dimensión de cliente.</summary>
        public int CustomerKey { get; set; }

        /// <summary>Clave de la dimensión de fecha (AAAAMMDD).</summary>
        public int DateKey { get; set; }

        /// <summary>Clave de la dimensión de fuente.</summary>
        public int SourceKey { get; set; }

        /// <summary>Clave de la dimensión de sentimiento.</summary>
        public byte SentimentKey { get; set; }
    }
}
