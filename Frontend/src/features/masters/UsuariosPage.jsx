import React, { useState, useEffect } from 'react';
import { X, Save } from 'lucide-react';
import agent, { getErrorMessage } from '../../api/agent';
import MensajeError from '../../common/MensajeError';

const UsuarioForm = ({ isOpen, onClose, onSuccess, initialValues }) => {
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');

    useEffect(() => {
        if (isOpen) setError('');
    }, [isOpen]);

    const [formData, setFormData] = useState({
        idRed: '',
        nombre: '',
        apellido: '',
        nroDocumento: '',
        password: '',
        id_TipoDocumento: ''
    });

    const [tiposDocumento, setTiposDocumento] = useState([]);
    const [roles, setRoles] = useState([]);
    const [rolesSeleccionados, setRolesSeleccionados] = useState([]);

    useEffect(() => {
        if (!isOpen) return;

        setRolesSeleccionados([]);

        Promise.all([
            agent.Roles.list(),
            initialValues ? agent.Usuarios.roles(initialValues.id_Usuario) : Promise.resolve([]),
            agent.TiposDocumento.list(),
        ]).then(([todos, asignados, tipos]) => {
            setRoles(todos);
            setRolesSeleccionados(asignados);
            setTiposDocumento(tipos);
        }).catch(error =>
            setError(getErrorMessage(error, 'No se pudieron cargar los roles y los tipos de documento.'))
        );
    }, [isOpen, initialValues]);

    const toggleRol = (idRol) => {
        setRolesSeleccionados(prev =>
            prev.includes(idRol)
                ? prev.filter(id => id !== idRol)
                : [...prev, idRol]
        );
    };

    useEffect(() => {
        if (isOpen) {
            if (initialValues) {
                setFormData({
                    idRed: initialValues.idRed || '',
                    nombre: initialValues.nombre || '',
                    apellido: initialValues.apellido || '',
                    nroDocumento: initialValues.nroDocumento || '',
                    password: '',
                    id_TipoDocumento: initialValues.id_TipoDocumento
                        ? String(initialValues.id_TipoDocumento)
                        : ''
                });
            } else {
                setFormData({
                    idRed: '',
                    nombre: '',
                    apellido: '',
                    nroDocumento: '',
                    password: '',
                    id_TipoDocumento: ''
                });
            }
        }
    }, [isOpen, initialValues]);

    const handleChange = (e) => {
        const { name, value } = e.target;
        setFormData(prev => ({ ...prev, [name]: value }));
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError('');
        // CU011-RN03 / CU013-RN03: al menos un rol (se controla antes de crear el usuario).
        if (rolesSeleccionados.length === 0) {
            setError('Debe asignar al menos un rol al usuario.');
            return;
        }
        setLoading(true);

        try {
            const payload = {
                idRed: formData.idRed,
                nombre: formData.nombre,
                apellido: formData.apellido,
                nroDocumento: formData.nroDocumento,
                id_TipoDocumento: parseInt(formData.id_TipoDocumento),
                password: formData.password || null,
            };

            let idUsuario;

            if (initialValues) {
                await agent.Usuarios.update(initialValues.id_Usuario, payload);
                idUsuario = initialValues.id_Usuario;
            } else {
                const creado = await agent.Usuarios.create(payload);
                idUsuario = creado.id_Usuario;
            }

            await agent.Usuarios.asignarRoles(idUsuario, rolesSeleccionados);
            onSuccess();
            onClose();
        } catch (error) {
            console.error("Error saving Usuario", error);
            setError(getErrorMessage(error, "Error al guardar Usuario."));
        } finally {
            setLoading(false);
        }
    };

    if (!isOpen) return null;

    return (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black bg-opacity-50 p-3">
            <div className="bg-white rounded-lg shadow-xl w-full max-w-lg mx-4 overflow-y-auto max-h-[90vh] animate-in fade-in zoom-in-95 duration-200">

                <div className="bg-blue-600 px-5 py-3 flex justify-between items-center sticky top-0 z-10">
                    <h3 className="text-lg font-bold text-white">
                        {initialValues ? 'Editar Usuario' : 'Nuevo Usuario'}
                    </h3>

                    <button onClick={onClose} className="text-white hover:text-blue-100">
                        <X size={22} />
                    </button>
                </div>

                <form onSubmit={handleSubmit} className="p-5 space-y-3">
                    <div className="grid grid-cols-2 gap-3">
                        <div className="col-span-2">
                            <label className="block text-sm font-medium text-gray-700">
                                ID Red (Login)
                            </label>
                            <input
                                type="text"
                                name="idRed"
                                value={formData.idRed}
                                onChange={handleChange}
                                className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 p-2 border"
                                required
                                minLength={3}
                                maxLength={50}
                                pattern="[a-zA-Z0-9._\\\-]+"
                                title="Letras, números, puntos, guiones y \ (ej. YPF\usuario)"
                            />
                        </div>

                        <div>
                            <label className="block text-sm font-medium text-gray-700">
                                Nombre
                            </label>
                            <input
                                type="text"
                                name="nombre"
                                value={formData.nombre}
                                onChange={handleChange}
                                className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 p-2 border"
                                required
                                minLength={2}
                                maxLength={100}
                                pattern="[a-zA-ZáéíóúÁÉÍÓÚüÜñÑ\s]+"
                                title="Solo letras y espacios"
                            />
                        </div>

                        <div>
                            <label className="block text-sm font-medium text-gray-700">
                                Apellido
                            </label>
                            <input
                                type="text"
                                name="apellido"
                                value={formData.apellido}
                                onChange={handleChange}
                                className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 p-2 border"
                                required
                                minLength={2}
                                maxLength={100}
                                pattern="[a-zA-ZáéíóúÁÉÍÓÚüÜñÑ\s]+"
                                title="Solo letras y espacios"
                            />
                        </div>

                        <div>
                            <label className="block text-sm font-medium text-gray-700">
                                Tipo de Documento
                            </label>
                            <select
                                name="id_TipoDocumento"
                                value={formData.id_TipoDocumento}
                                onChange={handleChange}
                                className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 p-2 border bg-white"
                                required
                            >
                                <option value="">Seleccione...</option>
                                {tiposDocumento.map(t => (
                                    <option
                                        key={t.id_TipoDocumentoIdentidad}
                                        value={t.id_TipoDocumentoIdentidad}
                                    >
                                        {t.descripcion}
                                    </option>
                                ))}
                            </select>
                        </div>

                        <div>
                            <label className="block text-sm font-medium text-gray-700">
                                Nro Documento
                            </label>
                            <input
                                type="text"
                                name="nroDocumento"
                                value={formData.nroDocumento}
                                onChange={handleChange}
                                className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 p-2 border"
                                maxLength={12}
                                required
                                minLength={6}
                                pattern="[a-zA-Z0-9]+"
                                title="Documento debe ser alfanumérico sin espacios"
                            />
                        </div>

                        <div className="col-span-2">
                            <label className="block text-sm font-medium text-gray-700">
                                Contraseña
                            </label>
                            <input
                                type="password"
                                name="password"
                                value={formData.password}
                                onChange={handleChange}
                                className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-blue-500 focus:ring-blue-500 p-2 border"
                                placeholder={initialValues ? 'Dejar vacío para conservar la actual' : ''}
                                autoComplete="new-password"
                                required={!initialValues}
                            />
                        </div>
                    </div>

                    <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                            Roles asignados ({rolesSeleccionados.length})
                        </label>

                        <div className="max-h-40 overflow-y-auto border border-gray-200 rounded-md divide-y divide-gray-100">
                            {roles.map((r) => (
                                <label
                                    key={r.id_Rol}
                                    className="flex items-center gap-2 px-3 py-1 text-sm hover:bg-gray-50"
                                >
                                    <input
                                        type="checkbox"
                                        checked={rolesSeleccionados.includes(r.id_Rol)}
                                        onChange={() => toggleRol(r.id_Rol)}
                                    />
                                    <span>{r.descripcion}</span>
                                </label>
                            ))}

                            {roles.length === 0 && (
                                <p className="px-3 py-2 text-sm text-gray-400">
                                    No hay roles disponibles.
                                </p>
                            )}
                        </div>

                        {rolesSeleccionados.length === 0 && (
                            <p className="text-xs text-amber-600 mt-1">
                                Seleccione al menos un rol: es obligatorio.
                            </p>
                        )}
                    </div>

                    <div className="text-xs **:text-xs">
                        <MensajeError mensaje={error} />
                    </div>

                    <div className="flex justify-end pt-2 gap-3">
                        <button
                            type="button"
                            onClick={onClose}
                            className="px-4 py-2 bg-white border border-gray-300 rounded-md shadow-sm text-sm font-medium text-gray-700 hover:bg-gray-50"
                        >
                            Cancelar
                        </button>

                        <button
                            type="submit"
                            disabled={loading}
                            className="px-4 py-2 bg-blue-600 border border-transparent rounded-md shadow-sm text-sm font-medium text-white hover:bg-blue-700 flex items-center gap-2"
                        >
                            <Save size={18} />
                            {loading ? 'Guardando...' : 'Guardar'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
};

export default UsuarioForm;
