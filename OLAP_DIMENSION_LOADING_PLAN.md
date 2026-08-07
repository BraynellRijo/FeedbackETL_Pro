# Plan de Implementación: Carga de Dimensiones OLAP

**Proyecto:** FeedbackETL  
**Fecha:** 2026-08-06  
**Versión:** 1.0  
**Estado:** Listo para implementación por agente

---

## 📋 Resumen Ejecutivo

Este documento describe el plan completo para implementar una estrategia robusta, escalable y mantenible de carga de dimensiones en el almacén de datos OLAP (`FeedbackDBOLAP`). El plan abarca desde correcciones críticas de diseño (SCD Type 2, rediseño de DimSource) hasta optimizaciones de rendimiento (batching, particionado) y capacidades operacionales (cargas incrementales, dimensiones tardías, observabilidad).

---

## 🏗️ Arquitectura Actual (Baseline)

### Flujo de Datos Existente

```
┌─────────────┐     ┌──────────────┐     ┌─────────────┐     ┌──────────────┐
│   Archivos  │────▶│  CatalogSync │────▶│   OLTP DB   │────▶│ OlapCatalog  │
│    CSV      │     │  (OLTP)      │     │  (Master)   │     │  Synchronizer│
└─────────────┘     └──────────────┘     └─────────────┘     └──────────────┘
                                                                       │
                                                                       ▼
┌─────────────┐     ┌──────────────┐     ┌─────────────┐     ┌──────────────┐
│   Archivos  │────▶│ CSVExtractor │────▶│  Pipeline   │────▶│ DimensionLdr │
│  Feedback   │     │  (3 fuentes) │     │  (TPL DF)   │     │  (MERGE/row) │
└─────────────┘     └──────────────┘     └─────────────┘     └──────────────┘
                                                                      │
                                                                      ▼
                                                              ┌──────────────┐
                                                              │  FactLoader  │
                                                              │ (BulkCopy)   │
                                                              └──────────────┘
```

### Componentes Clave Identificados

| Componente | Archivo | Responsabilidad |
|------------|---------|-----------------|
| `CatalogSynchronizer` | `Services/Loaders/Oltp/CatalogSynchronizer.cs` | CSV → OLTP (Products, Categories, Customers, Sources) |
| `OlapCatalogSynchronizer` | `Services/Loaders/Olap/OlapCatalogSynchronizer.cs` | OLTP → OLAP (bulk MERGE inicial) |
| `DimensionLoader` | `Services/Loaders/Olap/DimensionLoader.cs` | OLTP → OLAP (MERGE por fila durante pipeline) |
| `FactFeedbackLoader` | `Services/Loaders/Olap/FactFeedbackLoader.cs` | BulkCopy de hechos |
| `DimSentimentLoader` | `Services/Loaders/Olap/DimSentimentLoader.cs` | NLP → DimSentiment (MERGE) |
| `FeedbackPipelineExecutor` | `Pipelines/FeedbackPipelineExecutor.cs` | Orquesta bifurcación OLTP/OLAP |

---

## 🎯 Problemas Identificados (Gap Analysis)

| # | Área | Problema | Impacto |
|---|------|----------|---------|
| 1 | **SCD Type 2** | `DimCustomer` tiene `StartDate`/`EndDate`/`IsActive` pero nunca se usan | Pérdida de historial de clientes |
| 2 | **DimSource Design** | Clave natural = Channel+FileName (ambos de SourceType) | Granularidad pobre, duplicados |
| 3 | **Cargas Incrementales** | Re-sincronización completa en cada ejecución | Lento, intensivo en recursos |
| 4 | **Eficiencia de Conexiones** | Nueva `SqlConnection` por cada upsert de dimensión | Latencia alta, agotamiento de pool |
| 5 | **Dimensiones Tardías** | Sin manejo de hechos que llegan antes que dimensión | Violaciones FK, pérdida de datos |
| 6 | **Particionado** | `FactFeedBacks` no particionado | Degradación de consultas con volumen |
| 7 | **Observabilidad** | Sin métricas de sincronización de dimensiones | Puntos ciegos operacionales |
| 8 | **Calidad de Datos** | Sin validación de atributos de dimensión | "Garbage in, garbage out" |

---

## 📦 Plan por Fases

---

