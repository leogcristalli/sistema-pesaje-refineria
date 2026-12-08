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

        // Si el remito ya se dio de alta (modificaciones), se mantiene el vehículo con el que quedó la orden;
        // si no, se parte del vehículo habitual y el alta cambia a otro si ese está ocupado por una orden del seed.
        long vehiculoOrden = 0, transportistaOrden = 0;
        var recordada = remito is { } rm && Datos.TryAsignacionDeRemito(rm, out vehiculoOrden, out transportistaOrden);
        var idVehiculo = recordada
            ? vehiculoOrden
            : await Datos.IdPor(c, "/api/Vehiculos", descarga ? "AF789HJ" : "AD345MN", "id_Vehiculo");
        var idTransportista = recordada
            ? transportistaOrden
            : await Datos.IdPor(c, "/api/RazonesSociales", "Transportes Patag", "id_RazonSocial");

        return new Dictionary<string, object?>
        {
            ["id_Producto"] = await Datos.IdPor(c, "/api/Productos", descarga ? "Petróleo Crudo" : "Nafta", "id_Producto"),
            ["id_RazonSocialCliente"] = await Datos.IdPor(c, "/api/RazonesSociales", descarga ? "Petrolera Cuenca" : "Estaciones", "id_RazonSocial"),
            ["id_RazonSocialTransportista"] = idTransportista,
            ["id_Vehiculo"] = idVehiculo,
            ["id_Conductor"] = await Datos.IdPor(c, "/api/Conductores", descarga ? "31789456" : "28456123", "id_Conductor"),
            ["id_PuestoExpedicionRecepcion"] = await Datos.IdPor(c, "/api/Puestos", descarga ? "Acceso Norte" : "Salida", "id_PuestoExpedicionRecepcion"),
            ["nroRemito"] = remito ?? NuevoRemito(),
            ["cantidad"] = cantidad,
            ["fecha"] = DateTime.Today.AddDays(2),
            ["id_TipoOrden"] = tipo,
            ["id_Tanque"] = descarga ? await Datos.IdPor(c, "/api/Tanques", "TK-101", "id_Tanque") : null
        };
    }

    /// <summary>Alta de una orden; si el vehículo está ocupado por una orden abierta, reintenta con otro libre.</summary>
    public static Task<HttpResponseMessage> Alta(HttpClient c, Dictionary<string, object?> dto) =>
        Datos.AltaConVehiculoLibre(c, dto);

    /// <summary>Alta que debe salir bien; devuelve el identificador de la orden y el remito usado.</summary>
    public static async Task<(long Id, long Remito)> AltaOk(HttpClient c, byte tipo = Descarga, decimal cantidad = 1_000m)
    {
        var dto = await Dto(c, tipo, cantidad);
        var r = await Alta(c, dto);
        if (!r.IsSuccessStatusCode) throw new InvalidOperationException("El alta de la orden falló: " + await r.Content.ReadAsStringAsync());
        return (await Datos.IdDe(r), await Datos.IdDetalleDe(r), (long)dto["nroRemito"]!);
    }

    /// <summary>Alta que debe salir bien; devuelve el identificador de la OT y el remito usado.</summary>
    public static async Task<(long Id, long Remito)> AltaOk(HttpClient c, byte tipo = Descarga, decimal cantidad = 1_000m)
    {
        var (idOt, _, remito) = await AltaCompletaOk(c, tipo, cantidad);
        return (idOt, remito);
    }

    public static Task<HttpResponseMessage> Cancelar(HttpClient c, long idDetalle, string motivo = "Prueba automatizada") =>
        Api.Patch(c, $"/api/Ordenes/{idDetalle}/cancelar", new { motivo });

    public static Task<HttpResponseMessage> Replanificar(HttpClient c, long idOt, string motivo, DateTime? fecha = null) =>
        Api.Patch(c, $"/api/OrdenesTransporte/{idOt}/replanificar", new { fecha = fecha ?? DateTime.Today.AddDays(7), motivo });
}