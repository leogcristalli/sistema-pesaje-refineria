using System.Collections.Concurrent;
using System.Text;
using Backend.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Tesseract;

namespace Backend.Hardware
{
    public class ImagenDeviceConnector : IDeviceConnector, IDisposable
    {
        private static readonly string[] Extensiones = { ".jpg", ".jpeg", ".png", ".bmp", ".webp" };
        private const int GridW = 16;
        private const int GridH = 20;
        private const decimal ConfianzaMinimaOCR = 55m;

        private static readonly Dictionary<char, string[]> Plantillas = CrearPlantillas();

        private readonly SimulatedDeviceConnector _bascula;
        private readonly string _carpeta;
        private readonly string _tessdata;
        private readonly ILogger<ImagenDeviceConnector> _log;
        private readonly object _candado = new();
        private TesseractEngine? _motor;

        // Resultado del OCR por captura (archivo + tamaño + fecha): cada imagen se lee una sola vez
        // mientras no cambie, así recorrer todas las capturas solo cuesta la primera vez.
        private readonly ConcurrentDictionary<string, (string? Patente, decimal Confianza)> _cacheLecturas = new();

        // Última captura elegida a mano en la lista (queda en memoria): "Última captura" vuelve a ella.
        private volatile string? _ultimaSeleccion;

        public void RecordarSeleccion(string? nombreArchivo)
        {
            if (!string.IsNullOrWhiteSpace(nombreArchivo))
                _ultimaSeleccion = Path.GetFileName(nombreArchivo.Trim());
        }

        public ImagenDeviceConnector(
            SimulatedDeviceConnector bascula,
            string carpeta,
            string tessdata,
            ILogger<ImagenDeviceConnector> log)
        {
            _bascula = bascula;
            _carpeta = carpeta;
            _tessdata = tessdata;
            _log = log;
        }

        public string Modo => "Imagen";

        public Task<LecturaPeso> LeerPesoAsync(
            Bascula bascula,
            decimal? pesoEsperadoKg,
            decimal ruidoKg) =>
            _bascula.LeerPesoAsync(bascula, pesoEsperadoKg, ruidoKg);

        public string EstadoBascula(Bascula bascula) =>
            _bascula.EstadoBascula(bascula);

        public string EstadoDispositivo(DispositivoDetector dispositivo) =>
            Directory.Exists(_carpeta) && Directory.Exists(_tessdata)
                ? EstadoEquipo.Online
                : EstadoEquipo.SinConexion;

        public IReadOnlyList<string> ListarImagenes() =>
            !Directory.Exists(_carpeta)
                ? Array.Empty<string>()
                : Directory.EnumerateFiles(_carpeta)
                    .Where(f => Extensiones.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrEmpty(n))
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList()!;

        public Task<DeteccionPatente> DetectarPatenteAsync(
            DispositivoDetector dispositivo,
            string patenteEsperada) =>
            DetectarPatenteAsync(dispositivo, patenteEsperada, null);

        public Task<DeteccionPatente> DetectarPatenteAsync(
            DispositivoDetector dispositivo,
            string patenteEsperada,
            string? nombreArchivo)
        {
            string? archivo;

            if (!string.IsNullOrWhiteSpace(nombreArchivo))
            {
                var limpio = Path.GetFileName(nombreArchivo.Trim());
                var candidato = Path.Combine(_carpeta, limpio);

                archivo = Extensiones.Contains(Path.GetExtension(limpio).ToLowerInvariant()) &&
                          File.Exists(candidato)
                    ? candidato
                    : throw new InvalidOperationException(
                        $"No se encontró la captura \"{limpio}\" en \"{_carpeta}\".");
            }
            else
            {
                archivo = UltimaImagen()
                    ?? throw new InvalidOperationException(
                        $"La cámara no tiene capturas: no hay imágenes en \"{_carpeta}\".");
            }

            var (patente, confianza) = LeerConCache(archivo);

            if (string.IsNullOrWhiteSpace(patente))
                throw new InvalidOperationException(
                    $"No se pudo leer una patente en la captura \"{Path.GetFileName(archivo)}\".");

            _log.LogInformation(
                "OCR de {Archivo}: {Patente} ({Confianza} %)",
                Path.GetFileName(archivo),
                patente,
                confianza);

            return Task.FromResult(new DeteccionPatente(
                patente,
                confianza,
                FechaCaptura(archivo).ToLocalTime(),
                $"OCR - {dispositivo.Descripcion} ({Path.GetFileName(archivo)})"));
        }

