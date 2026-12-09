using Backend.Models;

namespace Backend.Data
{
    // Criterio único de "orden de transporte vigente" (la que todavía puede operarse).
    // Lo usan los maestros (vehículos, conductores, razones sociales) para decidir si una baja
    // está bloqueada: sólo las OT vigentes bloquean; las cerradas o anuladas no.
    public static class ConsultasOrdenTransporte
    {
        private const byte EstadoOtEjecutado = 5;       // t_EstadoOrdenTransporte
        private const byte EstadoOrdenEliminado = 3;    // t_EstadoOrden
        private const byte EstadoOrdenAnulado = 5;

        // Una OT NO está vigente cuando:
        //   - fue dada de baja (Activo = 0) o ya se ejecutó (2.ª pesada, estado Ejecutado), o
        //   - su detalle comercial fue dado de baja, o
        //   - la orden comercial fue cerrada con sus pesadas, anulada o eliminada.
        public static IQueryable<OrdenTransporte> Vigentes(this AppDbContext context) =>
            context.OrdenTransportes.Where(ot =>
                ot.Activo
                && ot.Id_EstadoOrdenTransporte != EstadoOtEjecutado
                && ot.OrdenDetalle!.Activo
                && ot.OrdenDetalle.Orden!.Activo
                && ot.OrdenDetalle.Orden.FechaCierre == null
                && ot.OrdenDetalle.Orden.FechaAnulacion == null
                && ot.OrdenDetalle.Orden.Id_EstadoOrden != EstadoOrdenEliminado
                && ot.OrdenDetalle.Orden.Id_EstadoOrden != EstadoOrdenAnulado);
    }
}
