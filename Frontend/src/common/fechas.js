// Fechas y horas siempre en el huso horario de Buenos Aires (UTC-3), sin importar la zona
// del navegador. El backend devuelve la hora de Buenos Aires SIN sufijo de zona
// ("2026-12-09T14:30:00"): esos textos se muestran tal cual (ya son hora de BA) y no se
// reinterpretan con la zona del navegador. Si llega con "Z" u offset, se convierte a BA.
export const ZONA_BA = 'America/Argentina/Buenos_Aires';

const SIN_ZONA = /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2})(?::(\d{2}))?(?:\.\d+)?)?$/;
const p2 = (n) => String(n).padStart(2, '0');

const formateadorBA = new Intl.DateTimeFormat('en-GB', {
    timeZone: ZONA_BA, hourCycle: 'h23',
    year: 'numeric', month: '2-digit', day: '2-digit',
    hour: '2-digit', minute: '2-digit', second: '2-digit'
});

// Devuelve { y, m, d, hh, mm, ss } en hora de Buenos Aires, o null si el valor no es una fecha.
const aPartes = (valor) => {
    if (valor === null || valor === undefined || valor === '') return null;
    if (typeof valor === 'string') {
        const m = SIN_ZONA.exec(valor.trim());
        if (m) return { y: +m[1], m: +m[2], d: +m[3], hh: +(m[4] ?? 0), mm: +(m[5] ?? 0), ss: +(m[6] ?? 0) };
    }
    const fecha = valor instanceof Date ? valor : new Date(valor);
    if (Number.isNaN(fecha.getTime())) return null;
    const o = Object.fromEntries(formateadorBA.formatToParts(fecha).map((x) => [x.type, x.value]));
    return { y: +o.year, m: +o.month, d: +o.day, hh: +o.hour, mm: +o.minute, ss: +o.second };
};

export const formatearFecha = (valor) => {            // 09/12/2026
    const p = aPartes(valor);
    return p ? `${p2(p.d)}/${p2(p.m)}/${p.y}` : '—';
};

export const formatearHora = (valor) => {             // 14:30:05
    const p = aPartes(valor);
    return p ? `${p2(p.hh)}:${p2(p.mm)}:${p2(p.ss)}` : '—';
};

export const formatearFechaHora = (valor) => {        // 09/12/2026 14:30:05
    const p = aPartes(valor);
    return p ? `${p2(p.d)}/${p2(p.m)}/${p.y} ${p2(p.hh)}:${p2(p.mm)}:${p2(p.ss)}` : '—';
};

// "Hoy" en Buenos Aires como yyyy-mm-dd (para <input type="date"> y rangos de reportes).
export const hoyBA = () => {
    const p = aPartes(new Date());
    return `${p.y}-${p2(p.m)}-${p2(p.d)}`;
};

// Suma días a un yyyy-mm-dd sin pasar por zonas horarias (usa UTC sólo como calendario).
export const sumarDiasBA = (ymd, dias) => {
    const [y, m, d] = ymd.split('-').map(Number);
    const f = new Date(Date.UTC(y, m - 1, d + dias));
    return `${f.getUTCFullYear()}-${p2(f.getUTCMonth() + 1)}-${p2(f.getUTCDate())}`;
};