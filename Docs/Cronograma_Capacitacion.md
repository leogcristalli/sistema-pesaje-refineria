# Presentación del cronograma de capacitación

## Objetivo

Que cada perfil de usuario pueda operar el sistema en forma autónoma desde el primer día de puesta en marcha. La capacitación es además la principal mitigación del riesgo **RO1 — Resistencia al cambio del personal de Balanza, Carga y Recepción**, identificado como de probabilidad alta en el análisis de riesgos.

## Modalidad

- Presencial en planta, en grupos reducidos por perfil (hasta 8 personas), sobre un entorno de prueba con los datos de demostración, que se restablecen antes de cada sesión.
- Cada sesión combina una demostración guiada con práctica individual sobre casos reales del puesto.
- Material: Manual de Usuario, guía rápida de una página por perfil y los casos de práctica.
- Evaluación: al final de cada sesión, cada participante resuelve un caso práctico completo de su puesto.
- Acompañamiento: soporte en sitio durante las dos primeras semanas de operación.

## Sesiones por perfil

<!-- requiere: usuarios,roles,puntos-menu,basculas,dispositivos -->
### S1 — Administración del sistema

- **Destinatarios:** Administrador de Sistema
- **Contenidos:** Usuarios, roles y puntos de menú, asignación de permisos, básculas y dispositivos, estado de hardware, restablecimiento de contraseñas y del doble factor de autenticación
- **Duración:** 4 h

<!-- requiere: vehiculos,conductores,productos,razones-sociales,puestos,tanques -->
### S2 — Datos maestros

- **Destinatarios:** Administrador de Negocio
- **Contenidos:** Vehículos, conductores, productos y tolerancias, razones sociales, puestos, tanques y capacidades
- **Duración:** 3 h

<!-- requiere: autorizaciones-descarga,ordenes-entrega,ordenes-transporte -->
### S3 — Planificación logística

- **Destinatarios:** Administradores de Recepción y de Despacho, Planificadores de Carga y Descarga
- **Contenidos:** Autorizaciones de descarga y órdenes de entrega, control de capacidad de tanques, órdenes de transporte, estados, modificación, replanificación y anulación
- **Duración:** 4 h

<!-- requiere: pesadas -->
### S4 — Operación de báscula

- **Destinatarios:** Personal operativo de báscula y usuarios con el rol Conductor Transporte
- **Contenidos:** Identificación del camión por patente y por cámara, pesada automática y manual con motivo, tolerancia, cierre de la orden, ticket, contingencias (báscula sin comunicación o con certificado vencido)
- **Duración:** 4 h + 2 h de práctica supervisada en puesto

<!-- requiere: reportes -->
### S5 — Reportes y toma de decisiones

- **Destinatarios:** Gerente de Puesto de Básculas y personal de Logística autorizado
- **Contenidos:** Panel de control, reportes de movimientos por período y por producto, duración de órdenes y frecuencia de uso de básculas, interpretación de los indicadores
- **Duración:** 2 h

### S6 — Repaso y consultas

- **Destinatarios:** Todos los perfiles
- **Contenidos:** Dudas frecuentes, casos reales de la primera semana de operación
- **Duración:** 1 h por grupo

## Cronograma

Se toma como referencia la semana de puesta en producción (semana **P**).

| Actividad | P−3 | P−2 | P−1 | P | P+1 | P+2 |
|---|:---:|:---:|:---:|:---:|:---:|:---:|
| Preparación del entorno de prueba y del material | X | | | | | |
| Configuración del autenticador de cada participante en su primer ingreso (15 min por persona) | | X | X | | | |
| S1 — Administración del sistema | X | | | | | |
| S2 — Datos maestros (y carga inicial de maestros) | | X | | | | |
| S3 — Planificación logística | | X | | | | |
| S4 — Operación de báscula | | | X | | | |
| S5 — Reportes y toma de decisiones | | | X | | | |
| Puesta en producción | | | | X | | |
| S6 — Repaso y consultas | | | | | X | |
| Soporte en sitio | | | | | X | X |

## Carga horaria estimada

**Carga total estimada: 19 horas** para las sesiones S1 a S5, incluyendo las 4 horas de capacitación y las 2 horas de práctica supervisada de S4.

A esta carga se suman 15 minutos por participante para la configuración inicial del autenticador y 1 hora por cada grupo para la sesión S6 de repaso y consultas.

Adicionalmente, se contempla soporte en sitio durante las dos primeras semanas de operación, cuya dedicación dependerá de las necesidades que surjan durante la puesta en producción.