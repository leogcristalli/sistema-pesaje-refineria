using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Hardware;
using Backend.Models;
using System.Text.RegularExpressions;

namespace Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Permiso(PuntoMenu.Vehiculos, LecturaLibre = true)]
    public class VehiculosController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public VehiculosController(
            AppDbContext context,
            IConfiguration config,
            IWebHostEnvironment env)
        {
            _context = context;
            _config = config;
            _env = env;
        }

        /// <summary>
        /// Obtiene la carpeta donde se almacenan las imágenes.
        /// </summary>
        private string ObtenerCarpetaImagenes()
        {
            return Path.GetFullPath(
                _config["Hardware:Imagen:Carpeta"] ?? "camaras",
                _env.ContentRootPath);
        }

        /// <summary>
        /// Comprueba si el hardware está configurado en modo Imagen.
        /// </summary>
        private bool ModoImagenActivo()
        {
            return (_config["Hardware:Modo"] ?? "Simulado")
                .Equals("Imagen", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Genera o sobrescribe la imagen de una patente válida.
        /// </summary>
        private void GenerarFotoPatente(string patente)
        {
            if (!ModoImagenActivo())
                return;

            var nombre = NormalizarPatente(patente);
            var carpeta = ObtenerCarpetaImagenes();

            GeneradorPatente.GuardarImagen(
                nombre,
                Path.Combine(carpeta, $"{nombre}.png"));
        }

        /// <summary>
        /// Elimina la imagen de una patente.
        /// </summary>
        private void EliminarFotoPatente(string patente)
        {
            if (!ModoImagenActivo())
                return;

            var nombre = NormalizarPatente(patente);
            var carpeta = ObtenerCarpetaImagenes();

            var rutaImagen = Path.Combine(
                carpeta,
                $"{nombre}.png");

            if (System.IO.File.Exists(rutaImagen))
                System.IO.File.Delete(rutaImagen);
        }

        // incluirInactivos: la pantalla de maestros muestra también los vehículos dados de baja.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Vehiculo>>> GetVehiculos(
            [FromQuery] bool incluirInactivos = false)
        {
            var consulta = _context.Vehiculos.AsQueryable();

            if (!incluirInactivos)
                consulta = consulta.Where(v => v.Activo);

            return await consulta
                .OrderBy(v => v.Id_Vehiculo)
                .ToListAsync();
        }

        /// <summary>
        /// Normaliza la patente eliminando espacios y guiones.
        /// </summary>
        private string NormalizarPatente(string? patente)
        {
            return Regex.Replace(
                patente?.Trim().ToUpperInvariant() ?? "",
                @"[\s-]",
                "");
        }

        /// <summary>
        /// Utiliza la validación centralizada del generador.
        /// </summary>
        private bool EsPatenteValida(string patente)
        {
            return GeneradorPatente.EsPatenteValida(patente);
        }

        /// <summary>
        /// Reglas de negocio para alta y modificación de vehículos.
        /// </summary>
        private async Task<string?> ValidarReglasAsync(
            Vehiculo vehiculo,
            int idActual)
        {
            if (string.IsNullOrWhiteSpace(vehiculo.PatenteChasis))
                return "La patente del chasis es requerida.";

            vehiculo.PatenteChasis =
                NormalizarPatente(vehiculo.PatenteChasis);

            vehiculo.PatenteAcoplado =
                NormalizarPatente(vehiculo.PatenteAcoplado);

            // Validación del formato de patente del chasis.
            if (!EsPatenteValida(vehiculo.PatenteChasis))
            {
                return "La patente del chasis no tiene un formato válido. Verifique los formatos admitidos para vehículos del Mercosur.";
            }

            // Validación del formato de patente del acoplado.
            if (!string.IsNullOrEmpty(vehiculo.PatenteAcoplado) &&
                !EsPatenteValida(vehiculo.PatenteAcoplado))
            {
                return "La patente del acoplado no tiene un formato válido. Verifique los formatos admitidos para vehículos del Mercosur.";
            }

            // CU21: Unicidad de la patente del chasis.
            var existePatente = await _context.Vehiculos
                .AnyAsync(v =>
                    v.Activo &&
                    v.Id_Vehiculo != idActual &&
                    v.PatenteChasis == vehiculo.PatenteChasis);

            if (existePatente)
            {
                return idActual == 0
                    ? $"Ya existe un vehículo activo registrado con la patente de chasis {vehiculo.PatenteChasis}."
                    : $"Ya existe otro vehículo activo registrado con la patente de chasis {vehiculo.PatenteChasis}.";
            }

            // La descripción es opcional: vacía se guarda como NULL.
            var descripcion = (vehiculo.Descripcion ?? "").Trim();
            vehiculo.Descripcion = descripcion.Length == 0 ? null : descripcion;

            // CU21: Validación de valores positivos y coherencia de pesos.
            if (vehiculo.PesoSinCargas <= 0)
                return "El peso sin carga debe ser mayor a 0 kg.";

            if (vehiculo.PesoMaximo <= 0)
                return "El peso máximo debe ser mayor a 0 kg.";

            if (vehiculo.VolumenMaximo <= 0)
                return "El volumen máximo debe ser mayor a 0 L.";

            if (vehiculo.PesoMaximo <= vehiculo.PesoSinCargas)
                return "El peso máximo debe ser mayor al peso sin carga.";

            // RN04: La razón social asociada debe existir y estar activa.
            if (!await _context.RazonesSociales.AnyAsync(
                r => r.Id_RazonSocial == vehiculo.Id_RazonSocial && r.Activo))
            {
                return "La razón social asociada no existe o no está activa.";
            }

            return null;
        }

        [HttpPost]
        public async Task<ActionResult<Vehiculo>> PostVehiculo(
            Vehiculo vehiculo)
        {
            // Validar todas las reglas antes de crear el vehículo.
            var error = await ValidarReglasAsync(vehiculo, 0);

            if (error != null)
                return BadRequest(error);

            vehiculo.Id_Vehiculo = 0;
            vehiculo.Activo = true;

            _context.Vehiculos.Add(vehiculo);

            // Persistir primero el vehículo.
            await _context.SaveChangesAsync();

            // Generar la imagen únicamente después del alta exitosa.
            GenerarFotoPatente(vehiculo.PatenteChasis);

            return CreatedAtAction(
                nameof(GetVehiculo),
                new { id = vehiculo.Id_Vehiculo },
                vehiculo);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Vehiculo>> GetVehiculo(int id)
        {
            var item = await _context.Vehiculos.FindAsync(id);

            if (item == null || !item.Activo)
                return NotFound();

            return item;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutVehiculo(
            int id,
            Vehiculo vehiculo)
        {
            if (id != vehiculo.Id_Vehiculo)
            {
                return BadRequest(
                    "El identificador del vehículo no coincide.");
            }

            var existente = await _context.Vehiculos
                .FirstOrDefaultAsync(v =>
                    v.Id_Vehiculo == id && v.Activo);

            if (existente == null)
                return NotFound();

            // Con OT vigentes no se puede modificar.
            if (await _context.Vigentes().AnyAsync(
                ot => ot.Id_Vehiculo == id))
            {
                return BadRequest(
                    $"No se puede modificar el vehículo {existente.PatenteChasis}: tiene órdenes de transporte vigentes (planificadas, replanificadas o en ejecución).");
            }

            // Con OT cerradas o anuladas se modifica "por copia": la fila original queda
            // intacta (dada de baja) para que el historial siga mostrando los datos de entonces.
            var tieneHistorial = await _context.OrdenTransportes.AnyAsync(
                ot => ot.Id_Vehiculo == id);

            var error = await ValidarReglasAsync(vehiculo, id);

            if (error != null)
                return BadRequest(error);

            // Conservar la patente anterior para actualizar su imagen
            // si el usuario cambia la patente del chasis.
            var patenteAnterior = existente.PatenteChasis;

            var resultante = existente;

            if (tieneHistorial)
            {
                resultante = new Vehiculo
                {
                    Id_RazonSocial = vehiculo.Id_RazonSocial,
                    Descripcion = vehiculo.Descripcion,
                    PatenteChasis = vehiculo.PatenteChasis,
                    PatenteAcoplado = vehiculo.PatenteAcoplado,
                    PesoSinCargas = vehiculo.PesoSinCargas,
                    PesoMaximo = vehiculo.PesoMaximo,
                    VolumenMaximo = vehiculo.VolumenMaximo,
                    Activo = true
                };
                existente.Activo = false;
                _context.Vehiculos.Add(resultante);
            }
            else
            {
                existente.Id_RazonSocial = vehiculo.Id_RazonSocial;
                existente.Descripcion = vehiculo.Descripcion;
                existente.PatenteChasis = vehiculo.PatenteChasis;
                existente.PatenteAcoplado = vehiculo.PatenteAcoplado;
                existente.PesoSinCargas = vehiculo.PesoSinCargas;
                existente.PesoMaximo = vehiculo.PesoMaximo;
                existente.VolumenMaximo = vehiculo.VolumenMaximo;
            }

            // Persistir primero los cambios.
            await _context.SaveChangesAsync();

            // Si cambió la patente, eliminar la imagen anterior.
            if (!NormalizarPatente(patenteAnterior).Equals(
                NormalizarPatente(resultante.PatenteChasis),
                StringComparison.OrdinalIgnoreCase))
            {
                EliminarFotoPatente(patenteAnterior);
            }

            // Generar la imagen correspondiente a la patente actual.
            GenerarFotoPatente(resultante.PatenteChasis);

            // Por copia, el vehículo pasa a tener un id nuevo: se informa para quien lo necesite.
            return tieneHistorial
                ? Ok(new { id_Vehiculo = resultante.Id_Vehiculo })
                : NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVehiculo(int id)
        {
            var vehiculo = await _context.Vehiculos
                .FirstOrDefaultAsync(v =>
                    v.Id_Vehiculo == id && v.Activo);

            if (vehiculo == null)
                return NotFound();

            // Sólo bloquean las OT vigentes (planificadas, replanificadas o en ejecución).
            // Si la OT está cerrada, anulada o dada de baja, el vehículo puede darse de baja:
            // la baja es lógica y el historial de la OT conserva su referencia.
            if (await _context.Vigentes().AnyAsync(
                ot => ot.Id_Vehiculo == id))
            {
                return BadRequest(
                    $"No se puede eliminar el vehículo {vehiculo.PatenteChasis}: tiene órdenes de transporte vigentes (planificadas, replanificadas o en ejecución).");
            }

            var patente = vehiculo.PatenteChasis;

            // Baja lógica.
            vehiculo.Activo = false;

            // Persistir primero la baja.
            await _context.SaveChangesAsync();

            // Eliminar la imagen únicamente después de guardar la baja.
            EliminarFotoPatente(patente);

            return NoContent();
        }
    }
}