/* =====================================================================
   Sistema de Analisis de Opiniones de Clientes con Proceso ETL
   Script de base de datos: creacion de BD, tablas, PK/FK,
   procedimientos almacenados y vistas.
   Reejecutable: elimina y vuelve a crear todos los objetos.
   ===================================================================== */

IF DB_ID('SistemaOpinionesETL') IS NULL
BEGIN
    CREATE DATABASE SistemaOpinionesETL;
END
GO

USE SistemaOpinionesETL;
GO

/* ---------------------------------------------------------------------
   1. Limpieza de objetos existentes (orden inverso de dependencias)
   --------------------------------------------------------------------- */
DROP VIEW IF EXISTS vw_TendenciaSatisfaccionMensual;
DROP VIEW IF EXISTS vw_VentasPorProducto;
DROP VIEW IF EXISTS vw_ResumenCargaPorTabla;
DROP VIEW IF EXISTS vw_SatisfaccionPorProducto;
DROP VIEW IF EXISTS vw_OpinionesConsolidadas;
GO

DROP PROCEDURE IF EXISTS sp_ConsolidarOpinion;
DROP PROCEDURE IF EXISTS sp_MarcarComentarioSocialClasificado;
DROP PROCEDURE IF EXISTS sp_MarcarResenaWebClasificada;
DROP PROCEDURE IF EXISTS sp_MarcarEncuestaClasificada;
DROP PROCEDURE IF EXISTS sp_InsertVenta;
DROP PROCEDURE IF EXISTS sp_InsertComentarioSocial;
DROP PROCEDURE IF EXISTS sp_InsertResenaWeb;
DROP PROCEDURE IF EXISTS sp_InsertEncuesta;
DROP PROCEDURE IF EXISTS sp_InsertProducto;
DROP PROCEDURE IF EXISTS sp_InsertCliente;
GO

DROP TABLE IF EXISTS Ventas;
DROP TABLE IF EXISTS Opiniones;
DROP TABLE IF EXISTS Comentarios_Sociales;
DROP TABLE IF EXISTS Resenas_Web;
DROP TABLE IF EXISTS Encuestas;
DROP TABLE IF EXISTS Fuentes_Datos;
DROP TABLE IF EXISTS Productos;
DROP TABLE IF EXISTS Clientes;
GO

/* ---------------------------------------------------------------------
   2. Tablas
   --------------------------------------------------------------------- */

CREATE TABLE Clientes (
    id_cliente      INT IDENTITY(1,1) NOT NULL,
    nombre          NVARCHAR(100)     NOT NULL,
    email           NVARCHAR(100)     NOT NULL,
    telefono        VARCHAR(20)       NULL,
    fecha_registro  DATE              NOT NULL CONSTRAINT DF_Clientes_FechaRegistro DEFAULT (CAST(GETDATE() AS DATE)),
    CONSTRAINT PK_Clientes PRIMARY KEY (id_cliente),
    CONSTRAINT UQ_Clientes_Email UNIQUE (email)
);

CREATE TABLE Productos (
    id_producto      INT IDENTITY(1,1) NOT NULL,
    nombre_producto  NVARCHAR(100)     NOT NULL,
    categoria        NVARCHAR(50)      NULL,
    precio           DECIMAL(10,2)     NOT NULL,
    CONSTRAINT PK_Productos PRIMARY KEY (id_producto),
    CONSTRAINT UQ_Productos_Nombre UNIQUE (nombre_producto),
    CONSTRAINT CK_Productos_Precio CHECK (precio >= 0)
);

CREATE TABLE Fuentes_Datos (
    id_fuente       INT IDENTITY(1,1) NOT NULL,
    nombre_fuente   NVARCHAR(100)     NOT NULL,
    tipo_fuente     NVARCHAR(50)      NOT NULL,
    CONSTRAINT PK_Fuentes_Datos PRIMARY KEY (id_fuente),
    CONSTRAINT UQ_Fuentes_Datos_Nombre UNIQUE (nombre_fuente),
    CONSTRAINT CK_Fuentes_Datos_Tipo CHECK (tipo_fuente IN ('CSV','BD','API'))
);

