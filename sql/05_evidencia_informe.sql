/* Consultas usadas para capturar la evidencia del informe de carga de dimensiones */
USE SistemaOpinionesDW;
GO
SELECT * FROM vw_ResumenDimensiones ORDER BY dimension;
SELECT TOP 5 sk_tiempo, fecha, anio, nombre_trimestre, nombre_mes, nombre_dia, es_fin_de_semana FROM DimTiempo ORDER BY sk_tiempo;
SELECT TOP 5 sk_cliente, id_cliente_origen, nombre, email, anio_registro FROM DimCliente ORDER BY sk_cliente;
SELECT TOP 6 sk_producto, nombre_producto, categoria, precio, rango_precio FROM DimProducto ORDER BY precio;
SELECT sk_fuente, nombre_fuente, tipo_fuente FROM DimFuente;
SELECT sk_sentimiento, sentimiento, polaridad FROM DimSentimiento;
SELECT DATEDIFF(DAY, MIN(fecha), MAX(fecha)) + 1 AS dias_esperados, COUNT(*) AS dias_cargados FROM DimTiempo;
GO
