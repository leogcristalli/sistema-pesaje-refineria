# CILP — Sistema de Gestión y Automatización de Pesajes

Aplicación web para planificar, ejecutar y auditar el pesaje de camiones que ingresan y egresan de una refinería, desde la orden de transporte hasta el ticket de báscula y los reportes de gestión.

Proyecto Final de la carrera de Ingeniería en Sistemas de Información (Universidad Tecnológica Nacional), 2026. Es un proyecto **académico**: no tiene relación ni afiliación con YPF ni con ninguna otra empresa, y todos los datos incluidos son ficticios.

## Funcionalidades principales

- **Planificación logística:** autorizaciones de descarga (recepción de crudo) y órdenes de entrega (despacho de refinados) en pantallas separadas con control de capacidad y reserva de volumen en los tanques, y órdenes de transporte independientes asociadas en relación 1 a 1 a una orden abierta.
- **Ciclo de vida de las órdenes:** la orden comercial pasa por Borrador (sin OT), Planificado (con OT) y Definitivo (con sus dos pesadas), y puede anularse. La orden de transporte pasa por Planificado, Replanificado (con motivo), Ejecución y Ejecutado, con reglas de modificación según el estado.
- **Registro de pesadas:** identificación del camión por patente o por cámara OCR (modo simulado o sobre capturas de imágenes), lectura automática de báscula (simulada) o ingreso manual con motivo, tara y bruto según el tipo de orden, tolerancia por producto, cálculo del neto y ticket imprimible.
- **Reportes y Panel de Control:** movimientos por período y por producto, duración promedio de las órdenes, ocupación por báscula e indicadores del día, siempre calculados sobre datos reales.
- **Control de acceso:** inicio de sesión con JWT, roles configurables y permisos por pantalla, aplicados tanto en la API como en la interfaz. Todos los usuarios con roles asignados deben utilizar doble factor de autenticación (2FA mediante TOTP con una aplicación autenticadora), independientemente de su rol.
- **Auditoría:** cada alta y modificación registra fecha y usuario de la aplicación.
- **Administración de maestros:** vehículos, conductores, productos, razones sociales, básculas, tanques, puestos, dispositivos de detección, puntos de menú, roles y usuarios, con protección de integridad para registros utilizados en órdenes o pesadas. Las bajas son lógicas (no hay borrado físico): los registros dados de baja se conservan y las listas muestran solo los activos; la lista de vehículos tiene además una pestaña con los dados de baja. Los vehículos tienen una descripción opcional (marca y modelo) para reconocerlos.

## Stack

| Capa | Tecnologías |
|---|---|
| Backend | C#, ASP.NET Core (.NET 10), Entity Framework Core, autenticación JWT Bearer, OpenAPI |
| Frontend | React 18, Vite, Tailwind CSS 4, React Router, Axios, Lucide |
| Base de datos | SQL Server, proyecto de base de datos SSDT (`.sqlproj`), T-SQL (triggers, funciones, procedimientos) |
| Herramientas | Visual Studio, sqlpackage, sqlcmd, Git y GitHub |

## Arquitectura

```mermaid
flowchart LR
    subgraph Cliente
        SPA["React SPA<br/>Vite + Tailwind"]
    end

    subgraph API["API REST · ASP.NET Core"]
        AUTH["Autenticación JWT<br/>+ [Permiso] por punto de menú"]
        CTRL["Controllers"]
        EF["EF Core<br/>+ AuditoriaInterceptor"]
        DEV["IDeviceConnector"]
    end

    subgraph Hardware
        SIM["SimulatedDeviceConnector<br/>básculas y cámara simulada"]
        IMG["ImagenDeviceConnector<br/>OCR de patentes (Tesseract)"]
    end

    subgraph SQL["SQL Server · BalanzaCILP"]
        TAB["Tablas t_*"]
        TRG["Triggers de auditoría<br/>fn_GetCurrentUser()"]
        CTX["CONTEXT_INFO<br/>pr_context_save"]
    end

    SSDT["Proyecto SSDT (.sqlproj)<br/>esquema versionado"]

    SPA -- "HTTP + Bearer token" --> AUTH
    AUTH --> CTRL
    CTRL --> EF
    CTRL --> DEV
    DEV -.-> SIM
    DEV -.-> IMG
    EF -- "al abrir la conexión" --> CTX
    EF --> TAB
    TAB --> TRG
    TRG -. "lee el usuario" .-> CTX
    SSDT -- "publish (dacpac)" --> SQL
```