CREATE TABLE Encuestas (
    id_encuesta     INT IDENTITY(1,1) NOT NULL,
    id_cliente      INT               NOT NULL,
    id_producto     INT               NOT NULL,
    pregunta        NVARCHAR(255)     NOT NULL,
    respuesta       NVARCHAR(MAX)     NOT NULL,
    fecha_encuesta  DATE              NOT NULL,
    sentimiento     NVARCHAR(20)      NULL,
    procesado       BIT               NOT NULL CONSTRAINT DF_Encuestas_Procesado DEFAULT (0),
    fecha_carga     DATETIME2         NOT NULL CONSTRAINT DF_Encuestas_FechaCarga DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Encuestas PRIMARY KEY (id_encuesta),
    CONSTRAINT FK_Encuestas_Clientes FOREIGN KEY (id_cliente) REFERENCES Clientes(id_cliente),
    CONSTRAINT FK_Encuestas_Productos FOREIGN KEY (id_producto) REFERENCES Productos(id_producto),
    CONSTRAINT CK_Encuestas_Sentimiento CHECK (sentimiento IN ('Positiva','Negativa','Neutra'))
);

CREATE TABLE Resenas_Web (
    id_resena       INT IDENTITY(1,1) NOT NULL,
    id_cliente      INT               NOT NULL,
    id_producto     INT               NOT NULL,
    sitio_web       NVARCHAR(100)     NULL,
    calificacion    INT               NOT NULL,
    comentario      NVARCHAR(MAX)     NULL,
    fecha_resena    DATE              NOT NULL,
    sentimiento     NVARCHAR(20)      NULL,
    procesado       BIT               NOT NULL CONSTRAINT DF_ResenasWeb_Procesado DEFAULT (0),
    fecha_carga     DATETIME2         NOT NULL CONSTRAINT DF_ResenasWeb_FechaCarga DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Resenas_Web PRIMARY KEY (id_resena),
    CONSTRAINT FK_ResenasWeb_Clientes FOREIGN KEY (id_cliente) REFERENCES Clientes(id_cliente),
    CONSTRAINT FK_ResenasWeb_Productos FOREIGN KEY (id_producto) REFERENCES Productos(id_producto),
    CONSTRAINT CK_ResenasWeb_Calificacion CHECK (calificacion BETWEEN 1 AND 5),
    CONSTRAINT CK_ResenasWeb_Sentimiento CHECK (sentimiento IN ('Positiva','Negativa','Neutra'))
);

CREATE TABLE Comentarios_Sociales (
    id_comentario       INT IDENTITY(1,1) NOT NULL,
    id_cliente          INT               NULL,
    id_producto         INT               NOT NULL,
    plataforma          NVARCHAR(50)      NOT NULL,
    comentario          NVARCHAR(MAX)     NOT NULL,
    fecha_publicacion   DATE              NOT NULL,
    sentimiento         NVARCHAR(20)      NULL,
    procesado           BIT               NOT NULL CONSTRAINT DF_ComentariosSociales_Procesado DEFAULT (0),
    fecha_carga         DATETIME2         NOT NULL CONSTRAINT DF_ComentariosSociales_FechaCarga DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Comentarios_Sociales PRIMARY KEY (id_comentario),
    CONSTRAINT FK_ComentariosSociales_Clientes FOREIGN KEY (id_cliente) REFERENCES Clientes(id_cliente),
    CONSTRAINT FK_ComentariosSociales_Productos FOREIGN KEY (id_producto) REFERENCES Productos(id_producto),
    CONSTRAINT CK_ComentariosSociales_Sentimiento CHECK (sentimiento IN ('Positiva','Negativa','Neutra'))
);

