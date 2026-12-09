import React, { useState, useEffect } from 'react';
import { formatearFecha } from '../../common/fechas';
import { Plus, Search, FileText, CheckCircle2, Clock, Eye, Pencil, Trash2, Ban } from 'lucide-react';
import agent, { getErrorMessage } from '../../api/agent';
import MensajeError from '../../common/MensajeError';
import {
    TIPO_ENTREGA, TIPO_DESCARGA,
    estadoOrdenComercial, esOrdenComercialEditable, esOrdenComercialCancelable,
    OrdenComercialFormModal, DetalleOrdenComercialModal, CancelarOrdenModal
} from './OrdenModales';

const OrdenesComercialesPage = ({ tipoOrden }) => {
    const esDescarga = tipoOrden === 'descarga';
    const idTipo = esDescarga ? TIPO_DESCARGA : TIPO_ENTREGA;

    const [ordenes, setOrdenes] = useState([]);
    const [loading, setLoading] = useState(true);
    const [search, setSearch] = useState('');
    const [modalOpen, setModalOpen] = useState(false);
    const [detalleItem, setDetalleItem] = useState(null);
    const [editarItem, setEditarItem] = useState(null);
    const [cancelarItem, setCancelarItem] = useState(null);
    const [error, setError] = useState('');

    const load = () => {
        setLoading(true);
        agent.Ordenes.list(idTipo)
            .then(data => { setOrdenes(data); setLoading(false); })
            .catch(() => setLoading(false));
    };

    useEffect(() => {
        setSearch('');
        setError('');
        load();
    }, [idTipo]);

    const handleDelete = async (item) => {
        if (window.confirm(`¿Eliminar permanentemente la orden #${item.id_Orden} (Remito ${item.nroRemito})?`)) {
            setError('');
            try {
                await agent.Ordenes.delete(item.id_OrdenDetalle);
                load();
            } catch (err) {
                setError(getErrorMessage(err, 'Error al eliminar la orden.'));
            }
        }
    };

    const filtered = ordenes.filter(item => {
        const q = search.toLowerCase();
        return !q ||
            String(item.nroRemito).includes(q) ||
            String(item.id_Orden).includes(q) ||
            (item.producto?.descripcion ?? '').toLowerCase().includes(q) ||
            (item.clienteProveedor?.descripcion ?? '').toLowerCase().includes(q);
    });

    const getEstadoBadge = (item) => {
        const { texto, tono } = estadoOrdenComercial(item);
        const estilos = {
            rojo: 'text-red-600',
            verde: 'text-emerald-600',
            amber: 'text-amber-600',
            azul: 'text-slate-600',
        };
        return (
            <div className="flex items-center gap-1.5">
                {tono === 'rojo'
                    ? <Ban size={14} className="text-red-500" />
                    : <CheckCircle2 size={14} className={tono === 'verde' ? 'text-emerald-500' : tono === 'amber' ? 'text-amber-500' : 'text-blue-500'} />}
                <span className={`text-xs font-bold ${estilos[tono]}`}>{texto}</span>
            </div>
        );
    };

    return (
        <div className="space-y-6">
            <div className="flex flex-col md:flex-row justify-between items-start md:items-center gap-4">
                <div>
                    <h2 className="text-2xl font-bold text-slate-800">
                        {esDescarga ? 'Autorizaciones de Descarga' : 'Órdenes de Entrega'}
                    </h2>
                    <p className="text-slate-500 text-sm">
                        {esDescarga ? 'Recepción de Crudo (CU060-CU065)' : 'Despacho de Productos Refinados (CU066-CU071)'}
                    </p>
                </div>
                <button
                    onClick={() => setModalOpen(true)}
                    className="bg-blue-600 text-white px-6 py-3 rounded-2xl font-bold flex items-center gap-2 hover:bg-blue-700 shadow-xl shadow-blue-500/20 transition-all active:scale-95"
                >
                    <Plus size={20} />
                    {esDescarga ? 'Nueva Autorización' : 'Nueva Entrega'}
                </button>
            </div>

            <MensajeError mensaje={error} onCerrar={() => setError('')} />

            <div className="bg-white rounded-3xl shadow-sm border border-slate-100 overflow-hidden">
                <div className="p-6 border-b border-slate-50">
                    <div className="relative max-w-md">
                        <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" size={18} />
                        <input
                            type="text"
                            placeholder={`Buscar por remito, producto o ${esDescarga ? 'proveedor' : 'cliente'}...`}
                            value={search}
                            onChange={e => setSearch(e.target.value)}
                            className="w-full bg-slate-50 border-none rounded-xl py-2.5 pl-10 pr-4 text-sm font-medium focus:ring-2 focus:ring-blue-500/20 outline-none"
                        />
                    </div>
                </div>

                <div className="overflow-x-auto">
                    <table className="w-full text-left">
                        <thead>
                            <tr className="text-slate-400 text-[11px] uppercase tracking-widest bg-slate-50/50">
                                <th className="px-6 py-4 font-bold">Orden / Remito</th>
                                <th className="px-6 py-4 font-bold">Producto</th>
                                <th className="px-6 py-4 font-bold">{esDescarga ? 'Proveedor' : 'Cliente'}</th>
                                <th className="px-6 py-4 font-bold">{esDescarga ? 'Centro Recepción' : 'Puesto Expedición'}</th>
                                <th className="px-6 py-4 font-bold">Cantidad</th>
                                <th className="px-6 py-4 font-bold">OT</th>
                                <th className="px-6 py-4 font-bold">Estado</th>
                                <th className="px-6 py-4 font-bold">Fecha</th>
                                <th className="px-6 py-4 font-bold">Acciones</th>
                            </tr>
                        </thead>
                        <tbody className="divide-y divide-slate-50">
                            {loading ? (
                                [1, 2, 3].map(i => (
                                    <tr key={i} className="animate-pulse">
                                        <td colSpan="9" className="px-6 py-6 h-16 bg-slate-50/20" />
                                    </tr>
                                ))
                            ) : filtered.length === 0 ? (
                                <tr>
                                    <td colSpan="9" className="px-6 py-16 text-center text-slate-400 font-medium">
                                        <FileText size={40} className="mx-auto mb-2 opacity-20" />
                                        No se encontraron registros.
                                    </td>
                                </tr>
                            ) : (
                                filtered.map(item => {
                                    const editable = esOrdenComercialEditable(item);
                                    const cancelable = esOrdenComercialCancelable(item);
                                    return (
                                        <tr key={item.id_OrdenDetalle} className="hover:bg-slate-50/80 transition-colors">
                                            <td className="px-6 py-4">
                                                <p className="font-bold text-slate-700 text-sm">Orden #{item.id_Orden}</p>
                                                <p className="text-[11px] text-slate-400 font-semibold">Remito {item.nroRemito}</p>
                                            </td>
                                            <td className="px-6 py-4 text-sm font-bold text-slate-800">
                                                {item.producto?.descripcion || 'N/A'}
                                            </td>
                                            <td className="px-6 py-4 text-sm text-slate-700">
                                                {item.clienteProveedor?.descripcion || 'N/A'}
                                            </td>
                                            <td className="px-6 py-4 text-sm text-slate-600">
                                                {item.orden?.puesto?.descripcion || 'N/A'}
                                            </td>
                                            <td className="px-6 py-4 text-sm font-bold text-slate-800">
                                                {Number(item.peso).toLocaleString('es-AR')} KG
                                            </td>
                                            <td className="px-6 py-4 text-xs font-bold">
                                                {(item.cantidadOTs ?? 0) > 0
                                                    ? <span className="text-blue-600">Asociada</span>
                                                    : <span className="text-slate-400">Pendiente</span>}
                                            </td>
                                            <td className="px-6 py-4">{getEstadoBadge(item)}</td>
                                            <td className="px-6 py-4 text-xs text-slate-500">
                                                <span className="inline-flex items-center gap-1">
                                                    <Clock size={12} />
                                                    {item.orden?.fechaPlanificacion
                                                        ? formatearFecha(item.orden.fechaPlanificacion)
                                                        : '—'}
                                                </span>
                                            </td>
                                            <td className="px-6 py-4">
                                                <div className="flex items-center gap-1.5">
                                                    <button onClick={() => setDetalleItem(item)} title="Ver detalle"
                                                        className="p-1.5 rounded-lg text-slate-400 hover:text-blue-600 hover:bg-blue-50">
                                                        <Eye size={16} />
                                                    </button>
                                                    {editable && (
                                                        <button onClick={() => setEditarItem(item)} title="Modificar"
                                                            className="p-1.5 rounded-lg text-slate-400 hover:text-amber-600 hover:bg-amber-50">
                                                            <Pencil size={16} />
                                                        </button>
                                                    )}
                                                    {cancelable && (
                                                        <button onClick={() => setCancelarItem(item)} title="Cancelar orden"
                                                            className="p-1.5 rounded-lg text-slate-400 hover:text-red-600 hover:bg-red-50">
                                                            <Ban size={16} />
                                                        </button>
                                                    )}
                                                    {editable && (item.cantidadOTs ?? 0) === 0 && (
                                                        <button onClick={() => handleDelete(item)} title="Eliminar orden"
                                                            className="p-1.5 rounded-lg text-slate-400 hover:text-red-700 hover:bg-red-50">
                                                            <Trash2 size={16} />
                                                        </button>
                                                    )}
                                                </div>
                                            </td>
                                        </tr>
                                    );
                                })
                            )}
                        </tbody>
                    </table>
                </div>
            </div>

            <OrdenComercialFormModal
                isOpen={modalOpen}
                onClose={() => setModalOpen(false)}
                onSuccess={load}
                tipoOrden={tipoOrden}
            />

            <OrdenComercialFormModal
                isOpen={!!editarItem}
                onClose={() => setEditarItem(null)}
                onSuccess={load}
                detalle={editarItem}
            />

            <DetalleOrdenComercialModal
                isOpen={!!detalleItem}
                onClose={() => setDetalleItem(null)}
                detalle={detalleItem}
            />

            <CancelarOrdenModal
                isOpen={!!cancelarItem}
                onClose={() => setCancelarItem(null)}
                onSuccess={load}
                detalle={cancelarItem}
            />
        </div>
    );
};

export default OrdenesComercialesPage;
