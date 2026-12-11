import React, { useEffect, useState } from 'react';
import { getErrorMessage } from '../api/agent';
import MensajeError from './MensajeError';
import { Trash2, Edit, Plus, AlertTriangle, X, Search, ArrowUp, ArrowDown, ArrowUpDown } from 'lucide-react';

// Modal de confirmación de eliminación.
// softDelete = true: baja lógica (Activo = false); false: borrado definitivo.
const ConfirmDeleteModal = ({ isOpen, onClose, onConfirm, itemName, softDelete }) => {
    if (!isOpen) return null;
    return (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm z-50 flex items-center justify-center p-4">
            <div className="bg-white rounded-2xl shadow-2xl max-w-sm w-full p-6 animate-in fade-in zoom-in duration-200">
                <div className="flex items-center gap-4 mb-4">
                    <div className="w-12 h-12 rounded-xl bg-red-50 flex items-center justify-center shrink-0">
                        <AlertTriangle className="text-red-500" size={24} />
                    </div>
                    <div>
                        <h3 className="font-bold text-slate-800 text-lg leading-tight">Confirmar eliminación</h3>
                        <p className="text-slate-500 text-sm mt-1">{softDelete ? 'El registro dejará de estar disponible.' : 'Esta acción no se puede deshacer.'}</p>
                    </div>
                </div>
                {itemName && (
                    <div className="bg-slate-50 rounded-xl px-4 py-3 mb-5 border border-slate-100">
                        <p className="text-sm text-slate-600">{softDelete ? 'Se dará de baja el registro:' : 'Se eliminará definitivamente el registro:'} <span className="font-bold text-slate-800">{itemName}</span></p>
                    </div>
                )}
                <div className="flex gap-3">
                    <button
                        onClick={onClose}
                        className="flex-1 px-4 py-2.5 rounded-xl border border-slate-200 text-slate-700 font-semibold hover:bg-slate-50 transition-colors"
                    >
                        Cancelar
                    </button>
                    <button
                        onClick={onConfirm}
                        className="flex-1 px-4 py-2.5 rounded-xl bg-red-600 text-white font-bold hover:bg-red-700 transition-colors active:scale-95"
                    >
                        Eliminar
                    </button>
                </div>
            </div>
        </div>
    );
};

// Valor de un campo; admite rutas anidadas ('vehiculo.patenteChasis').
const valorDe = (item, field) =>
    field ? String(field).split('.').reduce((o, k) => (o == null ? undefined : o[k]), item) : undefined;

// Dato crudo como texto ('' si no hay o es un objeto).
const crudoDe = (item, col) => {
    const v = valorDe(item, col.field);
    return v == null || typeof v === 'object' ? '' : String(v);
};

// Texto que ve el usuario en la celda: el de render() si devuelve texto; si no, el dato crudo.
const textoDe = (item, col) => {
    if (col.render) {
        const r = col.render(item);
        if (typeof r === 'string' || typeof r === 'number') return String(r);
    }
    return crudoDe(item, col);
};

// Valor para ordenar: el dato crudo (los números y las fechas ISO ordenan bien) o el texto visible.
const claveDe = (item, col) => {
    const v = valorDe(item, col.field);
    if (typeof v === 'number') return v;
    if (typeof v === 'boolean') return v ? 1 : 0;
    if (typeof v === 'string') return v;
    return textoDe(item, col);
};

const comparar = (a, b) => {
    if (typeof a === 'number' && typeof b === 'number') return a - b;
    return String(a).localeCompare(String(b), 'es', { numeric: true, sensitivity: 'base' });
};

// Alineación de la columna: por defecto a la izquierda, 'right' para importes y cantidades.
const alineacion = (col) => (col.align === 'right' ? 'text-right' : '');

