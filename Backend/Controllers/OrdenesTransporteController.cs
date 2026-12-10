using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Models;
using Backend.Infrastructure;

namespace Backend.Controllers
{
    // Órdenes de Transporte (CU072-CU076): vincula vehículo, conductor y transportista
    // a una Autorización de Descarga u Orden de Entrega existente (t_OrdenDetalle).
    //
    // Ciclo de estados:
    //   alta          -> orden Planificado (4), OT Planificado (2)
    //   replanificar  -> OT Replanificado (4) (nueva fecha + motivo)
    //   1.ª pesada    -> OT Ejecución (3)                     (PesadasController)
    //   2.ª pesada    -> orden Definitivo (2), OT Ejecutado (5) (PesadasController)
    [Route("api/[controller]")]
    [ApiController]
    [Permiso(PuntoMenu.OrdenesTransporte)]
    public class OrdenesTransporteController : ControllerBase
    {
        private readonly AppDbContext _context;

        private const byte EstadoOrdenBorrador = 1;        // t_EstadoOrden
        private const byte EstadoOrdenPlanificado = 4;
        private const byte EstadoOtPlanificado = 2;        // t_EstadoOrdenTransporte
        private const byte EstadoOtEnEjecucion = 3;
        private const byte EstadoOtReplanificado = 4;
        private const decimal CantidadMaximaKg = 99_999_999.99m;
        private const byte UnidadKilos = 1;                // t_UnidadMedida
        private const int LargoMaximoMotivoReplanificacion = 500;

