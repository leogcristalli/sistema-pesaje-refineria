using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Models;

namespace Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Permiso(PuntoMenu.Productos, LecturaLibre = true)]
    public class ProductosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProductosController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Producto>>> GetProductos()
        {
            return await _context.Productos.Where(p => p.Activo).OrderBy(p => p.Id_Producto).ToListAsync();
        }

        // La descripción no se repite entre los productos activos.
        private async Task<string?> ValidarDescripcionUnicaAsync(string descripcion, int idActual)
        {
            var repetida = await _context.Productos.AnyAsync(p =>
                p.Activo && p.Id_Producto != idActual && p.Descripcion == descripcion);

            return repetida
                ? $"Ya existe un producto activo con la descripción \"{descripcion}\"."
                : null;
        }

        [HttpPost]
        public async Task<ActionResult<Producto>> PostProducto(Producto producto)
        {
            if (!await _context.UnidadesMedida.AnyAsync(u => u.Id_UnidadMedida == producto.Id_UnidadMedida && u.Activo))
                return BadRequest("La unidad de medida no existe o no está activa.");

            var errorDescripcion = await ValidarDescripcionUnicaAsync((producto.Descripcion ?? "").Trim(), 0);
            if (errorDescripcion != null)
                return BadRequest(errorDescripcion);

            producto.Id_Producto = 0;
            producto.Descripcion = producto.Descripcion.Trim();
            producto.Activo = true;

            _context.Productos.Add(producto);
            await _context.SaveChangesAsync();
            return CreatedAtAction("GetProducto", new { id = producto.Id_Producto }, producto);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Producto>> GetProducto(int id)
        {
            var producto = await _context.Productos.FindAsync(id);

            if (producto == null || !producto.Activo)
            {
                return NotFound();
            }

            return producto;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutProducto(int id, Producto producto)
        {
            if (id != producto.Id_Producto)
            {
                return BadRequest("El identificador del producto no coincide.");
            }

            var existente = await _context.Productos.FirstOrDefaultAsync(p => p.Id_Producto == id && p.Activo);
            if (existente == null)
            {
                return NotFound();
            }

            // Un producto usado en órdenes no puede modificarse: densidad, tolerancia y nombre afectan reservas, pesadas y reportes.
            if (await _context.OrdenDetalles.AnyAsync(od => od.Id_Producto == id))
                return BadRequest($"No se puede modificar el producto \"{existente.Descripcion}\": tiene órdenes asociadas.");

            if (!await _context.UnidadesMedida.AnyAsync(u => u.Id_UnidadMedida == producto.Id_UnidadMedida && u.Activo))
                return BadRequest("La unidad de medida no existe o no está activa.");

            var errorDescripcion = await ValidarDescripcionUnicaAsync((producto.Descripcion ?? "").Trim(), id);
            if (errorDescripcion != null)
                return BadRequest(errorDescripcion);

            existente.Descripcion = producto.Descripcion.Trim();
            existente.Densidad = producto.Densidad;
            existente.Id_UnidadMedida = producto.Id_UnidadMedida;
            existente.ToleranciaPorc = producto.ToleranciaPorc;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProducto(int id)
        {
            var producto = await _context.Productos.FirstOrDefaultAsync(p => p.Id_Producto == id && p.Activo);
            if (producto == null)
            {
                return NotFound();
            }

            if (await _context.OrdenDetalles.AnyAsync(od => od.Id_Producto == id))
                return BadRequest($"No se puede eliminar el producto \"{producto.Descripcion}\": tiene órdenes asociadas.");

            producto.Activo = false;
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}