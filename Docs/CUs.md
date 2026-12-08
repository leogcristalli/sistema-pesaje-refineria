

# Especificación Funcional: Sistema Inteligente de Gestión y Automatización de Pesajes (CILP)

Este documento contiene la lógica detallada de los Casos de Uso (CUs) para el sistema de pesaje de camiones de una refinería.

## 1. Resumen de Casos de Uso (Módulos)

El sistema se compone de 78 Casos de Uso (CU01 a CU24 y CU030 a CU083) organizados en cuatro módulos principales: Maestros, Gestión, Operaciones y Reportes.

### Módulo de Maestros (Configuración y Parametrización)

* **CU01-CU04:** Gestión de Puntos de Menú (Consultar, Ver, Modificar, Eliminar).
* **CU05-CU09:** Gestión de Roles y Permisos.
* **CU10-CU14:** Gestión de Usuarios y Autenticación.
* **CU15-CU19:** Maestro de Conductores.
* **CU20-CU24:** Maestro de Vehículos (Chasis, Acoplado, Pesos Máximos).
* **CU030-CU034:** Maestro de Productos (Densidad, Unidad de Medida).
* **CU035-CU039:** Maestro de Razones Sociales (Clientes, Proveedores, Transportistas).
* **CU040-CU044:** Dispositivos de Detección de Vehículo (Cámaras OCR).
* **CU045-CU049:** Puntos de Expedición y Recepción.
* **CU050-CU054:** Maestro de Básculas (IP, Certificados INTI, Lotes).
* **CU055-CU059:** Maestro de Tanques de Almacenamiento.

### Módulo de Gestión (Planificación Logística)
* **CU060-CU065:** Autorización de Descarga (Recepción de Crudo). Punto de menú propio; registra la orden y su detalle en `t_Orden` y `t_OrdenDetalle` (estado inicial `Borrador`).
* **CU066-CU071:** Orden de Entrega (Despacho de Productos Refinados). Punto de menú propio; comparte las tablas `t_Orden` y `t_OrdenDetalle` con sus mismos estados.
* **CU072-CU076:** Orden de Transporte. Punto de menú separado; se asocia a una Autorización de Descarga o a una Orden de Entrega existente, asignando vehículo, conductor y transportista (pasando la orden asociada a `Planificado`).

### Módulo de Operaciones (Ejecución de Pesaje)

* **CU077:** Consultar Orden de Transporte asignada a Vehículo (vía OCR/Patente).
* **CU078:** Registrar Pesada de Transporte (Tara y Peso Bruto).
* **CU079:** Emitir Ticket de Pesada.

---

## 2. Detalle de Lógica de Negocio y Reglas (CUs Críticos)

### CU078 - Registrar Pesada de Transporte

**Meta:** Registrar el peso del vehículo (Tara o Bruto) de forma automática o manual.

* **Flujo Básico:**
  1. El vehículo arriba a la báscula.
  2. El sistema identifica la **Orden de Transporte** mediante OCR (Patente).
  3. El sistema valida que la Orden esté abierta y tenga pesajes pendientes.
  4. Se obtiene la lectura en tiempo real de la báscula digital a través del **Device Connector**.
  5. **Regla de Tolerancia:** El peso capturado debe estar dentro del margen configurado para el producto/entrega.
  6. Se registra el peso correspondiente según el tipo de operación: en una Autorización de Descarga, primero se registra el Bruto y luego la Tara; en una Orden de Entrega, primero se registra la Tara y luego el Bruto.
  7. Si se completan ambos pesajes, el sistema calcula el Peso Neto y cierra la transacción.

### CU21 - Crear Vehículo (Maestro)

**Reglas de Negocio (RN):**

* **CU21-RN01:** Los campos Patente Chasis, Patente Acoplado, Peso Sin Cargar, Peso Máximo y Volumen Máximo son obligatorios.
* **CU21-RN02:** La Patente Chasis debe ser única en el sistema.
* **CU21-RN03:** Los valores de peso y volumen deben ser mayores a cero.

### CU52 - Crear Báscula (Configuración de Hardware)

**Reglas de Negocio (RN):**

* **CU52-RN05:** La fecha de "Vencimiento Certificado" (INTI) debe ser posterior a la fecha actual.
* **CU52-RN06:** La dirección IP es obligatoria, debe tener formato IPv4 y ser única.

### CU61 - Crear Autorización de Descarga

**Lógica de Flujo:**

* Se deben definir: Centro de Recepción, Material, Cantidad y Tanque de destino.
* **Validación de Capacidad:** El sistema debe verificar que la cantidad planificada no supere la capacidad máxima disponible del tanque seleccionado.