### FASE 1: Fundación y Corrección (Semanas 1-2)
**Objetivo:** Corregir fallos de diseño críticos, habilitar SCD Type 2, rediseñar DimSource

#### 1.1 DimCustomer - Implementar SCD Type 2
```csharp
// Cambios en DimensionLoader.UpsertCustomerAsync
// - Detectar cambios en: Name, Email, Country, Age, CustomerType, Segment
// - Al cambiar: expirar fila actual (EndDate = ayer, IsActive = false)
// - Insertar nueva fila con misma CustomerId, nuevo CustomerKey
```

**Archivos a modificar:**
- `Entities/Olap/DimCustomer.cs` ✅ (ya tiene columnas)
- `Services/Loaders/Olap/DimensionLoader.cs` - Lógica SCD2
- `Context/Olap/Configurations/DimCustomerConfiguration.cs` - Índices para búsqueda histórica

#### 1.2 DimSource - Rediseñar Clave Natural
**Problema actual:** `Channel + FileName` ambos derivados de `SourceType.Name`
**Solución:** Usar `SourceId` (OLTP `Sources.Id`) como clave de negocio

```csharp
public partial class DimSource
{
    public int SourceKey { get; set; }
    public int SourceId { get; set; }        // NUEVO: Business key desde OLTP Sources.Id
    public byte SourceTypeKey { get; set; }  // NUEVO: FK a DimSourceType
    public string Channel { get; set; }
    public string SubChannel { get; set; }
    public DateOnly LoadDate { get; set; }
}
```

**Archivos a modificar:**
- `Entities/Olap/DimSource.cs` - Agregar `SourceId`, `SourceTypeKey`
- `Context/Olap/Configurations/DimSourceConfiguration.cs` - FK, índices
- `Services/Loaders/Olap/DimensionLoader.cs` - `UpsertSourceAsync` rediseñado
- `Services/Loaders/Olap/OlapCatalogSynchronizer.cs` - Sync rediseñado

#### 1.3 Nueva Dimensión: DimSourceType
```csharp
public partial class DimSourceType
{
    public byte SourceTypeKey { get; set; }  // Surrogate key (byte = 255 valores max)
    public int SourceTypeId { get; set; }    // Business key: OLTP SourceTypes.Id
    public string Name { get; set; }
    public string Description { get; set; }
    public DateOnly LoadDate { get; set; }
}
```

**Archivos nuevos:**
- `Entities/Olap/DimSourceType.cs`
- `Context/Olap/Configurations/DimSourceTypeConfiguration.cs`
- `Context/Olap/FeedbackDBOLAPContext.cs` - Agregar `DbSet<DimSourceType>`

#### 1.4 Migración de Datos Existentes
```sql
-- Script de migración (ejecutar antes del deploy)
-- 1. Poblar DimSourceType desde OLTP SourceTypes
-- 2. Actualizar DimSource.SourceTypeKey via JOIN
-- 3. Poblar DimSource.SourceId desde OLTP Sources.Id
-- 4. Validar integridad referencial
```

---

### FASE 2: Rendimiento y Escalabilidad (Semanas 2-3)
**Objetivo:** Operaciones en lote, pooling de conexiones, caché mejorado

#### 2.1 Cargador de Dimensiones en Lote (BatchDimensionLoader)
```csharp
public interface IBatchDimensionLoader
{
    Task<Dictionary<string, OlapDimensionKeys>> UpsertDimensionsBatchAsync(
        IEnumerable<ProcessedFeedback> feedbackBatch, 
        CancellationToken ct);
}
```

**Implementación:**
- Recolectar valores únicos de dimensiones del lote
- Un solo MERGE por dimensión usando TVP (Table-Valued Parameters) o tabla de staging
- Retornar mapeo: `Feedback.OriginalExternalId → OlapDimensionKeys`

**Archivos nuevos:**
- `Interfaces/Services/Loaders/Olap/IBatchDimensionLoader.cs`
- `Services/Loaders/Olap/BatchDimensionLoader.cs`

#### 2.2 Factory de Conexiones con Resiliencia
```csharp
public interface IOlapDbConnectionFactory
{
    Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken ct);
}

// Implementación con Polly:
// - Retry exponencial (3 intentos, 2s, 4s, 8s)
// - Circuit breaker (5 fallos → open 30s)
// - Timeout 30s
```

