

# Plan de pruebas - Sistema de Gestión de Pesajes (CILP)

## 1. Objetivo y alcance

Verificar que el sistema cumple las reglas de negocio de la especificación (`Docs/CUs.md`) y las condiciones de seguridad, antes de la puesta en marcha. Cubre los módulos de acceso y seguridad, pesadas, planificación logística, maestros y reportes. El hardware se prueba mediante la abstracción Device Connector. La báscula utiliza el conector simulado, mientras que la cámara admite un modo simulado y un modo de reconocimiento a partir de imágenes, que permite verificar la identificación de patentes mediante OCR.

## 2. Estrategia

| Nivel | Qué verifica | Cómo |
|---|---|---|
| **Unitarias automáticas** | Lógica del doble factor: algoritmo TOTP, Base32, rechazo de códigos reutilizados o vencidos y cifrado del secreto | Proyecto `Backend.Tests` (xUnit): `dotnet test Backend.Tests` |
| **Integración automáticas** | Endpoints reales de la API (`WebApplicationFactory<Program>`) contra la base de demostración, organizados en las baterías del informe: migración a SQL Server, integración de módulos, operaciones de báscula, seguridad y planificación logística | Proyecto `Backend.IntegrationTests` (xUnit): `dotnet test Backend.IntegrationTests` (requiere `CILP_TEST_CONNECTION`) |
| **Funcionales manuales** | Reglas de negocio de cada módulo, de punta a punta, desde la interfaz | Casos de la sección 5, sobre los datos de demostración |
| **Seguridad** | Autenticación, doble factor, permisos por rol y aislamiento de los tokens | Casos SEG de la sección 5 y baterías de seguridad de la sección 4 |
| **Aceptación** | Que cada perfil resuelva su caso práctico con el manual | Evaluación final de cada sesión del cronograma de capacitación |

## 3. Entorno y datos

- Base de datos publicada desde `Database/` con los datos de demostración (`seed_demo.sql`). `reset_demo.sql` devuelve la base al estado inicial antes de cada ronda de pruebas.
- Backend con `dotnet run --launch-profile http` y frontend con `npm run dev`.
- Usuarios de demostración (contraseña `Demo1234!`): `YPF\ADMIN` (Administrador de Sistema) y `YPF\OPERADOR` (Gerente de Puesto de Básculas). Todos los usuarios con roles asignados deben configurar y utilizar el doble factor de autenticación para ingresar al sistema, independientemente de su rol.
- Un teléfono con una aplicación autenticadora para los casos de doble factor.

## 4. Pruebas automáticas

En total son **269 casos automáticos**: 54 unitarios y 215 de integración. Cada `[Fact]` y cada `[InlineData]` cuenta como un caso.

### Unitarias (`Backend.Tests` — 54 casos)

| Clase | Qué comprueba |
|---|---|
| `TotpTests` | Los 6 vectores oficiales del RFC 6238; aceptación del paso actual, anterior y siguiente; rechazo fuera de la ventana, de códigos incorrectos, mal formados y reutilizados; admisión de espacios; Base32 contra el ejemplo del RFC 4648; generación de secretos; dirección `otpauth` |
| `ProtectorTotpTests` | Cifrado y descifrado del secreto; que no quede en claro; resultados distintos por cada cifrado; rechazo con otra clave, con valores alterados o inexistentes; error si falta `Jwt:Key` |
| `PatentesTests` | Normalización de patentes argentinas (`AA123BB` y `AAA123`), corrección de caracteres ambiguos (`O`/`0`, `I`/`1`, `B`/`8`, `S`/`5`, `Z`/`2`, `G`/`6`), tolerancia de hasta 1 carácter y resolución de empates |

### Integración (`Backend.IntegrationTests` — 215 casos)

Levantan la API real (`WebApplicationFactory<Program>`) y la consultan por HTTP contra la base de demostración (ejecutan `reset_demo.sql` antes de cada clase; usar solo con la base de demostración). `OrdenesHelper` es una clase de apoyo que arma las órdenes de prueba; no cuenta casos.