        public OrdenesTransporteController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/OrdenesTransporte
        [HttpGet]
        public async Task<ActionResult<IEnumerable<OrdenTransporte>>> Get()
        {
            return await _context.OrdenTransportes
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.Producto)
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.ClienteProveedor)
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.Orden).ThenInclude(o => o!.EstadoOrden)
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.Orden).ThenInclude(o => o!.Puesto)
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.TanquesAlmacenamiento)
                .Include(ot => ot.EstadoOrdenTransporte)
                .Include(ot => ot.Vehiculo)
                .Include(ot => ot.Conductor)
                .Include(ot => ot.RazonSocialTransportista)
                .OrderByDescending(ot => ot.Id_OrdenTransporte)
                .ToListAsync();
        }

        // CU077: OT asignada al vehículo que está en la báscula.
        [HttpGet("ByPatente/{patente}")]
        [Permiso(PuntoMenu.Pesadas)]
        public async Task<ActionResult<OrdenTransporte>> GetByPatente(string patente)
        {
            var buscada = patente.Trim();
            var pendientes = _context.PendientesDePesaje();

            var item = await _context.OrdenTransportes
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.Producto)
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.Orden)
                .Include(ot => ot.Vehiculo)
                .Include(ot => ot.Conductor)
                .Include(ot => ot.RazonSocialTransportista)
                .Where(ot => ot.Vehiculo!.PatenteChasis == buscada
                    && pendientes.Any(p => p.Id_OrdenTransporte == ot.Id_OrdenTransporte))
                .OrderByDescending(ot => ot.Id_EstadoOrdenTransporte == EstadoOtEnEjecucion)
                .ThenBy(ot => ot.FechaPlanificacion)
                .ThenBy(ot => ot.Id_OrdenTransporte)
                .FirstOrDefaultAsync();

            if (item == null)
                return NotFound($"El vehículo {buscada.ToUpperInvariant()} no tiene órdenes de transporte pendientes de pesaje.");

            return item;
        }

        [HttpGet("{id:long}")]
        [Permiso(PuntoMenu.Pesadas, PuntoMenu.OrdenesTransporte, PuntoMenu.AutorizacionesDescarga, PuntoMenu.OrdenesEntrega)]
        public async Task<ActionResult<OrdenTransporte>> Get(long id)
        {
            var item = await _context.OrdenTransportes
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.Producto)
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.ClienteProveedor)
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.Orden).ThenInclude(o => o!.Puesto)
                .Include(ot => ot.OrdenDetalle).ThenInclude(od => od!.TanquesAlmacenamiento)
                .Include(ot => ot.Vehiculo)
                .Include(ot => ot.Conductor)
                .Include(ot => ot.RazonSocialTransportista)
                .FirstOrDefaultAsync(ot => ot.Id_OrdenTransporte == id);
            if (item == null) return NotFound();
            return item;
        }

        private async Task<(string? error, OrdenDetalle? detalle, decimal cantidad)> ValidarAsync(OrdenTransporteCreationDto dto, bool esAlta, long? idOtActual = null)
        {
            var detalle = await _context.OrdenDetalles
                .Include(d => d.Orden)
                .FirstOrDefaultAsync(d => d.Id_OrdenDetalle == dto.Id_OrdenDetalle);

            if (detalle?.Orden == null || !detalle.Activo || !detalle.Orden.Activo || detalle.Orden.FechaCierre != null)
                return ("Seleccione una Autorización de Descarga u Orden de Entrega abierta y activa.", null, 0);

            // Relación 1 a 1: una orden comercial tiene una sola OT activa (la pantalla ya solo ofrece las libres).
            if (await _context.OrdenTransportes.AnyAsync(ot => ot.Activo
                    && ot.Id_OrdenDetalle == dto.Id_OrdenDetalle && ot.Id_OrdenTransporte != idOtActual))
                return ("La orden seleccionada ya tiene una Orden de Transporte asociada.", null, 0);

            var cantidad = dto.Cantidad ?? detalle.Peso;
            if (cantidad <= 0)
                return ("La cantidad planificada debe ser mayor a cero.", null, 0);
            if (cantidad != decimal.Round(cantidad, 2))
                return ("La cantidad admite como máximo dos decimales.", null, 0);
            if (cantidad > CantidadMaximaKg)
                return ($"La cantidad no puede superar {CantidadMaximaKg:N2} kg.", null, 0);
            if (esAlta && dto.Fecha.Date < Reloj.Hoy)
                return ("La fecha planificada no puede ser anterior a hoy.", null, 0);

            if (!await _context.RazonesSociales.AnyAsync(r => r.Id_RazonSocial == dto.Id_RazonSocialTransportista && r.Activo))
                return ("El transportista no existe o está dado de baja.", null, 0);
            var vehiculo = await _context.Vehiculos.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id_Vehiculo == dto.Id_Vehiculo && v.Activo);
            if (vehiculo == null)
                return ("El vehículo no existe o está dado de baja.", null, 0);

            // CU073-RN05: el vehículo debe pertenecer a la razón social indicada como transportista.
            if (vehiculo.Id_RazonSocial != dto.Id_RazonSocialTransportista)
                return ($"El vehículo {vehiculo.PatenteChasis} no pertenece al transportista seleccionado.", null, 0);

            // CU073-RN04: el vehículo no puede estar asignado a otra OT en estado Planificado, Ejecución o Replanificado
            // (al modificar, se excluye la propia OT).
            if (await _context.Vigentes().AnyAsync(ot => ot.Id_Vehiculo == dto.Id_Vehiculo && ot.Id_OrdenTransporte != idOtActual))
                return ($"El vehículo {vehiculo.PatenteChasis} ya está asignado a otra Orden de Transporte en estado Planificado, Ejecución o Replanificado.", null, 0);

            // Capacidad útil = peso máximo - tara del vehículo. Si la carga planificada no entra, el pesaje
            // quedaría trabado: el bruto superaría el peso máximo (CU078-RN03) o el neto quedaría
            // fuera de tolerancia. Se evita desde la planificación.
            var capacidadUtil = vehiculo.PesoMaximo - vehiculo.PesoSinCargas;
            if (cantidad > capacidadUtil)
                return ($"La cantidad planificada ({cantidad:N2} kg) supera la capacidad útil del vehículo {vehiculo.PatenteChasis}: " +
                        $"{capacidadUtil:N2} kg (peso máximo {vehiculo.PesoMaximo:N2} kg - tara {vehiculo.PesoSinCargas:N2} kg). " +
                        "Elija otro vehículo o reduzca la cantidad de la orden.", null, 0);
            if (!await _context.Conductores.AnyAsync(c => c.Id_Conductor == dto.Id_Conductor && c.Activo))
                return ("El conductor no existe o está dado de baja.", null, 0);

            return (null, detalle, cantidad);
        }

        private async Task<string?> ValidarOtEditableAsync(OrdenTransporte transporte, string accion)
        {
            var orden = transporte.OrdenDetalle?.Orden;
            if (orden?.FechaCierre != null)
                return $"La orden ya fue cerrada con sus pesadas y no puede {accion}.";
            if (orden == null || !orden.Activo || !transporte.Activo)
                return $"La orden está anulada y no puede {accion}.";
            if (await _context.Planificaciones.AnyAsync(p => p.Id_OrdenTransporte == transporte.Id_OrdenTransporte
                    && _context.Pesadas.Any(x => x.Id_Planificacion == p.Id_Planificacion)))
                return $"La orden ya tiene pesadas registradas (en ejecución) y no puede {accion}.";
            return null;
        }

        private async Task<OrdenTransporte?> CargarAsync(long id) =>
            await _context.OrdenTransportes
                .Include(t => t.OrdenDetalle)
                .ThenInclude(d => d!.Orden)
                .FirstOrDefaultAsync(t => t.Id_OrdenTransporte == id);

        // POST: api/OrdenesTransporte  (CU073)
        [HttpPost]
        public async Task<ActionResult<OrdenTransporte>> Post(OrdenTransporteCreationDto dto)
        {
            var (error, detalle, cantidad) = await ValidarAsync(dto, esAlta: true);
            if (error != null) return BadRequest(error);

            using var transaction = await _context.Database.BeginTransactionAsync();
            var ahora = Reloj.Ahora;

            var transporte = new OrdenTransporte
            {
                Id_OrdenDetalle = detalle!.Id_OrdenDetalle,
                Id_Vehiculo = dto.Id_Vehiculo,
                Id_Conductor = dto.Id_Conductor,
                Id_RazonSocialTransportista = dto.Id_RazonSocialTransportista,
                Id_EstadoOrdenTransporte = EstadoOtPlanificado,
                FechaPlanificacion = dto.Fecha,
                FechaFinPlanificacion = ahora,
                Activo = true
            };
            _context.OrdenTransportes.Add(transporte);
            await _context.SaveChangesAsync();

            var posicion = await _context.Planificaciones
                .CountAsync(p => p.OrdenTransporte!.Id_OrdenDetalle == detalle.Id_OrdenDetalle) + 1;

            _context.Planificaciones.Add(new Planificacion
            {
                Id_OrdenTransporte = transporte.Id_OrdenTransporte,
                NroPosicion = posicion,
                CantidadPlanificada = cantidad,
                Id_UnidadMedidaCantidadPlanificada = UnidadKilos,
                CantidadKG = cantidad,
                Activo = true
            });

            // Al asociarle una OT, la orden comercial pasa de Borrador a Planificado.
            if (detalle.Orden!.Id_EstadoOrden == EstadoOrdenBorrador)
                detalle.Orden.Id_EstadoOrden = EstadoOrdenPlanificado;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(Get), new { id = transporte.Id_OrdenTransporte }, transporte);
        }

        // PUT: api/OrdenesTransporte/5  (CU075)
        [HttpPut("{id:long}")]
        public async Task<IActionResult> Put(long id, OrdenTransporteCreationDto dto)
        {
            var transporte = await CargarAsync(id);
            if (transporte == null) return NotFound();

            var error = await ValidarOtEditableAsync(transporte, "modificarse");
            if (error != null) return BadRequest(error);

            var (errorDatos, detalle, cantidad) = await ValidarAsync(dto, esAlta: false, idOtActual: id);
            if (errorDatos != null) return BadRequest(errorDatos);

            var idDetalleAnterior = transporte.Id_OrdenDetalle;

            transporte.Id_OrdenDetalle = detalle!.Id_OrdenDetalle;
            transporte.Id_Vehiculo = dto.Id_Vehiculo;
            transporte.Id_Conductor = dto.Id_Conductor;
            transporte.Id_RazonSocialTransportista = dto.Id_RazonSocialTransportista;

            if (detalle.Orden!.Id_EstadoOrden == EstadoOrdenBorrador)
                detalle.Orden.Id_EstadoOrden = EstadoOrdenPlanificado;

            var plan = await _context.Planificaciones.FirstOrDefaultAsync(p => p.Id_OrdenTransporte == id);
            if (plan != null)
            {
                plan.CantidadPlanificada = cantidad;
                plan.CantidadKG = cantidad;
            }

            await _context.SaveChangesAsync();

            // Si se reasignó a otra orden y la anterior quedó sin OTs activas, vuelve a Borrador.
            if (idDetalleAnterior != detalle.Id_OrdenDetalle)
            {
                var quedanOts = await _context.OrdenTransportes.AnyAsync(ot => ot.Id_OrdenDetalle == idDetalleAnterior && ot.Activo);
                if (!quedanOts)
                {
                    var ordenAnterior = await _context.OrdenDetalles
                        .Where(d => d.Id_OrdenDetalle == idDetalleAnterior)
                        .Select(d => d.Orden)
                        .FirstOrDefaultAsync();
                    if (ordenAnterior != null && ordenAnterior.Activo && ordenAnterior.FechaCierre == null)
                    {
                        ordenAnterior.Id_EstadoOrden = EstadoOrdenBorrador;
                        await _context.SaveChangesAsync();
                    }
                }
            }

            return NoContent();
        }

        // PATCH: api/OrdenesTransporte/5/replanificar  (CU075)
        [HttpPatch("{id:long}/replanificar")]
        public async Task<IActionResult> Replanificar(long id, [FromBody] ReplanificarOrdenDto dto)
        {
            var transporte = await CargarAsync(id);
            if (transporte == null) return NotFound();

            var error = await ValidarOtEditableAsync(transporte, "replanificarse");
            if (error != null) return BadRequest(error);

            var motivo = dto.Motivo?.Trim() ?? "";
            if (motivo.Length == 0)
                return BadRequest("Indique el motivo de la replanificación.");
            if (motivo.Length > LargoMaximoMotivoReplanificacion)
                return BadRequest($"El motivo de la replanificación admite hasta {LargoMaximoMotivoReplanificacion} caracteres.");

            if (dto.Fecha == null)
                return BadRequest("Indique la nueva fecha planificada.");
            var fecha = dto.Fecha.Value;
            if (fecha.Date < Reloj.Hoy)
                return BadRequest("La nueva fecha no puede ser anterior a hoy.");
            if (fecha.Date == transporte.FechaPlanificacion.Date)
                return BadRequest("La nueva fecha debe ser distinta de la fecha planificada actual.");

            transporte.FechaPlanificacion = fecha;
            transporte.Id_EstadoOrdenTransporte = EstadoOtReplanificado;
            transporte.FechaFinReplanificacion = Reloj.Ahora;
            transporte.MotivoReplanificacion = motivo;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Orden de transporte replanificada." });
        }

        // DELETE: api/OrdenesTransporte/5  (CU076)
        // Elimina únicamente la OT y su planificación (con pesadas falla por FK -> 409).
        // La Orden de Entrega / Autorización de Descarga padre se conserva.
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            var transporte = await CargarAsync(id);
            if (transporte == null) return NotFound();

            var idDetalle = transporte.Id_OrdenDetalle;
            var ordenPadre = transporte.OrdenDetalle?.Orden;

            var plan = await _context.Planificaciones.FirstOrDefaultAsync(p => p.Id_OrdenTransporte == id);
            if (plan != null) _context.Planificaciones.Remove(plan);

            _context.OrdenTransportes.Remove(transporte);
            await _context.SaveChangesAsync();

            var quedanOts = await _context.OrdenTransportes.AnyAsync(ot => ot.Id_OrdenDetalle == idDetalle && ot.Activo);
            if (!quedanOts && ordenPadre != null && ordenPadre.Activo && ordenPadre.FechaCierre == null)
            {
                ordenPadre.Id_EstadoOrden = EstadoOrdenBorrador;
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return NoContent();
        }
    }

    public class CancelarOrdenDto
    {
        public string? Motivo { get; set; }
    }

    public class ReplanificarOrdenDto
    {
        public DateTime? Fecha { get; set; }
        public string? Motivo { get; set; }
    }

    public class OrdenTransporteCreationDto
    {
        public long Id_OrdenDetalle { get; set; }
        public int Id_RazonSocialTransportista { get; set; }
        public int Id_Vehiculo { get; set; }
        public int Id_Conductor { get; set; }
        public decimal? Cantidad { get; set; }
        public DateTime Fecha { get; set; }
    }
}