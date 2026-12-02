using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Hardware;
using Backend.Models;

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

        public VehiculosController(AppDbContext context, IConfiguration config, IWebHostEnvironment env)
        {
            _context = context;
            _config = config;
            _env = env;
        }

        private void GenerarFotoPatente(string patente)
        {
            if (!(_config["Hardware:Modo"] ?? "Simulado").Equals("Imagen", StringComparison.OrdinalIgnoreCase))
                return;

            var carpeta = Path.GetFullPath(_config["Hardware:Imagen:Carpeta"] ?? "camaras", _env.ContentRootPath);
            GeneradorPatente.GuardarImagen(patente, Path.Combine(carpeta, $"{patente}.png"));
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Vehiculo>>> GetVehiculos()
        {
            return await _context.Vehiculos.Where(v => v.Activo).OrderBy(v => v.Id_Vehiculo).ToListAsync();
        }

        // Reglas de CU21 (alta) y modificación de vehículos.
        private async Task<string?> ValidarReglasAsync(Vehiculo vehiculo, int idActual)
        {
            if (string.IsNullOrWhiteSpace(vehiculo.PatenteChasis))
                return "La patente del chasis es requerida.";

            vehiculo.PatenteChasis = vehiculo.PatenteChasis.Trim().ToUpper();
            vehiculo.PatenteAcoplado = vehiculo.PatenteAcoplado?.Trim().ToUpper() ?? "";

            // CU21: Unicidad de la patente del chasis
            var existePatente = await _context.Vehiculos
                .AnyAsync(v => v.Activo && v.Id_Vehiculo != idActual && v.PatenteChasis == vehiculo.PatenteChasis);
            if (existePatente)
                return idActual == 0
                    ? $"Ya existe un vehículo activo registrado con la patente de chasis {vehiculo.PatenteChasis}."
                    : $"Ya existe otro vehículo activo registrado con la patente de chasis {vehiculo.PatenteChasis}.";

            // CU21: Validación de valores positivos y coherencia de pesos
            if (vehiculo.PesoSinCargas <= 0)
                return "El peso sin carga debe ser mayor a 0 kg.";

            if (vehiculo.PesoMaximo <= 0)
                return "El peso máximo debe ser mayor a 0 kg.";

            if (vehiculo.VolumenMaximo <= 0)
                return "El volumen máximo debe ser mayor a 0 L.";

            if (vehiculo.PesoMaximo <= vehiculo.PesoSinCargas)
                return "El peso máximo debe ser mayor al peso sin carga.";

            // RN04: la razón social asociada debe existir y estar activa
            if (!await _context.RazonesSociales.AnyAsync(r => r.Id_RazonSocial == vehiculo.Id_RazonSocial && r.Activo))
                return "La razón social asociada no existe o no está activa.";

            return null;
        }

        [HttpPost]
        public async Task<ActionResult<Vehiculo>> PostVehiculo(Vehiculo vehiculo)
        {
            var error = await ValidarReglasAsync(vehiculo, 0);
            if (error != null) return BadRequest(error);


            return null;
        }

        [HttpPost]
        public async Task<ActionResult<Vehiculo>> PostVehiculo(Vehiculo vehiculo)
        {
            var error = await ValidarReglasAsync(vehiculo, 0);
            if (error != null) return BadRequest(error);

            vehiculo.Id_Vehiculo = 0;
            vehiculo.Activo = true;
            _context.Vehiculos.Add(vehiculo);
            await _context.SaveChangesAsync();
            GenerarFotoPatente(vehiculo.PatenteChasis);
            return CreatedAtAction("GetVehiculo", new { id = vehiculo.Id_Vehiculo }, vehiculo);
        }
        
        [HttpGet("{id}")]
        public async Task<ActionResult<Vehiculo>> GetVehiculo(int id)
        {
            var item = await _context.Vehiculos.FindAsync(id);
            if (item == null || !item.Activo) return NotFound();
            return item;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutVehiculo(int id, Vehiculo vehiculo)
        {
            if (id != vehiculo.Id_Vehiculo)
            {
                return BadRequest("El identificador del vehículo no coincide.");
            }

            var existente = await _context.Vehiculos.FirstOrDefaultAsync(v => v.Id_Vehiculo == id && v.Activo);
            if (existente == null)
            {
                return NotFound();
            }

            // Un vehículo asignado a órdenes de transporte no puede modificarse: alteraría pesadas e historial.
            if (await _context.OrdenTransportes.AnyAsync(ot => ot.Id_Vehiculo == id))
                return BadRequest($"No se puede modificar el vehículo {existente.PatenteChasis}: tiene órdenes de transporte asociadas.");

            var error = await ValidarReglasAsync(vehiculo, id);
            if (error != null) return BadRequest(error);

            existente.Id_RazonSocial = vehiculo.Id_RazonSocial;
            existente.PatenteChasis = vehiculo.PatenteChasis;
            existente.PatenteAcoplado = vehiculo.PatenteAcoplado;
            existente.PesoSinCargas = vehiculo.PesoSinCargas;
            existente.PesoMaximo = vehiculo.PesoMaximo;
            existente.VolumenMaximo = vehiculo.VolumenMaximo;

            await _context.SaveChangesAsync();
            GenerarFotoPatente(vehiculo.PatenteChasis);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVehiculo(int id)
        {
            var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.Id_Vehiculo == id && v.Activo);
            if (vehiculo == null)
            {
                return NotFound();
            }

            if (await _context.OrdenTransportes.AnyAsync(ot => ot.Id_Vehiculo == id))
                return BadRequest($"No se puede eliminar el vehículo {vehiculo.PatenteChasis}: tiene órdenes de transporte asociadas.");

            vehiculo.Activo = false;
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}