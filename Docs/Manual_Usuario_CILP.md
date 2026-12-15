# Manual de Usuario - Sistema de Gestión de Pesajes (CILP)

Bienvenido al sistema **CILP**. Este manual describe el acceso a la aplicación, sus funcionalidades y los procedimientos necesarios para gestionar las órdenes, registrar pesadas y consultar la información operativa.

## 1. Iniciar sesión

Al abrir la aplicación se muestra la pantalla de inicio de sesión.

1. Escriba su ID de red (por ejemplo, `YPF\USUARIO`). No distingue mayúsculas de minúsculas.
2. Escriba su contraseña.
3. Haga clic en **Ingresar**.

Si los datos no son correctos, la pantalla muestra el mensaje «Usuario o contraseña incorrectos».

Si el usuario existe, pero no tiene roles asignados, el sistema no permite iniciar sesión e indica que debe consultar al administrador. Para acceder a la aplicación, cada usuario debe tener al menos un rol asignado.

Si antes de iniciar sesión intentó abrir una pantalla, al ingresar el sistema lo lleva a esa pantalla siempre que sus roles lo permitan. De lo contrario, lo dirige a Inicio.

## 2. Verificación en dos pasos (2FA)

El doble factor de autenticación (2FA) es obligatorio para **todos los usuarios con roles asignados**, independientemente de sus permisos o perfil. Esto incluye a los usuarios administrativos, planificadores, operadores y responsables de consulta.

Consiste en un código de seis dígitos generado por una aplicación autenticadora instalada en el teléfono, como Google Authenticator, Microsoft Authenticator o Authy.

Todos los usuarios deben configurar su autenticador antes de acceder al sistema por primera vez. Una vez configurado, deberán ingresar un código válido cada vez que inicien sesión.

### Primera vez: configuración

1. Escriba su ID de red y su contraseña y haga clic en **Ingresar**.
2. Aparece la pantalla **Configurar doble factor**, con un código QR.
3. Instale una aplicación autenticadora en su teléfono, agregue una cuenta y escanee el código QR.
4. Si no puede escanearlo, escriba manualmente la clave que se muestra debajo del código.
5. Escriba el código de seis dígitos que muestra la aplicación y haga clic en **Verificar e ingresar**.

### Ingresos siguientes

Después de ingresar la contraseña, aparece la pantalla **Verificación en dos pasos**.

1. Abra la aplicación autenticadora.
2. Seleccione la cuenta CILP Refinería.
3. Escriba el código de seis dígitos.
4. Haga clic en **Verificar e ingresar**.

Cada código tiene una vigencia de 30 segundos y solo se puede utilizar una vez. Si acaba de utilizarlo, espere a que la aplicación genere uno nuevo.

Tiene cinco minutos desde que ingresó la contraseña para completar la verificación. Si ese tiempo vence, utilice **Volver al inicio de sesión** y comience nuevamente.

Después de cinco códigos incorrectos, el ingreso se bloquea durante cinco minutos.

Si perdió o cambió su teléfono, solicite al Administrador de Sistema que restablezca su doble factor. En el próximo ingreso deberá configurar nuevamente la aplicación autenticadora.

## 3. Duración de la sesión

La sesión dura como máximo ocho horas. Al vencer, el sistema vuelve a la pantalla de inicio de sesión y muestra el aviso «La sesión venció».

La sesión se guarda únicamente en la pestaña del navegador. Al cerrar la pestaña, la sesión se elimina. Esto evita que otra persona pueda utilizar una sesión abierta en una PC compartida, como la de un puesto de báscula.

Si un administrador modifica los roles de un usuario, los cambios se aplican cuando este vuelve a iniciar sesión.

## 4. Cerrar sesión

En la parte inferior del menú lateral se muestran las iniciales, el nombre y los roles del usuario autenticado.

Para cerrar la sesión, haga clic en el ícono de salida ubicado a la derecha de su nombre. El sistema vuelve a la pantalla de inicio de sesión.

## 5. Pantalla principal, menú y permisos

El menú lateral muestra las pantallas habilitadas para los roles del usuario. Si una persona tiene varios roles, verá las funcionalidades correspondientes a todos ellos.

La pantalla **Inicio (Panel de Control)** está disponible para todos los usuarios autenticados.

Si se intenta acceder directamente desde el navegador a una pantalla para la que no se tienen permisos, el sistema muestra el mensaje «No tiene permiso para ver esta pantalla».

### Asignación inicial de pantallas por rol

| Rol | Pantallas |
|---|---|
| Administrador de Sistema | Puntos de Menú, Roles y Permisos, Usuarios, Básculas y Dispositivos de Detección |
| Administrador de Negocio | Vehículos, Conductores, Productos, Razones Sociales, Puestos de Expedición y Tanques |
| Administrador de Recepción | Autorizaciones de Descarga |
| Administrador de Despacho | Órdenes de Entrega |
| Planificador de Descarga | Órdenes de Transporte |
| Planificador de Carga | Órdenes de Transporte |
| Conductor Transporte | Gestión de Pesadas |
| Gerente de Puesto de Básculas | Reportes & Métricas |

