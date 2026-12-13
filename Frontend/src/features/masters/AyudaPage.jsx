
import React, { useMemo, useState } from 'react';
import ReactMarkdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import { BookOpen, CalendarDays } from 'lucide-react';
import manualMd from '../../content/manual.md?raw';
import cronogramaMd from '../../content/cronograma.md?raw';
import { useAuth } from '../../auth/AuthContext';
import { PUNTOS } from '../../auth/puntosMenu';

// Ayuda y Capacitación: muestra el manual de usuario y el cronograma.
// Los textos se obtienen desde src/content.

// Misma regla de anclas que GitHub.
const slug = (texto) =>
    texto.toLowerCase()
        .trim()
        .replace(/[^\p{L}\p{N}\s-]/gu, '')
        .replace(/\s+/g, '-');

const textoDe = (children) =>
    React.Children.toArray(children)
        .map(c =>
            typeof c === 'string'
                ? c
                : c?.props?.children
                    ? textoDe(c.props.children)
                    : ''
        )
        .join('');

// El manual trae su propio índice.
// En la aplicación se reemplaza por el panel lateral.
const sinIndice = (md) =>
    md.replace(/^## Índice\n[\s\S]*?\n---\n/m, '');

// Pantalla que habilita cada sección del manual.
const PUNTO_DE_LA_SECCION = {
    pesadas: PUNTOS.PESADAS,
    'ordenes-transporte': PUNTOS.ORDENES_TRANSPORTE,
    'autorizaciones-descarga': PUNTOS.AUTORIZACIONES_DESCARGA,
    'ordenes-entrega': PUNTOS.ORDENES_ENTREGA,
    reportes: PUNTOS.REPORTES,
    vehiculos: PUNTOS.VEHICULOS,
    conductores: PUNTOS.CONDUCTORES,
    productos: PUNTOS.PRODUCTOS,
    'razones-sociales': PUNTOS.RAZONES_SOCIALES,
    basculas: PUNTOS.BASCULAS,
    tanques: PUNTOS.TANQUES,
    puestos: PUNTOS.PUESTOS,
    dispositivos: PUNTOS.DISPOSITIVOS,
    'puntos-menu': PUNTOS.PUNTOS_MENU,
    roles: PUNTOS.ROLES,
    usuarios: PUNTOS.USUARIOS,
};

// Deja solo las secciones habilitadas para el usuario.
const soloPermitidas = (md, puntos) => {
    const lineas = md.split('\n');

    const RE_MARCA = /^<!--\s*requiere:\s*([a-z0-9,\s-]+?)\s*-->$/;
    const RE_ENCABEZADO = /^(#{1,6})\s/;

    const ocultas = new Set();

    for (let i = 0; i < lineas.length; i++) {
        const marca = RE_MARCA.exec(lineas[i].trim());

        if (!marca) continue;

        const claves = marca[1]
            .split(',')
            .map(c => c.trim())
            .filter(Boolean);

        const permitida = claves.some(c =>
            puntos.includes(PUNTO_DE_LA_SECCION[c])
        );

        if (permitida) continue;

        const encabezado = RE_ENCABEZADO.exec(lineas[i + 1] ?? '');

        if (!encabezado) continue;

        // Oculta el encabezado y su contenido hasta el próximo
        // encabezado de igual o mayor jerarquía.
        const nivel = encabezado[1].length;

        for (let j = i + 1; j < lineas.length; j++) {
            const siguiente = RE_ENCABEZADO.exec(lineas[j]);

            if (
                j > i + 1 &&
                siguiente &&
                siguiente[1].length <= nivel
            ) {
                break;
            }

            ocultas.add(j);
        }
    }

    return lineas
        .filter((linea, i) =>
            !ocultas.has(i) &&
            !RE_MARCA.test(linea.trim())
        )
        .join('\n')
        .replace(/\n{3,}/g, '\n\n');
};

// Genera el índice lateral a partir de los encabezados Markdown.
// Excluye los títulos de portada.
const extraerIndice = (md) => {
    const items = [];
    let enCodigo = false;

    const titulosPortada = new Set([
        'manual de usuario',
        'sistema de gestión de pesajes',
    ]);

    for (const linea of md.split('\n')) {
        if (linea.startsWith('```')) {
            enCodigo = !enCodigo;
            continue;
        }

        if (enCodigo) continue;

        const m = /^(#{2,3})\s+(.+?)\s*$/.exec(linea);

        if (m) {
            const texto = m[2]
                .replace(/[`*_]/g, '')
                .trim();

            if (titulosPortada.has(texto.toLowerCase())) {
                continue;
            }

            items.push({
                nivel: m[1].length,
                texto,
                id: slug(texto),
            });
        }
    }

    return items;
};

// Navega hasta una sección del manual.
const irA = (id) => {
    document.getElementById(id)?.scrollIntoView({
        behavior: 'smooth',
        block: 'start',
    });
};

// Componentes visuales de Markdown.
const componentes = {
    // Título principal de portada.
    h1: ({ children }) => (
        <h1 className="text-3xl font-bold text-[#123B5D] text-center mb-3">
            {children}
        </h1>
    ),

    // Títulos de segundo nivel.
    h2: ({ children }) => {
        const texto = textoDe(children).trim().toLowerCase();

        const esTituloPortada =
            texto === 'manual de usuario';

        return (
            <h2
                id={slug(textoDe(children))}
                className={`scroll-mt-4 text-xl font-bold text-[#1769AA] mt-10 mb-3 pb-2 border-b border-blue-200 ${
                    esTituloPortada
                        ? 'text-center border-0 mt-2 mb-2'
                        : ''
                }`}
            >
                {children}
            </h2>
        );
    },

    // Subtítulos de tercer nivel.
    h3: ({ children }) => {
        const texto = textoDe(children).trim().toLowerCase();

        const esSubtituloPortada =
            texto === 'sistema de gestión de pesajes';

        return (
            <h3
                id={slug(textoDe(children))}
                className={`scroll-mt-4 text-base font-bold text-[#123B5D] mt-6 mb-2 ${
                    esSubtituloPortada
                        ? 'text-center mt-2 mb-8'
                        : ''
                }`}
            >
                {children}
            </h3>
        );
    },

    // Párrafos.
    p: ({ children }) => (
        <p className="text-sm text-slate-700 leading-relaxed my-3">
            {children}
        </p>
    ),

    // Listas.
    ul: ({ children }) => (
        <ul className="list-disc pl-6 my-3 space-y-1.5 text-sm text-slate-700">
            {children}
        </ul>
    ),

    ol: ({ children }) => (
        <ol className="list-decimal pl-6 my-3 space-y-1.5 text-sm text-slate-700">
            {children}
        </ol>
    ),

    li: ({ children }) => (
        <li className="leading-relaxed">
            {children}
        </li>
    ),

    // Texto destacado.
    strong: ({ children }) => (
        <strong className="font-semibold text-[#123B5D]">
            {children}
        </strong>
    ),

    // Recuadros informativos.
    blockquote: ({ children }) => (
        <blockquote className="my-3 border-l-4 border-blue-400 bg-blue-50/60 rounded-r-xl px-4 py-1 text-slate-700">
            {children}
        </blockquote>
    ),

    // Separadores.
    hr: () => (
        <hr className="my-6 border-blue-200" />
    ),

    // Código.
    code: ({ children }) => (
        <code className="px-1.5 py-0.5 rounded bg-blue-50 text-[12px] font-mono text-[#1769AA]">
            {children}
        </code>
    ),

    // Enlaces.
    a: ({ href, children }) => (
        href?.startsWith('#')
            ? (
                <a
                    href={href}
                    onClick={(e) => {
                        e.preventDefault();
                        irA(href.slice(1));
                    }}
                    className="text-blue-600 hover:underline"
                >
                    {children}
                </a>
            )
            : (
                <a
                    href={href}
                    target="_blank"
                    rel="noreferrer"
                    className="text-blue-600 hover:underline"
                >
                    {children}
                </a>
            )
    ),

    // Tablas.
    table: ({ children }) => (
        <div className="my-4 overflow-x-auto rounded-xl border border-blue-100">
            <table className="w-full text-sm text-left">
                {children}
            </table>
        </div>
    ),

    thead: ({ children }) => (
        <thead className="bg-[#123B5D] text-white">
            {children}
        </thead>
    ),

    th: ({ children, style }) => (
        <th
            style={style}
            className="px-3 py-2 font-bold border-b border-blue-200 whitespace-nowrap"
        >
            {children}
        </th>
    ),

    td: ({ children, style }) => (
        <td
            style={style}
            className="px-3 py-2 border-b border-blue-100 align-top text-slate-700"
        >
            {children}
        </td>
    ),
};

const AyudaPage = () => {
    const { sesion } = useAuth();

    const [activa, setActiva] = useState('manual');

    const puntosDelUsuario = sesion?.puntosMenu ?? [];

    // El manual muestra únicamente las secciones permitidas.
    const manualVisible = useMemo(
        () => soloPermitidas(
            sinIndice(manualMd),
            puntosDelUsuario
        ),
        [puntosDelUsuario.join(',')]
    );

    // Pestañas disponibles.
    const pestanas = [
        {
            id: 'manual',
            label: 'Manual de usuario',
            icono: <BookOpen size={16} />,
            md: manualVisible,
        },
        {
            id: 'cronograma',
            label: 'Cronograma de capacitación',
            icono: <CalendarDays size={16} />,
            md: cronogramaMd,
        },
    ];

    const pestana =
        pestanas.find(p => p.id === activa) ?? pestanas[0];

    const indice = useMemo(
        () => extraerIndice(pestana.md),
        [pestana.md]
    );

    return (
        <div className="space-y-6">

            {/* Encabezado de la página */}
            <div>
                <h2 className="text-2xl font-bold text-slate-800">
                    Ayuda y Capacitación
                </h2>

                <p className="text-sm text-slate-500">
                    Manual de usuario y plan de capacitación del sistema.
                    El manual muestra solo las pantallas que permiten sus roles.
                </p>
            </div>

            {/* Pestañas */}
            <div className="flex gap-2 border-b border-slate-200">
                {pestanas.map(p => (
                    <button
                        key={p.id}
                        onClick={() => setActiva(p.id)}
                        className={`flex items-center gap-2 px-4 py-2.5 text-sm font-semibold border-b-2 -mb-px transition-colors ${
                            activa === p.id
                                ? 'border-blue-600 text-blue-600'
                                : 'border-transparent text-slate-500 hover:text-slate-700'
                        }`}
                    >
                        {p.icono}
                        {p.label}
                    </button>
                ))}
            </div>

            {/* Índice y contenido */}
            <div className="flex gap-8 items-start">

                {/* Índice lateral */}
                <aside className="hidden lg:block w-64 shrink-0 sticky top-0 max-h-[calc(100vh-14rem)] overflow-y-auto bg-white border border-slate-200 rounded-2xl p-4">

                    <p className="text-[11px] font-bold text-slate-400 uppercase tracking-[0.15em] mb-3">
                        Índice
                    </p>

                    <nav className="space-y-0.5">
                        {indice.map(item => (
                            <button
                                key={item.id}
                                onClick={() => irA(item.id)}
                                className={`block w-full text-left rounded-lg px-2 py-1.5 transition-colors hover:bg-blue-50 hover:text-blue-700 ${
                                    item.nivel === 2
                                        ? 'text-[13px] font-semibold text-slate-700 mt-1.5'
                                        : 'text-xs text-slate-500 pl-5'
                                }`}
                            >
                                {item.texto}
                            </button>
                        ))}
                    </nav>
                </aside>

                {/* Contenido del documento */}
                <article className="flex-1 min-w-0 max-w-4xl bg-white border border-slate-200 rounded-2xl p-8 shadow-sm">

                    <ReactMarkdown
                        remarkPlugins={[remarkGfm]}
                        components={componentes}
                    >
                        {pestana.md}
                    </ReactMarkdown>

                </article>
            </div>
        </div>
    );
};

export default AyudaPage;
