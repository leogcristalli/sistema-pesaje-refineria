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
    [Permiso(PuntoMenu.Basculas, LecturaLibre = true)]
    public class BasculasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BasculasController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Bascula>>> Get()
        {
            return await _context.Basculas.Where(b => b.Activo).OrderBy(b => b.Id_Bascula).ToListAsync();
        }

        // Reglas de CU052 (crear) y CU053 (modificar).
        private async Task<string?> ValidarReglasAsync(Bascula item, int idActual)
        {
            item.Descripcion = item.Descripcion?.Trim() ?? "";
            item.Lote = item.Lote?.Trim() ?? "";
            item.Serie = item.Serie?.Trim() ?? "";
            item.CertificadoHabilitado = item.CertificadoHabilitado?.Trim() ?? "";
            item.IP = item.IP?.Trim() ?? "";

            // CU052 RN1: Fecha de vencimiento del certificado debe ser posterior a la actual
            if (item.VencimientoCertificado.Date <= Reloj.Hoy)
                return "La fecha de vencimiento del certificado debe ser posterior a la fecha actual.";

            // CU052 RN2: Formato IPv4 válido
            if (!IsValidIPv4(item.IP))
                return "La dirección IP debe tener un formato IPv4 válido (ej. 192.168.1.50).";

            // CU052 RN3: IP única entre básculas activas
            var existeIp = await _context.Basculas
                .AnyAsync(b => b.Activo && b.Id_Bascula != idActual && b.IP == item.IP);
            if (existeIp)
                return idActual == 0
                    ? $"Ya existe una báscula activa registrada con la dirección IP {item.IP}."
                    : $"Ya existe otra báscula activa registrada con la dirección IP {item.IP}.";

            // CU052 RN4 / CU053: la combinación de lote, serie y certificado habilitado debe ser única
            if (await ExisteCombinacionAsync(item, idActual))
                return idActual == 0
                    ? "Ya existe una báscula activa con la misma combinación de lote, serie y certificado habilitado."
                    : "Ya existe otra báscula activa con la misma combinación de lote, serie y certificado habilitado.";

            return null;
        }

        [HttpPost]
        public async Task<ActionResult<Bascula>> Post(Bascula item)
        {
            var error = await ValidarReglasAsync(item, 0);
            if (error != null) return BadRequest(error);

            item.Id_Bascula = 0;
            item.Activo = true;
            _context.Basculas.Add(item);
            await _context.SaveChangesAsync();
            return CreatedAtAction("Get", new { id = item.Id_Bascula }, item);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Bascula>> Get(int id)
        {
            var item = await _context.Basculas.FindAsync(id);
            if (item == null || !item.Activo) return NotFound();
            return item;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, Bascula item)
        {
            if (id != item.Id_Bascula) return BadRequest("El identificador de la báscula no coincide.");

            var existente = await _context.Basculas.FirstOrDefaultAsync(b => b.Id_Bascula == id && b.Activo);
            if (existente == null) return NotFound();

            var error = await ValidarReglasAsync(item, id);
            if (error != null) return BadRequest(error);

            // Si la báscula ya registró pesadas, se preservan sus datos identificatorios para no
            // alterar tickets ni reportes históricos; solo se permite renovar el certificado habilitado.
            var tienePesadas = await _context.Pesadas.AnyAsync(p => p.Id_Bascula == id);
            if (tienePesadas && (
                !string.Equals(item.Descripcion, existente.Descripcion, StringComparison.Ordinal)
                || !string.Equals(item.Lote, existente.Lote, StringComparison.Ordinal)
                || !string.Equals(item.Serie, existente.Serie, StringComparison.Ordinal)
                || !string.Equals(item.IP, existente.IP, StringComparison.Ordinal)))
            {
                return BadRequest($"La báscula \"{existente.Descripcion}\" tiene pesadas registradas: no puede modificarse su descripción, serie, lote ni IP (solo puede renovar el certificado).");
            }

            existente.Descripcion = item.Descripcion;
            existente.Lote = item.Lote;
            existente.Serie = item.Serie;
            existente.CertificadoHabilitado = item.CertificadoHabilitado;
            existente.VencimientoCertificado = item.VencimientoCertificado;
            existente.IP = item.IP;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Basculas.FirstOrDefaultAsync(b => b.Id_Bascula == id && b.Activo);
            if (item == null) return NotFound();

            if (await _context.Pesadas.AnyAsync(p => p.Id_Bascula == id))
                return BadRequest($"No se puede eliminar la báscula \"{item.Descripcion}\": tiene pesadas registradas.");

            // Baja lógica
            item.Activo = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private async Task<bool> ExisteCombinacionAsync(Bascula item, int idActual)
        {
            return await _context.Basculas.AnyAsync(b =>
                b.Activo &&
                b.Id_Bascula != idActual &&
                b.Lote == item.Lote &&
                b.Serie == item.Serie &&
                b.CertificadoHabilitado == item.CertificadoHabilitado);
        }

        private static bool IsValidIPv4(string? ipString)
        {
            if (string.IsNullOrWhiteSpace(ipString)) return false;
            var parts = ipString.Trim().Split('.');
            if (parts.Length != 4) return false;
            foreach (var part in parts)
            {
                if (!byte.TryParse(part, out _)) return false;
            }
            return true;
        }
    }
}