/*
--------------------------------------------------------------------------------
 Descripciones de vehículos automáticas: solo marca y modelo.

 Completa la descripción de todos los vehículos que no tienen una, con
 "<Marca> <Modelo>" (por ejemplo "Scania R450"). La marca y el modelo se
 reparten por turno de la lista, en orden de patente. Los que ya tienen
 descripción no se tocan. Incluye los vehículos dados de baja.

 La descripción se repite entre vehículos del mismo tipo: es lo esperado, en
 vehículos la descripción es libre.

 Si una sentencia falla, se deshace todo lo que se hizo (ROLLBACK) y el error
 se muestra tal cual. La base queda como estaba.

 Ejecutar con:
   LocalDB:
     sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d master -f 65001 -b -i Database\Balanza.CILP.DataBase\scripts\descripciones_vehiculos_auto.sql
   SQL Server Express:
     sqlcmd -S .\SQLEXPRESS -E -d BalanzaCILP -f 65001 -b -i Database\Balanza.CILP.DataBase\scripts\descripciones_vehiculos_auto.sql

 Este archivo no está en el .sqlproj: publicar la base no lo ejecuta.
--------------------------------------------------------------------------------
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

-- Lista de marcas y modelos. Se reparte por turno entre los vehículos.
-- Para cambiarla, editar estas filas. Sin acentos, porque la columna es VARCHAR.
DECLARE @Modelos TABLE
(
    Orden  INT           NOT NULL PRIMARY KEY,
    Marca  NVARCHAR(25)  NOT NULL,
    Modelo NVARCHAR(25)  NOT NULL
);

INSERT INTO @Modelos (Orden, Marca, Modelo) VALUES
     (1,  N'Scania',        N'R450'),
     (2,  N'Volvo',         N'FH 460'),
     (3,  N'Iveco',         N'Stralis'),
     (4,  N'Mercedes Benz', N'Actros 2646'),
     (5,  N'Scania',        N'G410'),
     (6,  N'Volvo',         N'VM 270'),
     (7,  N'Ford',          N'Cargo 2042'),
     (8,  N'Volkswagen',    N'Constellation 25.480'),
     (9,  N'Iveco',         N'Tector 170E22'),
     (10, N'Mercedes Benz', N'Atego 1725');

-- 1 = también los dados de baja, 0 = solo los activos.
DECLARE @IncluirInactivos BIT = 1;

DECLARE @CantidadModelos INT = (SELECT COUNT(*) FROM @Modelos);

BEGIN TRY
    BEGIN TRANSACTION;

    -- Relleno de las descripciones vacías: marca y modelo, sin patente.
    ;WITH pendientes AS
    (
        SELECT x.Id_Vehiculo,
               CAST((ROW_NUMBER() OVER (ORDER BY x.PatenteChasis_Vehiculo) - 1) % @CantidadModelos + 1 AS INT) AS Orden
        FROM dbo.t_Vehiculo x
        WHERE (x.Descripcion_Vehiculo IS NULL OR LTRIM(RTRIM(x.Descripcion_Vehiculo)) = '')
          AND (@IncluirInactivos = 1 OR x.Activo_Vehiculo = 1)
    )
    UPDATE x
       SET Descripcion_Vehiculo = LEFT(m.Marca + N' ' + m.Modelo, 50)
      FROM dbo.t_Vehiculo x
     INNER JOIN pendientes p ON p.Id_Vehiculo = x.Id_Vehiculo
     INNER JOIN @Modelos m   ON m.Orden = p.Orden;

    -------------------------------------------------------------------------------
    -- Resultado. Se muestra antes del COMMIT: si algo está mal, cancelar con
    -- Ctrl+C y el bloque CATCH deshace todo.
    -------------------------------------------------------------------------------
    SELECT COUNT(*) AS Vehiculos,
           SUM(CASE WHEN Activo_Vehiculo = 1 THEN 1 ELSE 0 END) AS Activos,
           SUM(CASE WHEN Activo_Vehiculo = 0 THEN 1 ELSE 0 END) AS DadosDeBaja,
           SUM(CASE WHEN Descripcion_Vehiculo IS NULL THEN 1 ELSE 0 END) AS SinDescripcion
    FROM dbo.t_Vehiculo;

    -- Cantidad de vehículos por descripción (informativo).
    SELECT v.Descripcion_Vehiculo, COUNT(*) AS Cantidad
    FROM dbo.t_Vehiculo v
    WHERE v.Descripcion_Vehiculo IS NOT NULL
    GROUP BY v.Descripcion_Vehiculo
    HAVING COUNT(*) > 1
    ORDER BY COUNT(*) DESC;

    -- Muestra de cómo quedaron.
    SELECT TOP (10) v.PatenteChasis_Vehiculo AS Chasis,
                    v.Descripcion_Vehiculo    AS Descripcion,
                    v.Activo_Vehiculo         AS Activo
    FROM dbo.t_Vehiculo v
    ORDER BY v.Activo_Vehiculo DESC, v.PatenteChasis_Vehiculo;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    -- Si queda una transacción abierta, se deshace completa.
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    -- Se muestra el error original y termina el script con error.
    THROW;
END CATCH;