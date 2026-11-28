using System.Text;
using System.Text.RegularExpressions;

namespace Backend.Hardware
{
    // Reconocimiento y corrección de patentes argentinas: Mercosur (AA123BB) y anterior (AAA123).
    // El OCR suele confundir letras con números parecidos (O/0, I/1, B/8, S/5, Z/2, G/6); como el
    // formato fija qué posiciones son letras y cuáles dígitos, esos errores se pueden corregir.
    public static class Patentes
    {
        private static readonly Regex Mercosur = new(@"[A-Z]{2}[0-9]{3}[A-Z]{2}", RegexOptions.Compiled);
        private static readonly Regex Anterior = new(@"[A-Z]{3}[0-9]{3}", RegexOptions.Compiled);

        // Letra leída donde va un dígito -> dígito.
        private static readonly Dictionary<char, char> LetraADigito = new()
        { ['O'] = '0', ['Q'] = '0', ['D'] = '0', ['I'] = '1', ['L'] = '1', ['Z'] = '2', ['S'] = '5', ['G'] = '6', ['B'] = '8' };

        // Dígito leído donde va una letra -> letra.
        private static readonly Dictionary<char, char> DigitoALetra = new()
        { ['0'] = 'O', ['1'] = 'I', ['2'] = 'Z', ['5'] = 'S', ['6'] = 'G', ['8'] = 'B' };

        // Mayúsculas, sin espacios ni símbolos.
        public static string Normalizar(string? texto) =>
            new((texto ?? "").ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());

        // Busca una patente dentro del texto que devolvió el OCR. Devuelve la patente y cuántos
        // caracteres hubo que corregir (0 = se leyó tal cual). Null si no hay ninguna.
        public static (string? Patente, int Correcciones) Extraer(string? texto)
        {
            var t = Normalizar(texto);

            var m = Mercosur.Match(t);
            if (m.Success) return (m.Value, 0);
            m = Anterior.Match(t);
            if (m.Success) return (m.Value, 0);

            string? mejor = null;
            var mejorCorrecciones = int.MaxValue;
            foreach (var largo in new[] { 7, 6 })
                for (var i = 0; i + largo <= t.Length; i++)
                {
                    var corregida = Corregir(t.Substring(i, largo), out var n);
                    if (corregida != null && n < mejorCorrecciones) { mejor = corregida; mejorCorrecciones = n; }
                }
            return (mejor, mejor == null ? 0 : mejorCorrecciones);
        }

        private static string? Corregir(string ventana, out int correcciones)
        {
            correcciones = 0;
            var formato = ventana.Length == 7 ? "LLDDDLL" : ventana.Length == 6 ? "LLLDDD" : null;
            if (formato == null) return null;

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

        // Distancia de Levenshtein (cantidad mínima de ediciones entre dos textos).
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

        // Elige, entre las patentes de las órdenes pendientes, la más parecida a la leída (hasta
        // maxDistancia ediciones). Null si ninguna se parece lo suficiente o si hay empate.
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
