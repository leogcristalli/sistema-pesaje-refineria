# Justificación de Tecnologías y Herramientas

## 1. Elección del Lenguaje de Programación y Stack Tecnológico

Para el desarrollo del sistema **CILP** se seleccionó una arquitectura moderna basada en una API REST en el servidor y una aplicación web de página única (SPA) en el cliente. Esta arquitectura permite separar las responsabilidades de la lógica de negocio, el acceso a los datos y la interfaz de usuario, favoreciendo la mantenibilidad, la seguridad y la evolución del sistema.

### Backend: C# con ASP.NET Core (.NET 10)

Se eligió **C#** sobre el framework **ASP.NET Core** (.NET 10) por las siguientes razones:

- **Tipado fuerte y seguridad:** al ser un lenguaje fuertemente tipado, permite detectar errores durante el desarrollo y reducir inconsistencias en tiempo de ejecución, algo importante en un sistema que administra información de pesajes y operaciones logísticas.
- **Rendimiento:** ASP.NET Core ofrece un entorno eficiente para desarrollar servicios web y procesar las operaciones de consulta, planificación y registro de pesadas.
- **Ecosistema empresarial:** cuenta con integración con SQL Server y herramientas de desarrollo y depuración como Visual Studio.
- **Acceso a datos con Entity Framework Core:** se utiliza el proveedor de SQL Server para mapear las entidades y realizar las operaciones de acceso a datos sobre el esquema existente. La estructura de la base de datos no se crea ni se migra desde Entity Framework Core: se define y versiona en el proyecto de base de datos de SQL Server (`.sqlproj`), que se publica de manera independiente.
- **Seguridad de credenciales:** la cadena de conexión y la clave de firma de los tokens no se guardan en el repositorio; se administran mediante *user-secrets* de .NET.
- **Documentación de la API:** el backend expone la especificación OpenAPI, que facilita la documentación y las pruebas de los endpoints durante el desarrollo.

### Frontend: React (JavaScript) con Vite y Tailwind CSS

Para la interfaz de usuario se seleccionó la librería **React**, junto con herramientas que facilitan el desarrollo y mantenimiento:

- **Arquitectura basada en componentes:** permite construir elementos reutilizables, como tablas de órdenes, formularios de pesaje y menús, manteniendo consistencia en la interfaz.
- **Experiencia de usuario (UX):** al ser una *Single Page Application*, la navegación entre las secciones de Operaciones, Maestros y Reportes se realiza sin recargas completas de página.
- **Vite:** herramienta de construcción y servidor de desarrollo con recarga inmediata, que agiliza el ciclo de implementación y prueba.
- **Tailwind CSS:** permite aplicar estilos mediante clases utilitarias y mantener una presentación uniforme.
- **Librerías de apoyo:** React Router se utiliza para la navegación entre pantallas y la protección de rutas; Axios, para la comunicación con la API y el envío del token de sesión en las peticiones; y Lucide, para la iconografía. Las validaciones de los formularios utilizan atributos nativos de HTML y se complementan con validaciones en el backend, que constituye la instancia definitiva de control.

### Base de Datos: Microsoft SQL Server

- **Integridad de datos:** se seleccionó un motor relacional que permite representar las relaciones entre vehículos, conductores, empresas, órdenes comerciales, órdenes de transporte y pesadas mediante claves primarias, claves foráneas, restricciones e índices.
- **Coherencia con el diseño:** SQL Server es el motor definido en la especificación del proyecto y utilizado en el diseño entidad-relación.
- **Esquema versionado como código:** la estructura de la base se define en un proyecto de base de datos de SQL Server (`.sqlproj`) incluido en el repositorio. Este proyecto contiene tablas, funciones, procedimientos almacenados, triggers de auditoría y datos iniciales del sistema, roles y puntos de menú. Su publicación permite reconstruir el esquema en una nueva instancia. Los datos ficticios para pruebas se cargan por separado mediante el script `seed_demo.sql`.
- **Auditoría:** los valores por defecto y los triggers registran la fecha y el usuario de alta y de última modificación. El backend informa el ID de red del usuario autenticado mediante `dbo.pr_context_save`, lo que permite mantener la trazabilidad de las operaciones.

## 2. Seguridad y Control de Acceso

### Inicio de sesión con JWT

El usuario se autentica mediante su ID de red y contraseña (`POST /api/auth/login`). El backend emite un **JSON Web Token (JWT)** firmado mediante HS256, con una vigencia de 8 horas. El token contiene información del usuario autenticado, sus roles y los puntos de menú habilitados.

La clave de firma se almacena mediante *user-secrets* y no se incorpora al repositorio. Se eligió JWT porque permite validar las peticiones de la API sin mantener una sesión de autenticación tradicional en el servidor.

