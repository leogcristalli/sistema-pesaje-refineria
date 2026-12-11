import React, { useState } from 'react';
import CrudTable from '../../common/CrudTable';
import agent from '../../api/agent';
import VehiculoForm from './VehiculoForm';

const VehiculosPage = () => {
    const [isFormOpen, setIsFormOpen] = useState(false);
    const [selectedVehiculo, setSelectedVehiculo] = useState(null);
    const [refreshKey, setRefreshKey] = useState(0);

    const columns = [
        {
            header: 'Descripción',
            field: 'descripcion',
            render: (v) => <span className="font-bold text-slate-700">{v.descripcion || 'Sin descripción'}</span>
        },
        { header: 'Patente Chasis', field: 'patenteChasis' },
        { header: 'Patente Acoplado', field: 'patenteAcoplado' },
        { header: 'Peso Máximo', field: 'pesoMaximo', align: 'right', render: (v) => <span className="font-medium tabular-nums">{Number(v.pesoMaximo).toLocaleString('es-AR')} kg</span> },
        { header: 'Volumen', field: 'volumenMaximo', align: 'right', render: (v) => <span className="font-medium tabular-nums">{Number(v.volumenMaximo).toLocaleString('es-AR')} L</span> }
    ];

    const handleCreate = () => {
        setSelectedVehiculo(null);
        setIsFormOpen(true);
    };

    const handleEdit = (vehiculo) => {
        setSelectedVehiculo(vehiculo);
        setIsFormOpen(true);
    };

    const handleSuccess = () => {
        setRefreshKey(prev => prev + 1);
        window.location.reload();
    };

    return (
        <>
            <CrudTable
                title="Gestión de Vehículos"
                agent={agent.Vehiculos}
                columns={columns}
                idField="id_Vehiculo"
                nameField="patenteChasis"
                activoField="activo"
                listFn={agent.Vehiculos.listTodos}
                onCreate={handleCreate}
                onEdit={handleEdit}
            />

            <VehiculoForm
                isOpen={isFormOpen}
                onClose={() => setIsFormOpen(false)}
                onSuccess={handleSuccess}
                initialValues={selectedVehiculo}
            />
        </>
    );
};

export default VehiculosPage;