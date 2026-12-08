using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Auth;
using Backend.Data;
using Backend.Models;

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
        // Solo OT abiertas con pesadas pendientes. Si el camión ya hizo su primera pesada,
        // esa OT va primero (está en medio del circuito); después, la de fecha planificada más antigua.
        [HttpGet("ByPatente/{patente}")]
        [Permiso(PuntoMenu.Pesadas)]
        public async Task<ActionResult<OrdenTransporte>> GetByPatente(string patente)
        {
            var buscada = patente.Trim();
            // CU077-RN01: la patente es alfanumérica y tiene hasta 12 caracteres.
            if (buscada.Length is 0 or > 12 || !buscada.All(char.IsAsciiLetterOrDigit))
                return BadRequest("La patente debe ser alfanumérica y tener hasta 12 caracteres.");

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

        // Incluye los datos que muestra la pantalla de pesadas (producto, vehículo, conductor, transportista).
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

        // ─── Permisos por tipo de orden ─────────────────────────────────────────

        // Órdenes de Transporte opera los dos tipos; Autorizaciones de Descarga y Órdenes de
        // Entrega, solo el suyo (pestañas de Planificación Logística).
        private bool PuedeOperar(byte tipoOrden) =>
            User.TienePunto(PuntoMenu.OrdenesTransporte)
            || User.TienePunto(tipoOrden == TipoOrdenDescarga ? PuntoMenu.AutorizacionesDescarga : PuntoMenu.OrdenesEntrega);

        private static ObjectResult SinPermisoTipo(byte tipoOrden) =>
            Permisos.Prohibido(tipoOrden == TipoOrdenDescarga
                ? "No tiene permiso para operar autorizaciones de descarga."
                : "No tiene permiso para operar órdenes de entrega.");

        // ─── Validaciones compartidas por el alta y la modificación ─────────────

        // Devuelve un mensaje de error o null si los datos son válidos.
        private async Task<string?> ValidarAsync(OrdenTransporteCreationDto dto, byte tipoOrden, long? idOrdenDetalleActual = null)
        {
            var esDescarga = tipoOrden == TipoOrdenDescarga;

            // Sin los dos controles siguientes, 0,004 pasaría el "mayor a cero" pero la base lo
            // redondea a 0,00, y un valor enorme provocaría un error de desbordamiento en SQL Server.
            if (dto.Cantidad <= 0)
                return "La cantidad debe ser mayor a cero.";
            if (dto.Cantidad != decimal.Round(dto.Cantidad, 2))
                return "La cantidad admite como máximo dos decimales.";
            if (dto.Cantidad > CantidadMaximaKg)
                return $"La cantidad no puede superar {CantidadMaximaKg:N2} kg.";
            if (dto.NroRemito <= 0)
                return "El número de remito debe ser mayor a cero.";
            if (await _context.OrdenDetalles.AnyAsync(d =>
                d.Activo && d.Orden!.Activo && d.NroRemito == dto.NroRemito && d.Id_OrdenDetalle != idOrdenDetalleActual))
                return $"Ya existe una orden activa con el número de remito {dto.NroRemito}.";

            if (!await _context.Puestos.AnyAsync(p => p.Id_PuestoExpedicionRecepcion == dto.Id_PuestoExpedicionRecepcion && p.Activo))
                return esDescarga
                    ? "Seleccione un centro de recepción existente y activo."
                    : "Seleccione un puesto de expedición existente y activo.";

            if (!await _context.Productos.AnyAsync(p => p.Id_Producto == dto.Id_Producto && p.Activo))
                return "El producto no existe o está dado de baja.";
            var clienteProveedor = await _context.RazonesSociales.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id_RazonSocial == dto.Id_RazonSocialCliente && r.Activo);
            if (clienteProveedor == null)
                return esDescarga ? "El proveedor no existe o está dado de baja." : "El cliente no existe o está dado de baja.";
            // CU061-RN05 / CU067-RN05: la razón social tiene que tener el rol que corresponde al tipo de orden.
            if (esDescarga && !clienteProveedor.EsProveedor)
                return $"{clienteProveedor.Descripcion} no está registrada como proveedor.";
            if (!esDescarga && !clienteProveedor.EsCliente)
                return $"{clienteProveedor.Descripcion} no está registrada como cliente.";

            var transportista = await _context.RazonesSociales.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id_RazonSocial == dto.Id_RazonSocialTransportista && r.Activo);
            if (transportista == null)
                return "El transportista no existe o está dado de baja.";
            // CU073-RN03: el transportista tiene que tener el rol de transportista.
            if (!transportista.EsTransportista)
                return $"{transportista.Descripcion} no está registrada como transportista.";

            var vehiculo = await _context.Vehiculos.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id_Vehiculo == dto.Id_Vehiculo && v.Activo);
            if (vehiculo == null)
                return "El vehículo no existe o está dado de baja.";
            // CU073-RN05: el vehículo tiene que pertenecer al transportista elegido.
            if (vehiculo.Id_RazonSocial != transportista.Id_RazonSocial)
                return $"El vehículo {vehiculo.PatenteChasis} no pertenece al transportista {transportista.Descripcion}.";
            // CU073-RN11: la cantidad no puede superar la capacidad de carga del vehículo
            // (peso máximo menos peso sin carga).
            var capacidadKg = vehiculo.PesoMaximo - vehiculo.PesoSinCargas;
            if (dto.Cantidad > capacidadKg)
                return $"La cantidad ({dto.Cantidad:N2} kg) supera la capacidad de carga del vehículo {vehiculo.PatenteChasis} " +
                       $"({capacidadKg:N2} kg: peso máximo menos peso sin carga).";
            // CU073-RN04: un vehículo no puede estar en dos órdenes de transporte abiertas a la vez
            // (Planificado, Replanificado o en Ejecución). Al modificar, se excluye la propia orden.
            var otAbierta = await _context.OrdenTransportes
                .Where(ot => ot.Id_Vehiculo == dto.Id_Vehiculo && ot.Activo
                    && ot.Id_OrdenDetalle != idOrdenDetalleActual
                    && (ot.Id_EstadoOrdenTransporte == EstadoOtPlanificado
                        || ot.Id_EstadoOrdenTransporte == EstadoOtEnEjecucion
                        || ot.Id_EstadoOrdenTransporte == EstadoOtReplanificado))
                .Select(ot => (long?)ot.Id_OrdenTransporte)
                .FirstOrDefaultAsync();
            if (otAbierta != null)
                return $"El vehículo {vehiculo.PatenteChasis} ya está asignado a la orden de transporte OT-{otAbierta}, que sigue abierta.";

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
            var tipoOrden = dto.Id_TipoOrden == TipoOrdenDescarga ? TipoOrdenDescarga : TipoOrdenEntrega;
            if (!PuedeOperar(tipoOrden)) return SinPermisoTipo(tipoOrden);

            // CU061 / CU067 / CU073-RN03: la fecha planificada no puede ser anterior a hoy.
            // (La modificación no cambia la fecha: se cambia con Replanificar, que ya lo controla.)
            if (dto.Fecha.Date < DateTime.Today)
                return BadRequest("La fecha planificada no puede ser anterior a hoy.");

            var error = await ValidarAsync(dto, tipoOrden);
            if (error != null) return BadRequest(error);

            using var transaction = await _context.Database.BeginTransactionAsync();
            var ahora = DateTime.Now;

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

            var (errorDatos, detalle, cantidad) = await ValidarAsync(dto, esAlta: false);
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
            if (fecha.Date < DateTime.Today)
                return BadRequest("La nueva fecha no puede ser anterior a hoy.");
            if (fecha.Date == transporte.FechaPlanificacion.Date)
                return BadRequest("La nueva fecha debe ser distinta de la fecha planificada actual.");

            transporte.FechaPlanificacion = fecha;
            transporte.Id_EstadoOrdenTransporte = EstadoOtReplanificado;
            transporte.FechaFinReplanificacion = DateTime.Now;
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