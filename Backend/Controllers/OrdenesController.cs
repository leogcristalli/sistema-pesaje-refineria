using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Models;
using Backend.Infrastructure;

namespace Backend.Controllers
{
    // Autorizaciones de Descarga (CU060-CU065) y Órdenes de Entrega (CU066-CU071).
    // Operan sobre t_Orden + t_OrdenDetalle (+ t_TanqueAlmacenamiento).
    // Las Órdenes de Transporte (t_OrdenTransporte) se asocian por separado en OrdenesTransporteController.
    [Route("api/[controller]")]
    [ApiController]
    [Permiso(PuntoMenu.AutorizacionesDescarga, PuntoMenu.OrdenesEntrega)]
    public class OrdenesController : ControllerBase
    {
        private readonly AppDbContext _context;

        // Ids fijos de sysdata (t_EstadoOrden, t_TipoOrden, t_UnidadMedida)
        private const byte EstadoOrdenBorrador = 1;        // creada sin OT asignada
        private const byte EstadoOrdenPlanificado = 4;     // tiene al menos una OT asociada
        private const byte EstadoOrdenAnulado = 5;
        private const byte TipoOrdenEntrega = 1;
        private const byte TipoOrdenDescarga = 2;
        private const decimal CantidadMaximaKg = 99_999_999.99m;
        private const byte UnidadKilos = 1;
        private const byte UnidadLitros = 3;
        private const int LargoMaximoMotivoAnulacion = 5000;

        public OrdenesController(AppDbContext context)
        {
            _context = context;
        }

        private bool PuedeOperar(byte tipoOrden) =>
            User.TienePunto(tipoOrden == TipoOrdenDescarga ? PuntoMenu.AutorizacionesDescarga : PuntoMenu.OrdenesEntrega);

        private static ObjectResult SinPermisoTipo(byte tipoOrden) =>
            Permisos.Prohibido(tipoOrden == TipoOrdenDescarga
                ? "No tiene permiso para operar autorizaciones de descarga."
                : "No tiene permiso para operar órdenes de entrega.");

        // GET: api/Ordenes?tipo=1|2
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> Get([FromQuery] byte? tipo = null)
        {
            if (tipo.HasValue && !PuedeOperar(tipo.Value))
                return SinPermisoTipo(tipo.Value);

            var query = _context.OrdenDetalles
                .AsNoTracking()
                .Include(d => d.Orden).ThenInclude(o => o!.EstadoOrden)
                .Include(d => d.Orden).ThenInclude(o => o!.Puesto)
                .Include(d => d.Producto)
                .Include(d => d.ClienteProveedor)
                .Include(d => d.TanquesAlmacenamiento)
                .AsQueryable();

            if (tipo.HasValue)
            {
                query = query.Where(d => d.Orden != null && d.Orden.Id_TipoOrden == tipo.Value);
            }
            else
            {
                var verDescargas = User.TienePunto(PuntoMenu.AutorizacionesDescarga);
                var verEntregas = User.TienePunto(PuntoMenu.OrdenesEntrega);
                query = query.Where(d => d.Orden != null &&
                    ((verDescargas && d.Orden.Id_TipoOrden == TipoOrdenDescarga) ||
                     (verEntregas && d.Orden.Id_TipoOrden == TipoOrdenEntrega)));
            }

            var detalles = await query
                .OrderByDescending(d => d.Orden!.FechaPlanificacion)
                .ThenByDescending(d => d.Id_OrdenDetalle)
                .ToListAsync();

            var idsDetalle = detalles.Select(d => d.Id_OrdenDetalle).ToList();
            var otsPorDetalle = await _context.OrdenTransportes
                .AsNoTracking()
                .Where(ot => idsDetalle.Contains(ot.Id_OrdenDetalle) && ot.Activo)
                .GroupBy(ot => ot.Id_OrdenDetalle)
                .Select(g => new { Id = g.Key, Cantidad = g.Count() })
                .ToDictionaryAsync(x => x.Id, x => x.Cantidad);

            var tienePesadasPorDetalle = await _context.Planificaciones
                .AsNoTracking()
                .Where(p => idsDetalle.Contains(p.OrdenTransporte!.Id_OrdenDetalle)
                    && _context.Pesadas.Any(pe => pe.Id_Planificacion == p.Id_Planificacion))
                .Select(p => p.OrdenTransporte!.Id_OrdenDetalle)
                .Distinct()
                .ToHashSetAsync();

            return Ok(detalles.Select(d => Proyectar(
                d,
                otsPorDetalle.GetValueOrDefault(d.Id_OrdenDetalle, 0),
                tienePesadasPorDetalle.Contains(d.Id_OrdenDetalle))));
        }

