import React, { useState, useEffect } from 'react';
import {
    X, Save, Loader2, AlertCircle, Calendar, FileText, Eye, Ban, Database, MapPin, CalendarClock, Truck
} from 'lucide-react';
import agent, { getErrorMessage } from '../../api/agent';
import MensajeError from '../../common/MensajeError';

// Valores de los datos de sistema.
export const TIPO_ENTREGA = 1;            // t_TipoOrden
export const TIPO_DESCARGA = 2;
const ORDEN_BORRADOR = 1;                 // t_EstadoOrden
const ORDEN_DEFINITIVO = 2;
const ORDEN_PLANIFICADO = 4;
const ORDEN_ANULADO = 5;
const OT_EN_EJECUCION = 3;                // t_EstadoOrdenTransporte
const OT_EJECUTADO = 5;

const hoyISO = () => {
    const d = new Date();
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
};
const fechaParaApi = (fecha) => `${fecha}T00:00:00`;
const formatoFecha = (valor) => (valor ? new Date(valor).toLocaleDateString('es-AR') : '—');

// Estado visible de una Orden de Transporte (OT)
export const estadoDe = (item) => {
    const orden = item.ordenDetalle?.orden;
    if (orden?.id_EstadoOrden === ORDEN_ANULADO) return { texto: 'Anulado', tono: 'rojo' };
    if (orden?.id_EstadoOrden === ORDEN_DEFINITIVO || orden?.fechaCierre) return { texto: 'Definitivo (cerrada)', tono: 'verde' };
    return { texto: item.estadoOrdenTransporte?.descripcion ?? orden?.estadoOrden?.descripcion ?? 'Planificado', tono: 'azul' };
};

// Estado visible de una Autorización de Descarga u Orden de Entrega (t_Orden)
export const estadoOrdenComercial = (detalle) => {
    const orden = detalle?.orden;
    if (!orden) return { texto: '—', tono: 'azul' };
    if (orden.id_EstadoOrden === ORDEN_ANULADO || (orden.activo === false && orden.fechaAnulacion))
        return { texto: 'Anulado', tono: 'rojo' };
    if (orden.id_EstadoOrden === ORDEN_DEFINITIVO || orden.fechaCierre)
        return { texto: 'Definitivo (cerrada)', tono: 'verde' };
    if (orden.id_EstadoOrden === ORDEN_BORRADOR)
        return { texto: 'Borrador (sin OT)', tono: 'amber' };
    return { texto: orden.estadoOrden?.descripcion ?? 'Planificado', tono: 'azul' };
};

// OT editable/replanificable/eliminable: abierta y sin pesadas
export const esEditable = (item) => {
    const orden = item.ordenDetalle?.orden;
    return orden?.activo !== false && !orden?.fechaCierre && item.activo !== false
        && item.id_EstadoOrdenTransporte !== OT_EN_EJECUCION && item.id_EstadoOrdenTransporte !== OT_EJECUTADO;
};

// Orden comercial editable: abierta y sin pesadas.
// Las Órdenes de Entrega dejan de ser editables cuando pasan a Planificado.
export const esOrdenComercialEditable = (detalle) => {
    const orden = detalle?.orden;

    if (
        orden?.id_TipoOrden === TIPO_ENTREGA &&
        orden?.id_EstadoOrden === ORDEN_PLANIFICADO
    ) {
        return false;
    }

    return orden?.activo !== false &&
        !orden?.fechaCierre &&
        !detalle?.tienePesadas;
};

export const esOrdenComercialCancelable = (detalle) => {
    const orden = detalle?.orden;
    return orden?.activo !== false && !orden?.fechaCierre;
};

const claseCampo = 'w-full p-2.5 border border-slate-200 rounded-xl text-sm font-medium focus:ring-2 focus:ring-blue-500/20 focus:border-blue-400 outline-none';
const claseSelect = `${claseCampo} bg-white`;