CREATE TABLE Opiniones (
    id_opinion      INT IDENTITY(1,1) NOT NULL,
    id_cliente      INT               NULL,
    id_producto     INT               NOT NULL,
    id_fuente       INT               NOT NULL,
    calificacion    INT               NULL,
    comentario      NVARCHAR(MAX)     NULL,
    fecha_opinion   DATE              NOT NULL,
    sentimiento     NVARCHAR(20)      NOT NULL,
    fecha_creacion  DATETIME2         NOT NULL CONSTRAINT DF_Opiniones_FechaCreacion DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Opiniones PRIMARY KEY (id_opinion),
    CONSTRAINT FK_Opiniones_Clientes FOREIGN KEY (id_cliente) REFERENCES Clientes(id_cliente),
    CONSTRAINT FK_Opiniones_Productos FOREIGN KEY (id_producto) REFERENCES Productos(id_producto),
    CONSTRAINT FK_Opiniones_Fuentes FOREIGN KEY (id_fuente) REFERENCES Fuentes_Datos(id_fuente),
    CONSTRAINT CK_Opiniones_Calificacion CHECK (calificacion BETWEEN 1 AND 5),
    CONSTRAINT CK_Opiniones_Sentimiento CHECK (sentimiento IN ('Positiva','Negativa','Neutra'))
);

CREATE TABLE Ventas (
    id_venta        INT IDENTITY(1,1) NOT NULL,
    id_cliente      INT               NOT NULL,
    id_producto     INT               NOT NULL,
    fecha_venta     DATE              NOT NULL,
    cantidad        INT               NOT NULL,
    monto_total     DECIMAL(10,2)     NOT NULL,
    procesado       BIT               NOT NULL CONSTRAINT DF_Ventas_Procesado DEFAULT (0),
    fecha_carga     DATETIME2         NOT NULL CONSTRAINT DF_Ventas_FechaCarga DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Ventas PRIMARY KEY (id_venta),
    CONSTRAINT FK_Ventas_Clientes FOREIGN KEY (id_cliente) REFERENCES Clientes(id_cliente),
    CONSTRAINT FK_Ventas_Productos FOREIGN KEY (id_producto) REFERENCES Productos(id_producto),
    CONSTRAINT CK_Ventas_Cantidad CHECK (cantidad > 0),
    CONSTRAINT CK_Ventas_Monto CHECK (monto_total >= 0)
);
GO

/* Indices de soporte para consultas frecuentes y para que el loader
   ubique rapido los registros pendientes de transformar */
CREATE INDEX IX_Opiniones_Producto_Fecha ON Opiniones(id_producto, fecha_opinion);
CREATE INDEX IX_Opiniones_Fecha ON Opiniones(fecha_opinion);
CREATE INDEX IX_Encuestas_Procesado ON Encuestas(procesado);
CREATE INDEX IX_ResenasWeb_Procesado ON Resenas_Web(procesado);
CREATE INDEX IX_ComentariosSociales_Procesado ON Comentarios_Sociales(procesado);
CREATE INDEX IX_Ventas_Producto_Fecha ON Ventas(id_producto, fecha_venta);
GO

/* Catalogo fijo de fuentes de datos */
INSERT INTO Fuentes_Datos (nombre_fuente, tipo_fuente) VALUES
    (N'Encuestas Internas', 'CSV'),
    (N'Resenas Web', 'BD'),
    (N'Comentarios Redes Sociales', 'API');
GO

/* ---------------------------------------------------------------------
   3. Procedimientos almacenados de carga (usados por el Loader .NET)
   Cada uno valida existencia previa (duplicado) e integridad
   referencial, y devuelve @Resultado = 'INSERTADO' | 'DUPLICADO' | 'ERROR_FK'
   --------------------------------------------------------------------- */

CREATE OR ALTER PROCEDURE sp_InsertCliente
    @nombre         NVARCHAR(100),
    @email          NVARCHAR(100),
    @telefono       VARCHAR(20) = NULL,
    @fecha_registro DATE = NULL,
    @id_cliente     INT OUTPUT,
    @Resultado      NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT @id_cliente = id_cliente FROM Clientes WHERE email = @email;
    IF @id_cliente IS NOT NULL
    BEGIN
        SET @Resultado = 'DUPLICADO';
        RETURN;
    END

    INSERT INTO Clientes (nombre, email, telefono, fecha_registro)
    VALUES (@nombre, @email, @telefono, ISNULL(@fecha_registro, CAST(GETDATE() AS DATE)));

    SET @id_cliente = SCOPE_IDENTITY();
    SET @Resultado = 'INSERTADO';
