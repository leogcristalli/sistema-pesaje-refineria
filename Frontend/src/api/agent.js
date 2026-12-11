
import axios from 'axios';
import { leerSesion, borrarSesion } from '../auth/sesion';

const agent = axios.create({
    baseURL: 'http://localhost:5033/api',
});

// Cada request lleva el token de la sesión.
agent.interceptors.request.use(config => {
    const sesion = leerSesion();
    if (sesion?.token) config.headers.Authorization = `Bearer ${sesion.token}`;
    return config;
});

// 401 = sin sesión o token vencido: se borra la sesión y se vuelve al login.
// Los 401 de /Auth/ (credenciales o código incorrectos) los muestra la pantalla de login.
agent.interceptors.response.use(
    response => response,
    error => {
        if (error?.response?.status === 401 && !error.config?.url?.startsWith('/Auth/')) {
            borrarSesion();
            if (window.location.pathname !== '/login') {
                window.location.assign('/login?vencida=1');
            }
        }
        return Promise.reject(error);
    }
);

const responseBody = (response) => response.data;

const requests = {
    get: (url, config) => agent.get(url, config).then(responseBody),
    post: (url, body) => agent.post(url, body).then(responseBody),
    put: (url, body) => agent.put(url, body).then(responseBody),
    del: (url) => agent.delete(url).then(responseBody),
    patch: (url, body) => agent.patch(url, body).then(responseBody),
};

const createCrud = (endpoint) => ({
    list: () => requests.get(endpoint),
    details: (id) => requests.get(`${endpoint}/${id}`),
    create: (body) => requests.post(endpoint, body),
    update: (id, body) => requests.put(`${endpoint}/${id}`, body),
    delete: (id) => requests.del(`${endpoint}/${id}`),
});

const Vehiculos = {
    ...createCrud('/Vehiculos'),
    // Incluye los vehículos dados de baja (la pantalla los muestra en una pestaña aparte).
    listTodos: () => requests.get('/Vehiculos?incluirInactivos=true'),
};
const Conductores = createCrud('/Conductores');
const Productos = createCrud('/Productos');
const RazonesSociales = createCrud('/RazonesSociales');
const Basculas = createCrud('/Basculas');

const Usuarios = {
    ...createCrud('/Usuarios'),
    roles: (id) => requests.get(`/Usuarios/${id}/roles`),
    asignarRoles: (id, roles) => requests.put(`/Usuarios/${id}/roles`, { roles }),
    reiniciar2fa: (id) => requests.post(`/Usuarios/${id}/reiniciar-2fa`),
};

const TiposDocumento = {
    list: () => requests.get('/TiposDocumento'),
};

const Auth = {
    login: (idRed, password) => requests.post('/Auth/login', { idRed, password }),
    verificar2fa: (desafio, codigo) => requests.post('/Auth/2fa/verificar', { desafio, codigo }),
    iniciarEnrolamiento: (desafio) => requests.post('/Auth/2fa/enrolar/iniciar', { desafio }),
    confirmarEnrolamiento: (desafio, codigo) => requests.post('/Auth/2fa/enrolar/confirmar', { desafio, codigo }),
};

const Tanques = createCrud('/Tanques');
const DispositivosDetectores = createCrud('/DispositivosDetectores');
const Puestos = createCrud('/Puestos');
const PuntosMenu = createCrud('/PuntosMenu');
const Roles = createCrud('/Roles');

const Hardware = {
    estado: () => requests.get('/Hardware/estado'),
    imagenes: () => requests.get('/Hardware/imagenes'),
    leerPeso: (idBascula, idPlanificacion, desvioPorc = 0) =>
        requests.get(`/Hardware/basculas/${idBascula}/peso`, {
            params: { idPlanificacion, desvioPorc },
        }),
    detectarPatente: (idDispositivo, archivo) =>
        requests.post(
            `/Hardware/dispositivos/${idDispositivo}/detectar${archivo ? `?archivo=${encodeURIComponent(archivo)}` : ''}`
        ),
};