**Archivos nuevos:**
- `Interfaces/Services/IOlapDbConnectionFactory.cs`
- `Services/OlapDbConnectionFactory.cs`

#### 2.3 Caché de Dimensiones con TTL y Límites
```csharp
public interface IDimensionCache
{
    Task<TValue> GetOrAddAsync<TKey, TValue>(
        TKey key, 
        Func<TKey, Task<TValue>> factory, 
        TimeSpan? ttl = null,
        CancellationToken ct = default);
}
```

**Implementación:** `MemoryCache` con `CacheEntryOptions` (SizeLimit, SlidingExpiration)

**Archivos nuevos:**
- `Interfaces/Services/IDimensionCache.cs`
- `Helpers/DimensionCache.cs`

---

### FASE 3: Cargas Incrementales y Excelencia Operacional (Semanas 3-4)
**Objetivo:** Delta loads, dimensiones tardías, particionado, monitoreo

#### 3.1 Sincronización Incremental de Dimensiones (CDC-style)
```csharp
public interface IIncrementalCatalogSynchronizer
{
    Task SyncDimensionsIncrementalAsync(DateTime lastSyncWatermark, CancellationToken ct);
    Task<DateTime> GetLastSyncWatermarkAsync(CancellationToken ct);
    Task UpdateSyncWatermarkAsync(DateTime watermark, CancellationToken ct);
}
```

**Requisitos previos:** Agregar columna `RowVersion` (`rowversion`/`timestamp`) a tablas maestras OLTP:
- `Products`, `Categories`, `Customers`, `Sources`, `SourceTypes`

**Estrategia:**
- Tabla `ETLControl` en OLAP: `DimensionName`, `LastSyncWatermark` (binary(8))
- Solo sincronizar filas con `RowVersion > @LastWatermark`
- Actualizar watermark al final de cada dimensión

**Archivos nuevos:**
- `Interfaces/Services/Loaders/Olap/IIncrementalCatalogSynchronizer.cs`
- `Services/Loaders/Olap/IncrementalOlapCatalogSynchronizer.cs`
- `Entities/Olap/ETLControl.cs` (tabla de control)
- `Context/Olap/Configurations/ETLControlConfiguration.cs`

#### 3.2 Manejo de Dimensiones Tardías (Late-Arriving Dimensions)
```csharp
public interface ILateArrivingDimensionHandler
{
    Task<int> EnsureDimensionExistsAsync(string dimensionName, object businessKey, CancellationToken ct);
    Task BackfillDimensionAttributesAsync(string dimensionName, int dimensionKey, object attributes, CancellationToken ct);
}
```

**Estrategia (Patrón Kimball - Inferred Member):**
1. Al procesar hecho: si dimensión no existe → crear "inferred member" (solo business key, atributos por defecto)
2. Job en background (o siguiente corrida): backfill atributos reales
3. Actualizar FK en hechos si cambió surrogate key (raro con inferred member)

**Archivos nuevos:**
- `Interfaces/Services/Loaders/Olap/ILateArrivingDimensionHandler.cs`
- `Services/Loaders/Olap/LateArrivingDimensionHandler.cs`

#### 3.3 Particionado de Tabla de Hechos
```sql
-- Particionar por DateKey (mensual)
CREATE PARTITION FUNCTION PF_FactFeedBack_DateKey (int)
AS RANGE LEFT FOR VALUES (20240101, 20240201, 20240301, ..., 20261201);

CREATE PARTITION SCHEME PS_FactFeedBack_DateKey
AS PARTITION PF_FactFeedBack_DateKey ALL TO ([PRIMARY]);

-- Índice Columnstore Clustered en particiones
CREATE CLUSTERED COLUMNSTORE INDEX CCI_FactFeedBacks
ON FactFeedBacks
WITH (DATA_COMPRESSION = COLUMNSTORE)
ON PS_FactFeedBack_DateKey(DateKey);
```

**Nota:** Requiere SQL Server Enterprise Edition. Si Standard → usar índices filtrados por rango de fechas.

**Archivos a modificar:**
- `Context/Olap/Configurations/FactFeedBackConfiguration.cs` - Configurar partición
- Script SQL de migración en `Migrations/`

