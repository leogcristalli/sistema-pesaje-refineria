# Especificación Funcional: Sistema Inteligente de Gestión y Automatización de Pesajes (CILP)

Este documento contiene la especificación funcional y la lógica de negocio del Sistema Inteligente de Gestión y Automatización de Pesajes para el Complejo Industrial La Plata (CILP). Se describen los módulos que componen el sistema, los Casos de Uso (CU), las principales reglas de negocio, las restricciones de integridad referencial y la arquitectura técnica definida para su implementación.

## 1. Resumen de Casos de Uso (Módulos)

El sistema comprende **78 Casos de Uso**, identificados desde CU01 hasta CU24 y desde CU030 hasta CU083, organizados en cuatro módulos principales: Maestros, Gestión, Operaciones y Reportes.

### 1.1. Módulo de Maestros (Configuración y Parametrización)

Este módulo comprende la administración de los datos maestros y parámetros necesarios para el funcionamiento del sistema.

- **CU01-CU04:** Gestión de Puntos de Menú (Consultar, Ver, Modificar y Eliminar).
- **CU05-CU09:** Gestión de Roles y Permisos.
- **CU10-CU14:** Gestión de Usuarios y Autenticación.
- **CU15-CU19:** Maestro de Conductores.
- **CU20-CU24:** Maestro de Vehículos (Chasis, Acoplado, Pesos Máximos).
- **CU030-CU034:** Maestro de Productos (Densidad y Unidad de Medida).
- **CU035-CU039:** Maestro de Razones Sociales (Clientes, Proveedores y Transportistas).
- **CU040-CU044:** Dispositivos de Detección de Vehículos (Cámaras OCR).
- **CU045-CU049:** Puntos de Expedición y Recepción.
- **CU050-CU054:** Maestro de Básculas (IP, Certificados INTI y Lotes).
- **CU055-CU059:** Maestro de Tanques de Almacenamiento.

### 1.2. Módulo de Gestión (Planificación Logística)

Este módulo permite administrar las órdenes comerciales y gestionar la planificación logística necesaria para ejecutar los movimientos de productos mediante el transporte automotor.

Se distinguen tres entidades funcionales:

- **CU060-CU065: Autorización de Descarga.** Permite gestionar la recepción de productos, principalmente crudo, mediante una orden comercial y su detalle. Cuenta con un punto de menú propio. En las descargas, el tanque de destino es obligatorio y se controla su capacidad disponible.
- **CU066-CU071: Orden de Entrega.** Permite gestionar el despacho de productos refinados mediante una orden comercial y su detalle. Cuenta con un punto de menú propio. El tanque de origen es opcional.
- **CU072-CU076: Orden de Transporte.** Permite planificar y gestionar el transporte asociado a una Autorización de Descarga o a una Orden de Entrega. Constituye una entidad independiente, con su propio punto de menú, planificación, asignaciones y datos de ejecución.

Las Autorizaciones de Descarga y las Órdenes de Entrega constituyen las órdenes comerciales. Se almacenan en las tablas `t_Orden` y `t_OrdenDetalle`, respectivamente, y mantienen un ciclo de vida independiente de las Órdenes de Transporte. **El estado Borrador no forma parte del flujo vigente del sistema.**

La Orden de Transporte se registra por separado y se vincula con el detalle comercial correspondiente. Para crearla, la orden comercial asociada debe encontrarse en estado **Definitivo**.

La Orden de Transporte cuenta con una etapa propia de planificación. En ella se administran los datos necesarios para organizar el movimiento, incluyendo la documentación comercial asociada, el transportista, el vehículo, el conductor, las posiciones asignadas, las cantidades y unidades de medida correspondientes y los precintos cuando corresponda.

La planificación contempla información diferenciada de fechas, entre ellas:

- Fecha de Planificación.
- Fecha de Fin de Planificación.
- Fecha de Inicio de Ejecución.
- Fecha de Fin de Ejecución.

La finalización de la planificación se realiza mediante la acción **Finalizar Planificación**. La replanificación de una Orden de Transporte contempla el registro del motivo y puede efectuarse cuando la orden se encuentra en los estados **Planificado** o **Ejecución**, de acuerdo con las reglas del proceso.

Las Autorizaciones de Descarga, las Órdenes de Entrega y las Órdenes de Transporte deben interpretarse como entidades relacionadas, pero con responsabilidades y ciclos de vida diferenciados. La planificación de transporte no debe confundirse con la creación ni con la planificación de la orden comercial.