### Integridad referencial en Maestros (Modificación y Baja)

**Regla transversal de negocio:**

* Un vehículo, conductor, producto, razón social, tanque o puesto asociado a órdenes (y una báscula con pesadas) no puede modificarse ni darse de baja, para conservar la trazabilidad. Los maestros referenciados en operaciones complejas (órdenes, planificaciones o pesadas) no pueden modificarse ni darse de baja lógicamente mientras mantengan asociaciones, para preservar la trazabilidad histórica de tickets, reportes y reservas:
  * **Vehículos y Conductores:** protegidos si tienen órdenes de transporte asociadas.
  * **Productos:** protegidos si tienen detalles de órdenes asociados.
  * **Razones Sociales:** protegidas si participan en órdenes (como cliente, proveedor o transportista); además, no pueden darse de baja ni perder el rol de transportista mientras tengan vehículos activos asociados.
  * **Puestos y Tanques:** protegidos si tienen órdenes asociadas. Excepción: en un tanque con órdenes puede corregirse la **descripción** (el código y el volumen máximo quedan bloqueados). Los tanques tampoco pueden darse de baja con volumen ocupado ni reducir su capacidad por debajo del mismo.
  * **Básculas:** si registran pesadas, no pueden darse de baja ni modificar descripción, serie, lote o IP; únicamente permiten renovar el certificado habilitado y su fecha de vencimiento.

---

## 3. Arquitectura Técnica para Implementación

Pila tecnológica definida para el proyecto:

* **Arquitectura:** aplicación web de tres capas. El backend es un único proyecto ASP.NET Core con carpetas de controladores, modelos y acceso a datos (Entity Framework Core). La especificación original proponía Clean Architecture; se optó por una estructura más simple, acorde al tamaño del proyecto.
* **Backend:** .NET (WebAPI).
* **Frontend:** React JS (Single Page Application).
* **Base de Datos:** SQL Server.
* **Integración de Hardware:** * **Integración de Hardware:** módulo "Device Connector" en .NET detrás de la interfaz `IDeviceConnector`. La báscula es siempre simulada. La cámara tiene dos modos: `Simulado` y `Imagen` (por defecto), que lee con OCR las capturas de una carpeta. Un conector real solo debe implementar la misma interfaz.
* **Seguridad:** inicio de sesión con JWT, control de acceso basado en roles y puntos de menú (RBAC) y doble factor de autenticación (2FA) obligatorio para todos los usuarios con roles asignados, independientemente de su perfil. La configuración inicial se realiza mediante código QR y la verificación utiliza TOTP.

### Autenticación y doble factor

El inicio de sesión requiere credenciales válidas y, para todo usuario que tenga al menos un rol asignado, la configuración y verificación de un segundo factor de autenticación.

* **Enrolamiento:** cuando el usuario todavía no configuró el autenticador, el sistema solicita completar el enrolamiento mediante un código QR. El acceso se habilita una vez verificado un código válido.
* **Verificación:** después del enrolamiento, cada inicio de sesión requiere un código temporal de 6 dígitos generado por una aplicación autenticadora compatible con TOTP.
* **Vigencia y reutilización:** los códigos se generan en intervalos de 30 segundos y no pueden reutilizarse.
* **Desafío temporal:** luego de validar la contraseña, el sistema emite un token de desafío independiente del token de sesión. Este desafío tiene una vigencia limitada y solo permite completar el proceso de autenticación; no habilita el acceso a los endpoints protegidos.
* **Intentos fallidos:** después de 5 códigos incorrectos, el proceso queda bloqueado durante 5 minutos.
* **Restablecimiento:** el Administrador de Sistema puede restablecer el doble factor de otro usuario. En su próximo ingreso, la persona deberá configurar nuevamente su autenticador, independientemente de su rol.

Los usuarios sin roles asignados no pueden iniciar sesión. La obligatoriedad del segundo factor no depende del tipo de rol ni de los permisos de acceso a las pantallas.

---

## 4. Reportes y Métricas (Módulo Reportes)

* **CU80:** Reporte de movimientos por período (órdenes ejecutadas, filtrado por fecha de fin de ejecución y tipo de movimiento).
* **CU81:** Reporte de movimientos por producto.
* **CU82:** Cálculo de duración promedio de la Orden de Transporte (tiempo transcurrido entre la primera y la última pesada registrada).
* **CU83:** Frecuencia de ocupación por báscula para optimización de flujo.

