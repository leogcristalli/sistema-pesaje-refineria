
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Text.RegularExpressions;

namespace Backend.Hardware
{
    /// <summary>
    /// Genera imágenes sintéticas de patentes para pruebas de reconocimiento OCR.
    /// </summary>
    public static class GeneradorPatente
    {
        private static readonly Dictionary<char, string[]> Fuente = new()
        {
            ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['B'] = new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" },
            ['C'] = new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" },
            ['D'] = new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" },
            ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
            ['F'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" },
            ['G'] = new[] { "01111", "10000", "10000", "10111", "10001", "10001", "01110" },
            ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['I'] = new[] { "01110", "00100", "00100", "00100", "00100", "00100", "01110" },
            ['J'] = new[] { "00111", "00010", "00010", "00010", "10010", "10010", "01100" },
            ['K'] = new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" },
            ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
            ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
            ['N'] = new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
            ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
            ['Q'] = new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" },
            ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
            ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
            ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
            ['U'] = new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
            ['W'] = new[] { "10001", "10001", "10001", "10101", "10101", "11011", "10001" },
            ['X'] = new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" },
            ['Y'] = new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" },
            ['Z'] = new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" },
            ['0'] = new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" },
            ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
            ['2'] = new[] { "01110", "10001", "00001", "00110", "01000", "10000", "11111" },
            ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
            ['4'] = new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
            ['5'] = new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
            ['6'] = new[] { "01110", "10000", "10000", "11110", "10001", "10001", "01110" },
            ['7'] = new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
            ['8'] = new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
            ['9'] = new[] { "01110", "10001", "10001", "01111", "00001", "00001", "01110" },
            [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" },
        };

        private static readonly string[] Extensiones =
            { ".jpg", ".jpeg", ".png", ".bmp", ".webp" };

        private static readonly string[] FormatosPatente =
        {
            // Argentina: formato anterior y Mercosur.
            @"^[A-Z]{3}[0-9]{3}$",
            @"^[A-Z]{2}[0-9]{3}[A-Z]{2}$",
            @"^[A-Z][0-9]{3}[A-Z]{3}$",

            // Brasil: formato anterior y Mercosur.
            @"^[A-Z]{3}[0-9]{4}$",
            @"^[A-Z]{3}[0-9][A-Z][0-9]{2}$",

            // Paraguay: formatos contemplados.
            @"^[0-9]{4}[A-Z]{3}$",
            @"^[A-Z]{4}[0-9]{3}$",

            // Uruguay.
            @"^[A-Z]{3}[0-9]{4}$",

            // Matrículas especiales y antiguas contempladas.
            @"^H[0-9]{5}$",
            @"^[0-9]{6}$",
            @"^[0-9]{5}A$",
            @"^H[A-Z]{2}[0-9]{3}$"
        };

        /// <summary>
        /// Comprueba si una patente tiene un formato admitido.
        /// </summary>
        public static bool EsPatenteValida(string? patente)
        {
            if (string.IsNullOrWhiteSpace(patente))
                return false;

            var normalizada = Patentes.Normalizar(patente);

            return FormatosPatente.Any(formato =>
                Regex.IsMatch(normalizada, formato));
        }

        /// <summary>
        /// Sincroniza las imágenes de patentes con los vehículos activos.
        /// </summary>
        public static void AsegurarTodas(
            IEnumerable<string> patentes,
            string carpeta)
        {
            Directory.CreateDirectory(carpeta);

            var patentesActivas = patentes
                .Select(Patentes.Normalizar)
                .Where(EsPatenteValida)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Eliminar imágenes de patentes que ya no están activas.
            foreach (var archivo in Directory.EnumerateFiles(carpeta))
            {
                var extension = Path.GetExtension(archivo).ToLowerInvariant();

                if (!Extensiones.Contains(extension))
                    continue;

                var nombre = Patentes.Normalizar(
                    Path.GetFileNameWithoutExtension(archivo));

                if (!EsNombreDePatente(nombre))
                    continue;

                if (!patentesActivas.Contains(nombre))
                    File.Delete(archivo);
            }

            // Regenerar las imágenes de las patentes activas.
            foreach (var patente in patentesActivas)
            {
                var rutaImagen = Path.Combine(carpeta, $"{patente}.png");

                foreach (var extension in Extensiones)
                {
                    var rutaAnterior = Path.Combine(
                        carpeta,
                        $"{patente}{extension}");

                    if (File.Exists(rutaAnterior) &&
                        !rutaAnterior.Equals(
                            rutaImagen,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(rutaAnterior);
                    }
                }

                GuardarImagen(patente, rutaImagen);
            }
        }

        private static bool EsNombreDePatente(string patente)
        {
            return EsPatenteValida(patente);
        }

        /// <summary>
        /// Genera una imagen sintética de una patente válida.
        /// </summary>
        public static void GuardarImagen(
            string patente,
            string rutaArchivo)
        {
            if (!EsPatenteValida(patente))
            {
                throw new ArgumentException(
                    $"No se puede generar una imagen para la patente '{patente}': formato inválido.",
                    nameof(patente));
            }

            var texto = FormatearParaChapa(patente);

            const int escala = 12;
            const int anchoChar = 5 * escala;
            const int altoChar = 7 * escala;
            const int sep = 16;
            const int anchoTotal = 800;
            const int altoTotal = 320;

            var blanco = new Rgb24(248, 248, 248);
            var negro = new Rgb24(15, 15, 15);
            var azul = new Rgb24(25, 65, 145);
            var gris = new Rgb24(45, 45, 45);

            using var img = new Image<Rgb24>(
                anchoTotal,
                altoTotal,
                gris);

            const int chapaX = 50;
            const int chapaY = 50;
            const int chapaW = 700;
            const int chapaH = 220;
            const int franjaH = 38;

            PintarRectangulo(
                img, chapaX, chapaY, chapaW, chapaH, blanco);

            PintarRectangulo(
                img, chapaX, chapaY, chapaW, franjaH, azul);

            var anchoTexto =
                texto.Length * anchoChar +
                (texto.Length - 1) * sep;

            var inicioX =
                chapaX + (chapaW - anchoTexto) / 2;

            var inicioY =
                chapaY + franjaH +
                (chapaH - franjaH - altoChar) / 2;

            for (var i = 0; i < texto.Length; i++)
            {
                var ch = texto[i];

                if (!Fuente.TryGetValue(ch, out var matriz))
                    continue;

                var baseX = inicioX + i * (anchoChar + sep);

                for (var r = 0; r < 7; r++)
                {
                    for (var c = 0; c < 5; c++)
                    {
                        if (matriz[r][c] == '1')
                        {
                            PintarRectangulo(
                                img,
                                baseX + c * escala,
                                inicioY + r * escala,
                                escala,
                                escala,
                                negro);
                        }
                    }
                }
            }

            var directorio = Path.GetDirectoryName(rutaArchivo);

            if (!string.IsNullOrWhiteSpace(directorio))
                Directory.CreateDirectory(directorio);

            img.SaveAsPng(rutaArchivo);
        }

        private static string FormatearParaChapa(string patente)
        {
            var p = Patentes.Normalizar(patente);

            // Argentina Mercosur: AB 123 CD.
            if (Regex.IsMatch(p, @"^[A-Z]{2}[0-9]{3}[A-Z]{2}$"))
                return $"{p[..2]} {p[2..5]} {p[5..]}";

            // Argentina anterior: ABC 123.
            if (Regex.IsMatch(p, @"^[A-Z]{3}[0-9]{3}$"))
                return $"{p[..3]} {p[3..]}";

            // Otros formatos: sin separaciones artificiales.
            return p;
        }

        private static void PintarRectangulo(
            Image<Rgb24> img,
            int x,
            int y,
            int w,
            int h,
            Rgb24 color)
        {
            for (var py = Math.Max(0, y);
                 py < Math.Min(img.Height, y + h);
                 py++)
            {
                for (var px = Math.Max(0, x);
                     px < Math.Min(img.Width, x + w);
                     px++)
                {
                    img[px, py] = color;
                }
            }
        }
    }
}