### 1.3. Módulo de Operaciones (Ejecución de Pesaje)

Este módulo comprende las operaciones de identificación de vehículos, registro de pesadas y emisión de tickets.

- **CU077:** Consultar Orden de Transporte asignada a un vehículo mediante su patente o la detección por cámara OCR.
- **CU078:** Registrar las pesadas de un transporte mediante lectura de báscula o ingreso manual justificado.
- **CU079:** Emitir el ticket de pesada con los datos correspondientes a la operación finalizada.

### 1.4. Módulo de Reportes

Este módulo proporciona información sobre los movimientos y el funcionamiento operativo del sistema.

- **CU080:** Reporte de movimientos por período, considerando las órdenes ejecutadas y permitiendo filtrar por fecha de fin de ejecución y tipo de movimiento.
- **CU081:** Reporte de movimientos por producto.
- **CU082:** Reporte de duración promedio de las Órdenes de Transporte, calculada a partir del tiempo transcurrido entre la primera y la última pesada registrada.
- **CU083:** Reporte de frecuencia de uso por báscula, calculada a partir de la cantidad de pesadas registradas, como indicador para el análisis y la optimización del flujo operativo.

## 2. Detalle de Lógica de Negocio y Reglas

### 2.1. Gestión de Autorizaciones de Descarga y Órdenes de Entrega

Las Autorizaciones de Descarga y las Órdenes de Entrega representan las órdenes comerciales que habilitan y describen los movimientos de productos.

Cada tipo de orden dispone de su propio punto de menú y de los datos comerciales y operativos correspondientes. Ambas se relacionan con una Orden de Transporte, pero no constituyen la misma entidad.

La Orden de Transporte se genera a partir de una orden comercial en estado **Definitivo**. La orden comercial conserva su propia información y estado, mientras que la Orden de Transporte administra la planificación y posterior ejecución del transporte.

En consecuencia, las operaciones de consulta, modificación, anulación o eliminación de una orden comercial deben respetar las restricciones propias de su tipo y estado, así como las asociaciones existentes con Órdenes de Transporte.

### 2.2. Gestión de Órdenes de Transporte

La Orden de Transporte cuenta con una planificación independiente de la orden comercial asociada.

Durante su planificación se administran los datos del transporte, incluyendo:

- Orden comercial de origen.
- Transportista.
- Vehículo.
- Conductor.
- Posiciones asignadas.
- Cantidades y unidades de medida.
- Precintos asociados, cuando corresponda.
- Información de planificación y ejecución.

La planificación contempla una etapa propia y una acción para finalizarla. La finalización de esta etapa permite avanzar el proceso de acuerdo con el estado correspondiente de la Orden de Transporte.

La replanificación debe registrar obligatoriamente el motivo y se encuentra permitida cuando la Orden de Transporte está en estado **Planificado** o **Ejecución**.

#### Validaciones para la planificación

- El transportista seleccionado debe estar habilitado para operar como transportista.
- El vehículo debe pertenecer al transportista seleccionado.
- El vehículo no puede estar asignado a otra Orden de Transporte activa.
- La orden comercial asociada debe encontrarse en estado Definitivo.
- La cantidad planificada debe respetar la cantidad disponible de la orden comercial asociada.
- La cantidad planificada debe respetar la capacidad de carga del vehículo.
- Las posiciones asignadas deben mantener su numeración y sus cantidades correspondientes.
- Los precintos deben registrarse de acuerdo con los datos requeridos por la planificación.

Las modificaciones y acciones disponibles sobre una Orden de Transporte dependen de su estado y deben respetar las restricciones del proceso. La replanificación no debe confundirse con la modificación general de la orden ni con la planificación inicial.

### 2.3. CU078 - Registrar Pesada de Transporte

**Meta:** Registrar las pesadas correspondientes a una Orden de Transporte, utilizando la lectura de la báscula o un ingreso manual justificado.

**Flujo básico:**

1. El vehículo arriba a la báscula.
2. El sistema identifica la Orden de Transporte mediante la patente del vehículo, ingresada manualmente o detectada mediante OCR.
3. El sistema verifica que la Orden de Transporte se encuentre abierta y tenga pesadas pendientes.
4. Se obtiene la lectura de la báscula digital mediante la interfaz `IDeviceConnector`.
5. El sistema valida que el peso capturado y el peso neto resultante se encuentren dentro de los márgenes de tolerancia configurados para el producto y la operación.
6. Se registra la pesada correspondiente según el tipo de operación:
   - **Autorización de Descarga:** primero se registra el peso bruto y luego la tara.
   - **Orden de Entrega:** primero se registra la tara y luego el peso bruto.