        // GET: api/Ordenes/disponibles?incluirDetalle=5
        // Órdenes abiertas (Descarga o Entrega) sin Orden de Transporte asociada (relación 1 a 1).
        // Al editar una OT existente se pasa incluirDetalle para conservar la orden ya asignada.
        [HttpGet("disponibles")]
        [Permiso(PuntoMenu.OrdenesTransporte, PuntoMenu.AutorizacionesDescarga, PuntoMenu.OrdenesEntrega)]
        public async Task<ActionResult<IEnumerable<object>>> GetDisponibles([FromQuery] long? incluirDetalle = null)
        {
            var detalles = await _context.OrdenDetalles
                .AsNoTracking()
                .Include(d => d.Orden).ThenInclude(o => o!.Puesto)
                .Include(d => d.Producto)
                .Include(d => d.ClienteProveedor)
                .Include(d => d.TanquesAlmacenamiento)
                .Where(d => d.Activo && d.Orden != null && d.Orden.Activo && d.Orden.FechaCierre == null
                    && (d.Id_OrdenDetalle == incluirDetalle
                        || !_context.OrdenTransportes.Any(ot => ot.Id_OrdenDetalle == d.Id_OrdenDetalle)))
                .OrderBy(d => d.Orden!.FechaPlanificacion)
                .ThenBy(d => d.Id_OrdenDetalle)
                .ToListAsync();

            return Ok(detalles.Select(d => Proyectar(d, 0, false)));
        }

        // GET: api/Ordenes/5
        [HttpGet("{idDetalle:long}")]
        public async Task<ActionResult<object>> GetById(long idDetalle)
        {
            var detalle = await _context.OrdenDetalles
                .AsNoTracking()
                .Include(d => d.Orden).ThenInclude(o => o!.EstadoOrden)
                .Include(d => d.Orden).ThenInclude(o => o!.Puesto)
                .Include(d => d.Producto)
                .Include(d => d.ClienteProveedor)
                .Include(d => d.TanquesAlmacenamiento)
                .FirstOrDefaultAsync(d => d.Id_OrdenDetalle == idDetalle);

            if (detalle?.Orden == null) return NotFound();
            if (!PuedeOperar(detalle.Orden.Id_TipoOrden)) return SinPermisoTipo(detalle.Orden.Id_TipoOrden);

            var ots = await _context.OrdenTransportes.CountAsync(ot => ot.Id_OrdenDetalle == idDetalle && ot.Activo);
            var tienePesadas = await TienePesadasAsync(idDetalle);

            return Ok(Proyectar(detalle, ots, tienePesadas));
        }

        private static object Proyectar(OrdenDetalle d, int cantidadOTs, bool tienePesadas) => new
        {
            d.Id_OrdenDetalle,
            d.Id_Orden,
            d.NroRemito,
            d.Peso,
            d.Id_Producto,
            d.Id_RazonSocialClienteProveedor,
            d.Activo,
            d.Producto,
            d.ClienteProveedor,
            d.Orden,
            d.TanquesAlmacenamiento,
            CantidadOTs = cantidadOTs,
            TienePesadas = tienePesadas
        };

        private Task<bool> TienePesadasAsync(long idOrdenDetalle) =>
            _context.Planificaciones.AnyAsync(p =>
                p.OrdenTransporte!.Id_OrdenDetalle == idOrdenDetalle
                && _context.Pesadas.Any(pe => pe.Id_Planificacion == p.Id_Planificacion));