// ─────────── Alta y modificación de Autorización de Descarga / Orden de Entrega (CU061/063/067/069) ───────────
export const OrdenComercialFormModal = ({ isOpen, onClose, onSuccess, detalle, tipoOrden }) => {
    const esEdicion = !!detalle;
    const esDescarga = (esEdicion
        ? (detalle?.orden?.id_TipoOrden === TIPO_DESCARGA ? 'descarga' : 'despacho')
        : tipoOrden) === 'descarga';

    const [opciones, setOpciones] = useState({ productos: [], razones: [], tanques: [], puestos: [] });
    const [loading, setLoading] = useState(false);
    const [loadingOpts, setLoadingOpts] = useState(true);
    const [error, setError] = useState('');
    const [formData, setFormData] = useState({});

    useEffect(() => {
        if (!isOpen) return;
        setError('');
        setFormData(esEdicion ? {
            id_PuestoExpedicionRecepcion: detalle.orden?.id_PuestoExpedicionRecepcion ?? '',
            id_Producto: detalle.id_Producto ?? '',
            id_RazonSocialCliente: detalle.id_RazonSocialClienteProveedor ?? '',
            nroRemito: detalle.nroRemito ?? '',
            cantidad: detalle.peso ?? '',
            id_Tanque: detalle.tanquesAlmacenamiento?.[0]?.id_Tanque ?? '',
            fecha: (detalle.orden?.fechaPlanificacion ?? '').split('T')[0],
        } : {
            id_PuestoExpedicionRecepcion: '',
            id_Producto: '',
            id_RazonSocialCliente: '',
            nroRemito: '',
            cantidad: '',
            id_Tanque: '',
            fecha: hoyISO(),
        });

        setLoadingOpts(true);
        Promise.all([
            agent.Productos.list(),
            agent.RazonesSociales.list(),
            agent.Tanques.list(),
            agent.Puestos.list(),
        ]).then(([productos, razones, tanques, puestos]) => {
            setOpciones({ productos, razones, tanques, puestos });
        }).catch(err => setError(getErrorMessage(err, 'No se pudieron cargar las opciones.')))
            .finally(() => setLoadingOpts(false));
    }, [isOpen, detalle, esEdicion]);

    if (!isOpen) return null;

    const razonesFiltradas = opciones.razones.filter(r => esDescarga ? r.esProveedor : r.esCliente);
    const listaClientesProveedores = razonesFiltradas.length > 0 ? razonesFiltradas : opciones.razones;

    const tanque = opciones.tanques.find(t => String(t.id_Tanque) === String(formData.id_Tanque));
    const producto = opciones.productos.find(p => String(p.id_Producto) === String(formData.id_Producto));
    const litros = producto?.densidad > 0 && formData.cantidad ? parseFloat(formData.cantidad) / producto.densidad : null;
    const reservaActual = detalle?.tanquesAlmacenamiento?.[0];
    const disponible = tanque
        ? tanque.capacidadDisponible + (esEdicion && esDescarga && reservaActual?.id_Tanque === tanque.id_Tanque ? reservaActual.volumen : 0)
        : null;
    const capacidadExcedida = esDescarga && tanque && litros != null && litros > disponible;

    // Entrega: lo que importa es lo que HAY en el tanque (volumen ocupado), no lo que le falta para llenarse.
    // Al editar, la reserva de la propia orden se devuelve antes de volver a validar.
    const existencias = tanque
        ? tanque.volumenOcupado + (esEdicion && !esDescarga && reservaActual?.id_Tanque === tanque.id_Tanque ? reservaActual.volumen : 0)
        : null;
    const existenciasInsuficientes = !esDescarga && tanque && litros != null && litros > existencias;

    const handleChange = (e) => {
        const { name, value } = e.target;
        setError('');
        setFormData(prev => ({ ...prev, [name]: value }));
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError('');
        if (capacidadExcedida) {
            setError(`Capacidad insuficiente en el tanque ${tanque.codigo}: disponible ${Math.floor(disponible).toLocaleString('es-AR')} L, requerido ${Math.ceil(litros).toLocaleString('es-AR')} L.`);
            return;
        }
        if (existenciasInsuficientes) {
            setError(`Existencias insuficientes en el tanque ${tanque.codigo}: hay ${Math.floor(existencias).toLocaleString('es-AR')} L, requerido ${Math.ceil(litros).toLocaleString('es-AR')} L.`);
            return;
        }
        if (!(parseFloat(formData.cantidad) > 0)) {
            setError('La cantidad debe ser mayor a cero.');
            return;
        }
        setLoading(true);
        try {
            const payload = {
                id_TipoOrden: esDescarga ? TIPO_DESCARGA : TIPO_ENTREGA,
                id_PuestoExpedicionRecepcion: parseInt(formData.id_PuestoExpedicionRecepcion),
                id_Producto: parseInt(formData.id_Producto),
                id_RazonSocialCliente: parseInt(formData.id_RazonSocialCliente),
                nroRemito: parseInt(formData.nroRemito),
                cantidad: parseFloat(formData.cantidad),
                id_Tanque: formData.id_Tanque ? parseInt(formData.id_Tanque) : null,
                fecha: fechaParaApi(formData.fecha),
            };
            if (esEdicion) await agent.Ordenes.update(detalle.id_OrdenDetalle, payload);
            else await agent.Ordenes.create(payload);
            onSuccess();
            onClose();
        } catch (err) {
            setError(getErrorMessage(err, 'No se pudo guardar la orden.'));
        } finally {
            setLoading(false);
        }
    };

    const titulo = `${esEdicion ? 'Modificar' : 'Nueva'} ${esDescarga ? 'Autorización de Descarga' : 'Orden de Entrega'}`;
    const color = esDescarga ? 'from-blue-700 to-blue-600' : 'from-emerald-700 to-emerald-600';

    return (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 backdrop-blur-sm p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-xl max-h-[90vh] overflow-y-auto animate-in fade-in zoom-in-95 duration-200">
                <div className={`px-6 py-5 flex justify-between items-center rounded-t-2xl sticky top-0 z-10 bg-linear-to-r ${color}`}>
                    <div className="flex items-center gap-3">
                        <div className="p-2 bg-white/10 rounded-xl"><FileText size={20} className="text-white" /></div>
                        <div>
                            <h3 className="text-lg font-bold text-white">{titulo}</h3>
                            {esEdicion && <p className="text-xs text-white/70">Orden #{detalle.id_Orden} · Remito {detalle.nroRemito}</p>}
                        </div>
                    </div>
                    <button onClick={onClose} className="text-white/70 hover:text-white"><X size={22} /></button>
                </div>

                <form onSubmit={handleSubmit} className="p-6 space-y-4">
                    <div className="grid grid-cols-2 gap-4">
                        <div>
                            <label className="block text-sm font-semibold text-slate-700 mb-1.5">
                                <Calendar size={13} className="inline mr-1" />Fecha planificada *
                            </label>
                            <input
                                type="date"
                                name="fecha"
                                value={formData.fecha || ''}
                                min={esEdicion ? undefined : hoyISO()}
                                onChange={handleChange}
                                className={claseCampo}
                                required
                            />
                        </div>
                        <div>
                            <label className="block text-sm font-semibold text-slate-700 mb-1.5">Cantidad (KG) *</label>
                            <input
                                type="number"
                                name="cantidad"
                                value={formData.cantidad ?? ''}
                                onChange={handleChange}
                                onKeyDown={(e) => ['-', '+', 'e', 'E'].includes(e.key) && e.preventDefault()}
                                min="0.01"
                                max="99999999.99"
                                step="0.01"
                                placeholder="Ej: 30000"
                                className={claseCampo}
                                required
                            />
                        </div>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                        <div>
                            <label className="block text-sm font-semibold text-slate-700 mb-1.5">
                                <MapPin size={13} className="inline mr-1" />{esDescarga ? 'Centro de recepción *' : 'Puesto de expedición *'}
                            </label>
                            <select name="id_PuestoExpedicionRecepcion" value={formData.id_PuestoExpedicionRecepcion ?? ''} onChange={handleChange} className={claseSelect} required disabled={loadingOpts}>
                                <option value="">Seleccione...</option>
                                {opciones.puestos.map(p => <option key={p.id_PuestoExpedicionRecepcion} value={p.id_PuestoExpedicionRecepcion}>{p.descripcion}</option>)}
                            </select>
                        </div>
                        <div>
                            <label className="block text-sm font-semibold text-slate-700 mb-1.5">Nro. de remito *</label>
                            <input type="number" name="nroRemito" value={formData.nroRemito ?? ''} onChange={handleChange} min="1" step="1" placeholder="Ej: 1000123" className={claseCampo} required />
                        </div>
                    </div>

                    <div>
                        <label className="block text-sm font-semibold text-slate-700 mb-1.5">Producto / Material *</label>
                        <select name="id_Producto" value={formData.id_Producto ?? ''} onChange={handleChange} className={claseSelect} required disabled={loadingOpts}>
                            <option value="">Seleccione producto...</option>
                            {opciones.productos.map(p => <option key={p.id_Producto} value={p.id_Producto}>{p.descripcion}</option>)}
                        </select>
                    </div>

                    <div>
                        <label className="block text-sm font-semibold text-slate-700 mb-1.5">{esDescarga ? 'Proveedor (origen) *' : 'Cliente (destino) *'}</label>
                        <select name="id_RazonSocialCliente" value={formData.id_RazonSocialCliente ?? ''} onChange={handleChange} className={claseSelect} required disabled={loadingOpts}>
                            <option value="">Seleccione...</option>
                            {listaClientesProveedores.map(c => <option key={c.id_RazonSocial} value={c.id_RazonSocial}>{c.descripcion}</option>)}
                        </select>
                    </div>

                    <div>
                        <label className="block text-sm font-semibold text-slate-700 mb-1.5">
                            <Database size={13} className="inline mr-1" />{esDescarga ? 'Tanque de destino *' : 'Tanque de origen (opcional)'}
                        </label>
                        <select name="id_Tanque" value={formData.id_Tanque ?? ''} onChange={handleChange} required={esDescarga} disabled={loadingOpts}
                            className={`${claseSelect} ${capacidadExcedida || existenciasInsuficientes ? 'border-red-400' : ''}`}>
                            <option value="">{esDescarga ? 'Seleccione tanque...' : 'Sin tanque'}</option>
                            {opciones.tanques.map(t => (
                                <option key={t.id_Tanque} value={t.id_Tanque}>
                                    {t.codigo} — {t.descripcion} ({esDescarga
                                        ? `disp.: ${Number(t.capacidadDisponible).toLocaleString('es-AR')} L`
                                        : `existencias: ${Number(t.volumenOcupado).toLocaleString('es-AR')} L`})
                                </option>
                            ))}
                        </select>
                        {existenciasInsuficientes && (
                            <p className="text-xs text-red-600 font-semibold mt-1 flex items-center gap-1">
                                <AlertCircle size={12} /> Existencias insuficientes: {Math.floor(existencias).toLocaleString('es-AR')} L en el tanque, se requieren {Math.ceil(litros).toLocaleString('es-AR')} L.
                            </p>
                        )}
                        {capacidadExcedida && (
                            <p className="text-xs text-red-600 font-semibold mt-1 flex items-center gap-1">
                                <AlertCircle size={12} /> Capacidad insuficiente: {Math.floor(disponible).toLocaleString('es-AR')} L disponibles, se requieren {Math.ceil(litros).toLocaleString('es-AR')} L.
                            </p>
                        )}
                    </div>

                    <MensajeError mensaje={error} />

                    <div className="flex gap-3 pt-2">
                        <button type="button" onClick={onClose} className="flex-1 py-2.5 rounded-xl border border-slate-200 text-slate-700 font-semibold text-sm hover:bg-slate-50 transition-colors">
                            Cancelar
                        </button>
                        <button type="submit" disabled={loading || loadingOpts || capacidadExcedida || existenciasInsuficientes}
                            className={`flex-1 py-2.5 rounded-xl text-white font-bold text-sm transition-colors flex items-center justify-center gap-2 disabled:opacity-50 ${esDescarga ? 'bg-blue-600 hover:bg-blue-700' : 'bg-emerald-600 hover:bg-emerald-700'}`}>
                            {loading ? <Loader2 size={16} className="animate-spin" /> : <Save size={16} />}
                            {loading ? 'Guardando...' : esEdicion ? 'Guardar cambios' : 'Crear orden'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

// ─────────── Alta y modificación de Orden de Transporte (CU073 / CU075) ───────────
// Asocia Vehículo, Conductor y Transportista a una Orden de Entrega o Autorización de Descarga.
export const OrdenTransporteFormModal = ({ isOpen, onClose, onSuccess, orden }) => {
    const esEdicion = !!orden;
    const [opciones, setOpciones] = useState({ ordenesDisponibles: [], razones: [], vehiculos: [], conductores: [] });
    const [loading, setLoading] = useState(false);
    const [loadingOpts, setLoadingOpts] = useState(true);
    const [error, setError] = useState('');
    const [formData, setFormData] = useState({});

    useEffect(() => {
        if (!isOpen) return;
        setError('');
        setFormData(esEdicion ? {
            id_OrdenDetalle: orden.id_OrdenDetalle ?? '',
            id_RazonSocialTransportista: orden.id_RazonSocialTransportista ?? '',
            id_Vehiculo: orden.id_Vehiculo ?? '',
            id_Conductor: orden.id_Conductor ?? '',
            cantidad: orden.ordenDetalle?.peso ?? '',
            fecha: (orden.fechaPlanificacion ?? '').split('T')[0],
        } : {
            id_OrdenDetalle: '',
            id_RazonSocialTransportista: '',
            id_Vehiculo: '',
            id_Conductor: '',
            cantidad: '',
            fecha: hoyISO(),
        });

        setLoadingOpts(true);
        Promise.all([
            agent.Ordenes.disponibles(esEdicion ? orden.id_OrdenDetalle : undefined),
            agent.RazonesSociales.list(),
            agent.Vehiculos.list(),
            agent.Conductores.list(),
        ]).then(([ordenesDisponibles, razones, vehiculos, conductores]) => {
            setOpciones({ ordenesDisponibles, razones, vehiculos, conductores });
        }).catch(err => setError(getErrorMessage(err, 'No se pudieron cargar las opciones.')))
            .finally(() => setLoadingOpts(false));
    }, [isOpen, orden, esEdicion]);

    if (!isOpen) return null;

    const transportistas = opciones.razones.filter(r => r.esTransportista);
    const listaTransportistas = transportistas.length > 0 ? transportistas : opciones.razones;
    const ordenAsociada = opciones.ordenesDisponibles.find(o => String(o.id_OrdenDetalle) === String(formData.id_OrdenDetalle));

    // Capacidad útil del vehículo = peso máximo - tara; si la carga no entra, el pesaje quedaría trabado.
    const capacidadUtil = (v) => Number(v.pesoMaximo) - Number(v.pesoSinCargas);
    const cantidadOrden = parseFloat(formData.cantidad);
    const noEntra = (v) => cantidadOrden > 0 && cantidadOrden > capacidadUtil(v);
    // CU073-RN05: sólo se ofrecen los vehículos que pertenecen al transportista elegido.
    const vehiculosDelTransportista = opciones.vehiculos.filter(
        v => String(v.id_RazonSocial) === String(formData.id_RazonSocialTransportista));
    const vehiculoElegido = opciones.vehiculos.find(v => String(v.id_Vehiculo) === String(formData.id_Vehiculo));
    const vehiculoSinCapacidad = vehiculoElegido && noEntra(vehiculoElegido);

    const handleOrdenChange = (e) => {
        const idOrdenDetalle = e.target.value;
        setError('');
        const elegida = opciones.ordenesDisponibles.find(o => String(o.id_OrdenDetalle) === idOrdenDetalle);
        setFormData(prev => ({
            ...prev,
            id_OrdenDetalle: idOrdenDetalle,
            cantidad: elegida ? elegida.peso : prev.cantidad,
            fecha: (!esEdicion && elegida?.orden?.fechaPlanificacion)
                ? elegida.orden.fechaPlanificacion.split('T')[0]
                : prev.fecha,
        }));
    };

    const handleChange = (e) => {
        const { name, value } = e.target;
        setError('');
        // Al cambiar de transportista, el vehículo elegido (de otro transportista) deja de valer.
        setFormData(prev => ({
            ...prev,
            [name]: value,
            ...(name === 'id_RazonSocialTransportista' ? { id_Vehiculo: '' } : {}),
        }));
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError('');
        setLoading(true);
        try {
            const payload = {
                id_OrdenDetalle: parseInt(formData.id_OrdenDetalle),
                id_RazonSocialTransportista: parseInt(formData.id_RazonSocialTransportista),
                id_Vehiculo: parseInt(formData.id_Vehiculo),
                id_Conductor: parseInt(formData.id_Conductor),
                fecha: fechaParaApi(formData.fecha),
            };
            if (esEdicion) await agent.OrdenesTransporte.update(orden.id_OrdenTransporte, payload);
            else await agent.OrdenesTransporte.create(payload);
            onSuccess();
            onClose();
        } catch (err) {
            setError(getErrorMessage(err, 'No se pudo guardar la orden de transporte.'));
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 backdrop-blur-sm p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-xl max-h-[90vh] overflow-y-auto animate-in fade-in zoom-in-95 duration-200">
                <div className="px-6 py-5 flex justify-between items-center rounded-t-2xl sticky top-0 z-10 bg-linear-to-r from-slate-800 to-slate-700">
                    <div className="flex items-center gap-3">
                        <div className="p-2 bg-white/10 rounded-xl"><Truck size={20} className="text-white" /></div>
                        <div>
                            <h3 className="text-lg font-bold text-white">
                                {esEdicion ? 'Modificar Orden de Transporte' : 'Nueva Orden de Transporte'}
                            </h3>
                            {esEdicion && <p className="text-xs text-white/70">OT-{orden.id_OrdenTransporte}</p>}
                        </div>
                    </div>
                    <button onClick={onClose} className="text-white/70 hover:text-white"><X size={22} /></button>
                </div>

                <form onSubmit={handleSubmit} className="p-6 space-y-4">
                    <div>
                        <label className="block text-sm font-semibold text-slate-700 mb-1.5">
                            Orden asociada (Entrega o Autorización de Descarga) *
                        </label>
                        <select name="id_OrdenDetalle" value={formData.id_OrdenDetalle ?? ''} onChange={handleOrdenChange} className={claseSelect} required disabled={loadingOpts}>
                            <option value="">Seleccione una orden abierta...</option>
                            {opciones.ordenesDisponibles.map(o => {
                                const tipoLabel = o.orden?.id_TipoOrden === TIPO_DESCARGA ? 'Descarga' : 'Entrega';
                                return (
                                    <option key={o.id_OrdenDetalle} value={o.id_OrdenDetalle}>
                                        [{tipoLabel}] Remito {o.nroRemito} · {o.producto?.descripcion || 'Material'} · {Number(o.peso).toLocaleString('es-AR')} kg
                                    </option>
                                );
                            })}
                        </select>
                        {!loadingOpts && opciones.ordenesDisponibles.length === 0 && (
                            <p className="text-xs text-amber-600 mt-1 flex items-center gap-1">
                                <AlertCircle size={12} /> No hay órdenes de entrega o autorizaciones de descarga abiertas sin OT asignada.
                            </p>
                        )}
                        {ordenAsociada && (
                            <p className="text-xs text-slate-500 mt-1">
                                {ordenAsociada.orden?.id_TipoOrden === TIPO_DESCARGA ? 'Proveedor' : 'Cliente'}: <strong>{ordenAsociada.clienteProveedor?.descripcion}</strong> · Puesto: <strong>{ordenAsociada.orden?.puesto?.descripcion}</strong>
                            </p>
                        )}
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                        <div>
                            <label className="block text-sm font-semibold text-slate-700 mb-1.5">
                                <Calendar size={13} className="inline mr-1" />Fecha planificada *
                            </label>
                            {esEdicion ? (
                                <>
                                    <p className="p-2.5 text-sm font-medium text-slate-700 bg-slate-50 rounded-xl border border-slate-100">{formatoFecha(orden.fechaPlanificacion)}</p>
                                    <p className="text-[11px] text-slate-400 mt-1">Para cambiarla, use Replanificar.</p>
                                </>
                            ) : (
                                <input type="date" name="fecha" value={formData.fecha || ''} min={hoyISO()} onChange={handleChange} className={claseCampo} required />
                            )}
                        </div>
                        <div>
                            <label className="block text-sm font-semibold text-slate-700 mb-1.5">Cantidad de la orden (KG)</label>
                            <p className="p-2.5 text-sm font-medium text-slate-700 bg-slate-50 rounded-xl border border-slate-100">
                                {formData.cantidad ? `${Number(formData.cantidad).toLocaleString('es-AR')} KG` : '—'}
                            </p>
                        </div>
                    </div>

                    <div>
                        <label className="block text-sm font-semibold text-slate-700 mb-1.5">Transportista *</label>
                        <select name="id_RazonSocialTransportista" value={formData.id_RazonSocialTransportista ?? ''} onChange={handleChange} className={claseSelect} required disabled={loadingOpts}>
                            <option value="">Seleccione transportista...</option>
                            {listaTransportistas.map(t => <option key={t.id_RazonSocial} value={t.id_RazonSocial}>{t.descripcion}</option>)}
                        </select>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                        <div>
                            <label className="block text-sm font-semibold text-slate-700 mb-1.5">Vehículo (chasis) *</label>
                            <select name="id_Vehiculo" value={formData.id_Vehiculo ?? ''} onChange={handleChange} className={claseSelect} required disabled={loadingOpts || !formData.id_RazonSocialTransportista}>
                                <option value="">{formData.id_RazonSocialTransportista ? 'Seleccione vehículo...' : 'Seleccione primero el transportista'}</option>
                                {vehiculosDelTransportista.map(v => (
                                    <option key={v.id_Vehiculo} value={v.id_Vehiculo} disabled={noEntra(v)}>
                                        {v.patenteChasis} — útil: {capacidadUtil(v).toLocaleString('es-AR')} kg{noEntra(v) ? ' (no entra la carga)' : ''}
                                    </option>
                                ))}
                            </select>
                            {vehiculoSinCapacidad && (
                                <p className="text-xs text-red-600 font-semibold mt-1">
                                    La carga ({cantidadOrden.toLocaleString('es-AR')} kg) supera la capacidad útil del vehículo ({capacidadUtil(vehiculoElegido).toLocaleString('es-AR')} kg).
                                </p>
                            )}
                        </div>
                        <div>
                            <label className="block text-sm font-semibold text-slate-700 mb-1.5">Conductor *</label>
                            <select name="id_Conductor" value={formData.id_Conductor ?? ''} onChange={handleChange} className={claseSelect} required disabled={loadingOpts}>
                                <option value="">Seleccione conductor...</option>
                                {opciones.conductores.map(c => <option key={c.id_Conductor} value={c.id_Conductor}>{c.apellido}, {c.nombre}</option>)}
                            </select>
                        </div>
                    </div>

                    <MensajeError mensaje={error} />

                    <div className="flex gap-3 pt-2">
                        <button type="button" onClick={onClose} className="flex-1 py-2.5 rounded-xl border border-slate-200 text-slate-700 font-semibold text-sm hover:bg-slate-50 transition-colors">
                            Cancelar
                        </button>
                        <button type="submit" disabled={loading || loadingOpts || vehiculoSinCapacidad}
                            className="flex-1 py-2.5 rounded-xl bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm transition-colors flex items-center justify-center gap-2 disabled:opacity-50">
                            {loading ? <Loader2 size={16} className="animate-spin" /> : <Save size={16} />}
                            {loading ? 'Guardando...' : esEdicion ? 'Guardar cambios' : 'Crear OT'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

// ─────────── Ver detalle de Autorización / Orden de Entrega (CU062 / CU068) ───────────
export const DetalleOrdenComercialModal = ({ isOpen, onClose, detalle }) => {
    if (!isOpen || !detalle) return null;

    const ordenObj = detalle.orden;
    const esDescarga = ordenObj?.id_TipoOrden === TIPO_DESCARGA;
    const tanque = detalle.tanquesAlmacenamiento?.[0];

    const Campo = ({ label, value }) => (
        <div>
            <p className="text-[11px] font-bold text-slate-400 uppercase tracking-widest mb-0.5">{label}</p>
            <p className="text-sm font-semibold text-slate-700">{value || '—'}</p>
        </div>
    );

    return (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 backdrop-blur-sm p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-xl max-h-[90vh] overflow-y-auto animate-in fade-in zoom-in-95 duration-200">
                <div className={`px-6 py-5 flex justify-between items-center rounded-t-2xl sticky top-0 bg-linear-to-r ${esDescarga ? 'from-blue-700 to-blue-600' : 'from-emerald-700 to-emerald-600'}`}>
                    <div className="flex items-center gap-3">
                        <div className="p-2 bg-white/10 rounded-xl"><Eye size={20} className="text-white" /></div>
                        <div>
                            <h3 className="text-lg font-bold text-white">Detalle — Orden #{detalle.id_Orden}</h3>
                            <p className="text-xs text-white/70">{esDescarga ? 'Autorización de Descarga' : 'Orden de Entrega'}</p>
                        </div>
                    </div>
                    <button onClick={onClose} className="text-white/70 hover:text-white"><X size={22} /></button>
                </div>

                <div className="p-6 space-y-5">
                    <div className="grid grid-cols-2 gap-5">
                        <Campo label="Estado" value={estadoOrdenComercial(detalle).texto} />
                        <Campo label="Fecha planificada" value={formatoFecha(ordenObj?.fechaPlanificacion)} />
                        <Campo label={esDescarga ? 'Centro de recepción' : 'Puesto de expedición'} value={ordenObj?.puesto?.descripcion} />
                        <Campo label="Nro. de remito" value={detalle.nroRemito} />
                        <Campo label="Producto / Material" value={detalle.producto?.descripcion} />
                        <Campo label="Cantidad" value={detalle.peso ? `${Number(detalle.peso).toLocaleString('es-AR')} KG` : undefined} />
                        <Campo label={esDescarga ? 'Proveedor' : 'Cliente'} value={detalle.clienteProveedor?.descripcion} />
                        <Campo label={esDescarga ? 'Tanque de destino' : 'Tanque de origen'}
                            value={tanque ? `Tanque #${tanque.id_Tanque} · ${Number(tanque.volumen).toLocaleString('es-AR')} L` : undefined} />
                    </div>

                    {ordenObj?.id_EstadoOrden === ORDEN_ANULADO && (
                        <div className="text-sm bg-red-50 border border-red-100 rounded-xl p-3">
                            <p className="font-bold text-red-800">Anulada el {formatoFecha(ordenObj.fechaAnulacion)}</p>
                            <p className="text-red-700">Motivo: {ordenObj.motivoAnulacion}</p>
                        </div>
                    )}

                    <div className="flex justify-end pt-2">
                        <button onClick={onClose} className="px-6 py-2.5 rounded-xl border border-slate-200 text-slate-700 font-semibold text-sm hover:bg-slate-50 transition-colors">
                            Cerrar
                        </button>
                    </div>
                </div>
            </div>
        </div>
    );
};

// ─────────── Cancelar Autorización / Orden de Entrega (CU064 / CU070) ───────────
export const CancelarOrdenModal = ({ isOpen, onClose, onSuccess, detalle }) => {
    const [motivo, setMotivo] = useState('');
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');

    useEffect(() => {
        if (isOpen) { setMotivo(''); setError(''); }
    }, [isOpen]);

    if (!isOpen || !detalle) return null;

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError('');
        if (!motivo.trim()) {
            setError('Indique el motivo de la cancelación.');
            return;
        }
        setLoading(true);
        try {
            await agent.Ordenes.cancelar(detalle.id_OrdenDetalle, motivo.trim());
            onSuccess();
            onClose();
        } catch (err) {
            setError(getErrorMessage(err, 'No se pudo cancelar la orden.'));
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 backdrop-blur-sm p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-md animate-in fade-in zoom-in-95 duration-200">
                <div className="px-6 py-5 flex justify-between items-center rounded-t-2xl bg-linear-to-r from-red-700 to-red-600">
                    <div className="flex items-center gap-3">
                        <div className="p-2 bg-white/10 rounded-xl"><Ban size={20} className="text-white" /></div>
                        <div>
                            <h3 className="text-lg font-bold text-white">Cancelar orden</h3>
                            <p className="text-xs text-white/70">Remito {detalle.nroRemito} · {detalle.producto?.descripcion || 'Material'}</p>
                        </div>
                    </div>
                    <button onClick={onClose} className="text-white/70 hover:text-white"><X size={22} /></button>
                </div>
                <form onSubmit={handleSubmit} className="p-6 space-y-4">
                    <div>
                        <label className="block text-sm font-semibold text-slate-700 mb-1.5">Motivo de la anulación *</label>
                        <textarea value={motivo} onChange={(e) => { setMotivo(e.target.value); setError(''); }} rows={3} required
                            placeholder="Ingrese el motivo..." className={`${claseCampo} resize-none`} />
                    </div>
                    <MensajeError mensaje={error} />
                    <div className="flex gap-3 pt-2">
                        <button type="button" onClick={onClose} className="flex-1 py-2.5 rounded-xl border border-slate-200 text-slate-700 font-semibold text-sm hover:bg-slate-50 transition-colors">
                            Volver
                        </button>
                        <button type="submit" disabled={loading} className="flex-1 py-2.5 rounded-xl bg-red-600 text-white font-bold text-sm hover:bg-red-700 transition-colors flex items-center justify-center gap-2">
                            {loading ? <Loader2 size={16} className="animate-spin" /> : <Ban size={16} />}
                            {loading ? 'Cancelando...' : 'Confirmar cancelación'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

// ─────────── Replanificar Orden de Transporte (CU075) ───────────
const LARGO_MAXIMO_MOTIVO_REPLANIFICACION = 500;

export const ReplanificarOrdenModal = ({ isOpen, onClose, onSuccess, orden }) => {
    const [fecha, setFecha] = useState('');
    const [motivo, setMotivo] = useState('');
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');

    useEffect(() => {
        if (isOpen) { setFecha(''); setMotivo(''); setError(''); }
    }, [isOpen]);

    if (!isOpen || !orden) return null;

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError('');
        if (!motivo.trim()) {
            setError('Indique el motivo de la replanificación.');
            return;
        }
        setLoading(true);
        try {
            await agent.OrdenesTransporte.replanificar(orden.id_OrdenTransporte, fechaParaApi(fecha), motivo.trim());
            onSuccess();
            onClose();
        } catch (err) {
            setError(getErrorMessage(err, 'No se pudo replanificar la orden.'));
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/60 backdrop-blur-sm p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-md animate-in fade-in zoom-in-95 duration-200">
                <div className="px-6 py-5 flex justify-between items-center rounded-t-2xl bg-linear-to-r from-amber-600 to-amber-500">
                    <div className="flex items-center gap-3">
                        <div className="p-2 bg-white/10 rounded-xl"><CalendarClock size={20} className="text-white" /></div>
                        <div>
                            <h3 className="text-lg font-bold text-white">Replanificar OT</h3>
                            <p className="text-xs text-white/80">OT-{orden.id_OrdenTransporte} · planificada para el {formatoFecha(orden.fechaPlanificacion)}</p>
                        </div>
                    </div>
                    <button onClick={onClose} className="text-white/70 hover:text-white"><X size={22} /></button>
                </div>
                <form onSubmit={handleSubmit} className="p-6 space-y-4">
                    <div>
                        <label className="block text-sm font-semibold text-slate-700 mb-1.5">Nueva fecha planificada *</label>
                        <input type="date" value={fecha} min={hoyISO()} onChange={(e) => { setFecha(e.target.value); setError(''); }} className={claseCampo} required />
                    </div>
                    <div>
                        <label className="block text-sm font-semibold text-slate-700 mb-1.5">Motivo *</label>
                        <textarea value={motivo} onChange={(e) => { setMotivo(e.target.value); setError(''); }} rows={3} required
                            maxLength={LARGO_MAXIMO_MOTIVO_REPLANIFICACION} placeholder="Motivo de la replanificación..." className={`${claseCampo} resize-none`} />
                    </div>
                    <MensajeError mensaje={error} />
                    <div className="flex gap-3 pt-2">
                        <button type="button" onClick={onClose} className="flex-1 py-2.5 rounded-xl border border-slate-200 text-slate-700 font-semibold text-sm hover:bg-slate-50 transition-colors">
                            Volver
                        </button>
                        <button type="submit" disabled={loading} className="flex-1 py-2.5 rounded-xl bg-amber-500 text-white font-bold text-sm hover:bg-amber-600 transition-colors flex items-center justify-center gap-2">
                            {loading ? <Loader2 size={16} className="animate-spin" /> : <CalendarClock size={16} />}
                            {loading ? 'Guardando...' : 'Replanificar'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};
