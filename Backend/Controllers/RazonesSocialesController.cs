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

        // RN01: el CUIT tiene 11 dígitos (se admiten los guiones de formato) y es único entre las razones sociales activas.
        private async Task<string?> ValidarCuitAsync(string? cuit, int idActual)
        {
            var valor = (cuit ?? "").Trim();
            var digitos = new string(valor.Where(char.IsDigit).ToArray());
            if (digitos.Length != 11)
                return "El CUIT debe tener 11 dígitos.";

            var duplicado = await _context.RazonesSociales.AnyAsync(r =>
                r.Activo && r.Id_RazonSocial != idActual && r.CUIT.Replace("-", "") == digitos);
            if (duplicado)
                return $"Ya existe una razón social activa con el CUIT {valor}.";

            return null;
        }

        [HttpPost]
        public async Task<ActionResult<RazonSocial>> Post(RazonSocial item)
        {
            item.Id_RazonSocial = 0;
            item.Descripcion = item.Descripcion.Trim();
            item.CUIT = item.CUIT.Trim();
            item.Activo = true;

            var error = await ValidarCuitAsync(item.CUIT, 0);
            if (error != null) return BadRequest(error);

            _context.RazonesSociales.Add(item);
            await _context.SaveChangesAsync();
            return CreatedAtAction("Get", new { id = item.Id_RazonSocial }, item);
        }

        private async Task<bool> TieneOrdenesAsync(int id) =>
            await _context.OrdenDetalles.AnyAsync(od => od.Id_RazonSocialClienteProveedor == id)
            || await _context.OrdenTransportes.AnyAsync(ot => ot.Id_RazonSocialTransportista == id);

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, RazonSocial item)
        {
            if (id != item.Id_RazonSocial) return BadRequest("El identificador de la razón social no coincide.");

            var existente = await _context.RazonesSociales.FirstOrDefaultAsync(r => r.Id_RazonSocial == id && r.Activo);
            if (existente == null) return NotFound();

            if (await TieneOrdenesAsync(id))
            {
                return BadRequest($"No se puede modificar la razón social \"{existente.Descripcion}\": tiene órdenes asociadas.");
            }

            if (!item.EsTransportista && await _context.Vehiculos.AnyAsync(v => v.Activo && v.Id_RazonSocial == id))
            {
                return BadRequest($"No se puede quitar el rol de transportista a \"{existente.Descripcion}\": tiene vehículos activos asociados.");
            }

            var errorCuit = await ValidarCuitAsync(item.CUIT, id);
            if (errorCuit != null) return BadRequest(errorCuit);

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

            if (await TieneOrdenesAsync(id))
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