| Batería del informe | Casos | Clases |
|---|---|---|
| Migración a SQL Server | **43** | `MaestrosTests` (25) y `MaestrosCrudTests` (18) |
| Integración de módulos | **50** | `ReportesTests` (11) e `IntegracionModulosTests` (39) |
| Operaciones de báscula | **26** | `OperacionesBasculaTests` (26) |
| Seguridad | **49** | `SeguridadTests` (25), `DobleFactorTests` (10) y `SeguridadAccesoTests` (14) |
| Planificación logística | **47** | `PlanificacionTests` (17) y `PlanificacionOrdenesTests` (30) |
| **Total de integración** | **215** | |

| Clase | Casos | Qué comprueba |
|---|---|---|
| `MaestrosTests` | 25 | Consultas de maestros por usuario logueado y alta, modificación y baja de tanques y usuarios (validaciones de código, volumen, contraseña y bloqueo de código y capacidad —pero no de la descripción— cuando el tanque tiene órdenes asociadas) |
| `MaestrosCrudTests` | 18 | Vehículos, conductores y productos: alta, modificación y baja con sus validaciones (patente repetida, pesos y volumen, razón social, tipo de documento, densidad, tolerancia y bloqueo cuando tienen órdenes asociadas) |
| `ReportesTests` | 11 | Movimientos por período (validación de fechas, períodos sin movimientos y filtro por tipo de orden), panel de control (KPIs) y exigencia de sesión |
| `IntegracionModulosTests` | 39 | Bajas lógicas, bloqueos por uso en órdenes/pesadas y validaciones de puestos, básculas (IP, certificado vencido, unicidad, renovación de certificado con pesadas previas) y razones sociales (órdenes y vehículos activos); reportes CU080 a CU083 y KPIs (formato JSON, sesión, períodos sin datos, filtros); alta de órdenes de entrega y validación de la cantidad |
| `OperacionesBasculaTests` | 26 | Búsqueda por patente (pendientes vs. cerradas), lecturas de báscula, pesadas automáticas y manuales (motivo y concurrencia), validaciones de peso y tolerancia y cierre de orden |
| `SeguridadTests` | 25 | Los 8 endpoints principales exigen sesión (401) y el operador no puede dar de alta maestros (403; el permiso se valida antes que el contenido) |
| `DobleFactorTests` | 10 | Obligatoriedad del doble factor para usuarios de distintos roles, enrolamiento TOTP, verificación, aislamiento del token de desafío, rechazo de códigos reutilizados, bloqueo tras 5 intentos fallidos y restablecimiento del 2FA por administrador |
| `SeguridadAccesoTests` | 14 | Acceso y permisos por rol sobre los endpoints de la API |
| `PlanificacionTests` | 17 | Altas de descarga, capacidad de tanque, unicidad de número de remito, cancelación (motivo, largo máximo y liberación de volumen), replanificación, modificación y baja |
| `PlanificacionOrdenesTests` | 30 | Altas de descarga con puesto, tanque y datos inexistentes; relación 1 a 1 entre orden comercial y OT; reserva proporcional y recálculo al modificar; replanificación y cancelación de órdenes cerradas, anuladas y en ejecución; listado de pendientes de pesaje |

## 5. Casos de prueba funcionales y de seguridad

Son **33 casos manuales**, con los mismos identificadores que la tabla de casos funcionales del informe. Los 33 casos se encuentran aprobados. Las demás reglas de negocio (capacidad de tanque, tolerancia, cierre de orden, unicidad de remitos, puestos, dispositivos, cancelaciones, etc.) se verifican de forma automática en las baterías de integración de la sección 4.

### Pesadas (PES)