#### 3.4 Observabilidad y Métricas
```csharp
// Extender IMetricsCollector
interface IMetricsCollector
{
    void RecordDimensionSyncDuration(string dimension, TimeSpan duration);
    void RecordDimensionUpsertCount(string dimension, int count);
    void RecordLateArrivingDimension(string dimension);
    void RecordDimensionCacheHit(string dimension);
    void RecordDimensionCacheMiss(string dimension);
    void RecordIncrementalSyncWatermark(string dimension, long watermark);
}
```

**Dashboards sugeridos (Grafana/Prometheus):**
- Duración de sync por dimensión (p95, p99)
- Filas upsertadas por corrida
- Cache hit ratio por dimensión
- Dimensiones tardías detectadas/semana
- Watermark lag (tiempo desde último sync)

---

### FASE 4: Funciones Avanzadas (Semana 4+)
**Objetivo:** Calidad de datos, testing, automatización

#### 4.1 Framework de Calidad de Datos
```csharp
public interface IDimensionDataQualityChecker
{
    Task<DimensionQualityReport> CheckAsync(string dimensionName, CancellationToken ct);
}

public record DimensionQualityReport(
    string DimensionName,
    int TotalRows,
    int NullBusinessKeys,
    int DuplicateBusinessKeys,
    int OrphanedKeys,              // Dimensiones sin hechos referenciándolas
    Dictionary<string, int> AttributeNullCounts,
    List<string> Warnings
);
```

**Checks por dimensión:**
| Dimensión | Checks Críticos |
|-----------|-----------------|
| DimCustomer | Email único, CustomerId > 0, IsActive coherente con EndDate |
| DimProduct | ProductId único, Category no nula |
| DimSource | SourceId único, SourceTypeKey válido |
| DimDate | Cobertura completa (sin gaps), DateKey = YYYYMMDD |
| DimSentiment | SentimentKey único, NumericValue en rango 1-5 |

#### 4.2 Pruebas de Integración
- Test SCD Type 2: cambio de email → nueva fila, antigua expira
- Test Late-Arriving: hecho llega antes que cliente → inferred member creado
- Test Incremental Sync: watermark avanza correctamente
- Test Particionado: datos caen en partición correcta
- Test Cache: hit/miss ratios bajo carga

---

## 🔧 Decisiones Técnicas Pendientes (Requieren Confirmación)

| Decisión | Opciones | Recomendación | Confirmación Necesaria |
|----------|----------|---------------|------------------------|
| **SCD DimProduct** | Type 1 (overwrite) vs Type 2 (historia) | Type 1 - productos rara vez cambian | ☐ Sí/No |
| **SCD DimCustomer** | Type 1 vs Type 2 | **Type 2** - ya tiene columnas, negocio necesita historia | ☐ Confirmar |
| **Granularidad DimSource** | Por archivo (actual) vs Por SourceType vs Por OLTP Source.Id | **Por OLTP Source.Id** - trazable a lote de carga | ☐ Confirmar |
| **Mecanismo Incremental** | `ModifiedDate` vs `RowVersion` vs CDC | `RowVersion` - sin skew de reloj, ordenamiento garantizado | ☐ Confirmar (requiere ALTER TABLE OLTP) |
| **Grano Particionado** | Mensual vs Trimestral | Mensual - alinea con DateKey (YYYYMMDD) | ☐ Confirmar |
| **Edición SQL Server** | Enterprise (particionado nativo) vs Standard | Verificar edición. Si Standard → índices filtrados | ☐ Verificar |
| **Estrategia Tardía** | Inferred member vs Tabla de staging | Inferred member - más simple, patrón Kimball estándar | ☐ Confirmar |
| **NLP Sentimiento** | Por fila en DimensionLoader vs Pre-computado en Extractor | Pre-computado en Extractor (paralelizable, cacheable) | ☐ Evaluar |
| **Migraciones** | EF Core Migrations vs Scripts SQL puros | Scripts SQL para DDL complejo (particiones, TVPs) | ☐ Preferencia equipo |

---

## 📁 Estructura de Archivos a Crear/Modificar