Esta es la asignación inicial definida para el proyecto. El Administrador de Sistema puede modificarla desde la pantalla **Roles y Permisos**.

### Organización del menú

- **Operaciones:** Inicio, Gestión de Pesadas, Autorizaciones de Descarga, Órdenes de Entrega, Órdenes de Transporte y Reportes.
- **Administración:** Vehículos, Conductores, Productos, Razones Sociales, Básculas, Tanques, Puestos de Expedición, Dispositivos de Detección, Puntos de Menú, Roles y Permisos y Usuarios.
- **Ayuda:** Ayuda y Capacitación, donde se encuentran los materiales de consulta y el cronograma de capacitación. Está disponible para los usuarios con sesión iniciada.

## 6. Panel de Control (Inicio)

La pantalla **Inicio** permite consultar un resumen de la actividad del sistema.

Presenta los siguientes indicadores:

- **Pesajes Hoy:** cantidad de pesadas registradas durante el día.
- **Órdenes de Transporte:** cantidad de órdenes activas.
- **Tonelaje Hoy:** peso neto de las órdenes cerradas durante el día, expresado en toneladas.
- **Conductores Activos:** cantidad de conductores activos registrados.

Debajo de los indicadores se muestran la actividad de pesaje reciente, el estado de hardware —básculas y cámaras— y los accesos rápidos disponibles.

<!-- requiere: pesadas,ordenes-transporte,autorizaciones-descarga,ordenes-entrega -->
## 7. Gestión de órdenes y operaciones de pesaje

Para que un vehículo pueda ingresar al circuito de pesaje, primero debe existir una orden comercial válida y una **Orden de Transporte** que autorice y organice el traslado.

El sistema distingue tres entidades:

- **Autorización de Descarga:** representa una operación de recepción de producto.
- **Orden de Entrega:** representa una operación de despacho de producto.
- **Orden de Transporte (OT):** organiza el transporte de una orden comercial con un vehículo y un conductor determinados y habilita el circuito operativo de pesaje.

Estas entidades tienen responsabilidades y ciclos de gestión diferentes. La Autorización de Descarga y la Orden de Entrega no deben confundirse con la Orden de Transporte.

<!-- requiere: autorizaciones-descarga -->
### 7.1. Autorizaciones de Descarga

La Autorización de Descarga se utiliza para gestionar la recepción de productos transportados hacia la refinería.

El usuario con rol **Administrador de Recepción** ingresa a la pantalla **Autorizaciones de Descarga** para consultar y gestionar las autorizaciones.

La información de la autorización contempla los datos necesarios para identificar la operación, entre ellos el puesto de recepción, el remito cuando corresponda, el proveedor, la fecha de cumplimiento, el producto, el peso y el volumen, junto con sus unidades de medida y la información del movimiento.

En las operaciones que requieren asignación de almacenamiento, se debe considerar el tanque de destino y la disponibilidad de capacidad correspondiente.

La autorización debe estar abierta (ni cerrada ni anulada) y no tener otra Orden de Transporte para poder asociarse a una. Al asociarla, pasa de **Borrador** a **Planificado**.

Las acciones disponibles sobre una autorización dependen de su estado y de las relaciones que tenga con otras órdenes. La anulación y la eliminación son operaciones diferentes: la anulación conserva el registro y su motivo, mientras que la eliminación está sujeta a las restricciones de integridad del sistema.

<!-- requiere: ordenes-entrega -->
### 7.2. Órdenes de Entrega

La Orden de Entrega se utiliza para gestionar el despacho de productos desde la refinería.

El usuario con rol **Administrador de Despacho** ingresa a la pantalla **Órdenes de Entrega** para consultar y gestionar las órdenes.

La información contempla el puesto de expedición, el número de remito cuando corresponda, el cliente, la fecha de cumplimiento, el producto, el peso, el volumen, las unidades de medida y la identificación de movimientos internos de producto.

El peso y el volumen se relacionan mediante la densidad del producto. El sistema utiliza esa información para realizar las conversiones correspondientes.

La disponibilidad de producto en los tanques debe contemplar las cantidades comprometidas por otras operaciones, de acuerdo con las reglas de reserva definidas para el sistema.

El tanque de origen es opcional. Cuando se informa, la lista muestra las **existencias** de cada tanque (el volumen que contiene) y el sistema no permite despachar más de lo que hay: si el volumen requerido supera las existencias, aparece el aviso «Existencias insuficientes» y no se puede guardar. La cantidad se descuenta del tanque al crear la orden y se devuelve si la orden se modifica, se cancela o se elimina.