END
GO

CREATE OR ALTER PROCEDURE sp_InsertProducto
    @nombre_producto NVARCHAR(100),
    @categoria       NVARCHAR(50) = NULL,
    @precio          DECIMAL(10,2),
    @id_producto     INT OUTPUT,
    @Resultado       NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT @id_producto = id_producto FROM Productos WHERE nombre_producto = @nombre_producto;
    IF @id_producto IS NOT NULL
    BEGIN
        SET @Resultado = 'DUPLICADO';
        RETURN;
    END

    INSERT INTO Productos (nombre_producto, categoria, precio)
    VALUES (@nombre_producto, @categoria, @precio);

    SET @id_producto = SCOPE_IDENTITY();
    SET @Resultado = 'INSERTADO';
END
GO

CREATE OR ALTER PROCEDURE sp_InsertEncuesta
    @id_cliente     INT,
    @id_producto    INT,
    @pregunta       NVARCHAR(255),
    @respuesta      NVARCHAR(MAX),
    @fecha_encuesta DATE,
    @id_encuesta    INT OUTPUT,
    @Resultado      NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Clientes WHERE id_cliente = @id_cliente)
       OR NOT EXISTS (SELECT 1 FROM Productos WHERE id_producto = @id_producto)
    BEGIN
        SET @Resultado = 'ERROR_FK';
        RETURN;
    END

    IF EXISTS (
        SELECT 1 FROM Encuestas
        WHERE id_cliente = @id_cliente AND id_producto = @id_producto
          AND pregunta = @pregunta AND fecha_encuesta = @fecha_encuesta
    )
    BEGIN
        SET @Resultado = 'DUPLICADO';
        RETURN;
    END

    INSERT INTO Encuestas (id_cliente, id_producto, pregunta, respuesta, fecha_encuesta)
    VALUES (@id_cliente, @id_producto, @pregunta, @respuesta, @fecha_encuesta);

    SET @id_encuesta = SCOPE_IDENTITY();
    SET @Resultado = 'INSERTADO';
END
GO

CREATE OR ALTER PROCEDURE sp_InsertResenaWeb
    @id_cliente     INT,
    @id_producto    INT,
    @sitio_web      NVARCHAR(100) = NULL,
    @calificacion   INT,
    @comentario     NVARCHAR(MAX) = NULL,
    @fecha_resena   DATE,
    @id_resena      INT OUTPUT,
    @Resultado      NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Clientes WHERE id_cliente = @id_cliente)
       OR NOT EXISTS (SELECT 1 FROM Productos WHERE id_producto = @id_producto)
    BEGIN
        SET @Resultado = 'ERROR_FK';
        RETURN;
    END

    IF EXISTS (
        SELECT 1 FROM Resenas_Web
        WHERE id_cliente = @id_cliente AND id_producto = @id_producto AND fecha_resena = @fecha_resena
    )
    BEGIN
        SET @Resultado = 'DUPLICADO';
        RETURN;
    END

    INSERT INTO Resenas_Web (id_cliente, id_producto, sitio_web, calificacion, comentario, fecha_resena)
    VALUES (@id_cliente, @id_producto, @sitio_web, @calificacion, @comentario, @fecha_resena);

    SET @id_resena = SCOPE_IDENTITY();
    SET @Resultado = 'INSERTADO';
END
GO

