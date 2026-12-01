using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Backend.IntegrationTests;

/// <summary>Batería "Migración a SQL Server": consulta, alta, modificación y baja de maestros (vehículos, conductores, productos); validaciones y conflictos.</summary>
[Collection(ColeccionApi.Nombre)]
public class MaestrosCrudTests : IClassFixture<CilpFactory>
{
    private readonly CilpFactory _f;
    public MaestrosCrudTests(CilpFactory f) { _f = f; BaseDatos.Restablecer(); }

    private static string PatenteNueva() => $"Z{(char)('A' + Random.Shared.Next(26))}{Random.Shared.Next(100, 999)}ZZ";

    private static Dictionary<string, object?> Vehiculo(long razon, string patente, int id = 0,
        decimal sinCarga = 15_000m, decimal maximo = 45_000m, decimal volumen = 40_000m) => new()
    {
        ["id_Vehiculo"] = id, ["id_RazonSocial"] = razon, ["patenteChasis"] = patente, ["patenteAcoplado"] = "XA000XA",
        ["pesoSinCargas"] = sinCarga, ["pesoMaximo"] = maximo, ["volumenMaximo"] = volumen, ["activo"] = true
    };

    private static Task<long> Transportista(HttpClient c) => Datos.IdPor(c, "/api/RazonesSociales", "Transportes Patag", "id_RazonSocial");

    // ───────────── Vehículos ─────────────
    [Fact]
    public async Task Alta_de_un_vehiculo_valido()
    {
        var c = await Api.ComoAdmin(_f);
        var r = await c.PostAsJsonAsync("/api/Vehiculos", Vehiculo(await Transportista(c), PatenteNueva()));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
    }