La Orden de Entrega debe estar abierta (ni cerrada ni anulada) y no tener otra Orden de Transporte para poder asociarse a una. Al asociarla, pasa de **Borrador** a **Planificado**. El estado **Definitivo** corresponde a la orden ya cerrada con sus dos pesadas.

**Restricción de modificación:** una Orden de Entrega que se encuentre en estado **Planificado** y tenga una Orden de Transporte asociada no puede modificarse. Para cambiar sus datos comerciales, primero debe eliminarse la OT asociada, siempre que todavía no tenga pesadas registradas. Al eliminar la OT, la Orden de Entrega vuelve a **Borrador** si no le quedan otras OT activas; entonces podrán realizarse las modificaciones permitidas.

La anulación y la eliminación están sujetas a condiciones diferentes. Una orden anulada conserva su registro y el motivo informado; la eliminación solo puede realizarse cuando se cumplen las restricciones de integridad correspondientes.

<!-- requiere: ordenes-transporte -->
### 7.3. Órdenes de Transporte

La Orden de Transporte (OT) es la entidad que organiza el traslado que se realizará con un vehículo y un conductor determinados para una Autorización de Descarga o una Orden de Entrega. Cada orden comercial tiene, como máximo, una OT.

El usuario con rol **Planificador de Carga** o **Planificador de Descarga** ingresa a **Órdenes de Transporte** para consultar, crear, visualizar, modificar, replanificar o eliminar órdenes, según su estado y las acciones habilitadas.

#### Información de cabecera

La cabecera de una Orden de Transporte contempla:

- Transportista.
- Vehículo.
- Conductor.
- Fecha de Planificación.
- Fecha de Fin Planificación.
- Fecha de Inicio Ejecución.
- Fecha de Fin Ejecución.
- Fecha de Replanificación.
- Motivo de Replanificación.

La fecha planificada la indica el usuario; las demás fechas son administradas por el sistema según el avance de la operación.

#### Orden comercial asociada

La OT se crea sobre una Autorización de Descarga u Orden de Entrega abierta (ni cerrada ni anulada) que todavía no tenga una OT. Se muestran el número de la orden, el producto, el peso, el cliente o proveedor y la fecha.

La cantidad de la OT es el peso total de la orden comercial y no se edita en la OT. Si hay que cambiarla, se modifica la orden comercial, respetando las restricciones de modificación correspondientes a su estado y a la existencia de una OT asociada.

#### Crear una Orden de Transporte

1. Ingrese a **Órdenes de Transporte**.
2. Seleccione la opción para crear una nueva OT.
3. Seleccione la Autorización de Descarga o la Orden de Entrega que desea transportar.
4. Indique la fecha planificada (no puede ser anterior a hoy).
5. Seleccione el transportista.
6. Seleccione el vehículo. La lista se habilita una vez elegido el transportista y muestra solo los vehículos que pertenecen a ese transportista. Para cada uno se indica la capacidad útil (peso máximo menos peso sin carga) y se deshabilitan los que no pueden llevar la carga. Si cambia de transportista, debe volver a elegir el vehículo.
7. Seleccione el conductor.
8. Guarde con **Crear OT**.

Al guardar, la OT queda en estado **Planificado** y la orden comercial asociada pasa de Borrador a Planificado.

#### Validaciones de la Orden de Transporte

Al crear o modificar una OT, el sistema controla, entre otros aspectos:

- La orden comercial debe estar abierta y activa (ni cerrada ni anulada).
- La cantidad debe ser mayor que cero, con hasta dos decimales.
- La fecha planificada no puede ser anterior a hoy (al crear la OT).
- El transportista, el vehículo y el conductor deben existir y estar activos.
- El vehículo debe pertenecer al transportista seleccionado.
- El vehículo no puede estar asignado a otra Orden de Transporte en estado Planificado, Ejecución o Replanificado. Al modificar una OT, su propio vehículo no se considera ocupado.
- La cantidad no puede superar la capacidad útil del vehículo (peso máximo menos peso sin carga). Esto evita crear órdenes que luego no se puedan pesar.

Si alguna validación no se cumple, el sistema informa el error y no permite completar la operación.

#### Modificar y replanificar una Orden de Transporte

La modificación, la replanificación y la eliminación están habilitadas mientras la orden esté abierta y sin pesadas registradas. La primera pesada pasa la OT a **Ejecución** y, desde ese momento, ya no puede modificarse, replanificarse ni eliminarse. Al completarse la segunda pesada, la OT pasa a **Ejecutado** y la orden comercial a **Definitivo**.

La fecha planificada no se cambia desde la modificación general: se utiliza la acción **Replanificar**, que requiere una nueva fecha (distinta de la actual y no anterior a hoy) y el motivo del cambio, de hasta 500 caracteres. La OT pasa al estado **Replanificado** y el sistema registra la fecha de replanificación y el motivo para conservar la trazabilidad.

