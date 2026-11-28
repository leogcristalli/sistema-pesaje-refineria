using Backend.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Tesseract;

namespace Backend.Hardware
{
    // Cámara OCR alimentada por imágenes (Hardware:Modo = "Imagen").
    // Hace lo mismo que una cámara de portería real: toma la captura más reciente que llega a una
    // carpeta, la procesa (escala de grises, contraste, recuadros, leve rotación) y la lee con Tesseract. Con
    // hardware real, la cámara deja sus capturas en esa carpeta (FTP o carpeta compartida);
    // para una demostración alcanza con copiar la foto de una patente.
    // La báscula sigue simulada: solo la lectura de patentes es real.
    public class ImagenDeviceConnector : IDeviceConnector, IDisposable
    {
        private static readonly string[] Extensiones = { ".jpg", ".jpeg", ".png", ".bmp", ".webp" };
        private const int AnchoOcr = 700;   // ancho al que se lleva cada recuadro antes del OCR
        private const string CaracteresPatente = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        private readonly SimulatedDeviceConnector _bascula;
        private readonly string _carpeta;
        private readonly string _tessdata;
        private readonly ILogger<ImagenDeviceConnector> _log;
        private readonly object _candado = new();   // Tesseract no admite uso concurrente de un mismo motor
        private TesseractEngine? _motor;

        public ImagenDeviceConnector(SimulatedDeviceConnector bascula, string carpeta, string tessdata, ILogger<ImagenDeviceConnector> log)
        {
            _bascula = bascula;
            _carpeta = carpeta;
            _tessdata = tessdata;
            _log = log;
        }

        public string Modo => "Imagen";

        public Task<LecturaPeso> LeerPesoAsync(Bascula bascula, decimal? pesoEsperadoKg, decimal ruidoKg) =>
            _bascula.LeerPesoAsync(bascula, pesoEsperadoKg, ruidoKg);

        public string EstadoBascula(Bascula bascula) => _bascula.EstadoBascula(bascula);

        public string EstadoDispositivo(DispositivoDetector dispositivo) =>
            Directory.Exists(_carpeta) && Directory.Exists(_tessdata) ? EstadoEquipo.Online : EstadoEquipo.SinConexion;

        // Lista los nombres de archivo de imagen disponibles en la carpeta configurada.
        public IReadOnlyList<string> ListarImagenes() =>
            !Directory.Exists(_carpeta)
                ? Array.Empty<string>()
                : Directory.EnumerateFiles(_carpeta)
                    .Where(f => Extensiones.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrEmpty(n))
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList()!;

        // patenteEsperada es solo una pista del simulador: acá se lee la imagen.
        public Task<DeteccionPatente> DetectarPatenteAsync(DispositivoDetector dispositivo, string patenteEsperada) =>
            DetectarPatenteAsync(dispositivo, patenteEsperada, null);

        public Task<DeteccionPatente> DetectarPatenteAsync(DispositivoDetector dispositivo, string patenteEsperada, string? nombreArchivo)
        {
            string? archivo;
            if (!string.IsNullOrWhiteSpace(nombreArchivo))
            {
                var limpio = Path.GetFileName(nombreArchivo.Trim());
                var candidato = Path.Combine(_carpeta, limpio);
                archivo = Extensiones.Contains(Path.GetExtension(limpio).ToLowerInvariant()) && File.Exists(candidato)
                    ? candidato
                    : throw new InvalidOperationException($"No se encontró la captura \"{limpio}\" en \"{_carpeta}\".");
            }
            else
            {
                archivo = UltimaImagen()
                    ?? throw new InvalidOperationException($"La cámara no tiene capturas: no hay imágenes en \"{_carpeta}\".");
            }

            var (patente, confianza) = Leer(archivo);
            if (patente == null)
                throw new InvalidOperationException($"No se pudo leer una patente en la captura \"{Path.GetFileName(archivo)}\".");

            _log.LogInformation("OCR de {Archivo}: {Patente} ({Confianza} %)", Path.GetFileName(archivo), patente, confianza);
            return Task.FromResult(new DeteccionPatente(patente, confianza, File.GetLastWriteTime(archivo),
                $"OCR - {dispositivo.Descripcion} ({Path.GetFileName(archivo)})"));
        }