| ID | CU | Caso | Datos de entrada | Resultado esperado | Resultado obtenido | Estado |
|---|---|---|---|---|---|---|
| PES-01 | CU077 | Buscar la orden de un camión | Patente AD345MN | Muestra la orden pendiente de ese camión, no una ya cerrada | Coincide con lo esperado | Aprobado |
| PES-02 | CU078 | Primera pesada automática | Leer de báscula, sin modificar el peso | Pesada TARA registrada como AUTO; aviso “Aguardando pesada BRUTO” | Coincide con lo esperado | Aprobado |
| PES-03 | CU078 | Segunda pesada y cierre | Leer de báscula sobre la misma orden | Calcula el peso neto y cierra la orden | Coincide con lo esperado | Aprobado |
| PES-04 | CU077 | Buscar un camión sin órdenes pendientes | Patente AD345MN luego del cierre | Informa que el vehículo no tiene órdenes pendientes de pesaje | Coincide con lo esperado | Aprobado |
| PES-05 | CU079 | Emitir e imprimir el ticket | Orden cerrada | Ticket con tara, bruto, neto y nombre de la báscula; se imprime solo el comprobante | Coincide con lo esperado | Aprobado |
| PES-06 | CU078 | Pesada manual sin motivo | Peso escrito a mano, motivo vacío | No permite registrar; exige el motivo | Coincide con lo esperado | Aprobado |
| PES-07 | CU078 | Peso fuera de tolerancia | Tara de 15800 kg y bruto de 41000 kg en una descarga de 25.500 kg planificados | Rechaza la pesada informando la diferencia y la tolerancia del producto | Coincide con lo esperado | Aprobado |
| PES-08 | CU077 | Detección por cámara | Camión con orden pendiente | Muestra la orden que corresponde al vehículo detectado | Coincide con lo esperado | Aprobado |

### Seguridad y acceso (SEG)

| ID | CU | Caso | Datos de entrada | Resultado esperado | Resultado obtenido | Estado |
|---|---|---|---|---|---|---|
| SEG-01 | CU10-14 | Login con contraseña incorrecta | YPF\ADMIN / contraseña errónea | “Usuario o contraseña incorrectos” | Coincide con lo esperado | Aprobado |
| SEG-02 | CU10-14 | Login del administrador | YPF\ADMIN | Completa la autenticación de doble factor y accede a todas las pantallas habilitadas por sus roles | Coincide con lo esperado | Aprobado |
| SEG-03 | CU10-14 | Alta de usuario con un rol | Usuario con rol Administrador de Recepción | Se crea con su rol asignado | Coincide con lo esperado | Aprobado |
| SEG-04 | CU05-09 | Usuario con permisos limitados | YPF\OPERADOR | Completa la autenticación de doble factor y ve solo Inicio, Gestión de Pesadas y Reportes | Coincide con lo esperado | Aprobado |
| SEG-05 | CU01-09 | Acceso por URL a una pantalla no permitida | YPF\OPERADOR en /usuarios | “No tiene permiso para ver esta pantalla” | Coincide con lo esperado | Aprobado |
| SEG-06 | CU060-071 | Permiso por tipo de orden | Usuario Administrador de Recepción | En el menú ve Autorizaciones de Descarga, pero no Órdenes de Entrega ni Órdenes de Transporte | Coincide con lo esperado | Aprobado |
| SEG-07 | — | Cierre de la sesión al cerrar la pestaña | Cerrar y volver a abrir el navegador | Solicita nuevamente el inicio de sesión | Coincide con lo esperado | Aprobado |
| SEG-08 | — | Auditoría con el usuario de la aplicación | Pesada registrada por YPF\OPERADOR | Las columnas de auditoría registran YPF\OPERADOR | Coincide con lo esperado | Aprobado |
| SEG-09 | CU10-14 | Alta del doble factor | Usuario con un rol asignado y sin 2FA configurado; escanear el QR y confirmar con un código | El sistema exige configurar el autenticador antes de ingresar; luego de confirmar un código válido, permite el acceso y el usuario figura con el doble factor activo, independientemente de su rol | Coincide con lo esperado | Aprobado |
| SEG-10 | CU10-14 | Ingreso con doble factor | Cerrar sesión e ingresar con contraseña y código | Con el código correcto ingresa, independientemente del rol asignado | Coincide con lo esperado | Aprobado |
| SEG-11 | CU10-14 | Código incorrecto y bloqueo | 5 códigos incorrectos seguidos | Se rechazan; al quinto el ingreso queda bloqueado 5 minutos | Coincide con lo esperado | Aprobado |
| SEG-12 | CU10-14 | Código reutilizado | Usar el mismo código en dos ingresos | El segundo uso se rechaza | Coincide con lo esperado | Aprobado |
| SEG-13 | CU10-14 | Desafío vencido | Esperar más de 5 minutos entre la contraseña y el código | Pide volver a iniciar sesión | Coincide con lo esperado | Aprobado |
| SEG-14 | CU10-14 | Restablecer el doble factor | Desde Usuarios, restablecer el de otro usuario | La persona deberá configurar nuevamente su autenticador en el próximo ingreso, independientemente del rol que tenga asignado | Coincide con lo esperado | Aprobado |
| SEG-15 | — | El desafío no es una sesión | Usar el token de desafío en GET/api/Tanques | Responde 401 | Coincide con lo esperado | Aprobado |

