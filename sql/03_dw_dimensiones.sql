/* =====================================================================
   Sistema de Analisis de Opiniones de Clientes - Data Warehouse
   Script de creacion del DW (SistemaOpinionesDW) y sus DIMENSIONES.
   Modelo dimensional tipo estrella; en esta actividad se crean y
   cargan las dimensiones (las tablas de hechos se agregan luego).
   Reejecutable: elimina y vuelve a crear todos los objetos.
   ===================================================================== */

IF DB_ID('SistemaOpinionesDW') IS NULL
BEGIN
    CREATE DATABASE SistemaOpinionesDW;
END
GO

USE SistemaOpinionesDW;
GO

/* ---------------------------------------------------------------------
   1. Limpieza de objetos existentes
   --------------------------------------------------------------------- */
DROP VIEW IF EXISTS vw_ResumenDimensiones;
GO

DROP TABLE IF EXISTS DimSentimiento;
DROP TABLE IF EXISTS DimFuente;
DROP TABLE IF EXISTS DimProducto;
DROP TABLE IF EXISTS DimCliente;
DROP TABLE IF EXISTS DimTiempo;
GO

/* ---------------------------------------------------------------------
   2. Dimensiones
   Cada dimension usa una clave sustituta (surrogate key) propia del DW
   y conserva la clave natural / de negocio del sistema transaccional
   para poder rastrear el origen de cada registro.
   --------------------------------------------------------------------- */

/* Dimension de tiempo: un registro por dia del calendario.
   La clave sustituta es "inteligente" con formato yyyyMMdd. */
CREATE TABLE DimTiempo (
    sk_tiempo        INT           NOT NULL,          -- yyyyMMdd
    fecha            DATE          NOT NULL,
    anio             INT           NOT NULL,
    trimestre        INT           NOT NULL,
    nombre_trimestre CHAR(2)       NOT NULL,          -- T1..T4
    mes              INT           NOT NULL,
    nombre_mes       NVARCHAR(15)  NOT NULL,
    dia              INT           NOT NULL,
    dia_semana       INT           NOT NULL,          -- 1=Lunes .. 7=Domingo
    nombre_dia       NVARCHAR(15)  NOT NULL,
    es_fin_de_semana BIT           NOT NULL,
    CONSTRAINT PK_DimTiempo PRIMARY KEY (sk_tiempo),
    CONSTRAINT UQ_DimTiempo_Fecha UNIQUE (fecha),
    CONSTRAINT CK_DimTiempo_Trimestre CHECK (trimestre BETWEEN 1 AND 4),
    CONSTRAINT CK_DimTiempo_Mes CHECK (mes BETWEEN 1 AND 12),
    CONSTRAINT CK_DimTiempo_DiaSemana CHECK (dia_semana BETWEEN 1 AND 7)
);

/* Dimension de clientes (SCD Tipo 1: los cambios sobrescriben el valor). */
CREATE TABLE DimCliente (
    sk_cliente          INT IDENTITY(1,1) NOT NULL,
    id_cliente_origen   INT               NOT NULL,   -- clave natural en la BD transaccional
    nombre              NVARCHAR(100)     NOT NULL,
    email               NVARCHAR(100)     NOT NULL,
    telefono            VARCHAR(20)       NULL,
    fecha_registro      DATE              NOT NULL,
    anio_registro       INT               NOT NULL,
    fecha_carga         DATETIME2         NOT NULL CONSTRAINT DF_DimCliente_FechaCarga DEFAULT (SYSDATETIME()),
    fecha_actualizacion DATETIME2         NULL,
    CONSTRAINT PK_DimCliente PRIMARY KEY (sk_cliente),
    CONSTRAINT UQ_DimCliente_Origen UNIQUE (id_cliente_origen)
);

/* Dimension de productos (SCD Tipo 1) con atributo derivado rango_precio. */
CREATE TABLE DimProducto (
    sk_producto         INT IDENTITY(1,1) NOT NULL,
    id_producto_origen  INT               NOT NULL,
    nombre_producto     NVARCHAR(100)     NOT NULL,
    categoria           NVARCHAR(50)      NOT NULL,   -- 'Sin categoria' si el origen viene nulo
    precio              DECIMAL(10,2)     NOT NULL,
    rango_precio        NVARCHAR(20)      NOT NULL,   -- Economico / Medio / Premium
    fecha_carga         DATETIME2         NOT NULL CONSTRAINT DF_DimProducto_FechaCarga DEFAULT (SYSDATETIME()),
    fecha_actualizacion DATETIME2         NULL,
    CONSTRAINT PK_DimProducto PRIMARY KEY (sk_producto),
    CONSTRAINT UQ_DimProducto_Origen UNIQUE (id_producto_origen),
    CONSTRAINT CK_DimProducto_Rango CHECK (rango_precio IN (N'Economico', N'Medio', N'Premium'))
);

/* Dimension de fuentes de datos (catalogo pequenio, SCD Tipo 1). */
CREATE TABLE DimFuente (
    sk_fuente           INT IDENTITY(1,1) NOT NULL,
    id_fuente_origen    INT               NOT NULL,
    nombre_fuente       NVARCHAR(100)     NOT NULL,
    tipo_fuente         NVARCHAR(50)      NOT NULL,
    fecha_carga         DATETIME2         NOT NULL CONSTRAINT DF_DimFuente_FechaCarga DEFAULT (SYSDATETIME()),
    fecha_actualizacion DATETIME2         NULL,
    CONSTRAINT PK_DimFuente PRIMARY KEY (sk_fuente),
    CONSTRAINT UQ_DimFuente_Origen UNIQUE (id_fuente_origen),
    CONSTRAINT CK_DimFuente_Tipo CHECK (tipo_fuente IN ('CSV','BD','API'))
);

/* Dimension de sentimiento: catalogo fijo del resultado de la
   clasificacion realizada en la fase de transformacion del ETL. */
CREATE TABLE DimSentimiento (
    sk_sentimiento  INT IDENTITY(1,1) NOT NULL,
    sentimiento     NVARCHAR(20)      NOT NULL,
    descripcion     NVARCHAR(100)     NOT NULL,
    polaridad       INT               NOT NULL,       -- 1 positiva, 0 neutra, -1 negativa
    CONSTRAINT PK_DimSentimiento PRIMARY KEY (sk_sentimiento),
    CONSTRAINT UQ_DimSentimiento_Nombre UNIQUE (sentimiento),
    CONSTRAINT CK_DimSentimiento_Polaridad CHECK (polaridad IN (-1, 0, 1))
);
GO

/* ---------------------------------------------------------------------
   3. Vista de control de carga
   --------------------------------------------------------------------- */
CREATE OR ALTER VIEW vw_ResumenDimensiones AS
SELECT 'DimTiempo' AS dimension, COUNT(*) AS total_registros FROM DimTiempo
UNION ALL SELECT 'DimCliente', COUNT(*) FROM DimCliente
UNION ALL SELECT 'DimProducto', COUNT(*) FROM DimProducto
UNION ALL SELECT 'DimFuente', COUNT(*) FROM DimFuente
UNION ALL SELECT 'DimSentimiento', COUNT(*) FROM DimSentimiento;
GO
