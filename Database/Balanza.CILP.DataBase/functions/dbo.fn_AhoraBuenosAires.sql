CREATE FUNCTION [dbo].[fn_AhoraBuenosAires]()
RETURNS DATETIME
AS
BEGIN
	--
	-- Hora actual de Buenos Aires (UTC-3), sin importar la zona horaria del servidor SQL.
	-- Reemplaza a GETDATE() en los DEFAULT de auditoría y en los triggers.
	-- Requiere SQL Server 2016+ (AT TIME ZONE).
	RETURN CAST(SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'Argentina Standard Time' AS DATETIME);
	--
END;