#### Eliminar una Orden de Transporte

La eliminación de una OT requiere confirmación del usuario y solo es posible mientras no tenga pesadas registradas. Por lo tanto, **una OT que ya comenzó su ejecución —estado Ejecución— no puede eliminarse**. Tampoco puede eliminarse una OT que ya llegó al estado **Ejecutado**.

Al eliminar una OT que todavía no tiene pesadas, se elimina la OT y su planificación, y se conserva la Autorización de Descarga o la Orden de Entrega asociada. La orden comercial vuelve a **Borrador** si no le quedan otras OT activas. No debe confundirse con la anulación de una Autorización de Descarga o de una Orden de Entrega.

<!-- requiere: pesadas -->
### 7.4. Identificar el vehículo para registrar una pesada

La tarea de registro de pesadas se realiza desde **Gestión de Pesadas**.

Para identificar el vehículo se puede utilizar la patente o la detección mediante cámara.

#### Búsqueda por patente

1. Ingrese la patente del vehículo en el campo de consulta. Debe coincidir con la patente de chasis registrada del vehículo.
2. Haga clic en **Buscar por Patente**.
3. El sistema busca la Orden de Transporte pendiente correspondiente al vehículo.

#### Detección con cámara

1. Seleccione una captura disponible o utilice la opción **Última captura**.
2. Haga clic en **Detectar con cámara**.
3. El sistema procesa la imagen mediante OCR e intenta identificar la patente.
4. Si encuentra una OT pendiente para el vehículo, muestra la información correspondiente.

Si el vehículo no tiene una orden pendiente, el sistema informa la situación.

Cuando se identifica una OT, se puede iniciar el registro de la pesada correspondiente.

<!-- requiere: pesadas -->
### 7.5. Registrar una pesada

El registro de pesadas se realiza desde la pantalla **Gestión de Pesadas**.

1. Identifique el vehículo mediante la patente o la cámara.
2. Seleccione la Orden de Transporte correspondiente.
3. Inicie el registro de la pesada.
4. Seleccione la báscula cuando corresponda.
5. Utilice **Leer de báscula** para obtener el peso automáticamente, o realice el ingreso manual cuando sea necesario.
6. Confirme el registro.

#### Ingreso automático y manual

- **Automático (AUTO):** el peso se obtiene mediante la lectura de la báscula.
- **Manual (MANUAL):** el usuario ingresa el valor directamente. En este caso, debe informar obligatoriamente el motivo del ingreso manual.

Si la báscula no está disponible, puede utilizarse la opción de ingreso manual sin báscula, siempre que se informe el motivo correspondiente.

Una pesada que fue modificada manualmente no puede conservar la condición de automática.

#### Tipo de pesada

El tipo de pesada que corresponde registrar depende del movimiento:

| Tipo de operación | Primera pesada | Segunda pesada |
|---|---|---|
| Autorización de Descarga | Bruto (vehículo cargado) | Tara (vehículo vacío) |
| Orden de Entrega | Tara (vehículo vacío) | Bruto (vehículo cargado) |

El sistema determina cuál es la pesada que corresponde según el tipo de operación y el avance del registro.

#### Controles del registro

El sistema valida, entre otros aspectos:

- El peso debe ser mayor que cero.
- El peso no puede superar el peso máximo del vehículo.
- La báscula debe encontrarse activa y tener el certificado vigente cuando se utiliza una lectura de báscula.
- Una pesada automática debe coincidir con una lectura reciente del equipo.
- Si el peso se ingresa o corrige manualmente, debe registrarse como manual y contar con un motivo.
- La OT debe encontrarse habilitada para registrar la pesada.
- No se pueden registrar más de las dos pesadas correspondientes a la operación.
- El peso bruto debe ser mayor que la tara.
- El peso neto debe respetar la tolerancia definida para el producto.

Si una validación falla, el sistema muestra el motivo del rechazo y no registra la pesada.

#### Finalización de la operación

Una vez registradas las dos pesadas, el sistema calcula el peso neto mediante la diferencia entre el peso bruto y la tara.

El registro de la segunda pesada completa el circuito de pesaje y permite cerrar la operación, registrando la información necesaria para su consulta y emisión del comprobante.

<!-- requiere: pesadas -->
### 7.6. Emitir el ticket de pesada

Una vez completadas las dos pesadas, se habilita la emisión del comprobante correspondiente.

1. Ingrese a la consulta de pesadas u órdenes correspondiente.
2. Localice la operación completada.
3. Seleccione **Ticket**.
4. El sistema presenta el Comprobante Oficial de Pesada.
5. Utilice **Imprimir Comprobante** para imprimir el ticket.
6. Cierre el comprobante para volver a la pantalla anterior.

