/* =====================================================================
   Consultas de validacion post-carga
   Sistema de Analisis de Opiniones de Clientes con Proceso ETL
   Objetivo: demostrar que el proceso ETL cargo la informacion
   correctamente y que se mantiene la integridad referencial.
   ===================================================================== */

USE SistemaOpinionesETL;
GO

/* -----------------------------------------------------------------
   1. Resumen de carga por tabla (conteo de registros insertados)
   ----------------------------------------------------------------- */
SELECT * FROM vw_ResumenCargaPorTabla;
GO

/* -----------------------------------------------------------------
   2. Integridad referencial: Opiniones -> Productos / Fuentes_Datos / Clientes
   Debe devolver 0 filas (ningun huerfano)
   ----------------------------------------------------------------- */
SELECT o.id_opinion, o.id_producto, o.id_fuente, o.id_cliente
FROM Opiniones o
LEFT JOIN Productos p ON p.id_producto = o.id_producto
LEFT JOIN Fuentes_Datos f ON f.id_fuente = o.id_fuente
LEFT JOIN Clientes c ON c.id_cliente = o.id_cliente
WHERE p.id_producto IS NULL
   OR f.id_fuente IS NULL
   OR (o.id_cliente IS NOT NULL AND c.id_cliente IS NULL);
GO

/* -----------------------------------------------------------------
   3. Integridad referencial: Encuestas / Resenas_Web / Comentarios_Sociales
   -> Clientes / Productos. Debe devolver 0 filas.
   ----------------------------------------------------------------- */
SELECT 'Encuestas' AS tabla, e.id_encuesta AS id_registro
FROM Encuestas e
LEFT JOIN Clientes c ON c.id_cliente = e.id_cliente
LEFT JOIN Productos p ON p.id_producto = e.id_producto
WHERE c.id_cliente IS NULL OR p.id_producto IS NULL

UNION ALL
SELECT 'Resenas_Web', r.id_resena
FROM Resenas_Web r
LEFT JOIN Clientes c ON c.id_cliente = r.id_cliente
LEFT JOIN Productos p ON p.id_producto = r.id_producto
WHERE c.id_cliente IS NULL OR p.id_producto IS NULL

UNION ALL
SELECT 'Comentarios_Sociales', cs.id_comentario
FROM Comentarios_Sociales cs
LEFT JOIN Productos p ON p.id_producto = cs.id_producto
LEFT JOIN Clientes c ON c.id_cliente = cs.id_cliente
WHERE p.id_producto IS NULL OR (cs.id_cliente IS NOT NULL AND c.id_cliente IS NULL)

UNION ALL
SELECT 'Ventas', v.id_venta
FROM Ventas v
LEFT JOIN Clientes c ON c.id_cliente = v.id_cliente
LEFT JOIN Productos p ON p.id_producto = v.id_producto
WHERE c.id_cliente IS NULL OR p.id_producto IS NULL;
GO

/* -----------------------------------------------------------------
   4. Consistencia de la fase de transformacion: todo registro fuente
   marcado como procesado (procesado = 1) debe tener su contraparte
   consolidada en Opiniones con la misma fecha/producto. Debe devolver
   0 filas si el proceso ETL transformo y consolido correctamente.
   ----------------------------------------------------------------- */
SELECT 'Encuestas' AS tabla, e.id_encuesta
FROM Encuestas e
WHERE e.procesado = 1
  AND NOT EXISTS (
      SELECT 1 FROM Opiniones o
      WHERE o.id_producto = e.id_producto AND o.fecha_opinion = e.fecha_encuesta AND o.sentimiento = e.sentimiento
  )

UNION ALL
SELECT 'Resenas_Web', r.id_resena
FROM Resenas_Web r
WHERE r.procesado = 1
  AND NOT EXISTS (
      SELECT 1 FROM Opiniones o
      WHERE o.id_producto = r.id_producto AND o.fecha_opinion = r.fecha_resena AND o.sentimiento = r.sentimiento
  );
GO

/* -----------------------------------------------------------------
   5. Deduplicacion: no deben existir dos clientes con el mismo email
   ni dos productos con el mismo nombre. Debe devolver 0 filas.
   ----------------------------------------------------------------- */
SELECT email, COUNT(*) AS repeticiones
FROM Clientes
GROUP BY email
HAVING COUNT(*) > 1;

SELECT nombre_producto, COUNT(*) AS repeticiones
FROM Productos
GROUP BY nombre_producto
HAVING COUNT(*) > 1;
GO

/* -----------------------------------------------------------------
   6. Datos consolidados y correctamente relacionados (join completo)
   ----------------------------------------------------------------- */
SELECT * FROM vw_OpinionesConsolidadas ORDER BY fecha_opinion DESC;
GO

/* -----------------------------------------------------------------
   7. Indicadores de negocio: satisfaccion por producto
   ----------------------------------------------------------------- */
SELECT * FROM vw_SatisfaccionPorProducto ORDER BY porcentaje_satisfaccion DESC;
GO

/* -----------------------------------------------------------------
   8. Cruce Opiniones vs Ventas por producto (integra la tabla Ventas
   al analisis, como se acordo con el usuario)
   ----------------------------------------------------------------- */
SELECT
    sp.id_producto,
    sp.nombre_producto,
    sp.total_opiniones,
    sp.porcentaje_satisfaccion,
    vp.unidades_vendidas,
    vp.monto_total_vendido
FROM vw_SatisfaccionPorProducto sp
LEFT JOIN vw_VentasPorProducto vp ON vp.id_producto = sp.id_producto
ORDER BY vp.monto_total_vendido DESC;
GO
