using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Models;
using Backend.Infrastructure;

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
            return await _context.Conductores
                .Where(c => c.Activo)
                .OrderBy(c => c.Id_Conductor)
                .ToListAsync();
        }

        // El tipo de documento tiene que existir y estar activo.
        private Task<bool> TipoDocumentoValidoAsync(byte idTipo) =>
            _context.TiposDocumentoIdentidad.AnyAsync(t =>
                t.Id_TipoDocumentoIdentidad == idTipo && t.Activo);

        // CU016-RN03 / CU018-RN03: el formato del número debe corresponder al tipo de documento.
        private async Task<string?> FormatoDocumentoInvalidoAsync(byte idTipo, string nroDocumento)
        {
            var tipo = await _context.TiposDocumentoIdentidad.AsNoTracking().FirstOrDefaultAsync(t =>
                t.Id_TipoDocumentoIdentidad == idTipo && t.Activo);
            return tipo == null ? TipoDocumentoInvalido : FormatoDocumento.Validar(tipo.Descripcion, nroDocumento);
        }

        // Comprueba que el número de documento no esté registrado en otro conductor.
        private async Task<bool> DocumentoDuplicadoAsync(string nroDocumento, int? idExcluir = null)
        {
            // Sólo cuentan los activos: las filas dadas de baja (incluidas las versiones
            // anteriores que quedan por una modificación con historial) no bloquean el documento.
            var consulta = _context.Conductores
                .Where(c => c.Activo && c.NroDocumento == nroDocumento);

            if (idExcluir.HasValue)
                consulta = consulta.Where(c => c.Id_Conductor != idExcluir.Value);

            return await consulta.AnyAsync();
        }

        private const string TipoDocumentoInvalido =
            "El tipo de documento no existe o no está activo.";

        private const string DocumentoDuplicado =
            "Ya existe un conductor registrado con ese número de documento.";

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

            var errorFormato = await FormatoDocumentoInvalidoAsync(conductor.Id_TipoDocumento, conductor.NroDocumento);
            if (errorFormato != null)
                return BadRequest(errorFormato);

            if (await DocumentoDuplicadoAsync(conductor.NroDocumento))
                return Conflict(DocumentoDuplicado);

            _context.Conductores.Add(conductor);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetConductor",
                new { id = conductor.Id_Conductor }, conductor);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Conductor>> GetConductor(int id)
        {
            var item = await _context.Conductores.FindAsync(id);

            if (item == null || !item.Activo)
                return NotFound();

            return item;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutConductor(int id, Conductor conductor)
        {
            if (id != conductor.Id_Conductor)
                return BadRequest("El identificador del conductor no coincide.");

            var existente = await _context.Conductores
                .FirstOrDefaultAsync(c => c.Id_Conductor == id && c.Activo);

            if (existente == null)
                return NotFound();

            // Con OT vigentes no se puede modificar.
            if (await _context.Vigentes().AnyAsync(ot => ot.Id_Conductor == id))
                return BadRequest($"No se puede modificar el conductor \"{existente.Apellido}, {existente.Nombre}\": tiene órdenes de transporte vigentes (planificadas, replanificadas o en ejecución).");

            // Con OT cerradas o anuladas se modifica "por copia": la fila original queda
            // intacta (dada de baja) para que el historial conserve los datos de entonces.
            var tieneHistorial = await _context.OrdenTransportes.AnyAsync(ot => ot.Id_Conductor == id);

            if (!await TipoDocumentoValidoAsync(conductor.Id_TipoDocumento))
                return BadRequest(TipoDocumentoInvalido);

            var nroDocumento = conductor.NroDocumento.Trim();

            var errorFormato = await FormatoDocumentoInvalidoAsync(conductor.Id_TipoDocumento, nroDocumento);
            if (errorFormato != null)
                return BadRequest(errorFormato);

            if (await DocumentoDuplicadoAsync(nroDocumento, id))
                return Conflict(DocumentoDuplicado);

            if (tieneHistorial)
            {
                var nuevo = new Conductor
                {
                    Apellido = conductor.Apellido.Trim(),
                    Nombre = conductor.Nombre.Trim(),
                    Id_TipoDocumento = conductor.Id_TipoDocumento,
                    NroDocumento = nroDocumento,
                    Activo = true
                };
                existente.Activo = false;
                _context.Conductores.Add(nuevo);
                await _context.SaveChangesAsync();

                // Por copia, el conductor pasa a tener un id nuevo.
                return Ok(new { id_Conductor = nuevo.Id_Conductor });
            }

            existente.Apellido = conductor.Apellido.Trim();
            existente.Nombre = conductor.Nombre.Trim();
            existente.Id_TipoDocumento = conductor.Id_TipoDocumento;
            existente.NroDocumento = nroDocumento;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteConductor(int id)
        {
            var conductor = await _context.Conductores
                .FirstOrDefaultAsync(c => c.Id_Conductor == id && c.Activo);

            if (conductor == null)
                return NotFound();

            // Sólo bloquean las OT vigentes; con OT cerradas o anuladas la baja lógica es válida.
            if (await _context.Vigentes().AnyAsync(ot => ot.Id_Conductor == id))
                return BadRequest($"No se puede eliminar el conductor \"{conductor.Apellido}, {conductor.Nombre}\": tiene órdenes de transporte vigentes (planificadas, replanificadas o en ejecución).");

            conductor.Activo = false;
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}