El flujo de autenticación contempla una etapa adicional cuando el usuario tiene al menos un rol asignado. Después de validar las credenciales, el backend emite un desafío temporal independiente del token de sesión. Este desafío tiene una vigencia limitada y únicamente permite completar la verificación del segundo factor. El JWT de sesión definitivo se entrega después de validar correctamente el código TOTP, evitando que una contraseña válida por sí sola habilite el acceso a los endpoints protegidos.

### Autenticación de doble factor (2FA)

Se implementó un mecanismo de autenticación de doble factor basado en TOTP (*Time-Based One-Time Password*), conforme al estándar RFC 6238.

El segundo factor es obligatorio para **todos los usuarios que tengan al menos un rol asignado**, independientemente de su perfil o de los permisos que posean. Por lo tanto, no se limita a los administradores: también deben utilizarlo los usuarios que participan en planificación, operaciones de pesaje y consulta de reportes.

Además de ingresar sus credenciales habituales, cada usuario debe validar su identidad mediante un código temporal generado por una aplicación autenticadora, como Google Authenticator, Microsoft Authenticator o Authy. Se eligió esta tecnología porque no requiere el envío de SMS ni depende de servicios externos para generar o validar los códigos.

Los códigos generados tienen una longitud de seis dígitos y una vigencia de 30 segundos. El sistema contempla una ventana de tolerancia temporal para compensar posibles diferencias entre los relojes del servidor y del dispositivo del usuario. Asimismo, impide la reutilización de un código previamente aceptado.

Para la configuración inicial, el sistema genera un secreto aleatorio que el usuario vincula con su aplicación autenticadora mediante un código QR. Dicho secreto no se almacena en texto plano, sino que se protege mediante cifrado AES-GCM, utilizando una clave derivada de la clave de configuración de JWT. De esta manera, se protege la confidencialidad e integridad de los secretos almacenados.

La implementación refuerza la protección de las cuentas frente al robo o compromiso de contraseñas, incorporando una segunda instancia de verificación. También contempla la posibilidad de restablecer la configuración del segundo factor mediante la intervención del Administrador de Sistema, para recuperar el acceso cuando el usuario pierde o cambia su dispositivo autenticador.

### Contraseñas con hash

Las contraseñas se almacenan mediante `PasswordHasher` de ASP.NET Core Identity, utilizando PBKDF2 con SHA-512, 100.000 iteraciones y un *salt* aleatorio. No se almacenan en texto plano.

El inicio de sesión responde con el mismo mensaje cuando el usuario no existe o cuando la contraseña no coincide, para evitar revelar información sobre las cuentas registradas.

### Control de acceso por roles y puntos de menú (RBAC)

Cada pantalla del sistema se representa mediante un **punto de menú**. Los roles tienen asignados los puntos de menú que habilitan y un usuario puede tener varios roles.

La asignación inicial sigue la tabla de actores definida en la especificación del proyecto. El Administrador de Sistema puede modificarla desde la aplicación.

El sistema incorpora restricciones para preservar la disponibilidad de la administración: no se puede quitar el rol Administrador de Sistema al último usuario que lo posee ni retirar de ese rol los accesos a las pantallas de Roles y Permisos y Usuarios.

### Protección de la API

Todos los endpoints requieren un usuario autenticado, excepto el endpoint de inicio de sesión, de acuerdo con la política de autorización predeterminada de ASP.NET Core.

Además, cada controlador exige el punto de menú correspondiente a su funcionalidad. Si el usuario no posee el permiso necesario, la API responde con un error 403 (Forbidden).

Las restricciones no dependen únicamente de lo que muestra la interfaz: el menú y las rutas del frontend ocultan las funcionalidades no habilitadas, pero la autorización también se verifica en el backend.

### Sesión en el navegador

El frontend guarda la sesión en `sessionStorage`, que se elimina al cerrar la pestaña del navegador. Esto resulta útil en puestos de trabajo compartidos, como los equipos utilizados en el sector de básculas.

El token se envía en cada petición a la API. Si el backend responde con un error 401 por vencimiento o invalidez del token, el frontend vuelve a la pantalla de inicio de sesión.

### Auditoría con el usuario de la aplicación

En cada conexión a la base de datos, un interceptor de Entity Framework ejecuta `dbo.pr_context_save` con el ID de red del usuario autenticado.

Los valores por defecto y los triggers de auditoría utilizan `dbo.fn_GetCurrentUser()`. De esta forma, las altas y modificaciones quedan registradas a nombre del usuario de la aplicación y no únicamente a nombre de la cuenta técnica utilizada por el servidor.

### Limitación conocida

Como los permisos viajan en el token, los cambios de roles o la baja de un usuario se aplican cuando este vuelve a iniciar sesión.

## 3. Integración de Hardware y Reconocimiento de Patentes

El sistema incorpora un módulo denominado **Device Connector**, desarrollado en .NET y desacoplado mediante la interfaz `IDeviceConnector`. Esta abstracción permite separar la lógica de negocio de las implementaciones específicas de los dispositivos utilizados durante la operación de pesaje.

### Báscula

