using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Models;

namespace Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Permiso(PuntoMenu.RazonesSociales, LecturaLibre = true)]
    public class RazonesSocialesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RazonesSocialesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RazonSocial>>> Get()
        {
            return await _context.RazonesSociales.Where(r => r.Activo).OrderBy(r => r.Id_RazonSocial).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<RazonSocial>> Get(int id)
        {
            var item = await _context.RazonesSociales.FindAsync(id);
            if (item == null || !item.Activo) return NotFound();
            return item;
        }

        // CU037 / CU038: reglas de alta y modificación.
        private async Task<string?> ValidarReglasAsync(RazonSocial item, int idActual)
        {
            // RN03: al menos un rol.
            if (!item.EsCliente && !item.EsProveedor && !item.EsTransportista)
                return "Debe marcar al menos una de las opciones: Es Cliente, Es Proveedor o Es Transportista.";

            // RN01: el CUIT tiene 11 dígitos (se admiten los guiones de formato) y es único entre las razones sociales activas.
            var cuit = (item.CUIT ?? "").Trim();
            var digitos = new string(cuit.Where(char.IsDigit).ToArray());
            if (digitos.Length != 11)
                return "El CUIT debe tener 11 dígitos.";

            var duplicado = await _context.RazonesSociales.AnyAsync(r =>
                r.Activo && r.Id_RazonSocial != idActual && r.CUIT.Replace("-", "") == digitos);
            if (duplicado)
                return $"Ya existe una razón social activa con el CUIT {cuit}.";

            return null;
        }

        [HttpPost]
        public async Task<ActionResult<RazonSocial>> Post(RazonSocial item)
        {
            item.Id_RazonSocial = 0;
            item.Descripcion = item.Descripcion.Trim();
            item.CUIT = item.CUIT.Trim();
            item.Activo = true;

            var error = await ValidarReglasAsync(item, 0);
            if (error != null) return BadRequest(error);

            _context.RazonesSociales.Add(item);
            await _context.SaveChangesAsync();
            return CreatedAtAction("Get", new { id = item.Id_RazonSocial }, item);
        }

        private async Task<bool> TieneOrdenesAsync(int id) =>
            await _context.OrdenDetalles.AnyAsync(od => od.Id_RazonSocialClienteProveedor == id)
            || await _context.OrdenTransportes.AnyAsync(ot => ot.Id_RazonSocialTransportista == id);

        // Para la baja: como transportista sólo bloquean las OT vigentes; como cliente/proveedor
        // se mantiene el criterio anterior (cualquier orden comercial asociada).
        private async Task<bool> TieneOrdenesVigentesAsync(int id) =>
            await _context.OrdenDetalles.AnyAsync(od => od.Id_RazonSocialClienteProveedor == id)
            || await _context.Vigentes().AnyAsync(ot => ot.Id_RazonSocialTransportista == id);

        // Para modificar: bloquean las órdenes en curso (OT vigente como transportista u orden
        // comercial abierta como cliente/proveedor). Las cerradas o anuladas no.
        private async Task<bool> TieneOrdenesEnCursoAsync(int id) =>
            await _context.OrdenDetalles.AnyAsync(od => od.Id_RazonSocialClienteProveedor == id
                && od.Activo && od.Orden!.Activo && od.Orden.FechaCierre == null)
            || await _context.Vigentes().AnyAsync(ot => ot.Id_RazonSocialTransportista == id);

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, RazonSocial item)
        {
            if (id != item.Id_RazonSocial) return BadRequest("El identificador de la razón social no coincide.");

            var existente = await _context.RazonesSociales.FirstOrDefaultAsync(r => r.Id_RazonSocial == id && r.Activo);
            if (existente == null) return NotFound();

            if (await TieneOrdenesEnCursoAsync(id))
            {
                return BadRequest($"No se puede modificar la razón social \"{existente.Descripcion}\": tiene órdenes en curso asociadas.");
            }

            if (!item.EsTransportista && await _context.Vehiculos.AnyAsync(v => v.Activo && v.Id_RazonSocial == id))
            {
                return BadRequest($"No se puede quitar el rol de transportista a \"{existente.Descripcion}\": tiene vehículos activos asociados.");
            }

            var errorReglas = await ValidarReglasAsync(item, id);
            if (errorReglas != null) return BadRequest(errorReglas);

            // Con órdenes históricas (cerradas o anuladas) se modifica "por copia": la fila original
            // queda intacta (dada de baja) y los vehículos activos pasan a la fila nueva.
            if (await TieneOrdenesAsync(id))
            {
                using var transaction = await _context.Database.BeginTransactionAsync();

                var nueva = new RazonSocial
                {
                    Descripcion = item.Descripcion.Trim(),
                    CUIT = item.CUIT.Trim(),
                    EsCliente = item.EsCliente,
                    EsProveedor = item.EsProveedor,
                    EsTransportista = item.EsTransportista,
                    Activo = true
                };
                existente.Activo = false;
                _context.RazonesSociales.Add(nueva);
                await _context.SaveChangesAsync();

                var vehiculos = await _context.Vehiculos
                    .Where(v => v.Activo && v.Id_RazonSocial == id)
                    .ToListAsync();
                foreach (var v in vehiculos) v.Id_RazonSocial = nueva.Id_RazonSocial;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Por copia, la razón social pasa a tener un id nuevo.
                return Ok(new { id_RazonSocial = nueva.Id_RazonSocial });
            }

            existente.Descripcion = item.Descripcion.Trim();
            existente.CUIT = item.CUIT.Trim();
            existente.EsCliente = item.EsCliente;
            existente.EsProveedor = item.EsProveedor;
            existente.EsTransportista = item.EsTransportista;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.RazonesSociales.FirstOrDefaultAsync(r => r.Id_RazonSocial == id && r.Activo);
            if (item == null) return NotFound();

            if (await TieneOrdenesVigentesAsync(id))
            {
                return BadRequest($"No se puede eliminar la razón social \"{item.Descripcion}\": tiene órdenes asociadas.");
            }

            if (await _context.Vehiculos.AnyAsync(v => v.Activo && v.Id_RazonSocial == id))
            {
                return BadRequest($"No se puede eliminar la razón social \"{item.Descripcion}\": tiene vehículos activos asociados.");
            }

            item.Activo = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}