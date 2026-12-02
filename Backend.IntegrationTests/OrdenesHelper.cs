using System.Net.Http.Json;

namespace Backend.IntegrationTests;

/// <summary>Armado del cuerpo de alta de órdenes (descarga o entrega) con datos del seed. Cada prueba lo modifica a gusto.</summary>
internal static class Ordenes
{
    public const byte Entrega = 1, Descarga = 2;

    public static long NuevoRemito() => Random.Shared.NextInt64(9_000_000_000, 9_900_000_000);

    public static async Task<Dictionary<string, object?>> Dto(HttpClient c, byte tipo = Descarga, decimal cantidad = 1_000m, long? remito = null)
    {
        var descarga = tipo == Descarga;
        return new Dictionary<string, object?>
        {
            ["id_Producto"] = await Datos.IdPor(c, "/api/Productos", descarga ? "Petróleo Crudo" : "Nafta", "id_Producto"),
            ["id_RazonSocialCliente"] = await Datos.IdPor(c, "/api/RazonesSociales", descarga ? "Petrolera Cuenca" : "Estaciones", "id_RazonSocial"),
            ["id_RazonSocialTransportista"] = await Datos.IdPor(c, "/api/RazonesSociales", "Transportes Patag", "id_RazonSocial"),
            ["id_Vehiculo"] = await Datos.IdPor(c, "/api/Vehiculos", descarga ? "AF789HJ" : "AD345MN", "id_Vehiculo"),
            ["id_Conductor"] = await Datos.IdPor(c, "/api/Conductores", descarga ? "31789456" : "28456123", "id_Conductor"),
            ["id_PuestoExpedicionRecepcion"] = await Datos.IdPor(c, "/api/Puestos", descarga ? "Acceso Norte" : "Salida", "id_PuestoExpedicionRecepcion"),
            ["nroRemito"] = remito ?? NuevoRemito(),
            ["cantidad"] = cantidad,
            ["fecha"] = DateTime.Today.AddDays(2),
            ["id_TipoOrden"] = tipo,
            ["id_Tanque"] = descarga ? await Datos.IdPor(c, "/api/Tanques", "TK-101", "id_Tanque") : null
        };
    }

    public static Task<HttpResponseMessage> Alta(HttpClient c, Dictionary<string, object?> dto) =>
        c.PostAsJsonAsync("/api/OrdenesTransporte", dto);

    /// <summary>Alta que debe salir bien; devuelve el identificador de la orden y el remito usado.</summary>
    public static async Task<(long Id, long Remito)> AltaOk(HttpClient c, byte tipo = Descarga, decimal cantidad = 1_000m)
    {
        var dto = await Dto(c, tipo, cantidad);
        var r = await Alta(c, dto);
        if (!r.IsSuccessStatusCode) throw new InvalidOperationException("El alta de la orden falló: " + await r.Content.ReadAsStringAsync());
        return (await Datos.IdDe(r), (long)dto["nroRemito"]!);
    }

    public static Task<HttpResponseMessage> Cancelar(HttpClient c, long id, string motivo = "Prueba automatizada") =>
        Api.Patch(c, $"/api/OrdenesTransporte/{id}/cancelar", new { motivo });

    public static Task<HttpResponseMessage> Replanificar(HttpClient c, long id, string motivo, DateTime? fecha = null) =>
        Api.Patch(c, $"/api/OrdenesTransporte/{id}/replanificar", new { fecha = fecha ?? DateTime.Today.AddDays(7), motivo });
}