La báscula funciona en modo simulado. Su implementación permite generar lecturas de peso para ejecutar y probar el circuito de pesaje sin depender de la conexión física con un dispositivo real.

La lectura se consume mediante la interfaz común del módulo de hardware, manteniendo desacoplado el proceso de registro de pesadas respecto de la implementación del dispositivo.

### Cámara OCR

El reconocimiento de patentes dispone de dos modos de funcionamiento:

- **Simulado:** permite emular la detección de una patente para realizar pruebas del proceso de identificación de vehículos.
- **Imagen:** utiliza reconocimiento óptico de caracteres (OCR) sobre capturas almacenadas en una carpeta. Este modo se establece como predeterminado.

El modo Imagen combina un mecanismo propio de identificación de caracteres mediante comparación con plantillas de glifos y el motor Tesseract como alternativa cuando el reconocimiento inicial no alcanza el nivel de confianza requerido.

El procesamiento contempla la normalización de las imágenes y de las patentes reconocidas, así como el almacenamiento temporal de resultados para evitar repetir innecesariamente el análisis de una misma captura.

El sistema registra información de diagnóstico del proceso de reconocimiento, incluyendo los resultados obtenidos y los casos en los que es necesario recurrir a Tesseract. La identificación resultante se utiliza para localizar las Órdenes de Transporte correspondientes al vehículo.

Esta implementación permite realizar pruebas con capturas de imágenes sin requerir una cámara física conectada al sistema y mantiene la posibilidad de incorporar una implementación de hardware real mediante la interfaz `IDeviceConnector`, sin modificar los componentes que consumen sus funcionalidades.

## 4. Herramientas para la Toma de Decisiones

El sistema no se limita a registrar las operaciones: transforma los datos de pesaje en información que permite analizar la actividad logística y apoyar la toma de decisiones.

Los indicadores y reportes se calculan a partir de los movimientos registrados en el sistema. Cuando no existen movimientos para los criterios consultados, los indicadores muestran los valores correspondientes sin recurrir a datos ficticios.

### Panel de Control (Inicio)

- **Para quién:** todos los usuarios, especialmente el operador de báscula y el Gerente de Puesto de Básculas.
- **Qué muestra:** pesajes del día, tonelaje neto de las órdenes cerradas durante el día, órdenes de transporte activas, conductores activos, actividad de pesaje reciente y estado de las básculas y cámaras.
- **Decisiones que apoya:** permite supervisar la actividad durante el turno. Por ejemplo, ante una báscula fuera de servicio o con el certificado vencido, se puede evaluar la utilización de otra báscula o el ingreso manual. La cantidad de órdenes activas y el tonelaje registrado también permiten identificar acumulaciones de trabajo y necesidades de coordinación con Logística.

### Reporte de Movimientos por Período (CU080)

- **Para quién:** Gerente de Puesto de Básculas y responsables de Logística.
- **Qué muestra:** las órdenes ejecutadas dentro de un rango de fechas, clasificadas por tipo de movimiento (recepción o despacho), con los valores de tara, bruto y neto, totales y promedio diario. También permite filtrar las órdenes replanificadas.
- **Decisiones que apoya:** permite medir el volumen real movilizado durante un período, comparar recepción y despacho, y analizar la frecuencia de replanificaciones para revisar la planificación logística y el desarrollo de las operaciones.

### Reporte de Movimientos por Producto (CU081)

- **Para quién:** Gerente de Puesto de Básculas, Logística y responsables de planificación del almacenamiento.
- **Qué muestra:** por producto, la cantidad de órdenes, el total planificado frente al peso neto real y el promedio por orden.
- **Decisiones que apoya:** permite analizar la cantidad de producto movilizada y detectar diferencias entre lo planificado y lo efectivamente pesado. Esta información puede utilizarse para revisar la planificación de las operaciones y las necesidades de almacenamiento.

### Reporte de Duración Promedio de Orden de Transporte (CU082)

- **Para quién:** Gerente de Puesto de Básculas.
- **Qué muestra:** el tiempo promedio transcurrido entre la primera y la última pesada de cada Orden de Transporte, su distribución por rangos y el detalle por orden.
- **Decisiones que apoya:** permite identificar operaciones que demandan más tiempo, analizar posibles cuellos de botella y evaluar ajustes en la organización de los turnos y en el circuito de ingreso y egreso de vehículos.

### Reporte de Frecuencia de Uso por Báscula (CU083)

- **Para quién:** Gerente de Puesto de Básculas y responsables de mantenimiento.
- **Qué muestra:** cantidad y porcentaje de pesadas registradas por báscula, incluidas las pesadas de ingreso manual que no utilizaron una báscula.
- **Decisiones que apoya:** permite comparar la distribución de las pesadas entre las básculas, identificar diferencias de utilización y detectar una cantidad elevada de ingresos manuales, que puede justificar la revisión del funcionamiento o la comunicación de los equipos. Este indicador representa la frecuencia de utilización y no el tiempo de ocupación de los dispositivos.