        private async Task<string?> ValidarAsync(OrdenComercialDto dto, byte tipoOrden, long? idOrdenDetalleActual = null)
        {
            var esDescarga = tipoOrden == TipoOrdenDescarga;

            if (dto.Cantidad <= 0)
                return "La cantidad debe ser mayor a cero.";
            if (dto.Cantidad != decimal.Round(dto.Cantidad, 2))
                return "La cantidad admite como máximo dos decimales.";
            if (dto.Cantidad > CantidadMaximaKg)
                return $"La cantidad no puede superar {CantidadMaximaKg:N2} kg.";
            if (dto.NroRemito <= 0)
                return "El número de remito debe ser mayor a cero.";
            if (idOrdenDetalleActual == null && dto.Fecha.Date < Reloj.Hoy)
                return "La fecha planificada no puede ser anterior a hoy.";

            if (await _context.OrdenDetalles.AnyAsync(d =>
                d.Activo && d.Orden!.Activo && d.NroRemito == dto.NroRemito && d.Id_OrdenDetalle != idOrdenDetalleActual))
                return $"Ya existe una orden activa con el número de remito {dto.NroRemito}.";

            if (!await _context.Puestos.AnyAsync(p => p.Id_PuestoExpedicionRecepcion == dto.Id_PuestoExpedicionRecepcion && p.Activo))
                return esDescarga
                    ? "Seleccione un centro de recepción existente y activo."
                    : "Seleccione un puesto de expedición existente y activo.";

            if (!await _context.Productos.AnyAsync(p => p.Id_Producto == dto.Id_Producto && p.Activo))
                return "El producto no existe o está dado de baja.";

            if (!await _context.RazonesSociales.AnyAsync(r => r.Id_RazonSocial == dto.Id_RazonSocialCliente && r.Activo))
                return esDescarga ? "El proveedor no existe o está dado de baja." : "El cliente no existe o está dado de baja.";

            if (esDescarga && (dto.Id_Tanque ?? 0) <= 0)
                return "Una autorización de descarga requiere el tanque de destino.";

            return null;
        }

        private async Task<string?> VincularTanqueAsync(long idDetalle, int? idTanque, int idProducto, decimal cantidadKg, bool esDescarga)
        {
            if (idTanque is null or <= 0) return null;

            var tanque = await _context.Tanques.FindAsync(idTanque.Value);
            if (tanque == null || !tanque.Activo)
                return "El tanque seleccionado no existe o no está activo.";

            var producto = await _context.Productos.FindAsync(idProducto);
            if (producto == null || producto.Densidad <= 0)
                return "El producto no tiene una densidad válida para calcular el volumen.";

            var litros = Math.Round(cantidadKg / producto.Densidad, 2);
            if (esDescarga)
            {
                var disponible = tanque.VolumenMaximo - tanque.VolumenOcupado;
                if (litros > disponible)
                    return $"Capacidad insuficiente en el tanque {tanque.Codigo}: disponible {disponible:N2} L, requerido {litros:N2} L ({cantidadKg:N2} kg).";
                tanque.VolumenOcupado += litros;
            }
            else
            {
                // Orden de entrega: sale producto del tanque, no se puede despachar más de lo que hay.
                // El volumen se reserva al crear la orden (igual que la descarga) y se devuelve
                // si la orden se modifica, se cancela o se elimina.
                if (litros > tanque.VolumenOcupado)
                    return $"Existencias insuficientes en el tanque {tanque.Codigo}: hay {tanque.VolumenOcupado:N2} L, requerido {litros:N2} L ({cantidadKg:N2} kg).";
                tanque.VolumenOcupado -= litros;
            }

            _context.TanqueAlmacenamientos.Add(new TanqueAlmacenamiento
            {
                Id_OrdenDetalle = idDetalle,
                Id_Tanque = idTanque.Value,
                Volumen = litros,
                Activo = true
            });
            return null;
        }

        private async Task LiberarTanqueAsync(OrdenDetalle? detalle)
        {
            if (detalle?.Orden == null || !detalle.Orden.Activo)
                return;

            var esDescarga = detalle.Orden.Id_TipoOrden == TipoOrdenDescarga;

            var vinculos = await _context.TanqueAlmacenamientos
                .Where(ta => ta.Id_OrdenDetalle == detalle.Id_OrdenDetalle)
                .ToListAsync();

            foreach (var vinculo in vinculos)
            {
                var tanque = await _context.Tanques.FindAsync(vinculo.Id_Tanque);
                if (tanque == null) continue;

                tanque.VolumenOcupado = esDescarga
                    ? Math.Max(0, tanque.VolumenOcupado - vinculo.Volumen)                          // la descarga ocupaba lugar
                    : Math.Min(tanque.VolumenMaximo, tanque.VolumenOcupado + vinculo.Volumen);      // la entrega descontaba existencias
            }
        }

