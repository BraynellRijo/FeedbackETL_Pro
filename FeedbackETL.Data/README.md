# Organización de `FeedbackETL.Data`

Este proyecto conserva la implementación del ETL en un único ensamblado, separado por módulos funcionales para permitir su crecimiento sin introducir nuevos proyectos todavía.

## Módulos

- `Application`: contratos del flujo, orquestación y pipeline TPL Dataflow.
- `Ingestion/Csv`: filas de entrada, mapeos CsvHelper y extracción de archivos CSV.
- `OperationalStore/Oltp`: entidades, contexto EF Core, contratos y servicios de la base operacional.
- `Warehouse/Olap`: entidades dimensionales, contexto EF Core, contratos y servicios de carga analítica.
- `Shared`: modelos que atraviesan el pipeline, contratos transversales, helpers, servicios compartidos y observabilidad.

## Regla de ubicación

Todo archivo nuevo debe quedar en el módulo dueño de la responsabilidad. `Shared` solo admite elementos usados por más de un módulo; un contrato debe vivir junto al módulo que define ese límite. El `Worker` se limita a componer dependencias y ejecutar el pipeline.

## Fase activa

El Worker ejecuta actualmente solo la fase dimensional: carga masiva de catálogos OLTP, sincronización masiva de dimensiones OLAP y publicación de una caché inmutable de claves. La carga de feedback y de la tabla de hechos permanece compilada como trabajo futuro, pero no está registrada ni se ejecuta.

La sincronización aplica de forma idempotente la migración aditiva ubicada en `Warehouse/Olap/Persistence/Migrations` antes de cargar `DimSource` y `DimCustomer`.
