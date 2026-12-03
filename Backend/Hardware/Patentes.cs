using System.Text;
using System.Text.RegularExpressions;

namespace Backend.Hardware
{
    public static class Patentes
    {
        private static readonly Regex Mercosur = new(@"[A-Z]{2}[0-9]{3}[A-Z]{2}", RegexOptions.Compiled);
        private static readonly Regex Anterior = new(@"[A-Z]{3}[0-9]{3}", RegexOptions.Compiled);
        private static readonly Regex SeisMixta = new(@"[A-Z]{2}[0-9]{3}[A-Z]{1}", RegexOptions.Compiled);

        private static readonly Dictionary<char, char> LetraADigito = new()
        { ['O'] = '0', ['Q'] = '0', ['D'] = '0', ['I'] = '1', ['L'] = '1', ['Z'] = '2', ['S'] = '5', ['G'] = '6', ['B'] = '8' };

        private static readonly Dictionary<char, char> DigitoALetra = new()
        { ['0'] = 'O', ['1'] = 'I', ['2'] = 'Z', ['5'] = 'S', ['6'] = 'G', ['8'] = 'B' };

        public static string Normalizar(string? texto) =>
            new((texto ?? "").ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());

        public static (string? Patente, int Correcciones) Extraer(string? texto)
        {
            var t = Normalizar(texto);

            var m = Mercosur.Match(t);
            if (m.Success) return (m.Value, 0);
            m = Anterior.Match(t);
            if (m.Success) return (m.Value, 0);
            m = SeisMixta.Match(t);
            if (m.Success) return (m.Value, 0);

            string? mejor = null;
            var mejorCorrecciones = int.MaxValue;
            foreach (var formato in new[] { "LLDDDLL", "LLLDDD", "LLDDDL" })
            {
                int largo = formato.Length;
                for (var i = 0; i + largo <= t.Length; i++)
                {
                    var corregida = Corregir(t.Substring(i, largo), formato, out var n);
                    if (corregida != null && n < mejorCorrecciones) { mejor = corregida; mejorCorrecciones = n; }
                }
            }
            return (mejor, mejor == null ? 0 : mejorCorrecciones);
        }

        private static string? Corregir(string ventana, string formato, out int correcciones)
        {
            correcciones = 0;
            if (ventana.Length != formato.Length) return null;

            var sb = new StringBuilder();
            for (var k = 0; k < ventana.Length; k++)
            {
                var c = ventana[k];
                if (formato[k] == 'L')
                {
                    if (char.IsAsciiLetter(c)) sb.Append(c);
                    else if (DigitoALetra.TryGetValue(c, out var letra)) { sb.Append(letra); correcciones++; }
                    else return null;
                }
                else
                {
                    if (char.IsAsciiDigit(c)) sb.Append(c);
                    else if (LetraADigito.TryGetValue(c, out var digito)) { sb.Append(digito); correcciones++; }
                    else return null;
                }
            }
            return sb.ToString();
        }

        public static int Distancia(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (var j = 0; j <= b.Length; j++) d[0, j] = j;
            for (var i = 1; i <= a.Length; i++)
                for (var j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }

        public static string? MasParecida(string leida, IEnumerable<string> candidatas, int maxDistancia, out int distancia)
        {
            distancia = int.MaxValue;
            string? mejor = null;
            var empate = false;
            var buscada = Normalizar(leida);
            foreach (var candidata in candidatas.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var d = Distancia(buscada, Normalizar(candidata));
                if (d > maxDistancia) continue;
                if (d < distancia) { distancia = d; mejor = candidata; empate = false; }
                else if (d == distancia) empate = true;
            }
            if (empate) { distancia = int.MaxValue; return null; }
            return mejor;
        }
    }
}