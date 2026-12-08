
using System.Net.Http.Json;

namespace Backend.IntegrationTests;

/// <summary>
/// Armado del cuerpo de alta de órdenes (descarga o entrega) con datos del seed.
/// Cada prueba lo modifica a gusto.
/// </summary>
internal static class Ordenes
{
    public const byte Entrega = 1, Descarga = 2;

    public static long NuevoRemito() =>
        Random.Shared.NextInt64(9_000_000_000, 9_900_000_000);

    public static async Task<Dictionary<string, object?>> Dto(
        HttpClient c,
        byte tipo = Descarga,
        decimal cantidad = 1_000m,
        long? remito = null)
    {
        var descarga = tipo == Descarga;

        // Si el remito ya se dio de alta, se conserva el vehículo
        // y transportista asociados.
        long vehiculoOrden = 0, transportistaOrden = 0;

        var recordada = remito is { } rm &&
            Datos.TryAsignacionDeRemito(
                rm,
                out vehiculoOrden,
                out transportistaOrden);

        var idVehiculo = recordada
            ? vehiculoOrden
            : await Datos.IdPor(
                c,
                "/api/Vehiculos",
                descarga ? "AF789HJ" : "AD345MN",
                "id_Vehiculo");

        var idTransportista = recordada
            ? transportistaOrden
            : await Datos.IdPor(
                c,
                "/api/RazonesSociales",
                "Transportes Patag",
                "id_RazonSocial");

        return new Dictionary<string, object?>
        {
            ["id_Producto"] = await Datos.IdPor(
                c,
                "/api/Productos",
                descarga ? "Petróleo Crudo" : "Nafta",
                "id_Producto"),

            ["id_RazonSocialCliente"] = await Datos.IdPor(
                c,
                "/api/RazonesSociales",
                descarga ? "Petrolera Cuenca" : "Estaciones",
                "id_RazonSocial"),

            ["id_RazonSocialTransportista"] = idTransportista,

            ["id_Vehiculo"] = idVehiculo,

            ["id_Conductor"] = await Datos.IdPor(
                c,
                "/api/Conductores",
                descarga ? "31789456" : "28456123",
                "id_Conductor"),

            ["id_PuestoExpedicionRecepcion"] = await Datos.IdPor(
                c,
                "/api/Puestos",
                descarga ? "Acceso Norte" : "Salida",
                "id_PuestoExpedicionRecepcion"),

            ["nroRemito"] = remito ?? NuevoRemito(),

            ["cantidad"] = cantidad,

            ["fecha"] = DateTime.Today.AddDays(2),

            ["id_TipoOrden"] = tipo,

            ["id_Tanque"] = descarga
                ? await Datos.IdPor(
                    c,
                    "/api/Tanques",
                    "TK-101",
                    "id_Tanque")
                : null
        };
    }

    /// <summary>
    /// Crea únicamente la orden comercial y su detalle.
    /// </summary>
    public static Task<HttpResponseMessage> Alta(
        HttpClient c,
        Dictionary<string, object?> dto) =>
        c.PostAsJsonAsync("/api/Ordenes", dto);

    /// <summary>
    /// Crea una orden comercial y luego su Orden de Transporte.
    /// Devuelve el identificador de la OT, el identificador del detalle
    /// comercial y el remito utilizado.
    /// </summary>
    public static async Task<(long IdOt, long IdDetalle, long Remito)> AltaCompletaOk(
        HttpClient c,
        byte tipo = Descarga,
        decimal cantidad = 1_000m)
    {
        var dto = await Dto(c, tipo, cantidad);

        // Primero se crea la orden comercial.
        var respuestaOrden = await Alta(c, dto);

        if (!respuestaOrden.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                "El alta de la orden comercial falló: " +
                await respuestaOrden.Content.ReadAsStringAsync());
        }

        var idDetalle = await Datos.IdDetalleDe(respuestaOrden);

        // Después se crea la OT asociada al detalle comercial.
        // Se conservan los datos auxiliares para los reintentos
        // por vehículo ocupado.
        var dtoTransporte = new Dictionary<string, object?>(dto)
        {
            ["id_OrdenDetalle"] = idDetalle
        };

        var respuestaOt = await Datos.AltaConVehiculoLibre(
            c,
            dtoTransporte);

        if (!respuestaOt.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                "La orden comercial se creó, pero falló el alta de la Orden de Transporte: " +
                await respuestaOt.Content.ReadAsStringAsync());
        }

        return (
            await Datos.IdDe(respuestaOt),
            idDetalle,
            (long)dto["nroRemito"]!
        );
    }

    /// <summary>
    /// Crea una orden comercial y su OT.
    /// Devuelve el identificador de la OT y el remito utilizado.
    /// </summary>
    public static async Task<(long Id, long Remito)> AltaOk(
        HttpClient c,
        byte tipo = Descarga,
        decimal cantidad = 1_000m)
    {
        var (idOt, _, remito) =
            await AltaCompletaOk(c, tipo, cantidad);

        return (idOt, remito);
    }

    public static Task<HttpResponseMessage> Cancelar(
        HttpClient c,
        long idDetalle,
        string motivo = "Prueba automatizada") =>
        Api.Patch(
            c,
            $"/api/Ordenes/{idDetalle}/cancelar",
            new { motivo });

    public static Task<HttpResponseMessage> Replanificar(
        HttpClient c,
        long idOt,
        string motivo,
        DateTime? fecha = null) =>
        Api.Patch(
            c,
            $"/api/OrdenesTransporte/{idOt}/replanificar",
            new
            {
                fecha = fecha ?? DateTime.Today.AddDays(7),
                motivo
            });
}