CREATE OR ALTER PROCEDURE sp_InsertComentarioSocial
    @id_cliente         INT = NULL,
    @id_producto        INT,
    @plataforma         NVARCHAR(50),
    @comentario         NVARCHAR(MAX),
    @fecha_publicacion  DATE,
    @id_comentario      INT OUTPUT,
    @Resultado          NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Productos WHERE id_producto = @id_producto)
       OR (@id_cliente IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Clientes WHERE id_cliente = @id_cliente))
    BEGIN
        SET @Resultado = 'ERROR_FK';
        RETURN;
    END

    IF EXISTS (
        SELECT 1 FROM Comentarios_Sociales
        WHERE id_producto = @id_producto AND plataforma = @plataforma
          AND comentario = @comentario AND fecha_publicacion = @fecha_publicacion
    )
    BEGIN
        SET @Resultado = 'DUPLICADO';
        RETURN;
    END

    INSERT INTO Comentarios_Sociales (id_cliente, id_producto, plataforma, comentario, fecha_publicacion)
    VALUES (@id_cliente, @id_producto, @plataforma, @comentario, @fecha_publicacion);

    SET @id_comentario = SCOPE_IDENTITY();
    SET @Resultado = 'INSERTADO';
END
GO

CREATE OR ALTER PROCEDURE sp_InsertVenta
    @id_cliente     INT,
    @id_producto    INT,
    @fecha_venta    DATE,
    @cantidad       INT,
    @monto_total    DECIMAL(10,2),
    @id_venta       INT OUTPUT,
    @Resultado      NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Clientes WHERE id_cliente = @id_cliente)
       OR NOT EXISTS (SELECT 1 FROM Productos WHERE id_producto = @id_producto)
    BEGIN
        SET @Resultado = 'ERROR_FK';
        RETURN;
    END

    IF EXISTS (
        SELECT 1 FROM Ventas
        WHERE id_cliente = @id_cliente AND id_producto = @id_producto
          AND fecha_venta = @fecha_venta AND cantidad = @cantidad AND monto_total = @monto_total
    )
    BEGIN
        SET @Resultado = 'DUPLICADO';
        RETURN;
    END

    INSERT INTO Ventas (id_cliente, id_producto, fecha_venta, cantidad, monto_total)
    VALUES (@id_cliente, @id_producto, @fecha_venta, @cantidad, @monto_total);

    SET @id_venta = SCOPE_IDENTITY();
    SET @Resultado = 'INSERTADO';
END
GO

/* Fase de transformacion: marcan cada registro fuente con el sentimiento
   clasificado (calculado en el Loader) y lo dejan como procesado */
CREATE OR ALTER PROCEDURE sp_MarcarEncuestaClasificada
    @id_encuesta INT,
    @sentimiento NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Encuestas SET sentimiento = @sentimiento, procesado = 1 WHERE id_encuesta = @id_encuesta;
END
GO

CREATE OR ALTER PROCEDURE sp_MarcarResenaWebClasificada
    @id_resena INT,
    @sentimiento NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Resenas_Web SET sentimiento = @sentimiento, procesado = 1 WHERE id_resena = @id_resena;
END
GO

CREATE OR ALTER PROCEDURE sp_MarcarComentarioSocialClasificado
    @id_comentario INT,
    @sentimiento NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Comentarios_Sociales SET sentimiento = @sentimiento, procesado = 1 WHERE id_comentario = @id_comentario;
END
GO

/* Usado en la fase de transformacion: consolida un registro clasificado
   (de Encuestas / Resenas_Web / Comentarios_Sociales) en la tabla maestra Opiniones */
CREATE OR ALTER PROCEDURE sp_ConsolidarOpinion
    @id_cliente     INT = NULL,
    @id_producto    INT,
    @id_fuente      INT,
    @calificacion   INT = NULL,
    @comentario     NVARCHAR(MAX) = NULL,
    @fecha_opinion  DATE,
    @sentimiento    NVARCHAR(20),
    @id_opinion     INT OUTPUT,
    @Resultado      NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Productos WHERE id_producto = @id_producto)
       OR NOT EXISTS (SELECT 1 FROM Fuentes_Datos WHERE id_fuente = @id_fuente)
       OR (@id_cliente IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Clientes WHERE id_cliente = @id_cliente))
    BEGIN
        SET @Resultado = 'ERROR_FK';
        RETURN;
    END

    INSERT INTO Opiniones (id_cliente, id_producto, id_fuente, calificacion, comentario, fecha_opinion, sentimiento)
    VALUES (@id_cliente, @id_producto, @id_fuente, @calificacion, @comentario, @fecha_opinion, @sentimiento);

    SET @id_opinion = SCOPE_IDENTITY();
    SET @Resultado = 'INSERTADO';
