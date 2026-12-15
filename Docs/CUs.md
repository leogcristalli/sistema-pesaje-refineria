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

Las Autorizaciones de Descarga y las Órdenes de Entrega constituyen las órdenes comerciales. Se almacenan en las tablas `t_Orden` y `t_OrdenDetalle`, respectivamente, y mantienen un ciclo de vida independiente de las Órdenes de Transporte. Una orden comercial se crea en estado **Borrador** (todavía sin Orden de Transporte), pasa a **Planificado** cuando se le asocia una OT, a **Definitivo** cuando se completan sus dos pesadas (tara y bruto) y a **Anulado** si se cancela.

La Orden de Transporte se registra por separado y se vincula con el detalle comercial correspondiente. La relación es uno a uno: para crearla, la orden comercial asociada debe estar abierta (ni cerrada ni anulada) y no tener ya otra Orden de Transporte.

La Orden de Transporte cuenta con una etapa propia de planificación. En ella se administran los datos necesarios para organizar el movimiento: la orden comercial asociada, el transportista, el vehículo, el conductor y la fecha planificada. La cantidad planificada es el peso total de la orden comercial. El sistema no administra posiciones ni precintos.

La planificación contempla información diferenciada de fechas, entre ellas:

- Fecha de Planificación.
- Fecha de Fin de Planificación.
- Fecha de Inicio de Ejecución.
- Fecha de Fin de Ejecución.

Al guardarse, la Orden de Transporte queda en estado **Planificado** y se registra la fecha de fin de planificación; no existe una acción separada para finalizarla. La replanificación exige informar el motivo y una nueva fecha, deja la OT en estado **Replanificado** y solo puede efectuarse mientras la orden esté abierta y sin pesadas registradas. La primera pesada pasa la OT a **Ejecución** y la segunda a **Ejecutado**; desde la primera pesada la OT ya no puede modificarse, replanificarse ni eliminarse.

Las Autorizaciones de Descarga, las Órdenes de Entrega y las Órdenes de Transporte deben interpretarse como entidades relacionadas, pero con responsabilidades y ciclos de vida diferenciados. La planificación de transporte no debe confundirse con la creación ni con la planificación de la orden comercial.

### 1.3. Módulo de Operaciones (Ejecución de Pesaje)

Este módulo comprende las operaciones de identificación de vehículos, registro de pesadas y emisión de tickets.

- **CU077:** Consultar Orden de Transporte asignada a un vehículo mediante su patente o la detección por cámara OCR.
- **CU078:** Registrar las pesadas de un transporte mediante lectura de báscula o ingreso manual justificado.
- **CU079:** Emitir el ticket de pesada con los datos correspondientes a la operación finalizada.

### 1.4. Módulo de Reportes

Este módulo proporciona información sobre los movimientos y el funcionamiento operativo del sistema.

- **CU080:** Reporte de movimientos por período, considerando las órdenes ejecutadas y permitiendo filtrar por fecha de fin de ejecución y tipo de movimiento.
- **CU081:** Reporte de movimientos por producto, con filtro opcional por fecha de fin de ejecución y validación del rango cuando se informan ambas fechas.
- **CU082:** Reporte de duración promedio de las Órdenes de Transporte, calculada a partir del tiempo transcurrido entre la primera y la última pesada registrada, con filtro opcional por fecha de fin de ejecución.
- **CU083:** Reporte de frecuencia de uso por báscula, calculada a partir de la cantidad de pesadas registradas, con filtro opcional por fecha y validación del rango informado.

## 2. Detalle de Lógica de Negocio y Reglas

### 2.1. Gestión de Autorizaciones de Descarga y Órdenes de Entrega

Las Autorizaciones de Descarga y las Órdenes de Entrega representan las órdenes comerciales que habilitan y describen los movimientos de productos.

Cada tipo de orden dispone de su propio punto de menú y de los datos comerciales y operativos correspondientes. Ambas se relacionan con una Orden de Transporte, pero no constituyen la misma entidad.

La Orden de Transporte se genera a partir de una orden comercial abierta que todavía no tiene una OT. La orden comercial conserva su propia información y estado, mientras que la Orden de Transporte administra la planificación y posterior ejecución del transporte.

En consecuencia, las operaciones de consulta, modificación, anulación o eliminación de una orden comercial deben respetar las restricciones propias de su tipo y estado, así como las asociaciones existentes con Órdenes de Transporte.

