using Backend.Hardware;
using Xunit;

namespace Backend.Tests;

public class PatentesTests
{
    [Theory]
    [InlineData("AE123BC", "AE123BC", 0)]            // Mercosur tal cual
    [InlineData("  ae 123 bc\n", "AE123BC", 0)]      // minúsculas, espacios y saltos
    [InlineData("ABC123", "ABC123", 0)]              // formato anterior
    [InlineData("PATENTE AF789HJ ARG", "AF789HJ", 0)] // con ruido alrededor
    [InlineData("AEI23BC", "AE123BC", 1)]            // 'I' leída en lugar de '1'
    [InlineData("AE1Z3BC", "AE123BC", 1)]            // 'Z' en lugar de '2'
    [InlineData("AE1238C", "AE123BC", 1)]            // '8' en lugar de 'B'
    [InlineData("0E123BC", "OE123BC", 1)]            // '0' en lugar de 'O'
    public void Extrae_y_corrige_patentes(string leido, string esperada, int correcciones)
    {
        var (patente, n) = Patentes.Extraer(leido);
        Assert.Equal(esperada, patente);
        Assert.Equal(correcciones, n);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("XX")]
    [InlineData("12345")]
    [InlineData("HOLA MUNDO")]
    public void Sin_patente_devuelve_null(string? leido) => Assert.Null(Patentes.Extraer(leido).Patente);

    [Theory]
    [InlineData("AE123BC", "AE123BC", 0)]
    [InlineData("AE123BC", "AE128BC", 1)]
    [InlineData("", "ABC", 3)]
    public void Distancia_de_edicion(string a, string b, int esperada) => Assert.Equal(esperada, Patentes.Distancia(a, b));

    [Fact]
    public void Elige_la_patente_pendiente_mas_parecida()
    {
        var r = Patentes.MasParecida("AE128BC", new[] { "AE123BC", "AF789HJ", "AD345MN" }, 1, out var d);
        Assert.Equal("AE123BC", r);
        Assert.Equal(1, d);
    }

    [Fact]
    public void Con_empate_no_elige_ninguna()
    {
        Assert.Null(Patentes.MasParecida("AE123BC", new[] { "AE123BD", "AE123BE" }, 1, out _));
    }

    [Fact]
    public void Si_ninguna_se_parece_no_elige_ninguna()
    {
        Assert.Null(Patentes.MasParecida("ZZ999ZZ", new[] { "AE123BC", "AF789HJ" }, 1, out _));
    }

    [Fact]
    public void Una_lectura_exacta_tiene_distancia_cero()
    {
        Assert.Equal("AF789HJ", Patentes.MasParecida("af 789 hj", new[] { "AE123BC", "AF789HJ" }, 1, out var d));
        Assert.Equal(0, d);
    }
}