        // Al copiar un archivo en Windows se conserva su fecha de modificación original, y la copia
        // parecería vieja: por eso se toma la mayor entre la fecha de creación y la de modificación.
        private static DateTime FechaCaptura(string archivo) =>
            new[]
            {
                File.GetCreationTimeUtc(archivo),
                File.GetLastWriteTimeUtc(archivo)
            }.Max();

        private string? UltimaImagen() =>
            !Directory.Exists(_carpeta)
                ? null
                : Directory.EnumerateFiles(_carpeta)
                    .Where(f => Extensiones.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .OrderByDescending(FechaCaptura)
                    .FirstOrDefault();

        // Lee una captura con caché: el OCR de una misma imagen no se repite mientras el archivo no cambie.
        private (string? Patente, decimal Confianza) LeerConCache(string archivo)
        {
            var info = new FileInfo(archivo);
            var clave =
                $"{Path.GetFullPath(archivo)}|{info.Length}|{info.CreationTimeUtc.Ticks}|{info.LastWriteTimeUtc.Ticks}";

            return _cacheLecturas.GetOrAdd(clave, _ => Leer(archivo));
        }

        // "Última captura": la más reciente que corresponde a un camión con una orden pendiente de pesaje.
        // Recorre TODAS las capturas de la más nueva a la más vieja (hasta maxCapturas) y se queda con la
        // primera cuya patente se parece a la de alguna orden pendiente. Así, las imágenes de vehículos sin
        // órdenes (por ejemplo, de prueba) no tapan al camión que realmente está esperando, sin importar
        // cuántas haya. Gracias al caché, solo la primera vez se lee cada imagen.
        public Task<DeteccionPatente> DetectarUltimaConOrdenPendienteAsync(
            DispositivoDetector dispositivo,
            IReadOnlyCollection<string> patentesPendientes,
            int maxCapturas = 500)
        {
            if (patentesPendientes == null || patentesPendientes.Count == 0)
                throw new InvalidOperationException(
                    "No hay camiones con órdenes pendientes de pesaje.");

            if (maxCapturas <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(maxCapturas),
                    "La cantidad máxima de capturas debe ser mayor que cero.");

            // Si el usuario eligió antes una captura en la lista, "Última captura" vuelve a ella
            // mientras su camión siga con una orden pendiente.
            var seleccion = _ultimaSeleccion;

            if (!string.IsNullOrWhiteSpace(seleccion))
            {
                var archivoSel = Path.Combine(_carpeta, seleccion);

                if (File.Exists(archivoSel))
                {
                    var (patenteSel, confianzaSel) = LeerConCache(archivoSel);

                    if (!string.IsNullOrWhiteSpace(patenteSel))
                    {
                        var pendienteSel = Patentes.MasParecida(
                            patenteSel,
                            patentesPendientes,
                            1,
                            out var distanciaSel);

                        if (pendienteSel != null)
                        {
                            var deteccionSel = new DeteccionPatente(
                                patenteSel,
                                Math.Max(0m, confianzaSel - distanciaSel * 10m),
                                FechaCaptura(archivoSel).ToLocalTime(),
                                $"OCR - {dispositivo.Descripcion} ({Path.GetFileName(archivoSel)})");

                            _log.LogInformation(
                                "Última captura seleccionada: {Archivo} -> {Patente}",
                                Path.GetFileName(archivoSel),
                                patenteSel);

                            return Task.FromResult(deteccionSel);
                        }
                    }
                }

                // Su camión ya no tiene orden pendiente (o el archivo no está):
                // se vuelve al criterio habitual.
                _ultimaSeleccion = null;
            }

            var capturas = !Directory.Exists(_carpeta)
                ? new List<string>()
                : Directory.EnumerateFiles(_carpeta)
                    .Where(f => Extensiones.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .OrderByDescending(FechaCaptura)
                    .Take(maxCapturas)
                    .ToList();

            if (capturas.Count == 0)
                throw new InvalidOperationException(
                    $"La cámara no tiene capturas: no hay imágenes en \"{_carpeta}\".");

            foreach (var archivo in capturas)
            {
                var (patente, confianza) = LeerConCache(archivo);

                if (string.IsNullOrWhiteSpace(patente))
                    continue;

                var patentePendiente = Patentes.MasParecida(
                    patente,
                    patentesPendientes,
                    1,
                    out var distancia);

                if (patentePendiente == null)
                    continue;

                var confianzaFinal = Math.Max(0m, confianza - distancia * 10m);

                var deteccion = new DeteccionPatente(
                    patente,
                    confianzaFinal,
                    FechaCaptura(archivo).ToLocalTime(),
                    $"OCR - {dispositivo.Descripcion} ({Path.GetFileName(archivo)})");

                _log.LogInformation(
                    "Última captura con orden pendiente: {Archivo} -> {Patente} ({Confianza} %)",
                    Path.GetFileName(archivo),
                    deteccion.Patente,
                    deteccion.Confianza);

                return Task.FromResult(deteccion);
            }

            throw new InvalidOperationException(
                "No se encontró ninguna captura cuya patente corresponda a un vehículo con órdenes pendientes de pesaje.");
        }

        private (string? Patente, decimal Confianza) Leer(string archivo)
        {
            using var img = Image.Load<Rgb24>(archivo);
            img.Mutate(x => x.AutoOrient());

            var lecturas = new List<(string Patente, decimal Confianza)>();

            // Primer intento: reconocimiento mediante plantillas de glifos.
            foreach (var umbral in new[] { 0.45f, 0.55f, 0.65f })
            {
                var candidata = LeerPorGlifos(img, umbral);

                if (candidata != null)
                    lecturas.Add(candidata.Value);
            }

            (string Patente, decimal Confianza)? mejorGlifos = null;

            if (lecturas.Count > 0)
            {
                var mejor = lecturas
                    .GroupBy(x => x.Patente)
                    .OrderByDescending(g => g.Count())
                    .ThenByDescending(g => g.Max(x => x.Confianza))
                    .First();

                mejorGlifos = (
                    mejor.Key,
                    Math.Round(mejor.Max(x => x.Confianza), 1)
                );

                _log.LogInformation(
                    "Resultado por glifos: {Patente} ({Confianza} %)",
                    mejorGlifos.Value.Patente,
                    mejorGlifos.Value.Confianza
                );

                // Si la confianza es suficiente, aceptar el resultado.
                if (mejorGlifos.Value.Confianza >= ConfianzaMinimaOCR)
                    return mejorGlifos.Value;
            }

            // Segundo intento: Tesseract.
            _log.LogInformation(
                "Confianza insuficiente por glifos. Ejecutando Tesseract para {Archivo}.",
                Path.GetFileName(archivo)
            );

            var resultadoTesseract = LeerConTesseractFallback(img);

            if (!string.IsNullOrWhiteSpace(resultadoTesseract.Patente))
            {
                _log.LogInformation(
                    "Resultado Tesseract: {Patente} ({Confianza} %)",
                    resultadoTesseract.Patente,
                    resultadoTesseract.Confianza
                );

                if (resultadoTesseract.Confianza >= ConfianzaMinimaOCR)
                    return resultadoTesseract;
            }

            // Si ninguno de los dos métodos ofrece confianza suficiente,
            // no devolver una patente posiblemente incorrecta.
            _log.LogWarning(
                "No se pudo reconocer una patente confiable en {Archivo}. " +
                "Glifos: {ResultadoGlifos}. Tesseract: {ResultadoTesseract}.",
                Path.GetFileName(archivo),
                mejorGlifos?.Patente ?? "Sin resultado",
                resultadoTesseract.Patente ?? "Sin resultado"
            );

            return (null, 0m);
        }

        private (string Patente, decimal Confianza)? LeerPorGlifos(
            Image<Rgb24> origen,
            float umbral)
        {
            using var bin = origen.Clone(x =>
            {
                x.Grayscale();
                x.BinaryThreshold(umbral);
            });

            int w = bin.Width;
            int h = bin.Height;

            var oscuro = new bool[w, h];

            bin.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < h; y++)
                {
                    var row = accessor.GetRowSpan(y);

                    for (int x = 0; x < w; x++)
                        oscuro[x, y] = row[x].R < 128;
                }
            });

