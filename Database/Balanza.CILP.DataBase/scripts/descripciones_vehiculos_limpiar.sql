/*
--------------------------------------------------------------------------------
 Quitar la patente del final de las descripciones de vehículos.

 Deja la descripción solo con la marca y el modelo. Sirve para los vehículos
 que quedaron con la patente al final, por ejemplo:

   "Scania R450 AE123BC"   ->  "Scania R450"
   "Volvo FH 460-AF789HJ"  ->  "Volvo FH 460"

 Solo cambia las descripciones que terminan con la patente del chasis o del
 acoplado, con un espacio o un guion en el medio. Las demás quedan igual.
 Incluye los vehículos dados de baja.

 Ejecutar con:
   LocalDB:
     sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d master -f 65001 -b -i Database\Balanza.CILP.DataBase\scripts\descripciones_vehiculos_limpiar.sql
   SQL Server Express:
     sqlcmd -S .\SQLEXPRESS -E -d BalanzaCILP -f 65001 -b -i Database\Balanza.CILP.DataBase\scripts\descripciones_vehiculos_limpiar.sql

 Este archivo no está en el .sqlproj: publicar la base no lo ejecuta.
--------------------------------------------------------------------------------
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1) Se calcula la descripción nueva, sin tocar la tabla todavía.
    DECLARE @Cambios TABLE
    (
        Id_Vehiculo INT          NOT NULL PRIMARY KEY,
        Nueva       VARCHAR(50)  NULL
    );

    INSERT INTO @Cambios (Id_Vehiculo, Nueva)
    SELECT x.Id_Vehiculo,
           NULLIF(LTRIM(RTRIM(
                  CASE
                      WHEN x.Descripcion_Vehiculo LIKE N'% ' + x.PatenteChasis_Vehiculo
                        THEN LEFT(x.Descripcion_Vehiculo, LEN(x.Descripcion_Vehiculo) - LEN(x.PatenteChasis_Vehiculo) - 1)
                      WHEN x.Descripcion_Vehiculo LIKE N'%-' + x.PatenteChasis_Vehiculo
                        THEN LEFT(x.Descripcion_Vehiculo, LEN(x.Descripcion_Vehiculo) - LEN(x.PatenteChasis_Vehiculo) - 1)
                      WHEN x.PatenteAcoplado_Vehiculo IS NOT NULL
                       AND x.Descripcion_Vehiculo LIKE N'% ' + x.PatenteAcoplado_Vehiculo
                        THEN LEFT(x.Descripcion_Vehiculo, LEN(x.Descripcion_Vehiculo) - LEN(x.PatenteAcoplado_Vehiculo) - 1)
                      WHEN x.PatenteAcoplado_Vehiculo IS NOT NULL
                       AND x.Descripcion_Vehiculo LIKE N'%-' + x.PatenteAcoplado_Vehiculo
                        THEN LEFT(x.Descripcion_Vehiculo, LEN(x.Descripcion_Vehiculo) - LEN(x.PatenteAcoplado_Vehiculo) - 1)
                  END)), '') AS Nueva
    FROM dbo.t_Vehiculo x
    WHERE x.Descripcion_Vehiculo IS NOT NULL
      AND (   x.Descripcion_Vehiculo LIKE N'% ' + x.PatenteChasis_Vehiculo
           OR x.Descripcion_Vehiculo LIKE N'%-' + x.PatenteChasis_Vehiculo
           OR x.Descripcion_Vehiculo LIKE N'% ' + x.PatenteAcoplado_Vehiculo
           OR x.Descripcion_Vehiculo LIKE N'%-' + x.PatenteAcoplado_Vehiculo);

    -- 2) Se aplican los cambios.
    UPDATE x
       SET Descripcion_Vehiculo = c.Nueva
      FROM dbo.t_Vehiculo x
     INNER JOIN @Cambios c ON c.Id_Vehiculo = x.Id_Vehiculo;

    ---------------------------------------------------------------------------
    -- Resultado. Se muestra antes del COMMIT: si algo está mal, cancelar con
    -- Ctrl+C y el bloque CATCH deshace todo.
    ---------------------------------------------------------------------------
    -- Tiene que devolver 0 filas.
    SELECT x.PatenteChasis_Vehiculo AS Chasis,
           x.Descripcion_Vehiculo  AS Descripcion
    FROM dbo.t_Vehiculo x
    WHERE (   x.Descripcion_Vehiculo LIKE N'% ' + x.PatenteChasis_Vehiculo
           OR x.Descripcion_Vehiculo LIKE N'%-' + x.PatenteChasis_Vehiculo
           OR x.Descripcion_Vehiculo LIKE N'% ' + x.PatenteAcoplado_Vehiculo
           OR x.Descripcion_Vehiculo LIKE N'%-' + x.PatenteAcoplado_Vehiculo);

    -- Cómo quedaron.
    SELECT x.PatenteChasis_Vehiculo AS Chasis,
           x.Descripcion_Vehiculo  AS Descripcion,
           LEN(x.Descripcion_Vehiculo) AS Largo,
           x.Activo_Vehiculo       AS Activo
    FROM dbo.t_Vehiculo x
    ORDER BY x.Activo_Vehiculo DESC, x.PatenteChasis_Vehiculo;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    -- Si queda una transacción abierta, se deshace completa.
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    -- Se muestra el error original y termina el script con error.
    THROW;
END CATCH;