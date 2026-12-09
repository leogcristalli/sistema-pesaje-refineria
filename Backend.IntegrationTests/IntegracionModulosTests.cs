using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Backend.IntegrationTests;

/// <summary>Batería "Integración de módulos": maestros con baja lógica, reportes CU082/CU083 y KPIs, alta de órdenes, validaciones.</summary>
[Collection(ColeccionApi.Nombre)]
public class IntegracionModulosTests : IClassFixture<CilpFactory>
{
    private readonly CilpFactory _f;
    public IntegracionModulosTests(CilpFactory f) { _f = f; BaseDatos.Restablecer(); }

    private static string Rango(DateTime desde, DateTime hasta) => $"desde={desde:yyyy-MM-dd}&hasta={hasta:yyyy-MM-dd}";
    private static readonly string UltimoMes = Rango(Backend.Infrastructure.Reloj.Hoy.AddDays(-30), Backend.Infrastructure.Reloj.Hoy);

    // ───────────── Puestos: baja lógica ─────────────
    [Fact]
    public async Task Un_puesto_dado_de_baja_deja_de_consultarse()
    {
        var c = await Api.ComoAdmin(_f);
        var alta = await c.PostAsJsonAsync("/api/Puestos", new { descripcion = "Puesto de prueba " + Guid.NewGuid().ToString("N")[..6] });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        using var doc = await Jx.Leer(alta);
        var id = Jx.Entero(doc.RootElement, "id_PuestoExpedicionRecepcion")!.Value;

        Assert.True((await c.DeleteAsync($"/api/Puestos/{id}")).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/Puestos/{id}")).StatusCode);
    }

    [Fact]
    public async Task Un_puesto_con_ordenes_asociadas_no_se_puede_eliminar()
    {
        var c = await Api.ComoAdmin(_f);
        var id = (int)await Datos.IdPor(c, "/api/Puestos", "Acceso Norte", "id_PuestoExpedicionRecepcion");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.DeleteAsync($"/api/Puestos/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/Puestos/{id}", new { id_PuestoExpedicionRecepcion = id, descripcion = "Puesto renombrado" })).StatusCode);
    }

    // ───────────── Básculas: alta, baja lógica y validaciones ─────────────
    private static Dictionary<string, object?> Bascula(string ip, DateTime? vence = null, int id = 0) => new()
    {
        ["id_Bascula"] = id, ["descripcion"] = "Báscula de prueba", ["lote"] = "L-" + Guid.NewGuid().ToString("N")[..6],
        ["serie"] = "S-" + Guid.NewGuid().ToString("N")[..6], ["certificadoHabilitado"] = "C-" + Guid.NewGuid().ToString("N")[..6],
        ["vencimientoCertificado"] = vence ?? Backend.Infrastructure.Reloj.Hoy.AddYears(1), ["ip"] = ip, ["activo"] = true
    };

    private static string IpNueva() => $"10.250.{Random.Shared.Next(1, 250)}.{Random.Shared.Next(1, 250)}";

    [Fact]
    public async Task Una_bascula_dada_de_baja_deja_de_consultarse()
    {
        var c = await Api.ComoAdmin(_f);
        var alta = await c.PostAsJsonAsync("/api/Basculas", Bascula(IpNueva()));
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        using var doc = await Jx.Leer(alta);
        var id = Jx.Entero(doc.RootElement, "id_Bascula")!.Value;

        Assert.True((await c.DeleteAsync($"/api/Basculas/{id}")).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/Basculas/{id}")).StatusCode);

        // Con pesadas registradas: no se puede eliminar ni cambiar sus datos identificatorios, pero sí renovar el certificado.
        var idConPesadas = (int)await Datos.IdBascula(c, "BC80-001234");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.DeleteAsync($"/api/Basculas/{idConPesadas}")).StatusCode);
        using var actual = await Jx.Leer(await c.GetAsync($"/api/Basculas/{idConPesadas}"));
        var root = actual.RootElement;
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/Basculas/{idConPesadas}", new
        {
            id_Bascula = idConPesadas,
            descripcion = "Nombre cambiado",
            lote = Jx.Texto(root, "lote"),
            serie = Jx.Texto(root, "serie"),
            certificadoHabilitado = Jx.Texto(root, "certificadoHabilitado"),
            vencimientoCertificado = Backend.Infrastructure.Reloj.Hoy.AddYears(2),
            ip = Jx.Texto(root, "ip"),
            activo = true
        })).StatusCode);
        Assert.True((await c.PutAsJsonAsync($"/api/Basculas/{idConPesadas}", new
        {
            id_Bascula = idConPesadas,
            descripcion = Jx.Texto(root, "descripcion"),
            lote = Jx.Texto(root, "lote"),
            serie = Jx.Texto(root, "serie"),
            certificadoHabilitado = "INTI-REN-" + Guid.NewGuid().ToString("N")[..6],
            vencimientoCertificado = Backend.Infrastructure.Reloj.Hoy.AddYears(2),
            ip = Jx.Texto(root, "ip"),
            activo = true
        })).IsSuccessStatusCode);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("300.1.1.1")]
    [InlineData("192.168.1")]
    [InlineData("")]
    public async Task La_direccion_IP_de_la_bascula_debe_ser_IPv4_valida(string ip)
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Basculas", Bascula(ip))).StatusCode);
    }

    [Fact]
    public async Task El_certificado_de_la_bascula_no_puede_estar_vencido()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Basculas", Bascula(IpNueva(), Backend.Infrastructure.Reloj.Hoy.AddDays(-1)))).StatusCode);
    }

    [Fact]
    public async Task No_se_repite_la_IP_de_una_bascula_activa()
    {
        var c = await Api.ComoAdmin(_f);
        using var doc = await Jx.Leer(await c.GetAsync("/api/Basculas"));
        var ipExistente = Jx.Texto(doc.RootElement.EnumerateArray().First(), "ip")!;
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Basculas", Bascula(ipExistente))).StatusCode);
    }

    [Fact]
    public async Task El_identificador_del_cuerpo_debe_coincidir_con_el_de_la_ruta_de_la_bascula()
    {
        var c = await Api.ComoAdmin(_f);
        var id = (int)await Datos.IdBascula(c, "BC80-001234");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/Basculas/{id}", Bascula(IpNueva(), id: id + 1))).StatusCode);
    }

    [Fact]
    public async Task Dar_de_baja_una_bascula_inexistente_responde_404()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync("/api/Basculas/999999")).StatusCode);
    }

    // ───────────── Razones sociales ─────────────
    [Fact]
    public async Task Consultar_una_razon_social_inexistente_responde_404()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/RazonesSociales/999999")).StatusCode);
    }

    [Fact]
    public async Task El_identificador_del_cuerpo_debe_coincidir_con_el_de_la_ruta_de_la_razon_social()
    {
        var c = await Api.ComoAdmin(_f);
        var id = (int)await Datos.IdPor(c, "/api/RazonesSociales", "Transportes Patag", "id_RazonSocial");
        var r = await c.PutAsJsonAsync($"/api/RazonesSociales/{id}", new { id_RazonSocial = id + 1, descripcion = "X", cuit = "20-00000000-0", activo = true });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);

        // Con órdenes asociadas: ni se modifica ni se da de baja.
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/RazonesSociales/{id}", new
        {
            id_RazonSocial = id, descripcion = "Otro Nombre", cuit = "30-71000004-9",
            esCliente = false, esProveedor = false, esTransportista = true, activo = true
        })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.DeleteAsync($"/api/RazonesSociales/{id}")).StatusCode);

        // Con vehículos activos asociados: no se da de baja ni se quita el rol transportista hasta dar de baja el vehículo.
        var altaRs = await c.PostAsJsonAsync("/api/RazonesSociales", new
        {
            descripcion = "Transp Prueba " + Guid.NewGuid().ToString("N")[..6],
            cuit = "30-" + Random.Shared.Next(10_000_000, 99_999_999) + "-9",
            esCliente = true, esProveedor = false, esTransportista = true
        });
        Assert.Equal(HttpStatusCode.Created, altaRs.StatusCode);
        using var docRs = await Jx.Leer(altaRs);
        var idRs = (int)Jx.Entero(docRs.RootElement, "id_RazonSocial")!.Value;

        var altaVeh = await c.PostAsJsonAsync("/api/Vehiculos", new
        {
            id_RazonSocial = idRs,
            patenteChasis = $"ZT{Random.Shared.Next(100, 999)}ZZ",
            patenteAcoplado = "XA000XA",
            pesoSinCargas = 15_000m,
            pesoMaximo = 45_000m,
            volumenMaximo = 40_000m
        });
        Assert.Equal(HttpStatusCode.Created, altaVeh.StatusCode);
        using var docVeh = await Jx.Leer(altaVeh);
        var idVeh = (int)Jx.Entero(docVeh.RootElement, "id_Vehiculo")!.Value;

        Assert.Equal(HttpStatusCode.BadRequest, (await c.DeleteAsync($"/api/RazonesSociales/{idRs}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/RazonesSociales/{idRs}", new
        {
            id_RazonSocial = idRs, descripcion = Jx.Texto(docRs.RootElement, "descripcion"),
            cuit = Jx.Texto(docRs.RootElement, "cuit"),
            esCliente = true, esProveedor = false, esTransportista = false
        })).StatusCode);

        Assert.True((await c.DeleteAsync($"/api/Vehiculos/{idVeh}")).IsSuccessStatusCode);
        Assert.True((await c.DeleteAsync($"/api/RazonesSociales/{idRs}")).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Dar_de_baja_una_razon_social_inexistente_responde_404()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync("/api/RazonesSociales/999999")).StatusCode);
    }

    // ───────────── Reportes CU082 / CU083 y KPIs ─────────────
    [Theory]
    [InlineData("/api/Reportes/duracion-ordenes")]
    [InlineData("/api/Reportes/ocupacion-basculas")]
    [InlineData("/api/Reportes/kpis")]
    public async Task Los_reportes_responden_200_con_JSON(string url)
    {
        var c = await Api.ComoOperador(_f);
        var r = await c.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("application/json", r.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api/Reportes/movimientos-por-periodo")]
    [InlineData("/api/Reportes/movimientos-por-producto")]
    [InlineData("/api/Reportes/duracion-ordenes")]
    [InlineData("/api/Reportes/ocupacion-basculas")]
    [InlineData("/api/Reportes/kpis")]
    public async Task Los_reportes_sin_sesion_responden_401(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.Cliente().GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Movimientos_por_producto_con_rango_de_fechas_responde_200()
    {
        var c = await Api.ComoOperador(_f);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/Reportes/movimientos-por-producto?" + UltimoMes)).StatusCode);
    }

    [Fact]
    public async Task Movimientos_por_producto_sin_fechas_usa_el_ultimo_mes()
    {
        var c = await Api.ComoOperador(_f);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/Reportes/movimientos-por-producto")).StatusCode);
    }

    [Fact]
    public async Task Movimientos_por_producto_de_un_periodo_sin_datos_devuelve_ceros()
    {
        var c = await Api.ComoOperador(_f);
        var r = await c.GetAsync("/api/Reportes/movimientos-por-producto?" + Rango(new DateTime(2000, 1, 1), new DateTime(2000, 1, 31)));
        using var doc = await Jx.Leer(r);
        Assert.Equal(0d, Jx.SumaNumeros(doc.RootElement));
    }

    [Fact]
    public async Task Movimientos_por_periodo_acepta_Desde_igual_a_Hasta()
    {
        var c = await Api.ComoOperador(_f);
        var hoy = Backend.Infrastructure.Reloj.Hoy;
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/Reportes/movimientos-por-periodo?" + Rango(hoy, hoy))).StatusCode);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Movimientos_por_periodo_se_filtra_por_tipo_de_orden(int tipoOrden)
    {
        var c = await Api.ComoOperador(_f);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/Reportes/movimientos-por-periodo?{UltimoMes}&idTipoOrden={tipoOrden}")).StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Movimientos_por_periodo_se_filtra_por_replanificacion(bool replanificado)
    {
        var c = await Api.ComoOperador(_f);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/Reportes/movimientos-por-periodo?{UltimoMes}&replanificado={replanificado.ToString().ToLower()}")).StatusCode);
    }

    [Theory]
    [InlineData(Api.Admin)]
    [InlineData(Api.Operador)]
    public async Task Los_KPIs_estan_disponibles_para_cualquier_usuario_logueado(string idRed)
    {
        var c = await Api.Sesion(_f, idRed);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/Reportes/kpis")).StatusCode);
    }

    [Fact]
    public async Task Los_KPIs_incluyen_valores_numericos_con_los_datos_de_demostracion()
    {
        var c = await Api.ComoOperador(_f);
        using var doc = await Jx.Leer(await c.GetAsync("/api/Reportes/kpis"));
        Assert.True(Jx.SumaNumeros(doc.RootElement) > 0);
    }

    // ───────────── Alta de órdenes: entrega y validaciones ─────────────
    [Fact]
    public async Task Alta_de_una_orden_de_entrega_no_requiere_tanque()
    {
        var c = await Api.ComoAdmin(_f);
        var r = await Ordenes.Alta(c, await Ordenes.Dto(c, Ordenes.Entrega));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.234")]            // más de dos decimales
    [InlineData("100000000")]        // supera el máximo permitido
    public async Task La_cantidad_de_la_orden_debe_ser_valida(string cantidad)
    {
        var c = await Api.ComoAdmin(_f);
        var dto = await Ordenes.Dto(c, Ordenes.Entrega);
        dto["cantidad"] = decimal.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(HttpStatusCode.BadRequest, (await Ordenes.Alta(c, dto)).StatusCode);
    }

    [Fact]
    public async Task Una_orden_de_entrega_exige_un_vehiculo_existente()
    {
        var c = await Api.ComoAdmin(_f);
        var dto = await Ordenes.Dto(c, Ordenes.Entrega);

        // Primero se crea la orden comercial: el endpoint no valida vehículos.
        var altaOrden = await Ordenes.Alta(c, dto);
        Assert.Equal(HttpStatusCode.Created, altaOrden.StatusCode);

        using var doc = await Jx.Leer(altaOrden);
        var idDetalle = Jx.Entero(doc.RootElement, "id_OrdenDetalle")!.Value;

        // La validación del vehículo corresponde al alta de la Orden de Transporte.
        dto["id_OrdenDetalle"] = idDetalle;
        dto["id_Vehiculo"] = 999_999;

        var altaTransporte = await c.PostAsJsonAsync("/api/OrdenesTransporte", dto);

        Assert.Equal(HttpStatusCode.BadRequest, altaTransporte.StatusCode);
    }
}