    [Fact]
    public async Task No_se_repite_la_patente_de_chasis_de_un_vehiculo_activo()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Vehiculos", Vehiculo(await Transportista(c), "AE123BC"))).StatusCode);
    }

    [Theory]
    [InlineData(0, 45_000, 40_000)]   // peso sin carga
    [InlineData(15_000, 0, 40_000)]   // peso máximo
    [InlineData(15_000, 45_000, 0)]   // volumen máximo
    public async Task Pesos_y_volumen_del_vehiculo_deben_ser_mayores_a_cero(int sinCarga, int maximo, int volumen)
    {
        var c = await Api.ComoAdmin(_f);
        var r = await c.PostAsJsonAsync("/api/Vehiculos", Vehiculo(await Transportista(c), PatenteNueva(), sinCarga: sinCarga, maximo: maximo, volumen: volumen));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task El_peso_maximo_debe_ser_mayor_al_peso_sin_carga()
    {
        var c = await Api.ComoAdmin(_f);
        var r = await c.PostAsJsonAsync("/api/Vehiculos", Vehiculo(await Transportista(c), PatenteNueva(), sinCarga: 20_000m, maximo: 20_000m));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task El_vehiculo_exige_una_razon_social_existente()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Vehiculos", Vehiculo(999_999, PatenteNueva()))).StatusCode);
    }

    [Fact]
    public async Task El_vehiculo_exige_patente_de_chasis()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Vehiculos", Vehiculo(await Transportista(c), ""))).StatusCode);
    }

    [Fact]
    public async Task Modificar_un_vehiculo_se_acepta()
    {
        var c = await Api.ComoAdmin(_f);
        var patente = PatenteNueva();
        var razon = await Transportista(c);
        var alta = await c.PostAsJsonAsync("/api/Vehiculos", Vehiculo(razon, patente));
        using var doc = await Jx.Leer(alta);
        var id = (int)Jx.Entero(doc.RootElement, "id_Vehiculo")!.Value;

        var r = await c.PutAsJsonAsync($"/api/Vehiculos/{id}", Vehiculo(razon, patente, id, maximo: 50_000m));
        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());

        // Un vehículo con órdenes asociadas no puede modificarse.
        var idConOrden = (int)await Datos.IdPor(c, "/api/Vehiculos", "AE123BC", "id_Vehiculo");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/Vehiculos/{idConOrden}", Vehiculo(razon, "AE123BC", idConOrden, maximo: 50_000m))).StatusCode);
    }

    [Fact]
    public async Task El_identificador_del_cuerpo_debe_coincidir_con_el_de_la_ruta_del_vehiculo()
    {
        var c = await Api.ComoAdmin(_f);
        var id = (int)await Datos.IdPor(c, "/api/Vehiculos", "AE123BC", "id_Vehiculo");
        var r = await c.PutAsJsonAsync($"/api/Vehiculos/{id}", Vehiculo(await Transportista(c), "AE123BC", id + 1));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Un_vehiculo_sin_ordenes_se_da_de_baja_y_deja_de_listarse()
    {
        var c = await Api.ComoAdmin(_f);
        var patente = PatenteNueva();
        var alta = await c.PostAsJsonAsync("/api/Vehiculos", Vehiculo(await Transportista(c), patente));
        using var doc = await Jx.Leer(alta);
        var id = Jx.Entero(doc.RootElement, "id_Vehiculo")!.Value;

        Assert.True((await c.DeleteAsync($"/api/Vehiculos/{id}")).IsSuccessStatusCode);
        Assert.DoesNotContain(patente, await (await c.GetAsync("/api/Vehiculos")).Content.ReadAsStringAsync());

        // Con órdenes asociadas, la baja se rechaza.
        var idConOrden = (int)await Datos.IdPor(c, "/api/Vehiculos", "AE123BC", "id_Vehiculo");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.DeleteAsync($"/api/Vehiculos/{idConOrden}")).StatusCode);
    }

    [Fact]
    public async Task Dar_de_baja_un_vehiculo_inexistente_responde_404()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync("/api/Vehiculos/999999")).StatusCode);
    }

    // ───────────── Conductores ─────────────
    private static Dictionary<string, object?> Conductor(int tipoDocumento = 1) => new()
    {
        ["id_Conductor"] = 0, ["apellido"] = "Prueba", ["nombre"] = "Automatica", ["id_TipoDocumento"] = tipoDocumento,
        ["nroDocumento"] = Random.Shared.Next(10_000_000, 99_999_999).ToString(), ["activo"] = true
    };

    [Fact]
    public async Task Alta_de_un_conductor_valido()
    {
        var c = await Api.ComoAdmin(_f);
        var dto = Conductor();
        var alta = await c.PostAsJsonAsync("/api/Conductores", dto);
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        using var doc = await Jx.Leer(alta);
        var id = (int)Jx.Entero(doc.RootElement, "id_Conductor")!.Value;

        // Sin órdenes puede modificarse y darse de baja.
        dto["id_Conductor"] = id;
        dto["nombre"] = "Modificado";
        Assert.True((await c.PutAsJsonAsync($"/api/Conductores/{id}", dto)).IsSuccessStatusCode);
        Assert.True((await c.DeleteAsync($"/api/Conductores/{id}")).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/Conductores/{id}")).StatusCode);

        // Con órdenes asociadas, ni se modifica ni se da de baja.
        var idConOrden = (int)await Datos.IdPor(c, "/api/Conductores", "28456123", "id_Conductor");
        dto["id_Conductor"] = idConOrden;
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/Conductores/{idConOrden}", dto)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.DeleteAsync($"/api/Conductores/{idConOrden}")).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(250)]
    public async Task El_conductor_exige_un_tipo_de_documento_valido(int tipoDocumento)
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Conductores", Conductor(tipoDocumento))).StatusCode);
    }

    [Fact]
    public async Task Consultar_un_conductor_inexistente_responde_404()
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/Conductores/999999")).StatusCode);
    }

    // ───────────── Productos ─────────────
    private static async Task<Dictionary<string, object?>> Producto(HttpClient c, decimal densidad = 0.8m, decimal tolerancia = 0.5m)
    {
        var r = await c.GetAsync("/api/Productos");
        using var doc = await Jx.Leer(r);
        var unidad = Jx.Entero(doc.RootElement.EnumerateArray().First(), "id_UnidadMedida")!.Value;
        return new()
        {
            ["id_Producto"] = 0, ["descripcion"] = "Producto de prueba " + Guid.NewGuid().ToString("N")[..8],
            ["densidad"] = densidad, ["id_UnidadMedida"] = unidad, ["toleranciaPorc"] = tolerancia, ["activo"] = true
        };
    }

    [Fact]
    public async Task Alta_de_un_producto_valido()
    {
        var c = await Api.ComoAdmin(_f);
        var dto = await Producto(c);
        var alta = await c.PostAsJsonAsync("/api/Productos", dto);
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        using var doc = await Jx.Leer(alta);
        var id = (int)Jx.Entero(doc.RootElement, "id_Producto")!.Value;

        // Sin órdenes puede modificarse y darse de baja.
        dto["id_Producto"] = id;
        dto["descripcion"] = "Producto editado " + Guid.NewGuid().ToString("N")[..6];
        Assert.True((await c.PutAsJsonAsync($"/api/Productos/{id}", dto)).IsSuccessStatusCode);
        Assert.True((await c.DeleteAsync($"/api/Productos/{id}")).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/Productos/{id}")).StatusCode);

        // Con órdenes asociadas, ni se modifica ni se da de baja.
        var idConOrden = (int)await Datos.IdPor(c, "/api/Productos", "Nafta Súper", "id_Producto");
        dto["id_Producto"] = idConOrden;
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"/api/Productos/{idConOrden}", dto)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.DeleteAsync($"/api/Productos/{idConOrden}")).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public async Task La_densidad_debe_estar_entre_0_001_y_9_999(int densidad)
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Productos", await Producto(c, densidad: densidad))).StatusCode);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task La_tolerancia_debe_estar_entre_0_y_100_por_ciento(int tolerancia)
    {
        var c = await Api.ComoAdmin(_f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/Productos", await Producto(c, tolerancia: tolerancia))).StatusCode);
    }
}
