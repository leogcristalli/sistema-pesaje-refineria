namespace Backend.Infrastructure
{
    // Reloj de la aplicación: toda fecha/hora de negocio se toma en el huso horario de
    // Buenos Aires (UTC-3, sin horario de verano), sin importar la zona del servidor.
    // Usar Reloj.Ahora / Reloj.Hoy en lugar de DateTime.Now / DateTime.Today.
    // (Los tokens JWT y el TOTP siguen usando UTC: no deben pasar por acá.)
    public static class Reloj
    {
        private static readonly TimeZoneInfo Zona = BuscarZona();

        private static TimeZoneInfo BuscarZona()
        {
            // IANA en Linux/macOS; id de Windows en Windows (.NET 6+ convierte entre ambos si ICU está disponible).
            foreach (var id in new[] { "America/Argentina/Buenos_Aires", "Argentina Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            // Contenedor sin tzdata: Argentina no usa horario de verano, UTC-3 fijo es exacto.
            return TimeZoneInfo.CreateCustomTimeZone("ART", TimeSpan.FromHours(-3), "Buenos Aires", "Buenos Aires");
        }

        // Hora actual de Buenos Aires (Kind = Unspecified, igual que lo que guarda/lee EF para DATETIME).
        public static DateTime Ahora => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona);

        public static DateTime Hoy => Ahora.Date;
    }
}