El comprobante incluye los datos de la operación, el remito, el producto, el vehículo, el conductor, el transportista, los valores de las dos pesadas y el peso neto.

Cuando una pesada se realizó mediante ingreso manual, se identifica esa condición y se conserva el motivo informado.

<!-- requiere: reportes -->
## 8. Reportes y Métricas

La pantalla **Reportes & Métricas** permite consultar información consolidada sobre las operaciones realizadas.

Las consultas disponibles se organizan en tres grupos.

### 8.1. Operaciones y Básculas

Incluye:

- **Duración Promedio de Orden de Transporte:** muestra el tiempo transcurrido entre la primera y la última pesada de cada OT, su distribución por rangos y el detalle por orden.
- **Frecuencia de Ocupación por Báscula:** muestra la cantidad y el porcentaje de pesadas registradas por báscula, incluyendo los ingresos manuales que no utilizaron una báscula.

Para consultar cualquiera de estos indicadores:

1. Ingrese a la pestaña correspondiente.
2. Si lo necesita, complete **Fecha Desde** y **Fecha Hasta**.
3. Ejecute la consulta.

El rango de fechas es opcional. Si se completan ambas fechas, deben ser válidas: la fecha Desde no puede ser posterior a la fecha Hasta. Si el rango no es válido, el sistema informa el error y no ejecuta la consulta.

### 8.2. Movimientos por Período

1. Ingrese a la pestaña **Movimientos por Período**.
2. Complete **Fecha Desde** y **Fecha Hasta**.
3. Si lo necesita, seleccione un tipo de movimiento.
4. Puede filtrar también por la condición de replanificación.
5. Haga clic en **Filtrar Período**.

El rango de fechas debe ser válido: la fecha Desde no puede ser posterior a la fecha Hasta.

El reporte presenta los movimientos ejecutados en el período, con sus valores de tara, bruto y neto, totales y promedio diario.

### 8.3. Movimientos por Producto

1. Ingrese a la pestaña **Por Producto**.
2. Si desea limitar la consulta, complete **Fecha Desde** y **Fecha Hasta**.
3. Ejecute la consulta.

Cuando se informan ambas fechas, el rango debe ser válido: la fecha Desde no puede ser posterior a la fecha Hasta. Si el rango no es válido, el sistema informa el error y no ejecuta la consulta.

El reporte presenta por producto la cantidad de órdenes, el total planificado, el peso neto real y el promedio por orden.

### Actualización y exportación

La opción **Actualizar** vuelve a consultar los datos de la pestaña activa.

La opción **Exportar / Imprimir** permite imprimir el reporte mostrado en pantalla.

Los reportes de movimientos consideran las operaciones cerradas que cuentan con las pesadas necesarias para calcular sus resultados.

## 9. Administración

Las funcionalidades de administración están disponibles según los permisos asignados a cada rol.

Como procedimiento general:

1. Ingrese a la opción correspondiente desde el menú.
2. Para crear un registro, seleccione **+ Nuevo**.
3. Complete los datos requeridos.
4. Haga clic en **Guardar**.
5. Para modificar un registro existente, utilice el ícono de edición.
6. Para darlo de baja, utilice la acción correspondiente y confirme cuando el sistema lo solicite.

Las operaciones están sujetas a validaciones de integridad. Cuando un registro está relacionado con operaciones existentes, el sistema puede impedir su modificación o baja para preservar la trazabilidad.

<!-- requiere: usuarios -->
### 9.1. Usuarios

La administración de usuarios corresponde al Administrador de Sistema.

Los datos contemplados incluyen:

- ID de red.
- Nombre.
- Apellido.
- Tipo de documento.
- Número de documento.
- Contraseña.
- Roles asignados.

El ID de red debe ser único, incluso respecto de usuarios dados de baja.

El número de documento debe respetar el formato correspondiente al tipo seleccionado:

- **DNI:** únicamente números, con una longitud de 7 u 8 dígitos.
- **CI:** únicamente números, con una longitud de 6 a 10 dígitos.
- **Pasaporte:** caracteres alfanuméricos, con una longitud de 6 a 12 caracteres.

En el alta, la contraseña es obligatoria. Al modificar un usuario, si el campo de contraseña se deja vacío, se conserva la contraseña actual.

Las contraseñas se almacenan mediante un mecanismo de hash seguro y no reversible. No se guardan en texto plano.

#### Roles asignados

En la administración del usuario se pueden asignar los roles correspondientes. Es obligatorio asignar al menos un rol válido para crear o modificar un usuario. El sistema no permite guardar una asignación vacía.

Un usuario sin roles no puede iniciar sesión. Todo usuario que tenga al menos un rol asignado debe configurar y utilizar el segundo factor de autenticación.

#### Restablecer el doble factor

La lista de usuarios permite consultar si cada persona configuró su segundo factor.