**Restricción de modificación de Órdenes de Entrega:** una Orden de Entrega que se encuentre en estado **Planificado** y tenga una Orden de Transporte asociada no puede modificarse. Para realizar cambios en sus datos comerciales, debe eliminarse previamente la OT asociada, siempre que esta no tenga pesadas registradas. Al eliminar la OT, la orden comercial vuelve a **Borrador** si no le quedan otras OT activas. Una vez restablecido ese estado, pueden realizarse las modificaciones permitidas.

Esta restricción evita modificar los datos comerciales de una operación que ya se encuentra comprometida en una planificación de transporte. No debe confundirse con la anulación de la orden comercial, que conserva el registro y su motivo.

### 2.2. Gestión de Órdenes de Transporte

La Orden de Transporte vincula una orden comercial (Autorización de Descarga u Orden de Entrega) con un transportista, un vehículo y un conductor, y cuenta con una planificación independiente de la orden comercial asociada.

Al crearla se indican:

- Orden comercial de origen.
- Transportista.
- Vehículo.
- Conductor.
- Fecha planificada.

La cantidad planificada es el peso total de la orden comercial y no se edita en la OT. El sistema no administra posiciones ni precintos.

Al guardar, la OT queda en estado **Planificado**, se registra la fecha de fin de planificación y la orden comercial pasa de Borrador a Planificado. No existe una acción separada de «Finalizar Planificación».

La replanificación debe registrar obligatoriamente el motivo y una nueva fecha (distinta de la actual y no anterior a hoy), deja la OT en estado **Replanificado** y se encuentra permitida mientras la orden esté abierta y sin pesadas registradas; no está disponible cuando la OT está en **Ejecución** o **Ejecutado**.

#### Validaciones para la planificación

- La orden comercial asociada debe estar abierta y activa (ni cerrada ni anulada); la pantalla ofrece solo las que todavía no tienen una OT.
- La cantidad debe ser mayor que cero, admitir como máximo dos decimales y no superar 99.999.999,99 kg.
- La fecha planificada no puede ser anterior a hoy (al crear la OT).
- El transportista, el vehículo y el conductor deben existir y estar activos.
- **CU073-RN04:** Un vehículo solo puede asignarse a la Orden de Transporte cuando no se encuentre asignado a otra Orden de Transporte en estado Planificado, Ejecución o Replanificado. Al modificar una OT no se considera la propia OT.
- **CU073-RN05:** El vehículo asignado a la Orden de Transporte debe pertenecer a la razón social indicada como transportista. En pantalla, al elegir el transportista solo se ofrecen sus vehículos.
- La cantidad planificada debe respetar la capacidad de carga del vehículo, entendida como su capacidad útil (peso máximo menos peso sin carga). Con una carga mayor, el peso bruto superaría el peso máximo del vehículo o el neto quedaría fuera de la tolerancia del producto, y la orden no podría pesarse. Si la carga no entra, debe elegirse otro vehículo o reducirse la cantidad de la orden.

La modificación, la replanificación y la eliminación de una Orden de Transporte solo se habilitan mientras la orden esté abierta y sin pesadas registradas. **Por lo tanto, una OT solo puede eliminarse antes de que comience su ejecución. Una vez registrada la primera pesada, la OT pasa a estado Ejecución y ya no puede eliminarse, modificarse ni replanificarse. Esta restricción también se mantiene cuando la OT alcanza el estado Ejecutado.**

Al eliminar una OT que todavía no tiene pesadas, la orden comercial vuelve a Borrador si no le quedan OT activas. La replanificación no debe confundirse con la modificación general de la orden ni con la planificación inicial.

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
- **CU21-RN02:** La Patente Chasis debe ser única entre los vehículos activos.
- **CU21-RN03:** Los valores de peso y volumen deben ser mayores a cero.
- **CU21-RN04:** Todo vehículo se vincula a una razón social, que debe existir y estar activa. La pantalla ofrece solo las razones sociales con rol Transportista.
- **CU21-RN05:** La descripción es opcional, admite hasta 50 caracteres y se registra como marca y modelo, sin la patente. No es única: dos vehículos pueden tener la misma descripción. La pantalla la muestra junto a las patentes para reconocer el vehículo en las listas.

