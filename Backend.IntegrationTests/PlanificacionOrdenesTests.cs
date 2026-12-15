
using System.Net;
using System.Net.Http.Json;
using Xunit;
using static Backend.IntegrationTests.Datos;

namespace Backend.IntegrationTests;

/// <summary>
/// Batería "Planificación logística": alta con y sin puesto o tanque, capacidad de tanques, modificación de órdenes
/// cerradas, anuladas y en ejecución, recálculo de reservas, replanificación, cancelación y listado de pendientes.
/// Datos del seed: OT 2026001 cerrada con sus pesadas; OT 2026006 en ejecución (con una pesada).
/// </summary>
[Collection(ColeccionApi.Nombre)]
public class PlanificacionOrdenesTests : IClassFixture<CilpFactory>
{
    private readonly CilpFactory _f;

    public PlanificacionOrdenesTests(CilpFactory f)
    {
        _f = f;
        BaseDatos.Restablecer();
    }

    // ───────────────────── Alta con y sin puesto o tanque ─────────────────────

    [Fact]
    public async Task Una_descarga_sin_tanque_de_destino_se_rechaza()
    {
        var c = await Api.ComoAdmin(_f);
        var dto = await Ordenes.Dto(c);
        dto["id_Tanque"] = null;

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Alta(c, dto)).StatusCode);
    }

    [Fact]
    public async Task Una_descarga_con_un_tanque_inexistente_se_rechaza()
    {
        var c = await Api.ComoAdmin(_f);
        var dto = await Ordenes.Dto(c);
        dto["id_Tanque"] = 999_999;

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Alta(c, dto)).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999_999)]
    public async Task La_orden_exige_un_puesto_existente(int puesto)
    {
        var c = await Api.ComoAdmin(_f);
        var dto = await Ordenes.Dto(c);
        dto["id_PuestoExpedicionRecepcion"] = puesto;

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Alta(c, dto)).StatusCode);
    }

    [Fact]
    public async Task La_orden_exige_un_producto_existente()
    {
        var c = await Api.ComoAdmin(_f);
        var dto = await Ordenes.Dto(c);
        dto["id_Producto"] = 999_999;

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Alta(c, dto)).StatusCode);
    }

    [Theory]
    [InlineData("id_Vehiculo")]
    [InlineData("id_Conductor")]
    [InlineData("id_RazonSocialTransportista")]
    public async Task La_orden_de_transporte_exige_vehiculo_conductor_y_transportista_existentes(
        string campo)
    {
        var c = await Api.ComoAdmin(_f);

        // Primero se crea una orden comercial válida.
        var dtoComercial = await Ordenes.Dto(c);
        var respuestaComercial = await Ordenes.Alta(c, dtoComercial);

        Assert.Equal(
            HttpStatusCode.Created,
            respuestaComercial.StatusCode);

        var idDetalle = await IdDetalleDe(respuestaComercial);

        Assert.True(idDetalle > 0);

        // Se prepara el DTO específico que recibe OrdenesTransporteController.
        var dtoTransporte = new
        {
            id_OrdenDetalle = idDetalle,
            id_RazonSocialTransportista =
                Convert.ToInt32(dtoComercial["id_RazonSocialTransportista"]),
            id_Vehiculo =
                Convert.ToInt32(dtoComercial["id_Vehiculo"]),
            id_Conductor =
                Convert.ToInt32(dtoComercial["id_Conductor"]),
            cantidad = Convert.ToDecimal(dtoComercial["cantidad"]),
            fecha = DateTime.Today.AddDays(2)
        };

        // Se modifica únicamente el campo que se está probando.
        var dto = new Dictionary<string, object?>
        {
            ["id_OrdenDetalle"] = dtoTransporte.id_OrdenDetalle,
            ["id_RazonSocialTransportista"] = dtoTransporte.id_RazonSocialTransportista,
            ["id_Vehiculo"] = dtoTransporte.id_Vehiculo,
            ["id_Conductor"] = dtoTransporte.id_Conductor,
            ["cantidad"] = dtoTransporte.cantidad,
            ["fecha"] = dtoTransporte.fecha
        };

        dto[campo] = 999_999;

        var respuesta = await c.PostAsJsonAsync(
            "/api/OrdenesTransporte",
            dto);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task El_numero_de_remito_debe_ser_mayor_a_cero(long remito)
    {
        var c = await Api.ComoAdmin(_f);
        var dto = await Ordenes.Dto(c);
        dto["nroRemito"] = remito;

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Alta(c, dto)).StatusCode);
    }

    [Fact]
    public async Task El_alta_de_una_descarga_devuelve_la_orden_creada()
    {
        var c = await Api.ComoAdmin(_f);
        var r = await Ordenes.Alta(c, await Ordenes.Dto(c));

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.True(await IdDetalleDe(r) > 0);

        // Relación 1 a 1: una orden comercial que ya tiene OT no acepta una segunda.
        var (_, idDetalle, _) = await Ordenes.AltaCompletaOk(c);
        var dtoSegundaOt = await Ordenes.Dto(c);
        dtoSegundaOt["id_OrdenDetalle"] = idDetalle;
        var duplicada = await c.PostAsJsonAsync("/api/OrdenesTransporte", dtoSegundaOt);

        Assert.Equal(HttpStatusCode.BadRequest, duplicada.StatusCode);
    }

    // ───────────────────── Capacidad de tanques y recálculo de reservas ─────────────────────

    [Fact]
    public async Task La_reserva_en_el_tanque_es_proporcional_a_la_cantidad()
    {
        var c = await Api.ComoAdmin(_f);
        var base0 = await VolumenOcupado(c, "TK-101");

        await Ordenes.AltaOk(c, cantidad: 1_000m);
        var con1 = await VolumenOcupado(c, "TK-101");

        await Ordenes.AltaOk(c, cantidad: 2_000m);
        var con2 = await VolumenOcupado(c, "TK-101");

        var unidad = con1 - base0;

        Assert.InRange(
            con2 - con1,
            2 * unidad - 0.1m,
            2 * unidad + 0.1m);
    }

    [Fact]
    public async Task Reducir_la_cantidad_de_una_orden_abierta_reduce_la_reserva()
    {
        var c = await Api.ComoAdmin(_f);
        var (_, idDetalle, remito) =
            await Ordenes.AltaCompletaOk(c, cantidad: 2_000m);

        var antes = await VolumenOcupado(c, "TK-101");

        var r = await c.PutAsJsonAsync(
            $"/api/Ordenes/{idDetalle}",
            await Ordenes.Dto(c, cantidad: 1_000m, remito: remito));

        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
        Assert.True(await VolumenOcupado(c, "TK-101") < antes);
    }

    // ───────────────────── Modificación de órdenes anuladas, cerradas y en ejecución ─────────────────────

    [Fact]
    public async Task Una_orden_anulada_no_se_puede_modificar()
    {
        var c = await Api.ComoAdmin(_f);
        var (_, idDetalle, remito) = await Ordenes.AltaCompletaOk(c);

        await Ordenes.Cancelar(c, idDetalle);

        var r = await c.PutAsJsonAsync(
            $"/api/Ordenes/{idDetalle}",
            await Ordenes.Dto(c, remito: remito));

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Una_orden_cerrada_no_se_puede_replanificar()
    {
        var c = await Api.ComoAdmin(_f);
        var id = await IdPor(
            c,
            "/api/OrdenesTransporte",
            "2026001",
            "id_OrdenTransporte");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Replanificar(c, id, "Prueba")).StatusCode);
    }

    [Fact]
    public async Task Una_orden_anulada_no_se_puede_replanificar()
    {
        var c = await Api.ComoAdmin(_f);
        var (idOt, idDetalle, _) = await Ordenes.AltaCompletaOk(c);

        await Ordenes.Cancelar(c, idDetalle);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Replanificar(c, idOt, "Prueba")).StatusCode);
    }

    [Fact]
    public async Task Una_orden_en_ejecucion_no_se_puede_replanificar()
    {
        var c = await Api.ComoAdmin(_f);
        var id = await IdPor(
            c,
            "/api/OrdenesTransporte",
            "2026006",
            "id_OrdenTransporte");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Replanificar(c, id, "Prueba")).StatusCode);
    }

    // ───────────────────── Replanificación ─────────────────────

    [Fact]
    public async Task El_motivo_de_replanificacion_admite_hasta_500_caracteres()
    {
        var c = await Api.ComoAdmin(_f);
        var (id, _) = await Ordenes.AltaOk(c);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Replanificar(c, id, new string('x', 501))).StatusCode);
    }

    [Fact]
    public async Task Un_motivo_de_replanificacion_de_500_caracteres_se_acepta()
    {
        var c = await Api.ComoAdmin(_f);
        var (id, _) = await Ordenes.AltaOk(c);

        var r = await Ordenes.Replanificar(c, id, new string('x', 500));

        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Replanificar_una_orden_inexistente_responde_404()
    {
        var c = await Api.ComoAdmin(_f);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await Ordenes.Replanificar(c, 999_999_999, "Prueba")).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task La_replanificacion_exige_un_motivo_no_vacio(string motivo)
    {
        var c = await Api.ComoAdmin(_f);
        var (id, _) = await Ordenes.AltaOk(c);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Replanificar(c, id, motivo)).StatusCode);
    }

    // ───────────────────── Cancelación ─────────────────────

    [Fact]
    public async Task Cancelar_una_orden_inexistente_responde_404()
    {
        var c = await Api.ComoAdmin(_f);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await Ordenes.Cancelar(c, 999_999_999)).StatusCode);
    }

    [Fact]
    public async Task El_motivo_de_cancelacion_no_puede_superar_el_maximo()
    {
        var c = await Api.ComoAdmin(_f);
        var (_, idDetalle, _) = await Ordenes.AltaCompletaOk(c);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Cancelar(c, idDetalle, new string('x', 5_001))).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task La_cancelacion_exige_un_motivo_no_vacio(string motivo)
    {
        var c = await Api.ComoAdmin(_f);
        var (_, idDetalle, _) = await Ordenes.AltaCompletaOk(c);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Ordenes.Cancelar(c, idDetalle, motivo)).StatusCode);
    }

    [Fact]
    public async Task Dar_de_baja_una_orden_inexistente_responde_404()
    {
        var c = await Api.ComoAdmin(_f);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await c.DeleteAsync("/api/OrdenesTransporte/999999999")).StatusCode);
    }

    // ───────────────────── Pendientes de pesaje ─────────────────────

    [Fact]
    public async Task Una_orden_recien_creada_figura_entre_los_pendientes_de_pesaje()
    {
        var c = await Api.ComoOperador(_f);
        var admin = await Api.ComoAdmin(_f);
        var (_, remito) = await Ordenes.AltaOk(admin);

        Assert.True(
            await IdPor(
                c,
                "/api/Planificaciones/pendientes",
                remito.ToString(),
                "id_Planificacion") > 0);
    }

    [Fact]
    public async Task Una_orden_cancelada_deja_de_figurar_entre_los_pendientes()
    {
        var c = await Api.ComoOperador(_f);
        var admin = await Api.ComoAdmin(_f);
        var (_, idDetalle, remito) = await Ordenes.AltaCompletaOk(admin);

        Assert.True(
            await IdPor(
                c,
                "/api/Planificaciones/pendientes",
                remito.ToString(),
                "id_Planificacion") > 0);

        await Ordenes.Cancelar(admin, idDetalle);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => IdPor(
                c,
                "/api/Planificaciones/pendientes",
                remito.ToString(),
                "id_Planificacion"));
    }

    [Fact]
    public async Task Una_orden_replanificada_sigue_figurando_entre_los_pendientes()
    {
        var c = await Api.ComoOperador(_f);
        var admin = await Api.ComoAdmin(_f);
        var (id, remito) = await Ordenes.AltaOk(admin);

        Assert.True(
            (await Ordenes.Replanificar(admin, id, "Camión demorado")).IsSuccessStatusCode);

        Assert.True(
            await IdPor(
                c,
                "/api/Planificaciones/pendientes",
                remito.ToString(),
                "id_Planificacion") > 0);
    }
}