        private string? UltimaImagen() =>
            !Directory.Exists(_carpeta) ? null
            : Directory.EnumerateFiles(_carpeta)
                .Where(f => Extensiones.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();

        // Tesseract lee bien texto de tamaño "normal" pero no ubica una patente chica en medio de una foto
        // grande. Por eso se recorre la imagen por recuadros (completa, 70 % y 50 % del ancho), a un
        // tamaño fijo, con una leve rotación de cortesía (0, -5 y +5 grados), y se vota: gana la patente
        // que más recuadros leyeron igual. Los textos del entorno ("REPÚBLICA ARGENTINA", carteles) casi
        // nunca se repiten ni cumplen el formato de patente, así que no ganan la votación.
        private (string? Patente, decimal Confianza) Leer(string archivo)
        {
            using var imagen = Image.Load<Rgb24>(archivo);
            imagen.Mutate(x => { x.AutoOrient(); x.Grayscale(); x.Contrast(1.4f); x.GaussianBlur(0.7f); });

            var votos = new Dictionary<string, (int Votos, decimal Confianza)>();
            foreach (var angulo in new[] { 0f, -5f, 5f })
            {
                using var girada = angulo == 0f ? imagen.Clone() : imagen.Clone(x => x.Rotate(angulo));
                foreach (var ventana in Ventanas(girada.Width, girada.Height))
                {
                    using var recorte = girada.Clone(x => { x.Crop(ventana); x.Resize(AnchoOcr, 0); });
                    var (texto, palabras) = Reconocer(recorte);
                    var (patente, correcciones) = Patentes.Extraer(texto);
                    if (patente == null || correcciones > 1) continue;   // 2 o más correcciones: casi seguro texto ajeno

                    // Confianza de las palabras que forman la patente; cada carácter corregido resta 10 puntos.
                    var propias = palabras.Where(p => p.Texto.Length >= 2 && (patente.Contains(p.Texto) || p.Texto.Contains(patente))).ToList();
                    var basePuntos = propias.Count > 0 ? propias.Average(p => p.Confianza) : 50m;
                    var confianza = Math.Max(0m, basePuntos - correcciones * 10m);

                    votos[patente] = votos.TryGetValue(patente, out var previo)
                        ? (previo.Votos + 1, Math.Max(previo.Confianza, confianza))
                        : (1, confianza);
                }
                // Si ya hay una patente leída por dos recuadros, no hace falta seguir girando la imagen.
                if (angulo == 0f && votos.Values.Any(v => v.Votos >= 2)) break;
            }

            if (votos.Count == 0) return (null, 0m);
            var ganadora = votos.OrderByDescending(v => v.Value.Votos).ThenByDescending(v => v.Value.Confianza).First();
            return (ganadora.Key, Math.Round(ganadora.Value.Confianza, 1));
        }

        // Recuadros: la imagen completa y, para 70 % y 50 % del tamaño, una grilla de 3 x 3 superpuesta.
        private static IEnumerable<Rectangle> Ventanas(int ancho, int alto)
        {
            yield return new Rectangle(0, 0, ancho, alto);
            foreach (var factor in new[] { 0.7, 0.5 })
            {
                var w = (int)(ancho * factor);
                var h = (int)(alto * factor);
                var pasoX = Math.Max(1, (ancho - w) / 2);
                var pasoY = Math.Max(1, (alto - h) / 2);
                for (var x = 0; x <= ancho - w; x += pasoX)
                    for (var y = 0; y <= alto - h; y += pasoY)
                        yield return new Rectangle(x, y, w, h);
            }
        }

        private (string Texto, List<(string Texto, decimal Confianza)> Palabras) Reconocer(Image<Rgb24> imagen)
        {
            using var ms = new MemoryStream();
            imagen.SaveAsPng(ms);

            lock (_candado)
            {
                _motor ??= CrearMotor();
                using var pix = Pix.LoadFromMemory(ms.ToArray());
                using var pagina = _motor.Process(pix, PageSegMode.SparseText);

                var palabras = new List<(string, decimal)>();
                using var it = pagina.GetIterator();
                it.Begin();
                do
                {
                    var palabra = Patentes.Normalizar(it.GetText(PageIteratorLevel.Word));
                    if (palabra.Length > 0) palabras.Add((palabra, (decimal)it.GetConfidence(PageIteratorLevel.Word)));
                } while (it.Next(PageIteratorLevel.Word));

                return (pagina.GetText(), palabras);
            }
        }

        private TesseractEngine CrearMotor()
        {
            // Requiere tessdata/eng.traineddata (ver README del conector).
            var motor = new TesseractEngine(_tessdata, "eng", EngineMode.Default);
            motor.SetVariable("tessedit_char_whitelist", CaracteresPatente);
            return motor;
        }

        public void Dispose() => _motor?.Dispose();
    }
}
