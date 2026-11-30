using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Backend.IntegrationTests;

/// <summary>Batería "Seguridad": toda la API exige sesión y los permisos por rol se aplican antes de validar el pedido.</summary>
[Collection(ColeccionApi.Nombre)]
public class SeguridadAccesoTests : IClassFixture<CilpFactory>
{
    private readonly CilpFactory _f;
    public SeguridadAccesoTests(CilpFactory f) { _f = f; BaseDatos.Restablecer(); }

    [Theory]
    [InlineData("/api/Usuarios")]
    [InlineData("/api/Roles")]
    [InlineData("/api/Vehiculos")]
    [InlineData("/api/Basculas")]
    [InlineData("/api/Productos")]
    [InlineData("/api/OrdenesTransporte")]
    [InlineData("/api/Pesadas")]
    [InlineData("/api/Planificaciones/pendientes")]
    public async Task Sin_sesion_la_api_responde_401(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.Cliente().GetAsync(url)).StatusCode);
    }

    [Theory] // el permiso se valida antes que el contenido del pedido: un cuerpo vacío igual da 403
    [InlineData("/api/Vehiculos")]
    [InlineData("/api/Conductores")]
    [InlineData("/api/Basculas")]
    [InlineData("/api/Puestos")]
    [InlineData("/api/RazonesSociales")]
    [InlineData("/api/Tanques")]
    public async Task El_operador_no_puede_dar_de_alta_maestros(string url)
    {
        var c = await Api.ComoOperador(_f);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync(url, new { })).StatusCode);
    }
}