const Ordenes = {
    list: (tipo) =>
        requests.get('/Ordenes', {
            params: tipo ? { tipo } : undefined,
        }),
    disponibles: (incluirDetalle) =>
        requests.get('/Ordenes/disponibles', {
            params: incluirDetalle ? { incluirDetalle } : undefined,
        }),
    details: (idDetalle) => requests.get(`/Ordenes/${idDetalle}`),
    create: (body) => requests.post('/Ordenes', body),
    update: (idDetalle, body) => requests.put(`/Ordenes/${idDetalle}`, body),
    cancelar: (idDetalle, motivo) => requests.patch(`/Ordenes/${idDetalle}/cancelar`, { motivo }),
    delete: (idDetalle) => requests.del(`/Ordenes/${idDetalle}`),
};

const OrdenesTransporte = {
    ...createCrud('/OrdenesTransporte'),
    replanificar: (id, fecha, motivo) =>
        requests.patch(`/OrdenesTransporte/${id}/replanificar`, { fecha, motivo }),
    byPatente: (patente) => requests.get(`/OrdenesTransporte/ByPatente/${patente}`),
};

const Planificaciones = {
    ...createCrud('/Planificaciones'),
    pendientes: () => requests.get('/Planificaciones/pendientes'),
};

const Pesadas = {
    list: () => requests.get('/Pesadas'),
    create: (pesada) => requests.post('/Pesadas', pesada),
    byPlanificacion: (id) => requests.get(`/Pesadas/ByPlanificacion/${id}`),
    byOrdenTransporte: (id) => requests.get(`/Pesadas/ByOrdenTransporte/${id}`),
    ticket: (idPlanificacion) => requests.get(`/Pesadas/Ticket/${idPlanificacion}`),
};

// Las fechas se envían como YYYY-MM-DD para evitar conversiones UTC.
const Reportes = {
    duracionOrdenes: (desde, hasta) => {
        const params = {};
        if (desde) params.desde = desde;
        if (hasta) params.hasta = hasta;
        return requests.get('/Reportes/duracion-ordenes', { params });
    },

    ocupacionBasculas: (desde, hasta) => {
        const params = {};
        if (desde) params.desde = desde;
        if (hasta) params.hasta = hasta;
        return requests.get('/Reportes/ocupacion-basculas', { params });
    },

    kpis: () => requests.get('/Reportes/kpis'),

    movimientosPorPeriodo: (desde, hasta, idTipoOrden, replanificado) => {
        const params = {};
        if (desde) params.desde = desde;
        if (hasta) params.hasta = hasta;
        if (idTipoOrden !== undefined && idTipoOrden !== null && idTipoOrden !== '') {
            params.idTipoOrden = idTipoOrden;
        }
        if (replanificado !== undefined && replanificado !== null) {
            params.replanificado = replanificado;
        }
        return requests.get('/Reportes/movimientos-por-periodo', { params });
    },

    movimientosPorProducto: (desde, hasta) => {
        const params = {};
        if (desde) params.desde = desde;
        if (hasta) params.hasta = hasta;
        return requests.get('/Reportes/movimientos-por-producto', { params });
    },
};

export default {
    Auth,
    Vehiculos,
    Conductores,
    Productos,
    RazonesSociales,
    Basculas,
    Usuarios,
    TiposDocumento,
    Tanques,
    DispositivosDetectores,
    Puestos,
    PuntosMenu,
    Roles,
    Hardware,
    Ordenes,
    OrdenesTransporte,
    Planificaciones,
    Pesadas,
    Reportes,
};

// Devuelve el mensaje que manda el backend (ProblemDetails.detail, texto plano
// o errores de validación); si no hay, usa el texto por defecto.
export const getErrorMessage = (error, fallback) => {
    const data = error?.response?.data;
    if (typeof data === 'string' && data) return data;
    if (data?.detail) return data.detail;
    if (data?.errors) return Object.values(data.errors).flat().join('\n');
    return fallback;
};