            int yMin = (int)(h * 0.20);
            int yMax = (int)(h * 0.94);
            int xMin = (int)(w * 0.03);
            int xMax = (int)(w * 0.97);

            var visitado = new bool[w, h];

            var glifos = new List<(
                int X,
                int Y,
                int W,
                int H,
                List<(int X, int Y)> Pixeles)>();

            int altoZona = Math.Max(1, yMax - yMin);
            int altoEsperadoMax = (int)(altoZona * 0.92);
            int altoEsperadoMin = Math.Max(3, altoZona / 10);

            for (int y = yMin; y < yMax; y++)
            {
                for (int x = xMin; x < xMax; x++)
                {
                    if (!oscuro[x, y] || visitado[x, y])
                        continue;

                    var comp = new List<(int X, int Y)>();
                    var cola = new Queue<(int X, int Y)>();

                    visitado[x, y] = true;
                    cola.Enqueue((x, y));

                    int minX = x, maxX = x, minY = y, maxY = y;

                    while (cola.Count > 0)
                    {
                        var (cx, cy) = cola.Dequeue();

                        comp.Add((cx, cy));

                        if (cx < minX) minX = cx;
                        if (cx > maxX) maxX = cx;
                        if (cy < minY) minY = cy;
                        if (cy > maxY) maxY = cy;

                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                if (dx == 0 && dy == 0)
                                    continue;

                                int nx = cx + dx;
                                int ny = cy + dy;

                                if (nx >= xMin && nx < xMax &&
                                    ny >= yMin && ny < yMax &&
                                    !visitado[nx, ny] && oscuro[nx, ny])
                                {
                                    visitado[nx, ny] = true;
                                    cola.Enqueue((nx, ny));
                                }
                            }
                        }
                    }