## Decisiones técnicas

- **Esquema versionado con SSDT, sin migrations.** La base de datos se define en un proyecto de SQL Server incluido en el repositorio, que es la fuente de verdad del esquema. El backend solo mapea las tablas con Entity Framework Core: no usa migrations ni `EnsureCreated`. La publicación compara el `.dacpac` con la base y aplica las diferencias.
- **RBAC por punto de menú con JWT.** Cada pantalla es un punto de menú, cada rol tiene puntos asignados y un usuario puede tener varios roles. El token incluye los puntos del usuario; la API los exige con el atributo `[Permiso]` (403 si faltan) y el frontend solo oculta lo que el usuario no puede usar.
- **Autenticación y autorización.** El inicio de sesión utiliza JWT y autorización basada en roles y puntos de menú (RBAC). El doble factor es obligatorio para todos los usuarios con roles asignados, independientemente de su rol. El segundo factor utiliza TOTP (RFC 6238), con configuración inicial mediante código QR, verificación en cada ingreso y protección contra la reutilización de códigos. El token temporal del desafío 2FA está aislado del token de sesión y no permite acceder a los endpoints protegidos.
- **Auditoría por usuario vía `CONTEXT_INFO` y triggers.** Un interceptor de EF Core ejecuta `dbo.pr_context_save` con el ID de red del token en cada apertura de conexión. Los valores por defecto y los triggers leen ese contexto con `dbo.fn_GetCurrentUser()`, de modo que cada registro queda a nombre de la persona y no de la cuenta técnica del servidor.
- **Device Connector detrás de `IDeviceConnector`.** La lectura de básculas y la detección de patentes se abstraen en una interfaz. Incluye `SimulatedDeviceConnector` (básculas y cámara simuladas) e `ImagenDeviceConnector` (`Hardware:Modo = "Imagen"`), que lee capturas de `Backend/camaras/` con Tesseract, tolera errores de OCR contra las órdenes pendientes y genera automáticamente imágenes para vehículos sin captura.
- **Validación de pesadas automáticas contra la lectura de la báscula.** Una pesada se registra como automática solo si el peso coincide exactamente con la última lectura de esa báscula para esa orden, y la lectura se consume al usarse. Cualquier valor tipeado o editado se registra como ingreso manual con motivo obligatorio.
- **Fechas y horas en huso horario de Buenos Aires.** El backend toma la hora de una clase `Reloj` (UTC-3, sin depender de la zona del servidor), la base de datos usa `dbo.fn_AhoraBuenosAires()` en los valores por defecto y triggers de auditoría, y el frontend formatea con `common/fechas.js`. Los tokens JWT y el TOTP siguen en UTC.
- **Baja y modificación de maestros sin perder el histórico.** Todas las bajas son lógicas: el registro se conserva y deja de ofrecerse en las altas. Vehículos y conductores solo se bloquean si tienen órdenes de transporte vigentes; con órdenes solo históricas, la modificación se hace por copia (registro nuevo y el original dado de baja), de modo que las órdenes cerradas conservan los datos de su momento. Las razones sociales bloquean la modificación y la baja si tienen órdenes asociadas, y la baja si tienen vehículos activos.
- **Scripts de demo idempotentes.** Los datos de sistema se cargan con `MERGE` en cada publicación, los datos iniciales solo insertan lo que falta y los scripts de demostración pueden ejecutarse repetidamente sin duplicar datos; `reset_demo.sql` devuelve la demo a su estado inicial.

## Inicio rápido