// Tabla CRUD genérica con baja lógica y diseño premium
const CrudTable = ({
    title,
    agent,
    columns,
    idField = 'id',
    nameField,       // campo para mostrar en el modal de confirmación
    onCreate,
    canCreate = true, // false en maestros sin alta (Puntos de Menú)
    onEdit,
    canEdit,         // opcional: (item) => bool; oculta Editar en las filas que no se pueden modificar
    onDelete,
    softDelete = true, // false en tablas sin baja lógica (Básculas, OT)
    activoField,     // opcional: campo Activo; separa el listado en activos y dados de baja
    listFn,          // opcional: consulta propia para cargar los datos (ej. incluir inactivos)
    actions
}) => {
    const [data, setData] = useState([]);
    const [loading, setLoading] = useState(false);
    const [search, setSearch] = useState('');
    // Pestaña del listado cuando la tabla separa activos de dados de baja.
    const [vista, setVista] = useState('activos');
    // Orden por columna: { idx, dir: 'asc' | 'desc' }; null = el orden en que llega de la API.
    const [orden, setOrden] = useState(null);
    const [deleteModal, setDeleteModal] = useState({ open: false, id: null, name: null });
    // Error de la última acción sobre la tabla (ej. 409 al eliminar un registro en uso).
    const [error, setError] = useState('');

    const loadData = async () => {
        setLoading(true);
        try {
            const result = await (listFn ? listFn() : agent.list());
            setData(result);
        } catch (error) {
            console.error("Error loading data:", error);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadData();
    }, []);

    const handleDeleteClick = (item) => {
        setDeleteModal({
            open: true,
            id: item[idField],
            name: nameField ? item[nameField] : null,
            item
        });
    };

    const handleDeleteConfirm = async () => {
        setError('');
        try {
            if (onDelete) {
                await onDelete(deleteModal.id);
            } else {
                await agent.delete(deleteModal.id);
            }
            setDeleteModal({ open: false, id: null, name: null });
            loadData();
        } catch (error) {
            console.error("Error deleting:", error);
            // Ej. 409 si el registro está referenciado por otros (FK).
            setDeleteModal({ open: false, id: null, name: null });
            setError(getErrorMessage(error, "Error al eliminar el registro."));
        }
    };

    // Activos y dados de baja (solo si la tabla recibe activoField).
    const separaEstados = !!activoField;
    const esActivo = (item) => (activoField ? item[activoField] !== false : true);
    const totalActivos = separaEstados ? data.filter(esActivo).length : data.length;
    const totalInactivos = separaEstados ? data.length - totalActivos : 0;
    const base = separaEstados
        ? data.filter(item => esActivo(item) === (vista === 'activos'))
        : data;

    // Busca sobre lo que se ve en pantalla (render) y sobre el dato crudo, con rutas anidadas.
    const q = search.trim().toLowerCase();
    const filtered = !q ? base : base.filter(item =>
        columns.some(col =>
            textoDe(item, col).toLowerCase().includes(q) ||
            crudoDe(item, col).toLowerCase().includes(q)
        )
    );

    // Clic en el encabezado: ascendente, descendente y sin orden.
    const alternarOrden = (idx) => setOrden(prev =>
        !prev || prev.idx !== idx ? { idx, dir: 'asc' }
            : prev.dir === 'asc' ? { idx, dir: 'desc' } : null
    );

    const visibles = !orden ? filtered : [...filtered].sort((x, y) => {
        const col = columns[orden.idx];
        const a = claveDe(x, col);
        const b = claveDe(y, col);
        const vacioA = a === '' || a == null;
        const vacioB = b === '' || b == null;
        if (vacioA || vacioB) return vacioA === vacioB ? 0 : (vacioA ? 1 : -1);   // vacíos siempre al final
        return comparar(a, b) * (orden.dir === 'asc' ? 1 : -1);
    });

    const pestanas = [
        { id: 'activos', label: `Activos (${totalActivos})` },
        { id: 'inactivos', label: `Dados de baja (${totalInactivos})` },
    ];

    return (
        <div className="space-y-6">
            <ConfirmDeleteModal
                isOpen={deleteModal.open}
                onClose={() => setDeleteModal({ open: false, id: null, name: null })}
                onConfirm={handleDeleteConfirm}
                softDelete={softDelete}
                itemName={deleteModal.name}
            />

            {/* Header */}
            <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
                <div>
                    <h2 className="text-2xl font-bold text-slate-800">{title}</h2>
                    <p className="text-slate-500 text-sm mt-0.5">
                        {separaEstados
                            ? `${totalActivos} activo${totalActivos !== 1 ? 's' : ''} · ${totalInactivos} dado${totalInactivos !== 1 ? 's' : ''} de baja`
                            : `${data.length} registro${data.length !== 1 ? 's' : ''} activo${data.length !== 1 ? 's' : ''}`}
                    </p>
                </div>
                {canCreate && (
                    <button
                        onClick={onCreate}
                        className="bg-blue-600 text-white px-5 py-2.5 rounded-xl font-bold flex items-center gap-2 hover:bg-blue-700 shadow-lg shadow-blue-500/20 transition-all active:scale-95"
                    >
                        <Plus size={18} /> Nuevo
                    </button>
                )}
            </div>

            {/* Pestañas de estado y búsqueda */}
            <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                <div className="relative w-full max-w-sm">
                    <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" size={16} />
                    <input
                        type="text"
                        placeholder="Buscar..."
                        value={search}
                        onChange={e => setSearch(e.target.value)}
                        className="w-full bg-slate-50 border border-slate-200 rounded-xl py-2.5 pl-9 pr-4 text-sm font-medium focus:ring-2 focus:ring-blue-500/20 focus:border-blue-300 outline-none transition-all"
                    />
                </div>
                {separaEstados && (
                    <div className="flex gap-1 rounded-xl bg-slate-100 p-1">
                        {pestanas.map(p => (
                            <button
                                key={p.id}
                                type="button"
                                onClick={() => setVista(p.id)}
                                className={`px-4 py-2 rounded-lg text-sm font-bold transition-colors ${vista === p.id
                                    ? 'bg-white text-slate-800 shadow-sm'
                                    : 'text-slate-500 hover:text-slate-700'}`}
                            >
                                {p.label}
                            </button>
                        ))}
                    </div>
                )}
            </div>

            <MensajeError mensaje={error} onCerrar={() => setError('')} />

            {/* Table */}
            <div className="bg-white rounded-2xl shadow-sm border border-slate-100 overflow-hidden">
                <div className="overflow-x-auto">
                    <table className="w-full text-left">
                        <thead>
                            <tr className="text-slate-400 text-[11px] uppercase tracking-widest bg-slate-50/70 border-b border-slate-100">
                                {columns.map((col, idx) => {
                                    const ordenable = col.field && col.sortable !== false;
                                    const activa = orden?.idx === idx;
                                    return (
                                        <th
                                            key={idx}
                                            className={`px-6 py-4 font-bold ${alineacion(col)}`}
                                            aria-sort={activa ? (orden.dir === 'asc' ? 'ascending' : 'descending') : undefined}
                                        >
                                            {ordenable ? (
                                                <button
                                                    type="button"
                                                    onClick={() => alternarOrden(idx)}
                                                    title="Ordenar por esta columna"
                                                    className="inline-flex items-center gap-1.5 uppercase tracking-widest font-bold hover:text-slate-600 transition-colors"
                                                >
                                                    {col.header}
                                                    {activa
                                                        ? (orden.dir === 'asc' ? <ArrowUp size={12} /> : <ArrowDown size={12} />)
                                                        : <ArrowUpDown size={12} className="opacity-40" />}
                                                </button>
                                            ) : col.header}
                                        </th>
                                    );
                                })}
                                <th className="px-6 py-4 font-bold text-right">Acciones</th>
                            </tr>
                        </thead>
                        <tbody className="divide-y divide-slate-50">
                            {loading ? (
                                [1, 2, 3].map(i => (
                                    <tr key={i} className="animate-pulse">
                                        <td colSpan={columns.length + 1} className="px-6 py-5">
                                            <div className="h-4 bg-slate-100 rounded-full w-3/4"></div>
                                        </td>
                                    </tr>
                                ))
                            ) : visibles.length === 0 ? (
                                <tr>
                                    <td colSpan={columns.length + 1} className="px-6 py-16 text-center">
                                        <div className="flex flex-col items-center gap-2 text-slate-400">
                                            <Search size={36} className="opacity-20" />
                                            <p className="font-medium text-sm">No se encontraron registros</p>
                                        </div>
                                    </td>
                                </tr>
                            ) : (
                                visibles.map((item) => (
                                    <tr key={item[idField]} className={`transition-colors group ${esActivo(item) ? 'hover:bg-slate-50/80' : 'bg-slate-50/40'}`}>
                                        {columns.map((col, idx) => (
                                            <td key={idx} className={`px-6 py-4 text-sm text-slate-700 ${alineacion(col)}`}>
                                                {col.render ? col.render(item) : (
                                                    <span className={`${idx === 0 ? 'font-bold text-slate-500' : 'font-medium'} ${col.align === 'right' ? 'tabular-nums' : ''}`}>
                                                        {item[col.field] ?? '-'}
                                                    </span>
                                                )}
                                            </td>
                                        ))}
                                        <td className="px-6 py-4 whitespace-nowrap text-right">
                                            {!esActivo(item) ? (
                                                <span className="text-[11px] font-bold uppercase tracking-wider text-slate-400 bg-slate-100 px-2.5 py-1 rounded-lg">
                                                    Dado de baja
                                                </span>
                                            ) : (
                                                <div className="flex items-center justify-end gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                                                    {/* Custom Actions */}
                                                    {actions && actions(item)}

                                                    {/* Edit Button */}
                                                    {onEdit && (!canEdit || canEdit(item)) && (
                                                        <button
                                                            onClick={() => onEdit(item)}
                                                            title="Editar"
                                                            className="p-2 rounded-lg text-slate-400 hover:text-blue-600 hover:bg-blue-50 transition-all"
                                                        >
                                                            <Edit size={16} />
                                                        </button>
                                                    )}

                                                    {/* Delete Button (Baja Lógica) */}
                                                    <button
                                                        onClick={() => handleDeleteClick(item)}
                                                        title="Dar de baja"
                                                        className="p-2 rounded-lg text-slate-400 hover:text-red-500 hover:bg-red-50 transition-all"
                                                    >
                                                        <Trash2 size={16} />
                                                    </button>
                                                </div>
                                            )}
                                        </td>
                                    </tr>
                                ))
                            )}
                        </tbody>
                    </table>
                </div>
            </div>
        </div>
    );
};

export default CrudTable;