END
GO

/* ---------------------------------------------------------------------
   4. Vistas
   --------------------------------------------------------------------- */

CREATE OR ALTER VIEW vw_OpinionesConsolidadas AS
SELECT
    o.id_opinion,
    c.nombre            AS cliente,
    p.nombre_producto,
    p.categoria,
    f.nombre_fuente,
    f.tipo_fuente,
    o.calificacion,
    o.comentario,
    o.fecha_opinion,
    o.sentimiento
FROM Opiniones o
JOIN Productos p ON p.id_producto = o.id_producto
JOIN Fuentes_Datos f ON f.id_fuente = o.id_fuente
LEFT JOIN Clientes c ON c.id_cliente = o.id_cliente;
GO

CREATE OR ALTER VIEW vw_SatisfaccionPorProducto AS
SELECT
    p.id_producto,
    p.nombre_producto,
    COUNT(*)                                                            AS total_opiniones,
    SUM(CASE WHEN o.sentimiento = 'Positiva' THEN 1 ELSE 0 END)         AS positivas,
    SUM(CASE WHEN o.sentimiento = 'Negativa' THEN 1 ELSE 0 END)         AS negativas,
    SUM(CASE WHEN o.sentimiento = 'Neutra'   THEN 1 ELSE 0 END)         AS neutras,
    CAST(100.0 * SUM(CASE WHEN o.sentimiento = 'Positiva' THEN 1 ELSE 0 END) / COUNT(*) AS DECIMAL(5,2)) AS porcentaje_satisfaccion
FROM Opiniones o
JOIN Productos p ON p.id_producto = o.id_producto
GROUP BY p.id_producto, p.nombre_producto;
GO

CREATE OR ALTER VIEW vw_TendenciaSatisfaccionMensual AS
SELECT
    p.id_producto,
    p.nombre_producto,
    DATEFROMPARTS(YEAR(o.fecha_opinion), MONTH(o.fecha_opinion), 1)     AS mes,
    COUNT(*)                                                            AS total_opiniones,
    CAST(100.0 * SUM(CASE WHEN o.sentimiento = 'Positiva' THEN 1 ELSE 0 END) / COUNT(*) AS DECIMAL(5,2)) AS porcentaje_satisfaccion
FROM Opiniones o
JOIN Productos p ON p.id_producto = o.id_producto
GROUP BY p.id_producto, p.nombre_producto, DATEFROMPARTS(YEAR(o.fecha_opinion), MONTH(o.fecha_opinion), 1);
GO

CREATE OR ALTER VIEW vw_VentasPorProducto AS
SELECT
    p.id_producto,
    p.nombre_producto,
    COUNT(*)              AS total_ventas,
    SUM(v.cantidad)        AS unidades_vendidas,
    SUM(v.monto_total)     AS monto_total_vendido
FROM Ventas v
JOIN Productos p ON p.id_producto = v.id_producto
GROUP BY p.id_producto, p.nombre_producto;
GO

CREATE OR ALTER VIEW vw_ResumenCargaPorTabla AS
SELECT 'Clientes' AS tabla, COUNT(*) AS total_registros FROM Clientes
UNION ALL SELECT 'Productos', COUNT(*) FROM Productos
UNION ALL SELECT 'Fuentes_Datos', COUNT(*) FROM Fuentes_Datos
UNION ALL SELECT 'Encuestas', COUNT(*) FROM Encuestas
UNION ALL SELECT 'Resenas_Web', COUNT(*) FROM Resenas_Web
UNION ALL SELECT 'Comentarios_Sociales', COUNT(*) FROM Comentarios_Sociales
UNION ALL SELECT 'Ventas', COUNT(*) FROM Ventas
UNION ALL SELECT 'Opiniones', COUNT(*) FROM Opiniones;
GO