Si un usuario perdió o cambió su teléfono, el Administrador de Sistema puede utilizar la acción **Restablecer doble factor (2FA)**, previa confirmación.

En el siguiente inicio de sesión, el usuario deberá configurar nuevamente su aplicación autenticadora.

Nadie puede darse de baja a sí mismo. Tampoco se puede quitar el rol Administrador de Sistema al último usuario que lo tiene asignado.

<!-- requiere: roles -->
### 9.2. Roles y Permisos

Cada rol tiene una descripción y una selección de puntos de menú que determinan las pantallas habilitadas.

El Administrador de Sistema puede modificar las asignaciones de permisos.

No se puede eliminar un rol que tenga usuarios asignados.

El rol Administrador de Sistema no puede eliminarse ni perder los accesos a las pantallas Roles y Permisos y Usuarios. Esta restricción garantiza que siempre exista un usuario habilitado para administrar el sistema.

<!-- requiere: puntos-menu -->
### 9.3. Puntos de Menú

Cada punto de menú representa una pantalla del sistema.

Los puntos de menú son definidos por el sistema. Desde su administración se pueden consultar, visualizar, modificar los nombres y dar de baja cuando las reglas lo permiten.

El nombre debe ser obligatorio y único.

Al dar de baja un punto de menú, se lo quita de los roles que lo tenían asignado. Los puntos Roles y Permisos y Usuarios no pueden darse de baja.

<!-- requiere: conductores,productos,razones-sociales,tanques,basculas,vehiculos,dispositivos,puestos -->
### 9.4. Reglas de los demás maestros

Los maestros cuentan con controles para preservar la integridad de la información y evitar modificaciones que afecten operaciones registradas.

<!-- requiere: conductores -->
#### Conductores

Se administran el nombre, apellido, tipo de documento y número de documento.

El número de documento debe respetar el formato correspondiente al tipo seleccionado:

- **DNI:** únicamente números, con una longitud de 7 u 8 dígitos.
- **CI:** únicamente números, con una longitud de 6 a 10 dígitos.
- **Pasaporte:** caracteres alfanuméricos, con una longitud de 6 a 12 caracteres.

No se puede modificar ni dar de baja un conductor que tenga Órdenes de Transporte vigentes (planificadas, replanificadas o en ejecución). Cuando todas sus órdenes están cerradas o anuladas, se puede dar de baja y también modificar: la modificación crea un registro nuevo y las órdenes históricas conservan los datos anteriores.

<!-- requiere: productos -->
#### Productos

Se administran la descripción, densidad, tolerancia de pesaje y unidad de medida.

La descripción no puede repetirse entre los productos activos: si ya existe, el sistema rechaza el alta o la modificación con el mensaje `Ya existe un producto activo con la descripción "..."`. Esta unicidad rige solo para productos.

La densidad debe encontrarse dentro del rango permitido y la tolerancia debe respetar los límites definidos por el sistema.

No se puede modificar ni dar de baja un producto que tenga órdenes asociadas.

<!-- requiere: razones-sociales -->
#### Razones Sociales

Se administran la descripción, el CUIT y los roles que puede desempeñar la entidad: Cliente, Proveedor y Transportista.

El CUIT debe tener 11 dígitos (se aceptan los guiones del formato) y ser único entre las razones sociales activas. Es obligatorio asignar al menos uno de los roles disponibles: Cliente, Proveedor o Transportista.

Al crear o modificar una Autorización de Descarga, el Proveedor seleccionado debe ser una Razón Social activa que tenga asignado el rol Proveedor. Al crear o modificar una Orden de Entrega, el Cliente seleccionado debe ser una Razón Social activa que tenga asignado el rol Cliente.

No se puede modificar ni dar de baja una razón social que tenga órdenes en curso (una OT vigente como transportista o una orden comercial abierta como cliente o proveedor). Cuando solo tiene órdenes cerradas o anuladas, se puede modificar —se crea un registro nuevo y los vehículos activos pasan a él— y dar de baja como transportista. Tampoco se puede dar de baja ni quitar el rol Transportista mientras tenga vehículos activos asociados.

<!-- requiere: tanques -->
#### Tanques

Se administran el código, la descripción y el volumen máximo.

El código es obligatorio, alfanumérico, admite letras, números y guiones, y debe ser único entre los tanques activos.

El volumen máximo debe ser mayor que cero. El volumen ocupado no se edita manualmente: se actualiza mediante las operaciones que afectan las reservas.

No se puede reducir el volumen máximo por debajo del volumen ocupado ni dar de baja un tanque con volumen almacenado o con órdenes asociadas. Cuando tiene órdenes asociadas, solo se permite corregir su descripción, no su código ni su volumen máximo.

<!-- requiere: basculas -->
#### Básculas

Se administran los datos identificatorios, la IP y la información del certificado.

La fecha de vencimiento del certificado debe ser posterior a la fecha actual. La IP debe ser una dirección IPv4 válida y única entre las básculas activas.