### Archivos NUEVOS
```
FeedbackETL.Data/
├── Interfaces/
│   ├── Services/
│   │   ├── IDimensionCache.cs
│   │   └── IOlapDbConnectionFactory.cs
│   └── Services/Loaders/Olap/
│       ├── IBatchDimensionLoader.cs
│       ├── IIncrementalCatalogSynchronizer.cs
│       ├── ILateArrivingDimensionHandler.cs
│       └── IDimensionDataQualityChecker.cs
├── Entities/Olap/
│   ├── DimSourceType.cs                    # NUEVA dimensión
│   ├── ETLControl.cs                       # Tabla de control watermarks
│   └── FactFeedBack.cs                     # (modificar para partición)
├── Context/Olap/Configurations/
│   ├── DimSourceTypeConfiguration.cs
│   ├── ETLControlConfiguration.cs
│   └── FactFeedBackConfiguration.cs        # (modificar)
├── Services/Loaders/Olap/
│   ├── BatchDimensionLoader.cs
│   ├── IncrementalOlapCatalogSynchronizer.cs
│   ├── LateArrivingDimensionHandler.cs
│   └── DimensionQualityChecker.cs
├── Helpers/
│   └── DimensionCache.cs
├── Models/Olap/
│   └── DimensionQualityReport.cs
└── Migrations/
    ├── 001_Add_DimSourceType.sql
    ├── 002_Redesign_DimSource.sql
    ├── 003_Add_RowVersion_To_OLTP_Masters.sql
    ├── 004_Create_ETLControl_Table.sql
    └── 005_Partition_FactFeedBacks.sql
```

### Archivos a MODIFICAR
```
FeedbackETL.Data/
├── Entities/Olap/
│   ├── DimCustomer.cs          # Lógica SCD2 en comentarios/XML docs
│   ├── DimSource.cs            # Agregar SourceId, SourceTypeKey
│   └── DimSourceType.cs        # NUEVO (ver arriba)
├── Context/Olap/
│   └── FeedbackDBOLAPContext.cs  # Agregar DbSet<DimSourceType>, DbSet<ETLControl>
├── Context/Olap/Configurations/
│   ├── DimCustomerConfiguration.cs  # Índices para SCD2
│   ├── DimSourceConfiguration.cs    # FK a DimSourceType, índice SourceId
│   └── FactFeedBackConfiguration.cs # Configuración partición
├── Services/Loaders/Olap/
│   ├── DimensionLoader.cs      # SCD2 Customer, Batch support, Late-arriving
│   ├── OlapCatalogSynchronizer.cs   # Opción incremental, DimSourceType sync
│   └── DimSentimentLoader.cs   # Considerar mover NLP a extractor
├── Pipelines/
│   ├── OlapPipelineBuilder.cs  # Usar IBatchDimensionLoader
│   └── FeedbackPipelineExecutor.cs  # Manejo late-arriving
├── Models/Feedback/
│   └── FeedbackOptions.cs      # Nuevas configuraciones
├── Worker/ExtensionMethods/
│   └── ServiceRegistration.cs  # Registrar nuevos servicios
└── Worker/
    └── appsettings.Development.json  # Nuevos settings
```

---

## ⚙️ Configuración Adicional (appsettings.json)

```json
"FeedBackOptions": {
  "OltpConnectionString": "...",
  "OlapConnectionString": "...",
  "OlapBatchSize": 1000,
  "DimensionBatchSize": 500,                    // NUEVO: lote para dimensiones
  "EnableIncrementalDimensionSync": true,       // NUEVO: activar sync incremental
  "DimensionCacheTtlMinutes": 60,               // NUEVO: TTL caché dimensiones
  "DimensionCacheMaxSize": 10000,               // NUEVO: límite entradas caché
  "LateArrivingDimensionRetentionDays": 7,      // NUEVO: retención inferred members
  "FactPartitionGranularity": "Monthly",        // NUEVO: "Monthly" | "Quarterly"
  "EnableColumnstoreIndex": true,               // NUEVO: usar columnstore
  "CSVPaths": { ... }
}
```

---

## ✅ Criterios de Aceptación por Fase