        // POST: api/Ordenes  (CU061 / CU067)
        [HttpPost]
        public async Task<ActionResult<object>> Post(OrdenComercialDto dto)
        {
            var tipoOrden = dto.Id_TipoOrden == TipoOrdenDescarga ? TipoOrdenDescarga : TipoOrdenEntrega;
            if (!PuedeOperar(tipoOrden)) return SinPermisoTipo(tipoOrden);

            var error = await ValidarAsync(dto, tipoOrden);
            if (error != null) return BadRequest(error);

            using var transaction = await _context.Database.BeginTransactionAsync();

            var orden = new Orden
            {
                Id_EstadoOrden = EstadoOrdenBorrador,
                Id_TipoOrden = tipoOrden,
                Id_PuestoExpedicionRecepcion = dto.Id_PuestoExpedicionRecepcion,
                FechaPlanificacion = dto.Fecha,
                Activo = true
            };
            _context.Ordenes.Add(orden);
            await _context.SaveChangesAsync();

            var detalle = new OrdenDetalle
            {
                Id_Orden = orden.Id_Orden,
                Id_Producto = dto.Id_Producto,
                Id_RazonSocialClienteProveedor = dto.Id_RazonSocialCliente,
                NroRemito = dto.NroRemito,
                Peso = dto.Cantidad,
                Id_UnidadMedidaPeso = UnidadKilos,
                Volumen = 0,
                Id_UnidadMedidaVolumen = UnidadLitros,
                EsMovimientoInterno = false,
                Activo = true
            };
            _context.OrdenDetalles.Add(detalle);
            await _context.SaveChangesAsync();

            error = await VincularTanqueAsync(detalle.Id_OrdenDetalle, dto.Id_Tanque, dto.Id_Producto, dto.Cantidad, tipoOrden == TipoOrdenDescarga);
            if (error != null)
            {
                await transaction.RollbackAsync();
                return BadRequest(error);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(GetById), new { idDetalle = detalle.Id_OrdenDetalle }, Proyectar(detalle, 0, false));
        }