7. Una vez registradas ambas pesadas, el sistema calcula el peso neto y cierra la operación.
8. Se habilita la emisión del ticket de pesada correspondiente.

**Ingreso manual:** Si la pesada no se obtiene mediante una lectura válida de la báscula, el operador puede ingresar el peso manualmente, indicando obligatoriamente el motivo. El sistema distingue los registros automáticos de los manuales, conservando la trazabilidad de la operación.

**Control de tolerancia:** El sistema compara el peso neto calculado con la cantidad planificada y la tolerancia admitida para el producto. Si la diferencia supera el margen permitido, la pesada es rechazada y no queda registrada.

### 2.4. CU21 - Crear Vehículo (Maestro)

**Reglas de Negocio (RN):**

- **CU21-RN01:** Los campos Patente Chasis, Patente Acoplado, Peso Sin Cargar, Peso Máximo y Volumen Máximo son obligatorios.
- **CU21-RN02:** La Patente Chasis debe ser única en el sistema.
- **CU21-RN03:** Los valores de peso y volumen deben ser mayores a cero.

### 2.5. CU52 - Crear Báscula (Configuración de Hardware)

**Reglas de Negocio (RN):**

- **CU52-RN05:** La fecha de Vencimiento del Certificado INTI debe ser posterior a la fecha actual.
- **CU52-RN06:** La dirección IP es obligatoria, debe tener formato IPv4 válido y ser única entre las básculas activas.

### 2.6. CU061 - Crear Autorización de Descarga

La creación de una Autorización de Descarga requiere definir el centro de recepción, el producto o material, la cantidad planificada y el tanque de destino.

**Validación de capacidad:** El sistema debe verificar que la cantidad planificada no supere la capacidad máxima disponible del tanque seleccionado. Para ello, convierte la cantidad planificada de kilogramos a litros utilizando la densidad del producto y comprueba que exista capacidad suficiente.

Al crear la autorización, se actualiza el volumen reservado del tanque. Si se modifica la cantidad planificada o el tanque seleccionado, se recalcula la reserva correspondiente. Si la orden se anula, el volumen reservado se libera.

### 2.7. Integridad Referencial en Maestros (Modificación y Baja)

Los registros maestros asociados a operaciones deben protegerse para conservar la trazabilidad histórica de las órdenes, planificaciones, pesadas, tickets y reportes.

Se establecen las siguientes restricciones:

- **Vehículos y Conductores:** no pueden modificarse ni darse de baja cuando tienen Órdenes de Transporte asociadas.
- **Productos:** no pueden modificarse ni darse de baja cuando tienen detalles de órdenes asociados.
- **Razones Sociales:** no pueden modificarse ni darse de baja cuando participan en órdenes como clientes, proveedores o transportistas. Además, no pueden darse de baja ni perder el rol de transportista mientras tengan vehículos activos asociados.
- **Puestos de Expedición y Recepción:** no pueden modificarse ni darse de baja cuando tienen órdenes asociadas.
- **Tanques:** no pueden darse de baja cuando tienen órdenes asociadas. Se permite corregir su descripción, pero el código y el volumen máximo permanecen bloqueados cuando existen asociaciones. Tampoco se permite reducir la capacidad por debajo del volumen ocupado.
- **Básculas:** cuando tienen pesadas registradas, no pueden darse de baja ni modificarse sus datos identificatorios, como descripción, serie, lote o dirección IP. Únicamente se permite renovar el certificado habilitado y actualizar su fecha de vencimiento.

Estas restricciones permiten preservar la integridad de las relaciones entre los datos maestros y las operaciones realizadas, evitando modificaciones que puedan comprometer la información histórica del sistema.

## 3. Arquitectura Técnica para Implementación

La pila tecnológica definida para el proyecto contempla una aplicación web de tres capas, con separación entre la interfaz de usuario, la lógica de negocio y el acceso a datos.

### 3.1. Arquitectura

El backend se implementa como un único proyecto ASP.NET Core, organizado en carpetas de controladores, modelos y acceso a datos mediante Entity Framework Core.

La especificación original proponía una arquitectura basada en Clean Architecture. Sin embargo, se optó por una estructura más simple, acorde con el alcance y tamaño del proyecto, manteniendo la separación de responsabilidades necesaria.