Si una báscula tiene pesadas registradas, no se puede dar de baja ni cambiar su descripción, serie, lote o IP. Solo se permite renovar el certificado habilitado y su fecha de vencimiento.

<!-- requiere: vehiculos -->
#### Vehículos

Se administran la descripción, las patentes de chasis y acoplado, los pesos, el volumen y la razón social asociada.

La lista tiene dos pestañas: **Activos** y **Dados de baja**.

La descripción es opcional, admite hasta 50 caracteres y no es única: sirve para reconocer el vehículo en las listas, que muestran además las patentes. Se escribe con la marca y el modelo, sin la patente, porque la patente ya tiene su propia columna y cambia cuando el vehículo se reemplaza. La pestaña **Dados de baja** muestra los vehículos dados de baja con su descripción, para poder consultarlos.

La razón social es el transportista al que pertenece el vehículo; al cargar o editar un vehículo se elige entre las razones sociales con rol Transportista. Ese vínculo se utiliza luego al crear una Orden de Transporte: solo pueden asignarse vehículos del transportista elegido.

Los pesos y el volumen deben ser mayores que cero. El peso máximo debe superar al peso sin carga. La patente de chasis no puede repetirse entre vehículos activos y la razón social debe encontrarse activa. Una razón social no puede darse de baja ni perder el rol de transportista mientras tenga vehículos activos.

No se puede modificar ni dar de baja un vehículo que tenga Órdenes de Transporte vigentes (planificadas, replanificadas o en ejecución). Cuando todas sus órdenes están cerradas o anuladas, se puede dar de baja y también modificar: la modificación crea un registro nuevo y las órdenes históricas conservan la patente, la descripción y los demás datos anteriores.

<!-- requiere: dispositivos -->
#### Dispositivos de Detección

Se administran la descripción y la dirección IP del dispositivo.

La descripción admite hasta 50 caracteres. La IP es obligatoria, debe ser IPv4 válida y única entre los dispositivos activos.

<!-- requiere: puestos -->
#### Puestos de Expedición

La descripción es obligatoria y admite hasta 50 caracteres.

No se puede modificar ni dar de baja un puesto que tenga órdenes asociadas.

<!-- requiere: pesadas -->
## 10. Lectura de Báscula y Cámara

En esta versión, la báscula funciona de manera simulada.

La cámara dispone de dos modos de funcionamiento: **Simulado** e **Imagen**. El modo Imagen utiliza capturas almacenadas en la carpeta `Backend/camaras/` y procesa las imágenes mediante OCR.

### Leer de báscula

Desde el registro de una pesada, seleccione la báscula y utilice **Leer de báscula** para obtener el valor automáticamente.

Si la báscula no está operativa, por ejemplo, porque tiene el certificado vencido, se puede utilizar el ingreso manual con el motivo correspondiente.

### Detectar con cámara

Desde Gestión de Pesadas:

1. Seleccione una captura del desplegable o utilice **Última captura**.
2. Presione **Detectar con cámara**.
3. El sistema procesa la imagen y obtiene la patente mediante OCR.
4. Si existe una Orden de Transporte pendiente para ese vehículo, muestra la operación correspondiente.

Si ninguna captura corresponde a un vehículo con una orden pendiente, el sistema informa la patente detectada y que no tiene órdenes pendientes.

Cada vehículo activo cuenta además con una imagen generada automáticamente cuando no existe una captura previa.

### Estado de Hardware

El Panel de Control muestra el estado de las básculas y cámaras registradas, para facilitar la identificación de equipos que no se encuentren operativos.

## 11. Solución de Problemas Frecuentes

**P: El sistema me devolvió a la pantalla de inicio de sesión.**

R: La sesión pudo haber vencido —su duración máxima es de ocho horas— o se cerró la pestaña del navegador. Vuelva a iniciar sesión.

**P: La pantalla pide un código de seis dígitos y la aplicación autenticadora no lo muestra o el sistema lo rechaza.**

R: Verifique que esté utilizando la cuenta CILP Refinería y que el teléfono tenga activada la hora automática. Si el reloj está desfasado, los códigos pueden no coincidir. Cada código se utiliza una sola vez; espere a que se genere uno nuevo.

**P: Aparece «Demasiados intentos».**

R: Se ingresaron cinco códigos incorrectos. Espere cinco minutos e inténtelo nuevamente.

**P: Perdí o cambié mi teléfono y no puedo completar el segundo paso.**

R: Solicite al Administrador de Sistema que restablezca su doble factor desde la pantalla Usuarios. En el próximo ingreso deberá configurar nuevamente la aplicación autenticadora.

**P: No veo una pantalla en el menú o aparece «No tiene permiso para ver esta pantalla».**

