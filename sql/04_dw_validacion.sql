/* =====================================================================
   Consultas de validacion de la carga de dimensiones del DW
   ===================================================================== */
USE SistemaOpinionesDW;
GO

/* 1. Totales por dimension */
SELECT * FROM vw_ResumenDimensiones ORDER BY dimension;

/* 2. Muestra de DimTiempo: atributos derivados del calendario */
SELECT TOP 10 sk_tiempo, fecha, anio, nombre_trimestre, nombre_mes, nombre_dia, es_fin_de_semana
FROM DimTiempo ORDER BY sk_tiempo;

/* 3. DimCliente: clave sustituta vs clave natural del origen */
SELECT TOP 10 sk_cliente, id_cliente_origen, nombre, email, anio_registro
FROM DimCliente ORDER BY sk_cliente;

/* 4. DimProducto: atributo derivado rango_precio */
SELECT sk_producto, nombre_producto, categoria, precio, rango_precio
FROM DimProducto ORDER BY precio;

/* 5. Distribucion de productos por rango de precio */
SELECT rango_precio, COUNT(*) AS total_productos
FROM DimProducto GROUP BY rango_precio;

/* 6. Catalogos DimFuente y DimSentimiento */
SELECT sk_fuente, id_fuente_origen, nombre_fuente, tipo_fuente FROM DimFuente;
SELECT sk_sentimiento, sentimiento, descripcion, polaridad FROM DimSentimiento;

/* 7. Verificacion de unicidad de claves naturales (debe devolver 0 filas) */
SELECT id_cliente_origen, COUNT(*) FROM DimCliente GROUP BY id_cliente_origen HAVING COUNT(*) > 1;
SELECT id_producto_origen, COUNT(*) FROM DimProducto GROUP BY id_producto_origen HAVING COUNT(*) > 1;
SELECT fecha, COUNT(*) FROM DimTiempo GROUP BY fecha HAVING COUNT(*) > 1;

/* 8. Continuidad del calendario: dias esperados vs dias cargados (deben coincidir) */
SELECT DATEDIFF(DAY, MIN(fecha), MAX(fecha)) + 1 AS dias_esperados, COUNT(*) AS dias_cargados
FROM DimTiempo;
GO