**Baja y consulta:** la baja de un vehículo es lógica (`Activo_Vehiculo = 0`): el registro se conserva y deja de ofrecerse en las altas. La pantalla de vehículos tiene dos pestañas, **Activos** y **Dados de baja**, y la segunda permite consultar los registros dados de baja con su descripción. La modificación por copia conserva la descripción editada en el registro nuevo.

**Vínculo con la razón social (transportista):** el vehículo pertenece a la razón social que lo opera. Ese vínculo es el que se controla al crear o modificar una Orden de Transporte (CU073-RN05). Una razón social no puede darse de baja ni perder el rol de transportista mientras tenga vehículos activos asociados. Si una razón social con historial se modifica (la modificación se realiza por copia), sus vehículos activos pasan automáticamente al registro nuevo.

### 2.5. CU52 - Crear Báscula (Configuración de Hardware)

**Reglas de Negocio (RN):**

- **CU52-RN05:** La fecha de Vencimiento del Certificado INTI debe ser posterior a la fecha actual.
- **CU52-RN06:** La dirección IP es obligatoria, debe tener formato IPv4 válido y ser única entre las básculas activas.

### 2.6. CU061 - Crear Autorización de Descarga

La creación de una Autorización de Descarga requiere definir el centro de recepción, el producto o material, la cantidad planificada y el tanque de destino.

**Validación de capacidad:** El sistema debe verificar que la cantidad planificada no supere la capacidad máxima disponible del tanque seleccionado. Para ello, convierte la cantidad planificada de kilogramos a litros utilizando la densidad del producto y comprueba que exista capacidad suficiente.

Al crear la autorización, se actualiza el volumen reservado del tanque. Si se modifica la cantidad planificada o el tanque seleccionado, se recalcula la reserva correspondiente. Si la orden se anula, el volumen reservado se libera.

**Órdenes de Entrega y existencias:** cuando una Orden de Entrega indica un tanque de origen, el sistema convierte la cantidad planificada a litros con la densidad del producto y verifica que el tanque tenga existencias suficientes (volumen ocupado). Si no alcanzan, rechaza la orden. Al crearla se descuenta ese volumen del tanque; si la orden se modifica, se cancela o se elimina, el volumen se devuelve sin superar la capacidad máxima. En pantalla, la lista de tanques muestra la capacidad disponible en las descargas y las existencias en las entregas.

### 2.7. Validaciones funcionales complementarias

Las siguientes reglas se aplican tanto en las operaciones de alta como de modificación cuando corresponda. Las validaciones se ejecutan en el backend para asegurar que las restricciones se cumplan independientemente de los controles de la interfaz.

#### Usuarios (CU011 y CU013)

- **CU011-RN03 / CU013-RN03:** Es obligatorio asignar al menos un rol válido al usuario. El sistema no permite guardar un usuario sin roles asignados.
- **CU011-RN04 / CU013-RN04:** El formato del número de documento debe corresponder al tipo seleccionado:
  - **DNI:** únicamente caracteres numéricos, con una longitud de 7 u 8 dígitos.
  - **CI:** únicamente caracteres numéricos, con una longitud de 6 a 10 dígitos.
  - **Pasaporte:** caracteres alfanuméricos, con una longitud de 6 a 12 caracteres.

#### Conductores (CU016 y CU018)

- **CU016-RN03 / CU018-RN03:** El formato del número de documento debe corresponder al tipo seleccionado:
  - **DNI:** únicamente caracteres numéricos, con una longitud de 7 u 8 dígitos.
  - **CI:** únicamente caracteres numéricos, con una longitud de 6 a 10 dígitos.
  - **Pasaporte:** caracteres alfanuméricos, con una longitud de 6 a 12 caracteres.

#### Productos (CU030 a CU034)

- La descripción admite hasta 50 caracteres y debe ser única entre los productos activos. El alta y la modificación se rechazan con el mensaje `Ya existe un producto activo con la descripción "..."`.
- La unicidad de la descripción es una regla de Productos y no se aplica a los demás maestros.

#### Razones Sociales (CU037 y CU038)

- El CUIT debe contener 11 dígitos numéricos (se admiten los guiones del formato) y ser único entre las razones sociales activas. La unicidad se valida en la capa de aplicación; la base no tiene un índice único.
- Es obligatorio asignar al menos uno de los siguientes roles: Cliente, Proveedor o Transportista.

#### Órdenes comerciales (CU061, CU063, CU067 y CU069)

