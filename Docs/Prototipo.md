# Universidad Tecnológica Nacional
## Ingeniería en Sistemas de Información — 5° Año — Proyecto Final

# "CILP — Sistema de Gestión y Automatización de Pesajes"
### Entrega Final — Prototipo

**Autores:** Rodríguez, Miguel, Cristalli, Leonardo y Villa Flores, Marcelo  
**Facultad Regional:** Rosario  
**Tutor / Director:** Mario Bressano

---

## Resumen

Este documento presenta el prototipo evolutivo del **Sistema de Gestión y Automatización de Pesajes (CILP)**. Describe su objetivo, el alcance implementado respecto de la especificación funcional ([CUs.md](CUs.md)), la arquitectura en tres capas (SPA en React + Vite, API REST en ASP.NET Core .NET 10 y base de datos SQL Server versionada con SSDT), el detalle de **todas las pantallas y funcionalidades** del sistema con su descripción, los datos ficticios de demostración con los que se prueba, las instrucciones de ejecución y las limitaciones conocidas y próximos pasos.

**Palabras clave:** prototipo evolutivo; ASP.NET Core; React; SQL Server; SSDT; pesaje de camiones; OCR; RBAC; doble factor TOTP.

---

## Índice

- [Objetivo del prototipo](#objetivo-del-prototipo)
- [Alcance implementado](#alcance-implementado)
- [Arquitectura](#arquitectura)
- [Pantallas y funcionalidades del sistema](#pantallas-y-funcionalidades-del-sistema)
  - [1. Acceso y Pantalla Principal](#1-acceso-y-pantalla-principal)
  - [2. Módulo de Operaciones y Planificación Logística](#2-módulo-de-operaciones-y-planificación-logística)
  - [3. Módulo de Administración (Maestros y Seguridad)](#3-módulo-de-administración-maestros-y-seguridad)
  - [4. Módulo de Ayuda](#4-módulo-de-ayuda)
- [Datos utilizados](#datos-utilizados)
- [Cómo ejecutar el prototipo](#cómo-ejecutar-el-prototipo)
- [Limitaciones conocidas y próximos pasos](#limitaciones-conocidas-y-próximos-pasos)
- [Observaciones de la revisión del prototipo](#observaciones-de-la-revisión-del-prototipo)
- [Historial de Versiones](#historial-de-versiones)

---

## Objetivo del prototipo

El prototipo del sistema CILP demuestra que es posible digitalizar e integrar en una única plataforma web el circuito completo de ingreso, pesaje y egreso de camiones en una planta refinadora: desde el alta de las órdenes comerciales (Autorizaciones de Descarga y Órdenes de Entrega) y su planificación logística mediante Órdenes de Transporte, hasta la identificación vehicular en báscula (manual o por cámara OCR), el registro controlado de las pesadas de tara y bruto, la emisión del comprobante imprimible y el cálculo de métricas operativas sobre datos reales.

Se trata de un **prototipo evolutivo**: la base de código implementada conforma la aplicación real y se fue ampliando caso de uso por caso de uso sobre una arquitectura desacoplada y respaldada por pruebas automáticas.

---

## Alcance implementado

La siguiente tabla resume el estado de implementación de cada bloque funcional respecto de la especificación de casos de uso ([CUs.md](CUs.md)):

| Funcionalidad | Estado | Qué incluye el prototipo |
|---|---|---|
| Autenticación, JWT y Doble Factor (2FA) | Hecho | Inicio de sesión por ID de red y contraseña (CU10–CU14), enrolamiento obligatorio con código QR y TOTP (RFC 6238) para todo usuario con roles asignados, token de desafío aislado (5 min), bloqueo tras 5 intentos fallidos, prevención de reutilización de códigos y restablecimiento de 2FA por administrador. |
| Control de acceso por roles (RBAC) y Auditoría | Hecho | 8 roles iniciales y 16 puntos de menú (CU01–CU09). Validación en API mediante `[Permiso]` y renderizado dinámico en menú lateral y rutas. Auditoría automática por usuario de aplicación vía `CONTEXT_INFO` y triggers SQL. |
| Panel de Control (Dashboard) | Hecho | Indicadores reales del día (pesajes hoy, órdenes activas, tonelaje neto, conductores activos), últimas 5 pesadas registradas, estado operativo de hardware y accesos rápidos filtrados por rol. |
| Autorizaciones de Descarga y Órdenes de Entrega | Hecho | Dos pantallas y puntos de menú separados (CU060–CU071) sobre las tablas `t_Orden` y `t_OrdenDetalle`. Control obligatorio de tanque de destino en descargas y opcional de origen en entregas con conversión peso-volumen por densidad, bloqueo de edición cuando la orden pasa a `Planificado` con OT y anulación con motivo. |
| Órdenes de Transporte | Hecho | Punto de menú independiente (CU072–CU076) con relación **1 a 1** respecto de una Autorización de Descarga u Orden de Entrega abierta. Filtro automático de vehículos por transportista y capacidad útil, validación de vehículo libre en órdenes vigentes, replanificación con motivo obligatorio y eliminación que restituye la orden comercial a `Borrador`. |
| Gestión de Pesadas y Ticket | Hecho | Identificación por patente o cámara (CU077), determinación automática del orden Bruto/Tara según tipo de movimiento, registro automático por lectura de báscula o ingreso manual con motivo obligatorio (CU078), validación de peso máximo y tolerancia por producto, cierre automático de orden y ticket oficial imprimible (CU079). |
| Integración con Básculas y Cámara OCR | Simulado / Imagen | Abstracción `IDeviceConnector`. Básculas operan mediante `SimulatedDeviceConnector`. La cámara soporta modo `Simulado` y modo `Imagen` (`ImagenDeviceConnector`, activo por defecto), con OCR Tesseract sobre capturas de `Backend/camaras/`, tolerancia a confusiones de caracteres en patentes y generación automática de imágenes para vehículos sin captura. |
| Reportes & Métricas Operativas | Hecho | Tres pestañas (CU080–CU083): Operaciones & Básculas (duración promedio y distribución por rangos, ocupación por báscula), Movimientos por Período (filtro por fechas, tipo y replanificación) y Movimientos por Producto, con actualización e impresión/exportación. |
| Administración de Maestros | Hecho | 11 pantallas CRUD (CU01–CU59) con separación de activos/dados de baja donde aplica y protecciones de integridad referencial e histórica para registros con órdenes o pesadas asociadas. |
| Ayuda y Capacitación en línea | Hecho | Pantalla `/ayuda` con Manual de Usuario (filtrado automáticamente según los puntos de menú habilitados al usuario) y Cronograma de Capacitación sincronizados desde `Docs/`. |
| Pruebas automáticas y manuales | Hecho | 269 pruebas automáticas en xUnit (`54` unitarias en `Backend.Tests` + `215` de integración HTTP en `Backend.IntegrationTests`) y `33` casos funcionales/seguridad manuales documentados en [Plan_de_Pruebas.md](Plan_de_Pruebas.md). |

---

## Arquitectura

El sistema adopta una arquitectura cliente-servidor desacoplada en tres capas principales:

- **Frontend (SPA):** React 18, Vite, Tailwind CSS 4, React Router, Axios y Lucide Icons. Consume la API REST autenticada con JWT Bearer y organiza sus vistas por dominio funcional (`auth`, `dashboard`, `pesadas`, `planificacion`, `reportes`, `masters`, `layout`).
- **Backend (API REST):** C# sobre ASP.NET Core (.NET 10), Entity Framework Core (mapeo contra esquema existente sin migrations), autenticación JWT Bearer, protección de endpoints por `[Permiso]`, conector de hardware `IDeviceConnector` e interceptor `AuditoriaInterceptor` para propagar el usuario a SQL Server en cada conexión.
- **Base de datos:** SQL Server versionado mediante proyecto SSDT (`Database/Balanza.CILP.DataBase.sqlproj`) con tablas `t_*`, funciones (`dbo.fn_AhoraBuenosAires`, `dbo.fn_GetCurrentUser`), procedimientos (`dbo.pr_context_save`) y triggers de auditoría.

| Componente / Carpeta | Responsabilidad |
|---|---|
| `Backend/Auth` | Generación/validación JWT, TOTP RFC 6238, atributo `[Permiso]` y catálogo `PuntoMenu`. |
| `Backend/Controllers` | Endpoints REST por recurso (pesadas, órdenes comerciales, órdenes de transporte, planificaciones, reportes y 11 maestros). |
| `Backend/Data` | `AppDbContext` y consultas compartidas de pesaje y vigencia de órdenes. |
| `Backend/Hardware` | Interfaz `IDeviceConnector`, `SimulatedDeviceConnector`, `ImagenDeviceConnector` (Tesseract OCR) y generador automático de imágenes de patente. |
| `Backend/Infrastructure` | `AuditoriaInterceptor` (`CONTEXT_INFO`), `Reloj` (UTC-3 Buenos Aires) y manejo uniforme de errores de integridad/FK. |
| `Backend/Models` | Entidades mapeadas a las tablas `t_*` de SQL Server. |
| `Frontend/src` | Interfaz web SPA (`api/`, `auth/`, `common/`, `features/`, `layout/`, `content/`). |
| `Database/Balanza.CILP.DataBase` | Definición versionada de esquema, `sysdata`, `initdata` y scripts de demostración (`seed_demo.sql`, `reset_demo.sql`). |
| `Backend.Tests` y `Backend.IntegrationTests` | Suites unitarias (2FA TOTP, cifrado y patentes) y de integración HTTP contra base de demo. |

---

## Pantallas y funcionalidades del sistema

A continuación se describen **todas las pantallas** implementadas en la aplicación web, agrupadas según la estructura del menú y el flujo operativo del usuario, acompañadas por sus capturas reales obtenidas sobre los datos de demostración.

### 1. Acceso y Pantalla Principal

#### 1.1. Inicio de Sesión y Doble Factor 2FA (`/login`)
- **Acceso:** Público (usuarios con al menos un rol asignado).
- **Descripción:** Puerta de entrada al sistema que valida credenciales corporativas y exige la verificación en dos pasos mediante TOTP antes de emitir el token de sesión.
- **Funcionalidades:**
  - **Ingreso de credenciales:** formulario de `ID de red` (ej. `YPF\ADMIN`) y `Contraseña` con aviso específico cuando la sesión previa venció (`?vencida=1`).
  - **Enrolamiento inicial (2FA):** si el usuario no configuró su autenticador, muestra código QR (`otpauth://`) y clave secreta manual para vincular Google Authenticator, Microsoft Authenticator o Authy, requiriendo confirmar un código de 6 dígitos.
  - **Verificación de código:** en ingresos posteriores solicita únicamente el código TOTP de 6 dígitos (con bloqueo temporal de 5 minutos tras 5 intentos fallidos y rechazo de códigos ya utilizados).
  - **Redirección inteligente:** conserva la ruta solicitada antes del login si los roles del usuario la habilitan; en caso contrario dirige a Inicio.

![Figura 1: Inicio de sesión — ingreso de credenciales](capturas/fig01_login.png)
*Figura 1: Inicio de sesión — ingreso de credenciales.*

![Figura 2: Verificación en dos pasos (2FA TOTP)](capturas/fig02_login_2fa.png)
*Figura 2: Verificación en dos pasos (2FA TOTP).*

#### 1.2. Panel de Control / Inicio (`/`)
- **Acceso:** Todo usuario autenticado (no requiere punto de menú específico).
- **Descripción:** Tablero resumen del estado operativo de la refinería en el día actual, calculado directamente sobre datos reales de la base.
- **Funcionalidades:**
  - **Indicadores clave (KPIs):** tarjetas con *Pesajes Hoy*, *Órdenes de Transporte* activas, *Tonelaje Hoy* (peso neto cerrado en toneladas) y *Conductores Activos*.
  - **Actividad reciente:** listado de las últimas 5 pesadas registradas con patente, producto, tipo de pesada (TARA/BRUTO), horario y peso.
  - **Estado de Hardware:** monitoreo en línea de básculas registradas (estado operativo y vencimiento de certificado INTI) y cámaras de detección.
  - **Accesos rápidos dinámicos:** botones directos hacia *Nueva Pesada*, *Descargas*, *Entregas*, *Órdenes OT* y *Reportes*, filtrados según los permisos del usuario conectado.

![Figura 3: Panel de Control (Inicio)](capturas/fig03_dashboard.png)
*Figura 3: Panel de Control (Inicio) con KPIs, actividad reciente y estado de hardware.*

---

### 2. Módulo de Operaciones y Planificación Logística

#### 2.1. Gestión de Pesadas (`/pesadas`)
- **Rol inicial asignado:** *Conductor Transporte*.
- **Descripción:** Pantalla operativa utilizada en garita o báscula para identificar camiones con órdenes pendientes, capturar o registrar sus dos pesadas (tara y bruto) y emitir el comprobante oficial.
- **Funcionalidades:**
  - **Búsqueda manual por patente:** consulta alfanumérica (hasta 8 caracteres) que localiza la Orden de Transporte pendiente del vehículo, ignorando órdenes ya cerradas o anuladas.
  - **Detección mediante cámara OCR:** selector de capturas disponibles en `Backend/camaras/` o acceso directo a **Última captura**, procesando la imagen con Tesseract OCR para identificar la patente (con tolerancia ante caracteres ambiguos) y cargar automáticamente su orden pendiente.
  - **Registro de pesada automática o manual (modal):** determina si corresponde **BRUTO** o **TARA** (Descarga: Bruto luego Tara; Entrega: Tara luego Bruto), permite seleccionar la báscula activa con certificado vigente y presionar **Leer de báscula** (`AUTO`), o ingresar el peso manualmente (`MANUAL`) informando el motivo obligatorio.
  - **Validaciones en tiempo real:** impide superar el peso máximo del vehículo, controla que el bruto supere la tara y verifica al cierre que el peso neto se encuentre dentro de la tolerancia porcentual del producto.
  - **Emisión e impresión de Ticket (modal):** para operaciones completadas con 2 pesadas habilita el **Comprobante Oficial de Pesada** imprimible con remito, producto, transportista, vehículo, conductor, tara, bruto, neto y observaciones de ingreso manual si las hubo.

![Figura 4: Gestión de Pesadas — consulta por patente y listado de pesadas](capturas/fig04_pesadas.png)
*Figura 4: Gestión de Pesadas — consulta de orden por patente y listado de pesadas.*

![Figura 5: Comprobante Oficial de Pesada (Ticket imprimible)](capturas/fig05_ticket_pesada.png)
*Figura 5: Comprobante Oficial de Pesada (Ticket imprimible).*

#### 2.2. Autorizaciones de Descarga (`/autorizaciones-descarga`)
- **Rol inicial asignado:** *Administrador de Recepción*.
- **Descripción:** CRUD comercial dedicado a operaciones de **recepción de producto** (principalmente crudo). Comparte las tablas `t_Orden` y `t_OrdenDetalle` con las Órdenes de Entrega, pero ofrece una vista y flujo propios del área de recepción.
- **Funcionalidades:**
  - **Consulta y búsqueda:** listado filtrable por número de orden, remito, producto o proveedor, mostrando estado (`Borrador`, `Planificado`, `Definitivo`, `Anulado`) e indicador de OT asociada (`Asociada` / `Pendiente`).
  - **Alta y modificación:** captura puesto de recepción, número de remito único, proveedor activo (con rol Proveedor), fecha de cumplimiento, producto, peso/volumen (con conversión automática según densidad), indicador de movimiento interno y **tanque de destino obligatorio**.
  - **Gestión de reservas en tanque:** valida capacidad disponible al crear o modificar, reservando el volumen en el tanque seleccionado y recalculando o liberando ante cambios, anulaciones o bajas.
  - **Ver detalle, anular o eliminar:** modal de detalle completo; anulación con motivo obligatorio conservando trazabilidad histórica; eliminación definitiva permitida cuando no tiene restricciones activas.

![Figura 6: Autorizaciones de Descarga](capturas/fig06_autorizaciones_descarga.png)
*Figura 6: Listado y gestión de Autorizaciones de Descarga.*

#### 2.3. Órdenes de Entrega (`/ordenes-entrega`)
- **Rol inicial asignado:** *Administrador de Despacho*.
- **Descripción:** CRUD comercial dedicado a operaciones de **despacho de productos refinados** desde la planta. Comparte el modelo `t_Orden`/`t_OrdenDetalle` y estados (`Borrador`, `Planificado`, `Definitivo`, `Anulado`) con reglas específicas de salida de producto.
- **Funcionalidades:**
  - **Consulta y filtrado:** búsqueda rápida por remito, número de orden, producto o cliente, con indicador visual de estado y vínculo con OT.
  - **Alta y modificación:** selecciona puesto de expedición, remito, cliente activo (con rol Cliente), producto, peso/volumen, fecha de cumplimiento, movimiento interno y **tanque de origen opcional** (mostrando existencias reales y bloqueando si hay *Existencias insuficientes*).
  - **Protección frente a planificación comprometida:** si la Orden de Entrega pasó a estado `Planificado` por tener una Orden de Transporte asociada, bloquea la modificación comercial hasta que se elimine la OT (siempre que no tenga pesadas).
  - **Anulación y eliminación:** anulación con motivo conservando el registro y devolución automática del volumen descontado al tanque de origen si se informó.

![Figura 7: Órdenes de Entrega](capturas/fig07_ordenes_entrega.png)
*Figura 7: Gestión de Órdenes de Entrega para despacho de productos refinados.*

#### 2.4. Órdenes de Transporte (`/ordenes-transporte`)
- **Roles iniciales asignados:** *Planificador de Descarga* y *Planificador de Carga*.
- **Descripción:** Pantalla separada encargada de organizar el traslado físico de una Autorización de Descarga o de una Orden de Entrega mediante la asignación de transportista, vehículo y conductor. Mantiene relación **1 a 1** con la orden comercial asociada.
- **Funcionalidades:**
  - **Asociación 1 a 1 a orden comercial abierta:** el formulario ofrece exclusivamente Autorizaciones de Descarga u Órdenes de Entrega abiertas que aún no poseen una OT asociada, mostrando la cantidad total de la orden en modo de solo lectura.
  - **Asignación controlada de flota:** al elegir el transportista se filtran únicamente sus vehículos activos, se muestra la capacidad útil (`PesoMaximo - PesoSinCargas`), se deshabilitan los vehículos donde no entra la carga y se impide asignar un vehículo ya comprometido en otra OT vigente (`Planificado`, `Replanificado` o `Ejecución`).
  - **Modificación y detalle:** visualización completa de cabecera, fechas de planificación/ejecución y datos comerciales; edición habilitada solo mientras la OT no registre pesadas.
  - **Replanificación con motivo:** acción específica para reprogramar la fecha planificada (nueva fecha distinta y no anterior a hoy) dejando registro obligatorio del motivo (hasta 500 caracteres) y pasando la OT a `Replanificado`.
  - **Eliminación segura:** borra únicamente la OT y su planificación mientras no tenga pesadas (en `Ejecución` o `Ejecutado` se bloquea), devolviendo a `Borrador` a la orden comercial asociada sin eliminarla.

![Figura 8: Órdenes de Transporte](capturas/fig08_ordenes_transporte.png)
*Figura 8: Órdenes de Transporte, asociación 1 a 1 y acciones de replanificación.*

#### 2.5. Reportes & Métricas (`/reportes`)
- **Rol inicial asignado:** *Gerente de Puesto de Básculas*.
- **Descripción:** Centro analítico para consultar indicadores de eficiencia en báscula y volúmenes movilizados en planta, con soporte de impresión.
- **Funcionalidades:**
  - **Pestaña *Operaciones & Básculas* (CU082 y CU083):** filtro por rango de fechas; 4 KPIs resumen (*Duración Promedio OT*, *Órdenes Completadas*, *Total Pesadas*, *Básculas Activas*); gráfico de barras de distribución por rangos de duración; ocupación y porcentaje de uso por báscula (incluyendo pesajes manuales) y tabla detalle de duración por OT.
  - **Pestaña *Movimientos por Período* (CU080):** filtros por fecha desde/hasta, tipo de movimiento (*Entregas* / *Descargas*) y condición de replanificación (*Sí* / *No*); KPIs del período (*Total Órdenes en Período*, *Carga Total Neta Movilizada*, *Promedio Diario*) y grilla detallada con tara, bruto y neto.
  - **Pestaña *Por Producto* (CU081):** filtro de fechas opcional, comparativa gráfica de volumen relativo por producto, cantidad de OTs, total planificado, total neto real, promedio por orden y fila de total acumulado.
  - **Acciones globales:** botones **Actualizar** (recarga la pestaña activa) y **Exportar / Imprimir** (vista optimizada de impresión vía navegador).

![Figura 9: Reportes & Métricas — Operaciones & Básculas](capturas/fig09_reportes_operaciones.png)
*Figura 9: Reportes & Métricas — pestaña Operaciones & Básculas.*

![Figura 10: Reportes & Métricas — Movimientos por Período](capturas/fig10_reportes_periodos.png)
*Figura 10: Reportes & Métricas — pestaña Movimientos por Período.*

![Figura 11: Reportes & Métricas — Por Producto](capturas/fig11_reportes_productos.png)
*Figura 11: Reportes & Métricas — pestaña Por Producto.*

---

### 3. Módulo de Administración (Maestros y Seguridad)

Todas las pantallas maestras comparten la tabla unificada `CrudTable` con búsqueda instantánea, altas, ediciones y bajas con confirmación, aplicando reglas de integridad para proteger órdenes y pesadas históricas.

#### 3.1. Vehículos (`/vehiculos`)
- **Rol inicial:** *Administrador de Negocio*.
- **Descripción:** Administra camiones/cisternas habilitados para transporte de combustible y sus capacidades técnicas.
- **Funcionalidades:** pestañas **Activos** y **Dados de baja**; alta/edición de descripción (marca/modelo), patente de chasis única (con generación automática de imagen de patente en modo Imagen), patente de acoplado, peso sin carga, peso máximo, volumen máximo y razón social transportista; bloqueo ante OT vigentes y baja lógica/edición por copia cuando solo posee historial cerrado o anulado.

![Figura 12: Maestro de Vehículos](capturas/fig12_vehiculos.png)
*Figura 12: Maestro de Vehículos con pestañas Activos y Dados de baja.*

#### 3.2. Conductores (`/conductores`)
- **Rol inicial:** *Administrador de Negocio*.
- **Descripción:** Administra la nómina de choferes autorizados a operar en planta.
- **Funcionalidades:** alta, edición y baja de nombre, apellido, tipo de documento (`DNI`, `CI` o `Pasaporte`) y número alfanumérico de 6 a 12 caracteres; bloqueo ante OT vigentes y preservación histórica mediante copia en ediciones tras órdenes cerradas/anuladas.

![Figura 13: Maestro de Conductores](capturas/fig13_conductores.png)
*Figura 13: Gestión de Conductores.*

#### 3.3. Productos (`/productos`)
- **Rol inicial:** *Administrador de Negocio*.
- **Descripción:** Catálogo de productos manipulados en recepción y despacho y sus parámetros físicos de control.
- **Funcionalidades:** gestión de descripción única, densidad (utilizada en conversiones kg/litros), unidad de medida y porcentaje de tolerancia aplicado al cierre de pesadas; protección total contra edición o baja si el producto tiene órdenes asociadas.

![Figura 14: Maestro de Productos](capturas/fig14_productos.png)
*Figura 14: Gestión de Productos.*

#### 3.4. Razones Sociales (`/razones-sociales`)
- **Rol inicial:** *Administrador de Negocio*.
- **Descripción:** Registro unificado de terceros que operan con la refinería.
- **Funcionalidades:** gestión de razón social, CUIT único de 11 dígitos y asignación múltiple de roles de negocio (**Cliente**, **Proveedor**, **Transportista**); impide quitar el rol transportista o dar de baja si existen vehículos activos asociados, y protege registros con órdenes en curso.

![Figura 15: Maestro de Razones Sociales](capturas/fig15_razones_sociales.png)
*Figura 15: Gestión de Razones Sociales.*

#### 3.5. Básculas (`/basculas`)
- **Rol inicial:** *Administrador de Sistema*.
- **Descripción:** Administración de los equipos de pesaje instalados en planta y su vigencia metrológica.
- **Funcionalidades:** alta/edición de descripción, lote, serie, certificado habilitado INTI, fecha de vencimiento (debe ser futura) e IP IPv4 única; si la báscula registra pesadas previas, bloquea su baja y la edición de identidad/IP, permitiendo únicamente **renovar el certificado y su fecha de vencimiento**.

![Figura 16: Maestro de Básculas](capturas/fig16_basculas.png)
*Figura 16: Gestión de Básculas.*

#### 3.6. Tanques (`/tanques`)
- **Rol inicial:** *Administrador de Negocio*.
- **Descripción:** Control del parque de tanques de almacenamiento de crudo y derivados.
- **Funcionalidades:** gestión de código único alfanumérico, descripción y volumen máximo (el volumen ocupado se calcula solo por operaciones y no se edita manualmente); impide reducir capacidad por debajo de lo ocupado o dar de baja tanques con stock/órdenes; cuando tiene órdenes asociadas permite corregir la descripción sin alterar código ni capacidad.

![Figura 17: Maestro de Tanques](capturas/fig17_tanques.png)
*Figura 17: Gestión de Tanques.*

#### 3.7. Puestos de Expedición (`/puestos`)
- **Rol inicial:** *Administrador de Negocio*.
- **Descripción:** Administra los puestos físicos de ingreso/egreso donde se registran las operaciones.
- **Funcionalidades:** CRUD de descripción (hasta 50 caracteres), bloqueando modificación y baja cuando el puesto está referenciado en órdenes existentes.

![Figura 18: Maestro de Puestos de Expedición](capturas/fig18_puestos.png)
*Figura 18: Gestión de Puestos de Expedición y Recepción.*

#### 3.8. Dispositivos de Detección (`/dispositivos`)
- **Rol inicial:** *Administrador de Sistema*.
- **Descripción:** Mantenimiento de cámaras y dispositivos LPR/OCR de reconocimiento de patentes en barreras.
- **Funcionalidades:** alta, edición y baja de descripción (hasta 50 caracteres) y dirección IPv4 válida y única entre dispositivos activos.

![Figura 19: Maestro de Dispositivos de Detección](capturas/fig19_dispositivos.png)
*Figura 19: Gestión de Dispositivos de Detección.*

#### 3.9. Puntos de Menú (`/puntos-menu`)
- **Rol inicial:** *Administrador de Sistema*.
- **Descripción:** Catálogo de pantallas del sistema sobre las cuales se construyen los permisos RBAC (CU01–CU04).
- **Funcionalidades:** consulta, visualización de detalle en solo lectura, modificación del nombre visible y baja (quitándolo de los roles asociados), sin botón de alta por corresponder a pantallas definidas en el sistema; protege los puntos críticos *Roles y Permisos* y *Usuarios* contra baja.

![Figura 20: Catálogo de Puntos de Menú](capturas/fig20_puntos_menu.png)
*Figura 20: Puntos de Menú.*

#### 3.10. Roles y Permisos (`/roles`)
- **Rol inicial:** *Administrador de Sistema*.
- **Descripción:** Administración de perfiles funcionales y matriz de acceso a pantallas (CU05–CU09).
- **Funcionalidades:** creación, edición y baja de roles con selección granular de puntos de menú habilitados; impide eliminar roles con usuarios asignados y protege al rol *Administrador de Sistema* para que no pierda acceso a *Roles y Permisos* ni a *Usuarios*.

![Figura 21: Administración de Roles y Permisos](capturas/fig21_roles.png)
*Figura 21: Roles y Permisos.*

#### 3.11. Usuarios (`/usuarios`)
- **Rol inicial:** *Administrador de Sistema*.
- **Descripción:** Gestión de cuentas de acceso, roles y estado del doble factor de autenticación (CU10–CU14).
- **Funcionalidades:** alta y edición de ID de red único, nombre, apellido, documento (`DNI/CI/Pasaporte`), contraseña almacenada con hash PBKDF2-SHA512 (opcional en edición para mantener la actual) y asignación obligatoria de al menos un rol; indicador de estado 2FA (*Activo* / *Sin configurar*); botón **Restablecer doble factor (2FA)** para usuarios que perdieron o cambiaron su teléfono; protecciones contra auto-baja y contra dejar el sistema sin ningún usuario con rol *Administrador de Sistema*.

![Figura 22: Administración de Usuarios](capturas/fig22_usuarios.png)
*Figura 22: Administración de Usuarios, asignación de roles y estado 2FA.*

---

### 4. Módulo de Ayuda

#### 4.1. Ayuda y Capacitación (`/ayuda`)
- **Acceso:** Todo usuario autenticado (sin punto de menú específico).
- **Descripción:** Portal de documentación integrado en la aplicación que sincroniza automáticamente el Manual de Usuario y el Cronograma de Capacitación del repositorio.
- **Funcionalidades:**
  - **Dos pestañas:** *Manual de usuario* y *Cronograma de capacitación*.
  - **Filtrado automático por permisos:** mediante marcas `<!-- requiere: ... -->`, el usuario visualiza únicamente las secciones y sesiones correspondientes a las pantallas habilitadas por sus roles.
  - **Navegación lateral interactiva:** índice flotante generado a partir de los encabezados visibles con desplazamiento suave.

![Figura 23: Ayuda y Capacitación en línea](capturas/fig23_ayuda.png)
*Figura 23: Ayuda y Capacitación en línea con manual filtrado por permisos.*

---

## Datos utilizados

El prototipo incluye un script idempotente de carga de demostración ([seed_demo.sql](../Database/Balanza.CILP.DataBase/scripts/testdata/seed_demo.sql)) complementado con los datos iniciales de sistema (`initdata`) de la publicación SSDT. Todos los registros son ficticios:

| Entidad / Dato | Cantidad cargada | Detalle principal en demo |
|---|---|---|
| Puntos de menú (`t_CasoDeUso`) | 16 | 1 por cada pantalla operativa, maestra y de seguridad (initdata). |
| Roles (`t_Rol`) | 8 | Los 8 perfiles definidos en la especificación funcional (initdata). |
| Productos (`t_Producto`) | 5 | 4 operativos (*Petróleo Crudo Medanito*, *Nafta Súper*, *Gasoil Grado 3*, *Fuel Oil*) + `Producto de Demostración` libre de órdenes. |
| Razones Sociales (`t_RazonSocial`) | 6 | 1 proveedor, 2 clientes, 2 transportistas + `Empresa de Demostración S.A.` (con los 3 roles, sin órdenes). |
| Vehículos (`t_Vehiculo`) | 4 | Cisternas asignados con descripción de marca y modelo (Cisterna Scania R450 / AE123BC, Cisterna Volvo FH 460 / AF789HJ, Cisterna Iveco Stralis / AD345MN) + DM123AA sin órdenes.|
| Conductores (`t_Conductor`) | 4 | 3 conductores operativos + `Demostración, Carlos` sin órdenes. |
| Básculas (`t_Bascula`) | 3 | *Báscula Ingreso Norte*, *Báscula Egreso Sur* + `Báscula de Demostración` (`BC80-DEMO01`) sin pesadas. |
| Tanques (`t_Tanque`) | 5 | `TK-101`, `TK-205`, `TK-A1`, `TK-B1` + `TK-DEMO` (100.000 L, vacío y sin órdenes). |
| Puestos (`t_PuestoExpedicionRecepcion`) | 4 | *Puesto Principal de Básculas* (initdata), *Acceso Norte*, *Salida Sur* + `Puesto de Demostración`. |
| Dispositivos detectores (`t_DispositivoDetector`) | 2 | *Detector Barrera 1* (`192.168.1.150`) y *Detector Barrera 2* (`192.168.1.151`). |
| Usuarios demo (`t_Usuario`) | 2 | `YPF\ADMIN` (8 roles, todas las pantallas) e `YPF\OPERADOR` (Inicio, Pesadas y Reportes). Contraseña: `Demo1234!`. |
| Órdenes comerciales y OT (`t_Orden`, `t_OrdenTransporte`) | 8 | 8 operaciones en relación 1 a 1 (6 Órdenes de Entrega y 2 Autorizaciones de Descarga): 5 ya ejecutadas (historial de los últimos 6 días) y 3 pendientes (`2026006` en ejecución con bruto, `2026007` y `2026008` planificadas). |
| Pesadas (`t_Pesada`) | 11 | 10 pertenecientes a las 5 órdenes cerradas (incluyendo 1 ingreso manual justificado) + 1 pesada de bruto en curso sobre `2026006`. |

Además, el script `reset_demo.sql` permite restablecer en cualquier momento las órdenes pendientes y las reservas de tanques sin alterar los maestros creados durante las pruebas.

---

## Cómo ejecutar el prototipo

La guía completa y la solución de problemas se encuentran en [INSTALACION.md](INSTALACION.md) y el resumen en [README.md](../README.md). En síntesis, se ejecuta en cuatro pasos sobre Windows con SQL Server (Express o LocalDB), .NET SDK 10 y Node.js LTS:

1. **Publicar la base de datos:** abrir `Database/Balanza.CILP.DB.sln` en Visual Studio y publicar `Balanza.CILP.DataBase` con `Balanza.CILP.DataBase.publish.xml` (o compilar con `msbuild` y publicar con `sqlpackage`).
2. **Cargar los datos de demostración** desde la raíz del repositorio:

   ```powershell
   sqlcmd -S .\SQLEXPRESS -E -d BalanzaCILP -f 65001 -b -i Database\Balanza.CILP.DataBase\scripts\testdata\seed_demo.sql
   ```

3. **Configurar secretos y levantar el backend**, desde `Backend/`:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=BalanzaCILP;Trusted_Connection=True;TrustServerCertificate=True"
   $b = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($b))
   dotnet run --launch-profile http
   ```

4. **Ejecutar el frontend**, desde `Frontend/`:

   ```powershell
   npm install
   npm run dev
   ```

   La aplicación web queda disponible en `http://localhost:5173` (consumiendo la API en `http://localhost:5033`).

---

## Limitaciones conocidas y próximos pasos

De acuerdo con el relevamiento documentado en [INSTALACION.md](INSTALACION.md):

- **Integración con hardware físico:** las lecturas de báscula operan simuladas mediante `SimulatedDeviceConnector` y la detección por cámara utiliza imágenes locales mediante `ImagenDeviceConnector` (`Backend/camaras/`). Como próximo paso productivo, se debe implementar un conector real sobre protocolos serie/TCP de las balanzas y stream RTSP de cámaras IP detrás de `IDeviceConnector`.
- **Vigencia de permisos en el token JWT:** los puntos de menú viajan en el JWT emitido al autenticarse; por ello, un cambio de roles o la baja de un usuario tiene efecto al volver a iniciar sesión (o al vencer el token a las 8 horas).
- **Gestión de doble factor (2FA):** no implementa códigos de recuperación de respaldo (requiere reinicio por parte del Administrador de Sistema en `/usuarios`), el contador de 5 intentos fallidos reside en memoria y la clave de cifrado AES-GCM de los secretos deriva de `Jwt:Key` (si se rota dicha clave en producción, los usuarios deben re-enrolarse).
- **Control de stock en tanques:** representa reservas lógicas calculadas a partir de las órdenes comerciales y no se encuentra conectado a telemetría física de nivel en planta.
- **Unicidad de documento y CUIT:** la base admite documentos/CUIT históricos, mientras que las reglas de unicidad sobre registros activos se validan en la capa de aplicación.