                    int bw = maxX - minX + 1;
                    int bh = maxY - minY + 1;

                    if (comp.Count >= 3 &&
                        bh >= altoEsperadoMin &&
                        bh <= altoEsperadoMax &&
                        bw >= 1 &&
                        bw <= w / 2)
                    {
                        glifos.Add((minX, minY, bw, bh, comp));
                    }
                }
            }

            if (glifos.Count < 6)
                return null;

            double medianaH = glifos
                .Select(g => (double)g.H)
                .OrderBy(v => v)
                .ElementAt(glifos.Count / 2);

            var caracteres = glifos
                .Where(g => g.H >= medianaH * 0.5 && g.H <= medianaH * 1.6)
                .OrderBy(g => g.X)
                .ToList();

            if (caracteres.Count < 6)
                return null;

            var grillas = caracteres
                .Select(g => RasterizarGrilla(g, GridW, GridH))
                .ToList();

            (string Patente, decimal Confianza, int Correcciones, string Detalle)? mejorResultado = null;

            foreach (var patron in new[] { "LLDDDLL", "LLLDDD", "LLDDDL" })
            {
                int largo = patron.Length;

                for (int i = 0; i + largo <= grillas.Count; i++)
                {
                    var sb = new StringBuilder(largo);
                    var det = new StringBuilder();
                    var scores = new List<decimal>(largo);
                    int corr = 0;

                    for (int k = 0; k < largo; k++)
                    {
                        bool soloDigito = patron[k] == 'D';

                        var (ch, sim) = MejorPlantilla(grillas[i + k], soloDigito);

                        sb.Append(ch);
                        det.Append($"{ch}({sim:P0}) ");
                        scores.Add(sim * 100m);

                        if (sim < 0.72m)
                            corr++;
                    }

                    var candidate = sb.ToString();
                    var (validada, extraCorr) = Patentes.Extraer(candidate);

                    if (validada == null)
                        continue;

                    int totalCorr = corr + extraCorr;
                    var conf = Math.Clamp(
                        scores.Average() - totalCorr * 5m,
                        10m,
                        99.9m);

                    if (mejorResultado == null ||
                        totalCorr < mejorResultado.Value.Correcciones ||
                        (totalCorr == mejorResultado.Value.Correcciones &&
                         conf > mejorResultado.Value.Confianza))
                    {
                        mejorResultado = (
                            validada,
                            conf,
                            totalCorr,
                            det.ToString().Trim());
                    }
                }
            }

            if (mejorResultado == null)
                return null;

            _log.LogWarning(
                "Glifos ({Umbral}) [{Patron}]: {Detalle} -> {Patente}",
                umbral,
                mejorResultado.Value.Patente.Length,
                mejorResultado.Value.Detalle,
                mejorResultado.Value.Patente);

            return (
                mejorResultado.Value.Patente,
                mejorResultado.Value.Confianza);
        }

        private static bool[,] RasterizarGrilla(
            (int X, int Y, int W, int H, List<(int X, int Y)> Pixeles) g,
            int gw,
            int gh)
        {
            var local = new bool[g.W, g.H];

            foreach (var (px, py) in g.Pixeles)
                local[px - g.X, py - g.Y] = true;

            var grilla = new bool[gw, gh];

            for (int gy = 0; gy < gh; gy++)
            {
                int y0 = gy * g.H / gh;
                int y1 = Math.Max(y0 + 1, (gy + 1) * g.H / gh);

                for (int gx = 0; gx < gw; gx++)
                {
                    int x0 = gx * g.W / gw;
                    int x1 = Math.Max(x0 + 1, (gx + 1) * g.W / gw);

                    bool tienePixel = false;

                    for (int y = y0; y < y1 && y < g.H && !tienePixel; y++)
                    {
                        for (int x = x0; x < x1 && x < g.W; x++)
                        {
                            if (local[x, y])
                            {
                                tienePixel = true;
                                break;
                            }
                        }
                    }

                    grilla[gx, gy] = tienePixel;
                }
            }

            return grilla;
        }

        private static (char Caracter, decimal Similitud) MejorPlantilla(
            bool[,] grilla,
            bool soloDigitos)
        {
            char mejor = soloDigitos ? '0' : 'A';
            double mejorScore = -1;

            var scoresPorChar = new Dictionary<char, double>();

            foreach (var (ch, filas) in Plantillas)
            {
                if (soloDigitos && !char.IsAsciiDigit(ch))
                    continue;

                if (!soloDigitos && char.IsAsciiDigit(ch))
                    continue;

                double pesoTotal = 0;
                double pesoCoincide = 0;

                for (int y = 0; y < GridH; y++)
                {
                    var fila = filas[y];

                    for (int x = 0; x < GridW; x++)
                    {
                        bool esperado = x < fila.Length && fila[x] == '#';
                        double peso = esperado ? 2.5 : 1.0;

                        pesoTotal += peso;

                        if (grilla[x, y] == esperado)
                            pesoCoincide += peso;
                    }
                }

                double score = pesoTotal > 0
                    ? pesoCoincide / pesoTotal
                    : 0;

                scoresPorChar[ch] = score;

                if (score > mejorScore)
                {
                    mejorScore = score;
                    mejor = ch;
                }
            }

            if (soloDigitos &&
                mejor == '6' &&
                scoresPorChar.TryGetValue('5', out var score5) &&
                (mejorScore - score5) <= 0.35)
            {
                mejor = '5';
                mejorScore = score5;
            }

            return (
                mejor,
                (decimal)Math.Clamp(mejorScore, 0.0, 1.0));
        }

        private (string? Patente, decimal Confianza) LeerConTesseractFallback(
            Image<Rgb24> origen)
        {
            using var proc = origen.Clone(x =>
            {
                x.Grayscale();
                x.Contrast(1.3f);
                x.Resize(
                    origen.Width * 3,
                    origen.Height * 3,
                    KnownResamplers.NearestNeighbor);
                x.BinaryThreshold(0.5f);
                x.Pad(
                    origen.Width * 3 + 40,
                    origen.Height * 3 + 40,
                    Color.White);
            });

            using var ms = new MemoryStream();
            proc.SaveAsPng(ms);

            string texto;
            List<decimal> confs = new();

            lock (_candado)
            {
                _motor ??= CrearMotor();

                using var pix = Pix.LoadFromMemory(ms.ToArray());
                using var pagina = _motor.Process(pix, PageSegMode.SingleLine);

                texto = pagina.GetText() ?? "";

                using var it = pagina.GetIterator();

                it.Begin();

                do
                {
                    var palabra = Patentes.Normalizar(
                        it.GetText(PageIteratorLevel.Word));

                    if (palabra.Length > 0)
                    {
                        confs.Add(
                            (decimal)it.GetConfidence(PageIteratorLevel.Word));
                    }
                }
                while (it.Next(PageIteratorLevel.Word));
            }

            var (patente, correcciones) = Patentes.Extraer(texto);

            if (patente == null)
                return (null, 0m);

            var baseConf = confs.Count > 0
                ? confs.Average()
                : 50m;

            return (
                patente,
                Math.Round(Math.Max(0m, baseConf - correcciones * 8m), 1));
        }

        private TesseractEngine CrearMotor()
        {
            var motor = new TesseractEngine(
                _tessdata,
                "eng",
                EngineMode.LstmOnly);

            motor.SetVariable("user_defined_dpi", "300");

            return motor;
        }

        public void Dispose() => _motor?.Dispose();

        private static Dictionary<char, string[]> CrearPlantillas() => new()
        {
            ['0'] = new[] { "..############..", ".##..........##.", "##............##", "##...........###", "##..........####", "##.........##.##", "##........##..##", "##.......##...##", "##......##....##", "##.....##.....##", "##....##......##", "##...##.......##", "##..##........##", "##.###........##", "####..........##", "###...........##", "##............##", "##............##", ".##..........##.", "..############.." },
            ['1'] = new[] { ".......##.......", "......###.......", ".....####.......", "....#####.......", "......###.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", "..############.." },
            ['2'] = new[] { "..############..", ".##..........##.", "##............##", "..............##", "..............##", ".............##.", "...........###..", ".........###....", ".......###......", ".....###........", "...###..........", ".###............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "################" },
            ['3'] = new[] { "############....", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", ".......######...", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "############...." },
            ['4'] = new[] { ".........####...", "........#####...", ".......######...", "......#######...", ".....###...##...", "....###....##...", "...###.....##...", "..###......##...", ".###.......##...", "################", "...........##...", "...........##...", "...........##...", "...........##...", "...........##...", "...........##...", "...........##...", "...........##...", "...........##...", "...........##..." },
            ['5'] = new[] { "################", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "############....", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "################" },
            ['6'] = new[] { "..############..", ".##..........##.", "##............##", "##..............", "##..............", "##..............", "##..............", "##..............", "##.###########..", "###...........##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", ".##..........##.", "..############.." },
            ['7'] = new[] { "################", "..............##", ".............##.", "............##..", "...........##...", "..........##....", ".........##.....", "........##......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##......." },
            ['8'] = new[] { "..############..", ".##..........##.", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", ".##..........##.", "..############..", ".##..........##.", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", ".##..........##.", "..############.." },
            ['9'] = new[] { "..############..", ".##..........##.", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##...........###", ".##.........####", "..##############", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "##............##", ".##..........##.", "..############.." },

            ['A'] = new[] { ".....######.....", "....########....", "...##......##...", "..##........##..", ".##..........##.", "##............##", "##............##", "##............##", "##............##", "################", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##" },
            ['B'] = new[] { "##############..", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##...........##.", "##############..", "##...........##.", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##############.." },
            ['C'] = new[] { "..############..", ".##..........##.", "##............##", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##............##", ".##..........##.", "..############.." },
            ['D'] = new[] { "###########.....", "##.........##...", "##..........##..", "##...........##.", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##...........##.", "##..........##..", "##.........##...", "###########....." },
            ['E'] = new[] { "################", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "###########.....", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "################" },
            ['F'] = new[] { "################", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "###########.....", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##.............." },
            ['G'] = new[] { "..############..", ".##..........##.", "##............##", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##......########", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", ".##..........##.", "..############.." },
            ['H'] = new[] { "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "################", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##" },
            ['I'] = new[] { "..############..", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", "..############.." },
            ['J'] = new[] { "....############", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "........##......", "##......##......", "##......##......", "##......##......", ".##....##.......", "..######........" },
            ['K'] = new[] { "##...........##.", "##..........##..", "##.........##...", "##........##....", "##.......##.....", "##......##......", "##.....##.......", "##....##........", "##...##.........", "#####...........", "##...##.........", "##....##........", "##.....##.......", "##......##......", "##.......##.....", "##........##....", "##.........##...", "##..........##..", "##...........##.", "##............##" },
            ['L'] = new[] { "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "################" },
            ['M'] = new[] { "##............##", "###..........###", "####........####", "##.##......##.##", "##..##....##..##", "##...##..##...##", "##....####....##", "##.....##.....##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##" },
            ['N'] = new[] { "##............##", "###...........##", "####..........##", "##.##.........##", "##..##........##", "##...##.......##", "##....##......##", "##.....##.....##", "##......##....##", "##.......##...##", "##........##..##", "##.........##.##", "##..........####", "##...........###", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##" },
            ['O'] = new[] { "..############..", ".##..........##.", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", ".##..........##.", "..############.." },
            ['P'] = new[] { "##############..", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##############..", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##..............", "##.............." },
            ['Q'] = new[] { "..############..", ".##..........##.", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##.....##.....##", "##......##....##", "##.......##..###", ".##..........###", "..############.##", "..............##", "...............#", "................" },
            ['R'] = new[] { "##############..", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##############..", "##....##........", "##.....##.......", "##......##......", "##.......##.....", "##........##....", "##.........##...", "##..........##..", "##...........##.", "##............##", "##............##" },
            ['S'] = new[] { "..############..", ".##..........##.", "##............##", "##..............", "##..............", "##..............", "##..............", "##..............", ".##.............", "..############..", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "..............##", "##............##", ".##..........##.", "..############.." },
            ['T'] = new[] { "################", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##......." },
            ['U'] = new[] { "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", ".##..........##.", "..############.." },
            ['V'] = new[] { "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", ".##..........##.", ".##..........##.", "..##........##..", "..##........##..", "...##......##...", "...##......##...", "....##....##....", ".....##..##.....", "......####......", ".......##......." },
            ['W'] = new[] { "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##............##", "##.....##.....##", "##....####....##", "##...##..##...##", "##..##....##..##", "##.##......##.##", "####........####", "###..........###", "##............##", "##............##" },
            ['X'] = new[] { "##............##", ".##..........##.", "..##........##..", "...##......##...", "....##....##....", ".....##..##.....", "......####......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", "......####......", ".....##..##.....", "....##....##....", "...##......##...", "..##........##..", ".##..........##.", "##............##", "##............##", "##............##" },
            ['Y'] = new[] { "##............##", ".##..........##.", "..##........##..", "...##......##...", "....##....##....", ".....##..##.....", "......####......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##.......", ".......##......." },
            ['Z'] = new[] { "################", "..............##", ".............##.", "............##..", "...........##...", "..........##....", ".........##.....", "........##......", ".......##.......", "......##........", ".....##.........", "....##..........", "...##...........", "..##............", ".##.............", "##..............", "##..............", "##..............", "##..............", "################" }
        };
    }
}