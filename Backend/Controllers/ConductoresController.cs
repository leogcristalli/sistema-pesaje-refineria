using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Models;

namespace Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Permiso(PuntoMenu.Conductores, LecturaLibre = true)]
    public class ConductoresController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ConductoresController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Conductor>>> GetConductores()
        {
            return await _context.Conductores.Where(c => c.Activo).OrderBy(c => c.Id_Conductor).ToListAsync();
        }

        // El tipo de documento tiene que existir y estar activo (t_TipoDocumentoIdentidad).
        private Task<bool> TipoDocumentoValidoAsync(byte idTipo) =>
            _context.TiposDocumentoIdentidad.AnyAsync(t => t.Id_TipoDocumentoIdentidad == idTipo && t.Activo);

        private const string TipoDocumentoInvalido = "El tipo de documento no existe o no está activo.";

        [HttpPost]
        public async Task<ActionResult<Conductor>> PostConductor(Conductor conductor)
        {
            if (!await TipoDocumentoValidoAsync(conductor.Id_TipoDocumento))
                return BadRequest(TipoDocumentoInvalido);

            conductor.Id_Conductor = 0;
            conductor.Apellido = conductor.Apellido.Trim();
            conductor.Nombre = conductor.Nombre.Trim();
            conductor.NroDocumento = conductor.NroDocumento.Trim();
            conductor.Activo = true;

            _context.Conductores.Add(conductor);
            await _context.SaveChangesAsync();
            return CreatedAtAction("GetConductor", new { id = conductor.Id_Conductor }, conductor);
        }
        [HttpGet("{id}")]
        public async Task<ActionResult<Conductor>> GetConductor(int id)
        {
            var item = await _context.Conductores.FindAsync(id);
            if (item == null || !item.Activo) return NotFound();
            return item;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutConductor(int id, Conductor conductor)
        {
            if (id != conductor.Id_Conductor)
            {
                return BadRequest("El identificador del conductor no coincide.");
            }

            var existente = await _context.Conductores.FirstOrDefaultAsync(c => c.Id_Conductor == id && c.Activo);
            if (existente == null)
            {
                return NotFound();
            }

            // Un conductor asignado a órdenes de transporte no puede modificarse: se alteraría el historial y los tickets.
            if (await _context.OrdenTransportes.AnyAsync(ot => ot.Id_Conductor == id))
                return BadRequest($"No se puede modificar el conductor \"{existente.Apellido}, {existente.Nombre}\": tiene órdenes de transporte asociadas.");

            if (!await TipoDocumentoValidoAsync(conductor.Id_TipoDocumento))
                return BadRequest(TipoDocumentoInvalido);

            existente.Apellido = conductor.Apellido.Trim();
            existente.Nombre = conductor.Nombre.Trim();
            existente.Id_TipoDocumento = conductor.Id_TipoDocumento;
            existente.NroDocumento = conductor.NroDocumento.Trim();

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteConductor(int id)
        {
            var conductor = await _context.Conductores.FirstOrDefaultAsync(c => c.Id_Conductor == id && c.Activo);
            if (conductor == null)
            {
                return NotFound();
            }

            if (await _context.OrdenTransportes.AnyAsync(ot => ot.Id_Conductor == id))
                return BadRequest($"No se puede eliminar el conductor \"{conductor.Apellido}, {conductor.Nombre}\": tiene órdenes de transporte asociadas.");

            conductor.Activo = false;
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