R: Sus roles no incluyen esa pantalla. Solicite al Administrador de Sistema que revise la asignación de permisos. Luego cierre la sesión e ingrese nuevamente para que se actualicen los permisos del token.

**P: El vehículo está en la báscula, pero no aparece su orden.**

R: La búsqueda muestra las operaciones pendientes de pesaje. Verifique que exista una Orden de Transporte asociada al vehículo, que no esté cerrada, anulada ni eliminada y que todavía no tenga sus dos pesadas completas.

**P: Al registrar una pesada aparece «Peso fuera de tolerancia».**

R: El peso neto calculado se desvía de la cantidad planificada más allá de la tolerancia admitida para el producto. Verifique la lectura de la báscula y los datos de la operación. Si la pesada es rechazada, no queda registrada.

**P: Al registrar la pesada aparece que el peso supera el peso máximo del vehículo.**

R: El peso registrado supera el límite configurado para el vehículo. Verifique la lectura de la báscula o el valor ingresado manualmente.

**P: Aparece «El peso no coincide con una lectura reciente de la báscula».**

R: Se intentó registrar como automática una pesada cuyo valor no coincide con una lectura reciente del equipo. Vuelva a leer la báscula o realice un ingreso manual e informe el motivo.

**P: No puedo guardar una Orden de Transporte.**

R: Revise que estén completos la orden comercial, la fecha planificada, el transportista, el vehículo y el conductor, que la fecha no sea anterior a hoy y que todos los datos seleccionados estén activos. Revise también que el vehículo tenga capacidad suficiente para la cantidad de la orden.

**P: No puedo asignar un vehículo a una Orden de Transporte.**

R: Verifique que el vehículo esté activo, que pertenezca al transportista elegido (la lista solo muestra los de ese transportista), que no esté asignado a otra Orden de Transporte Planificada, Replanificada o en Ejecución y que su capacidad útil (peso máximo menos peso sin carga) alcance para la cantidad de la orden. Los vehículos que no alcanzan aparecen deshabilitados con la indicación «no entra la carga». Si el vehículo está en otra OT vigente, finalice o anule esa orden, o elija otro vehículo.

**P: No puedo asociar una Autorización de Descarga o una Orden de Entrega a una OT.**

R: La orden comercial debe estar abierta (ni cerrada ni anulada) y no tener ya una Orden de Transporte. La pantalla solo ofrece las órdenes que cumplen esas condiciones.

**P: No puedo modificar una Orden de Entrega.**

R: Si la Orden de Entrega está en estado Planificado y tiene una Orden de Transporte asociada, no puede modificarse. Para cambiar sus datos comerciales, primero debe eliminarse la OT asociada, siempre que todavía no tenga pesadas registradas. Al eliminarla, la orden comercial vuelve a Borrador si no le quedan otras OT activas.

**P: No puedo replanificar una Orden de Transporte.**

R: La replanificación solo está habilitada mientras la orden esté abierta y sin pesadas registradas: no se puede replanificar una OT en Ejecución ni Ejecutado. Debe informar el motivo y una nueva fecha, distinta de la actual y no anterior a hoy.

**P: No puedo eliminar una Orden de Transporte.**

R: La eliminación solo está habilitada mientras la OT no tenga pesadas registradas. Si ya se registró la primera pesada, la OT pasó a Ejecución y no puede eliminarse. Tampoco puede eliminarse cuando está Ejecutado, es decir, cuando ya completó sus dos pesadas.

**P: Al crear o modificar una Orden de Transporte aparece un error de cantidad o capacidad.**

R: La cantidad de la orden (su peso total) no puede superar la capacidad útil del vehículo (peso máximo menos peso sin carga). Elija otro vehículo o reduzca la cantidad de la orden comercial.

**P: Al crear o modificar una Autorización de Descarga aparece un error de capacidad.**

R: El tanque seleccionado puede no tener capacidad disponible para la operación. Revise el volumen requerido y la disponibilidad del tanque.

**P: Al crear una Orden de Entrega con tanque de origen aparece «Existencias insuficientes».**

R: El volumen requerido (la cantidad convertida a litros con la densidad del producto) supera lo que el tanque contiene. Elija otro tanque, reduzca la cantidad o cree la orden sin tanque de origen.

**P: No puedo modificar o dar de baja un maestro.**

R: Es una protección del sistema para conservar la trazabilidad. Algunos registros no pueden modificarse ni darse de baja cuando tienen órdenes en curso o pesadas asociadas. Los vehículos, conductores y razones sociales cuyas órdenes ya están cerradas o anuladas sí pueden darse de baja o modificarse. Revise el mensaje que muestra la aplicación para conocer la restricción específica.

**P: Hubo un error al guardar.**

R: El mensaje aparece en el formulario o en la pantalla correspondiente. Revise los datos indicados. Si el error persiste, informe al responsable de soporte el mensaje exacto y la operación que estaba realizando.