        // PUT: api/Ordenes/5  (CU063 / CU069)
        [HttpPut("{idDetalle:long}")]
        public async Task<IActionResult> Put(long idDetalle, OrdenComercialDto dto)
        {
            var detalle = await _context.OrdenDetalles
                .Include(d => d.Orden)
                .FirstOrDefaultAsync(d => d.Id_OrdenDetalle == idDetalle);
            var orden = detalle?.Orden;
            if (detalle == null || orden == null) return NotFound();

            var tipoOrden = orden.Id_TipoOrden;
            if (!PuedeOperar(tipoOrden)) return SinPermisoTipo(tipoOrden);

            if (orden.FechaCierre != null)
                return BadRequest("La orden ya fue cerrada con sus pesadas y no puede modificarse.");
            if (!orden.Activo || !detalle.Activo)
                return BadRequest("La orden está anulada y no puede modificarse.");

            // Una Orden de Entrega planificada ya no puede modificarse.
            if (tipoOrden == TipoOrdenEntrega &&
                orden.Id_EstadoOrden == EstadoOrdenPlanificado)
            {
                return BadRequest(
                    "La Orden de Entrega ya está planificada y no puede modificarse.");
            }

            if (await TienePesadasAsync(idDetalle))
                return BadRequest("La orden ya tiene pesadas registradas y no puede modificarse.");

            var error = await ValidarAsync(dto, tipoOrden, idDetalle);
            if (error != null) return BadRequest(error);

            // Si la orden ya tiene OT, la nueva cantidad tiene que seguir entrando en el vehículo asignado;
            // si no, el pesaje quedaría trabado (bruto > peso máximo o neto fuera de tolerancia).
            var vehiculosAsignados = await _context.OrdenTransportes
                .Where(ot => ot.Id_OrdenDetalle == idDetalle && ot.Activo)
                .Select(ot => new { ot.Vehiculo!.PatenteChasis, ot.Vehiculo.PesoMaximo, ot.Vehiculo.PesoSinCargas })
                .ToListAsync();
            foreach (var v in vehiculosAsignados)
            {
                var capacidadUtil = v.PesoMaximo - v.PesoSinCargas;
                if (dto.Cantidad > capacidadUtil)
                    return BadRequest($"La cantidad ({dto.Cantidad:N2} kg) supera la capacidad útil del vehículo {v.PatenteChasis} asignado a la Orden de Transporte: " +
                                      $"{capacidadUtil:N2} kg. Modifique antes la Orden de Transporte o reduzca la cantidad.");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            await LiberarTanqueAsync(detalle);
            _context.TanqueAlmacenamientos.RemoveRange(
                await _context.TanqueAlmacenamientos.Where(ta => ta.Id_OrdenDetalle == idDetalle).ToListAsync());

            orden.Id_PuestoExpedicionRecepcion = dto.Id_PuestoExpedicionRecepcion;
            orden.FechaPlanificacion = dto.Fecha;

            detalle.Id_Producto = dto.Id_Producto;
            detalle.Id_RazonSocialClienteProveedor = dto.Id_RazonSocialCliente;
            detalle.NroRemito = dto.NroRemito;
            detalle.Peso = dto.Cantidad;

            // Si tiene una planificación abierta sin pesadas, se mantiene alineado el peso planificado
            var planificaciones = await _context.Planificaciones
                .Where(p => p.OrdenTransporte!.Id_OrdenDetalle == idDetalle)
                .ToListAsync();
            if (planificaciones.Count == 1)
            {
                planificaciones[0].CantidadPlanificada = dto.Cantidad;
                planificaciones[0].CantidadKG = dto.Cantidad;
            }

            error = await VincularTanqueAsync(idDetalle, dto.Id_Tanque, dto.Id_Producto, dto.Cantidad, tipoOrden == TipoOrdenDescarga);
            if (error != null)
            {
                await transaction.RollbackAsync();
                return BadRequest(error);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return NoContent();
        }

        // PATCH: api/Ordenes/5/cancelar  (CU064 / CU070)
        [HttpPatch("{idDetalle:long}/cancelar")]
        public async Task<IActionResult> Cancelar(long idDetalle, [FromBody] CancelarOrdenDto dto)
        {
            var detalle = await _context.OrdenDetalles
                .Include(d => d.Orden)
                .FirstOrDefaultAsync(d => d.Id_OrdenDetalle == idDetalle);
            var orden = detalle?.Orden;
            if (detalle == null || orden == null) return NotFound();

            if (!PuedeOperar(orden.Id_TipoOrden)) return SinPermisoTipo(orden.Id_TipoOrden);

            if (orden.FechaCierre != null)
                return BadRequest("La orden ya fue cerrada con sus pesadas y no puede cancelarse.");
            if (!orden.Activo || !detalle.Activo)
                return BadRequest("La orden ya está cancelada.");

            var motivo = dto.Motivo?.Trim() ?? "";
            if (motivo.Length == 0)
                return BadRequest("Indique el motivo de la cancelación.");
            if (motivo.Length > LargoMaximoMotivoAnulacion)
                return BadRequest($"El motivo de la cancelación admite hasta {LargoMaximoMotivoAnulacion} caracteres.");

            await LiberarTanqueAsync(detalle);

            orden.Activo = false;
            orden.Id_EstadoOrden = EstadoOrdenAnulado;
            orden.FechaAnulacion = Reloj.Ahora;
            orden.MotivoAnulacion = motivo;
            detalle.Activo = false;

            var ots = await _context.OrdenTransportes
                .Where(ot => ot.Id_OrdenDetalle == idDetalle && ot.Activo)
                .ToListAsync();
            foreach (var ot in ots)
                ot.Activo = false;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Orden cancelada." });
        }

        // DELETE: api/Ordenes/5  (CU065 / CU071)
        [HttpDelete("{idDetalle:long}")]
        public async Task<IActionResult> Delete(long idDetalle)
        {
            var detalle = await _context.OrdenDetalles
                .Include(d => d.Orden)
                .FirstOrDefaultAsync(d => d.Id_OrdenDetalle == idDetalle);
            if (detalle?.Orden == null) return NotFound();

            if (!PuedeOperar(detalle.Orden.Id_TipoOrden)) return SinPermisoTipo(detalle.Orden.Id_TipoOrden);

            if (await _context.OrdenTransportes.AnyAsync(ot => ot.Id_OrdenDetalle == idDetalle))
                return BadRequest("No se puede eliminar la orden porque tiene órdenes de transporte asociadas.");

            using var transaction = await _context.Database.BeginTransactionAsync();

            await LiberarTanqueAsync(detalle);
            var vinculos = await _context.TanqueAlmacenamientos
                .Where(ta => ta.Id_OrdenDetalle == idDetalle)
                .ToListAsync();
            _context.TanqueAlmacenamientos.RemoveRange(vinculos);

            _context.OrdenDetalles.Remove(detalle);
            _context.Ordenes.Remove(detalle.Orden);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return NoContent();
        }
    }

    public class OrdenComercialDto
    {
        public byte Id_TipoOrden { get; set; }
        public int Id_PuestoExpedicionRecepcion { get; set; }
        public int Id_Producto { get; set; }
        public int Id_RazonSocialCliente { get; set; }
        public long NroRemito { get; set; }
        public decimal Cantidad { get; set; }
        public DateTime Fecha { get; set; }
        public int? Id_Tanque { get; set; }
    }
}