- **CU061-RN05:** La Razón Social seleccionada como Proveedor debe existir, estar activa y tener asignado el rol Proveedor.
- **CU063-RN07:** La Razón Social seleccionada como Proveedor debe existir, estar activa y tener asignado el rol Proveedor.
- **CU067-RN05:** La Razón Social seleccionada como Cliente debe existir, estar activa y tener asignado el rol Cliente.
- **CU069-RN07:** La Razón Social seleccionada como Cliente debe existir, estar activa y tener asignado el rol Cliente.

Estas condiciones se validan en el backend al crear o modificar la orden comercial. La disponibilidad de opciones filtradas en la interfaz no reemplaza esta validación.

#### Consulta de Orden de Transporte por patente (CU077-RN01)

- La patente ingresada para realizar la consulta debe corresponder a la patente de chasis registrada del vehículo. El campo no limita la longitud: la búsqueda compara la patente ingresada con la patente de chasis registrada.

#### Reportes (CU081, CU082 y CU083)

- **CU081-RN02:** Cuando se informan las fechas Desde y Hasta para el reporte de Movimientos por Producto, la fecha Desde debe ser menor o igual a la fecha Hasta.
- **CU082-RN02:** Para el reporte de Duración Promedio de Orden de Transporte, la fecha Desde debe ser menor o igual a la fecha Hasta.
- **CU083-RN01:** Para el reporte de Frecuencia de Ocupación por Báscula, la fecha Desde debe ser menor o igual a la fecha Hasta.
- Los reportes CU081, CU082 y CU083 reciben el rango de fechas correspondiente como filtro opcional y rechazan la consulta cuando la fecha Desde es posterior a la fecha Hasta.

### 2.8. Integridad Referencial en Maestros (Modificación y Baja)

Los registros maestros asociados a operaciones deben protegerse para conservar la trazabilidad histórica de las órdenes, planificaciones, pesadas, tickets y reportes.

Se establecen las siguientes restricciones:

- **Vehículos y Conductores:** no pueden modificarse ni darse de baja mientras tengan Órdenes de Transporte vigentes (planificadas, replanificadas o en ejecución). Si todas sus OT están cerradas, anuladas o dadas de baja, la baja es posible y la modificación se realiza *por copia*: se crea un registro nuevo con los datos modificados y el original se da de baja, de modo que las OT históricas conservan los datos vigentes en ese momento.
- **Productos:** no pueden modificarse ni darse de baja cuando tienen detalles de órdenes asociados.
- **Razones Sociales:** no pueden modificarse ni darse de baja mientras participen en órdenes en curso (como transportista en una OT vigente, o como cliente o proveedor en una orden comercial abierta). Si solo tienen órdenes históricas, la baja como transportista es posible y la modificación se realiza por copia, y los vehículos activos pasan al registro nuevo. Además, no pueden darse de baja ni perder el rol de transportista mientras tengan vehículos activos asociados.
- **Puestos de Expedición y Recepción:** no pueden modificarse ni darse de baja cuando tienen órdenes asociadas.
- **Tanques:** no pueden darse de baja cuando tienen órdenes asociadas. Se permite corregir su descripción, pero el código y el volumen máximo permanecen bloqueados cuando existen asociaciones. Tampoco se permite reducir la capacidad por debajo del volumen ocupado.
- **Básculas:** cuando tienen pesadas registradas, no pueden darse de baja ni modificarse sus datos identificatorios, como descripción, serie, lote o dirección IP. Únicamente se permite renovar el certificado habilitado y actualizar su fecha de vencimiento.

Estas restricciones permiten preservar la integridad de las relaciones entre los datos maestros y las operaciones realizadas, evitando modificaciones que puedan comprometer la información histórica del sistema.

### 2.9. Fecha y hora

Todas las fechas y horas del sistema (pesadas, tickets, reportes, auditoría y validaciones de «no anterior a hoy») se registran y muestran en el huso horario de Buenos Aires (UTC-3), independientemente de la zona horaria del servidor o del navegador. Los tokens de sesión y el segundo factor (TOTP) siguen utilizando UTC, como corresponde a sus estándares.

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

  El sistema registra información de diagnóstico del proceso de reconocimiento, incluyendo los resultados obtenidos y los casos en los que es necesario recurrir a Tesseract. La identificación resultante se utiliza para localizar las Órdenes de Transporte correspondientes.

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