Requisitos: SQL Server (Express o LocalDB), .NET SDK 10, Node.js LTS, `sqlcmd` y Visual Studio con SQL Server Data Tools (o `sqlpackage`). La guía completa, con LocalDB y solución de problemas, está en [Docs/INSTALACION.md](Docs/INSTALACION.md).

1. **Publicar la base de datos:** publicar `Database/Balanza.CILP.DataBase` con el perfil `Balanza.CILP.DataBase.publish.xml`, que crea la base `BalanzaCILP` en `.\SQLEXPRESS`.
2. **Cargar los datos de demostración**, desde la raíz del repositorio:

   ```powershell
   sqlcmd -S .\SQLEXPRESS -E -d BalanzaCILP -f 65001 -b -i Database\Balanza.CILP.DataBase\scripts\testdata\seed_demo.sql
   ```

3. **Configurar y ejecutar el backend**, desde `Backend/` en PowerShell:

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

   La aplicación queda disponible en `http://localhost:5173`.

Usuarios de demostración (contraseña `Demo1234!`):

| Usuario | Acceso |
|---|---|
| `YPF\ADMIN` | Todos los roles y pantallas |
| `YPF\OPERADOR` | Inicio, Gestión de Pesadas y Reportes |

Ambos usuarios deben configurar el doble factor de autenticación durante su primer ingreso, si todavía no lo tienen habilitado. Una vez configurado, deberán ingresar un código válido de su aplicación autenticadora cada vez que inicien sesión.

## Estructura del repositorio

```text
├── Backend/            API REST en ASP.NET Core
│   ├── Auth/           Atributo [Permiso] y catálogo de puntos de menú
│   ├── Controllers/    Endpoints por recurso
│   ├── Data/           AppDbContext y consultas de pesaje
│   ├── Hardware/       IDeviceConnector, simulador y conector OCR por imágenes
│   ├── Infrastructure/ Interceptor de auditoría y manejo de errores de FK
│   └── Models/         Entidades mapeadas a las tablas t_*
├── Backend.Tests/            Pruebas unitarias del doble factor (xUnit)
├── Backend.IntegrationTests/ Pruebas de integración HTTP contra la base de demo (xUnit)
├── Frontend/           SPA en React + Vite
│   └── src/
│       ├── api/        Cliente HTTP (axios)
│       ├── auth/       Login, sesión y puntos de menú del usuario
│       ├── common/     Componentes compartidos (CrudTable, etc.)
│       ├── features/   Pantallas: dashboard, maestros, pesadas, planificación, reportes
│       └── layout/     Menú lateral y estructura general
├── Database/           Proyecto de base de datos de SQL Server (.sqlproj)
│   └── Balanza.CILP.DataBase/
│       ├── tables/, functions/, storedprocedures/
│       └── scripts/    Datos de sistema, datos iniciales y datos de demostración
└── Docs/               Documentación
```

## Documentación

- [Instalación y configuración](Docs/INSTALACION.md): guía completa, permisos, limitaciones conocidas y solución de problemas.
- [Manual de usuario](Docs/Manual_Usuario_CILP.md): uso de cada pantalla. También se muestra dentro de la aplicación, en **Ayuda y Capacitación**.
- [Cronograma de capacitación](Docs/Cronograma_Capacitacion.md): sesiones por perfil y plan de puesta en marcha. También se muestra en **Ayuda y Capacitación**.
- [Plan de pruebas](Docs/Plan_de_Pruebas.md): estrategia, pruebas automáticas y casos funcionales y de seguridad.
- [Especificación funcional](Docs/CUs.md): casos de uso y reglas de negocio.
- [Prototipo y pantallas](Docs/Prototipo.md): alcance implementado, arquitectura y detalle de todas las pantallas y funcionalidades del sistema.
- [Justificación de tecnologías](Docs/Justificacion_Tecnologia.md): elección del stack y herramientas para la toma de decisiones.
- [Diagrama entidad-relación](Docs/DER.png): modelo de datos. Corresponde a una etapa anterior del diseño y puede no coincidir exactamente con el esquema actual; la referencia vigente es `Database/Balanza.CILP.DataBase/tables`.