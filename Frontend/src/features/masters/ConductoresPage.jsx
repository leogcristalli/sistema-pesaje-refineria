import React, { useState } from 'react';
import CrudTable from '../../common/CrudTable';
import agent from '../../api/agent';
import ConductorForm from './ConductorForm';

const ConductoresPage = () => {
    const [isFormOpen, setIsFormOpen] = useState(false);
    const [selectedConductor, setSelectedConductor] = useState(null);
    const [refreshKey, setRefreshKey] = useState(0);

    const columns = [
        { header: 'Apellido', field: 'apellido' },
        { header: 'Nombre', field: 'nombre' },
        { header: 'Documento', field: 'nroDocumento' },
    ];

    const handleCreate = () => {
        setSelectedConductor(null);
        setIsFormOpen(true);
    };

    const handleEdit = (conductor) => {
        setSelectedConductor(conductor);
        setIsFormOpen(true);
    };

    const handleSuccess = () => {
        setRefreshKey(prev => prev + 1);
        window.location.reload();
    };

    return (
        <>
            <CrudTable
                title="Gestión de Conductores"
                agent={agent.Conductores}
                columns={columns}
                idField="id_Conductor"
                nameField="apellido"
                onCreate={handleCreate}
                onEdit={handleEdit}
            />

            <ConductorForm
                isOpen={isFormOpen}
                onClose={() => setIsFormOpen(false)}
                onSuccess={handleSuccess}
                initialValues={selectedConductor}
            />
        </>
    );
};

export default ConductoresPage;