### Planificación logística (PLA)

| ID | CU | Caso | Datos de entrada | Resultado esperado | Resultado obtenido | Estado |
|---|---|---|---|---|---|---|
| PLA-01 | CU061 | Alta de una autorización de descarga | Crudo, tanque de destino, centro de recepción | Orden en estado Planificado y volumen reservado en el tanque | Coincide con lo esperado | Aprobado |
| PLA-02 | CU063 | Modificar una orden abierta | Nueva cantidad | Recalcula la reserva del tanque | Coincide con lo esperado | Aprobado |
| PLA-03 | CU075 | Replanificar | Nueva fecha y motivo | La orden queda Replanificada con su motivo | Coincide con lo esperado | Aprobado |

### Maestros (MAE)

| ID | CU | Caso | Datos de entrada | Resultado esperado | Resultado obtenido | Estado |
|---|---|---|---|---|---|---|
| MAE-01 | Maestros | Alta de un vehículo | Datos válidos de un vehículo, con razón social activa | El vehículo se crea y aparece en el listado | Coincide con lo esperado | Aprobado |
| MAE-02 | Maestros | Validación de datos duplicados | Intentar registrar una patente de chasis que ya pertenece a otro vehículo activo | El sistema rechaza el alta e informa que la patente ya existe | Coincide con lo esperado | Aprobado |
| MAE-03 | Maestros | Baja de un registro utilizado | Intentar dar de baja un vehículo asociado a órdenes de transporte | El sistema impide la baja y conserva el registro y su historial | Coincide con lo esperado | Aprobado |

### Reportes

| ID | CU | Caso | Datos de entrada | Resultado esperado | Resultado obtenido | Estado |
|---|---|---|---|---|---|---|
| REP-01 | CU080 | Reporte de movimientos por período | Rango de fechas que incluya órdenes cerradas | Se muestran los movimientos correspondientes al período seleccionado | Coincide con lo esperado | Aprobado |
| REP-02 | CU081 | Reporte de movimientos por producto | Rango de fechas con órdenes cerradas de distintos productos | Se muestra la cantidad movilizada agrupada por producto | Coincide con lo esperado | Aprobado |
| REP-03 | CU082 | Reporte de duración de órdenes | Órdenes cerradas con primera y última pesada registradas | Se calcula la duración entre la primera y la última pesada | Coincide con lo esperado | Aprobado |
| REP-04 | CU083 | Reporte de frecuencia de uso por báscula | Pesadas registradas en distintas básculas | Se muestra la cantidad de pesadas registradas por cada báscula | Coincide con lo esperado | Aprobado |

## 6. Registro de ejecución

| Versión probada (commit) | Responsable | Pruebas automáticas | Casos manuales aprobados | Observaciones |
|---|---|---|---|---|
| `#28` | `Miguel Rodríguez` | 34 de 34 correctas | 33 de 33 aprobados | |
| `#28` | `Miguel Rodríguez` | 145 de 145 correctas (34 unitarias + 111 de integración) | 33 de 33 aprobados | Se incorporó `Backend.IntegrationTests` y se agregó la validación de remito duplicado en `OrdenesTransporteController` |
| `#30` | `Miguel Rodríguez` | 165 de 165 correctas (54 unitarias + 111 de integración) | 33 de 33 aprobados | Se incorporó la cámara OCR por imágenes (`ImagenDeviceConnector`, `GeneradorPatente`, `PatentesTests`) |
| `#30` | `Miguel Rodríguez` | 269 de 269 correctas (54 unitarias + 215 de integración) | 33 de 33 aprobados | Se incorporaron las pruebas de integridad de maestros y de módulos (`MaestrosCrudTests`, `IntegracionModulosTests`, `PlanificacionOrdenesTests`, `SeguridadAccesoTests`) |