| Fase | Criterios |
|------|-----------|
| **1** | ✅ DimCustomer rastrea historia (SCD2): cambio de email → nueva fila, antigua expira<br>✅ DimSource referencia DimSourceType via FK<br>✅ Sin violaciones FK en pipeline completo<br>✅ Migración de datos existentes exitosa |
| **2** | ✅ Upserts de dimensiones en lote (≤500 filas/batch)<br>✅ Pool de conexiones estable bajo carga (1000+ hechos/seg)<br>✅ Cache hit rate > 90% para dimensiones frecuentes<br>✅ Retry/circuit breaker funcionando (simular fallos transitorios) |
| **3** | ✅ Sync incremental procesa solo filas cambiadas (verificar RowVersion)<br>✅ Dimensiones tardías auto-resueltas (inferred member + backfill)<br>✅ FactFeedBacks particionado por DateKey (mensual)<br>✅ Métricas expuestas: duración sync, filas, cache hit/miss, late-arriving |
| **4** | ✅ Reporte de calidad ejecuta post-sync<br>✅ Alertas en anomalías (duplicados, nulos, huérfanos)<br>✅ Pruebas de integración pasan en CI<br>✅ Documentación de runbooks operacionales |

---

## 🚀 Orden de Implementación Sugerido

```mermaid
graph TD
    A[Iniciar: Crear ramas feature] --> B[FASE 1.1: SCD2 DimCustomer]
    B --> C[FASE 1.2: Rediseño DimSource]
    C --> D[FASE 1.3: Crear DimSourceType]
    D --> E[FASE 1.4: Scripts migración + validar]
    E --> F[FASE 2.1: BatchDimensionLoader]
    F --> G[FASE 2.2: Connection Factory + Polly]
    G --> H[FASE 2.3: DimensionCache con TTL]
    H --> I[FASE 3.1: RowVersion en OLTP + Incremental Sync]
    I --> J[FASE 3.2: Late-Arriving Handler]
    J --> K[FASE 3.3: Particionado FactFeedBacks]
    K --> L[FASE 3.4: Métricas extendidas]
    L --> M[FASE 4.1: Data Quality Checker]
    M --> N[FASE 4.2: Integration Tests]
    N --> O[Merge a main + Deploy]
```

---

## 📝 Notas para el Agente Implementador

### Principios de Código
1. **SOLID:** Cada nueva interfaz tiene una responsabilidad única
2. **Dependency Injection:** Registrar todo en `ServiceRegistration.cs`
3. **Async/Await:** Todas las operaciones I/O asíncronas con `CancellationToken`
4. **Logging Estructurado:** Usar `ILogger<T>` con `LogInformation/Warning/Error` + propiedades
5. **Métricas:** Registrar en `IMetricsCollector` en puntos clave
6. **Tests:** Cobertura mínima 80% en lógica nueva

### Patrones Existentes a Seguir
- `CatalogSynchronizer` → patrón MERGE con transacción
- `DimensionLoader` → patrón MERGE por fila con caché `ConcurrentDictionary`
- `FactFeedbackLoader` → `SqlBulkCopy` con `DataTable`
- `OlapPipelineBuilder` → TPL Dataflow blocks

### Dependencias NuGet a Verificar/Agregar
```xml
<!-- Ya existentes -->
<PackageReference Include="Microsoft.Data.SqlClient" Version="5.2.*" />
<PackageReference Include="Microsoft.Extensions.Caching.Memory" Version="9.0.*" />
<PackageReference Include="Polly" Version="8.4.*" />          <!-- NUEVO para retry -->
<PackageReference Include="Polly.Extensions.Http" Version="3.0.*" /> <!-- Si HttpClient -->
```

### Scripts SQL de Referencia
Ubicación sugerida: `FeedbackETL.Data/Migrations/` con numeración secuencial y prefijo descriptivo.

### Ramificación Git Sugerida
```
main
├── feature/olap-scd2-customer
├── feature/olap-redesign-dimsource
├── feature/olap-dim-sourcetype
├── feature/olap-batch-dimension-loader
├── feature/olap-incremental-sync
├── feature/olap-late-arriving-dims
├── feature/olap-fact-partitioning
├── feature/olap-observability
└── feature/olap-data-quality
```

---

## 📞 Contacto y Escalación

| Rol | Responsabilidad |
|-----|-----------------|
| **Arquitecto Datos** | Decisiones SCD, particionado, modelo dimensional |
| **DBA** | RowVersion en OLTP, particionado Enterprise, índices |
| **DevOps** | Pipeline CI/CD, migraciones SQL, feature flags |
| **Product Owner** | Priorización fases, aceptación criterios negocio |

---

**Fin del Documento**  
*Generado automáticamente para implementación por agente especializado*