### 3.2. Tecnologías

- **Backend:** .NET (ASP.NET Core Web API).
- **Frontend:** React JS, implementado como una Single Page Application (SPA).
- **Base de Datos:** Microsoft SQL Server.
- **Acceso a datos:** Entity Framework Core.

### 3.3. Integración de Hardware

El sistema incorpora un módulo denominado **Device Connector**, desarrollado en .NET y desacoplado mediante la interfaz `IDeviceConnector`.

La integración contempla los siguientes dispositivos:

- **Báscula:** su funcionamiento es siempre simulado.
- **Cámara OCR:** dispone de dos modos de funcionamiento:
  - **Simulado:** permite emular la detección de una patente para realizar pruebas del proceso de identificación de vehículos.
  - **Imagen:** utiliza reconocimiento óptico de caracteres (OCR) sobre capturas almacenadas en una carpeta. Este modo se establece como predeterminado.

  El reconocimiento en modo Imagen combina un mecanismo propio de identificación de caracteres mediante comparación con plantillas de glifos y el motor Tesseract como alternativa cuando el reconocimiento inicial no alcanza el nivel de confianza requerido. El procesamiento contempla la normalización de las imágenes y de las patentes reconocidas, así como el almacenamiento temporal de resultados para evitar repetir innecesariamente el análisis de una misma captura.

  El sistema registra información de diagnóstico del proceso de reconocimiento, incluyendo los resultados obtenidos y los casos en los que es necesario recurrir a Tesseract. La identificación resultante se utiliza para localizar las Órdenes de Transporte correspondientes al vehículo.
### 3.4. Seguridad

El sistema implementa mecanismos de seguridad basados en:

- Autenticación mediante JWT.
- Control de acceso basado en roles y puntos de menú (RBAC).
- Doble factor de autenticación (2FA) obligatorio para todos los usuarios con al menos un rol asignado, independientemente de su perfil.

La configuración inicial del segundo factor se realiza mediante un código QR y la verificación utiliza el estándar TOTP (Time-based One-Time Password).

### 3.5. Autenticación y Doble Factor (2FA)

El inicio de sesión requiere credenciales válidas y, para todo usuario que tenga al menos un rol asignado, la configuración y verificación de un segundo factor de autenticación.

**Enrolamiento:** cuando el usuario todavía no configuró el autenticador, el sistema solicita completar el enrolamiento mediante un código QR. El acceso se habilita una vez verificado un código válido.

**Verificación:** después del enrolamiento, cada inicio de sesión requiere un código temporal de 6 dígitos generado por una aplicación autenticadora compatible con TOTP.

**Vigencia y reutilización:** los códigos se generan en intervalos de 30 segundos y no pueden reutilizarse.

**Desafío temporal:** luego de validar la contraseña, el sistema emite un token de desafío independiente del token de sesión. Este desafío tiene una vigencia limitada y solo permite completar el proceso de autenticación; no habilita el acceso a los endpoints protegidos.

**Intentos fallidos:** después de 5 códigos incorrectos, el proceso queda bloqueado durante 5 minutos.

**Restablecimiento:** el Administrador de Sistema puede restablecer el doble factor de otro usuario. En su próximo ingreso, la persona deberá configurar nuevamente su autenticador, independientemente de su rol.

Los usuarios sin roles asignados no pueden iniciar sesión. La obligatoriedad del segundo factor no depende del tipo de rol ni de los permisos de acceso a las pantallas.

## 4. Reportes y Métricas (Módulo Reportes)

El módulo de Reportes permite consultar información histórica y generar indicadores para analizar el funcionamiento del sistema y las operaciones de pesaje.

- **CU080 - Movimientos por período:** presenta las órdenes ejecutadas dentro de un período determinado. Permite filtrar por fecha de fin de ejecución y tipo de movimiento.
- **CU081 - Movimientos por producto:** presenta los movimientos agrupados por producto, permitiendo analizar las cantidades operadas en el período seleccionado.
- **CU082 - Duración de órdenes:** calcula la duración promedio de las Órdenes de Transporte, considerando el tiempo transcurrido entre la primera y la última pesada registrada para cada operación.
- **CU083 - Frecuencia de uso por báscula:** informa la cantidad de pesadas registradas por báscula durante el período consultado. Este indicador permite comparar la frecuencia de utilización de los dispositivos y analizar la distribución del flujo operativo. No representa el tiempo de ocupación de las básculas.