# Sistema de Análisis de Opiniones de Clientes — Carga de Dimensiones del Data Warehouse

Proyecto de la asignatura **Electiva 1 – Big Data**. Esta entrega implementa la **creación y carga de las dimensiones** del Data Warehouse `SistemaOpinionesDW` a partir de la base de datos transaccional `SistemaOpinionesETL` (poblada en la actividad anterior), utilizando una aplicación de consola en **C# / .NET 9** y **SQL Server**.

## Modelo dimensional (esquema estrella)

| Dimensión | Registros | Descripción |
|---|---|---|
| `DimTiempo` | 122 | Calendario diario generado entre la fecha mínima y máxima del negocio, con atributos derivados (año, trimestre, mes, día de la semana, fin de semana). |
| `DimCliente` | 15 | Clientes con clave sustituta, clave natural del origen y año de registro derivado (SCD Tipo 1). |
| `DimProducto` | 12 | Productos con categoría normalizada (`Sin categoria` si viene nula) y atributo derivado `rango_precio` (Económico / Medio / Premium). |
| `DimFuente` | 3 | Catálogo de fuentes de datos del ETL (CSV, BD, API). |
| `DimSentimiento` | 3 | Catálogo del resultado de la clasificación de sentimiento (Positiva / Neutra / Negativa) con polaridad numérica. |

## Estructura del repositorio

```
├── sql/
│   ├── 01_schema.sql            # BD transaccional (actividad anterior)
│   ├── 02_validacion.sql        # Validación de la BD transaccional
│   ├── 03_dw_dimensiones.sql    # Creación del DW y sus dimensiones
│   └── 04_dw_validacion.sql     # Consultas de validación de la carga del DW
├── SistemaOpinionesETL.Loader/  # Loader de la actividad anterior (CSV -> BD transaccional)
├── SistemaOpinionesETL.DW/      # ESTA ENTREGA: carga de dimensiones (BD transaccional -> DW)
├── data/                        # CSV de origen
└── Informe_Carga_Dimensiones_DW.pdf
```

## Cómo ejecutar

Requisitos: SQL Server local (autenticación de Windows), .NET 9 SDK.

```powershell
# 1. Crear y poblar la BD transaccional (si no existe)
sqlcmd -S localhost -E -i sql\01_schema.sql
dotnet run --project SistemaOpinionesETL.Loader

# 2. Crear el Data Warehouse y sus dimensiones
sqlcmd -S localhost -E -i sql\03_dw_dimensiones.sql

# 3. Cargar las dimensiones
dotnet run --project SistemaOpinionesETL.DW

# 4. Validar la carga
sqlcmd -S localhost -E -i sql\04_dw_validacion.sql
```

El proceso de carga es **idempotente**: usa `MERGE` (SCD Tipo 1), por lo que puede ejecutarse varias veces sin duplicar registros — la segunda ejecución reporta `0 insertados / 155 sin cambios`.
