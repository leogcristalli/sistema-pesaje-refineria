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

## 7. Gestión de órdenes y operaciones de pesaje

Para que un vehículo pueda ingresar al circuito de pesaje, primero debe existir una orden comercial válida y una **Orden de Transporte** que autorice y organice el traslado.

El sistema distingue tres entidades:

- **Autorización de Descarga:** representa una operación de recepción de producto.
- **Orden de Entrega:** representa una operación de despacho de producto.
- **Orden de Transporte (OT):** organiza el transporte asociado a una o más posiciones de las órdenes comerciales y habilita el circuito operativo de pesaje.

Estas entidades tienen responsabilidades y ciclos de gestión diferentes. La Autorización de Descarga y la Orden de Entrega no deben confundirse con la Orden de Transporte.

### 7.1. Autorizaciones de Descarga

La Autorización de Descarga se utiliza para gestionar la recepción de productos transportados hacia la refinería.

El usuario con rol **Administrador de Recepción** ingresa a la pantalla **Autorizaciones de Descarga** para consultar y gestionar las autorizaciones.

La información de la autorización contempla los datos necesarios para identificar la operación, entre ellos el puesto de recepción, el remito cuando corresponda, el proveedor, la fecha de cumplimiento, el producto, el peso y el volumen, junto con sus unidades de medida y la información del movimiento.

En las operaciones que requieren asignación de almacenamiento, se debe considerar el tanque de destino y la disponibilidad de capacidad correspondiente.

La autorización debe encontrarse en estado **Definitivo** para poder asociarse a una Orden de Transporte.

Las acciones disponibles sobre una autorización dependen de su estado y de las relaciones que tenga con otras órdenes. La anulación y la eliminación son operaciones diferentes: la anulación conserva el registro y su motivo, mientras que la eliminación está sujeta a las restricciones de integridad del sistema.

### 7.2. Órdenes de Entrega

La Orden de Entrega se utiliza para gestionar el despacho de productos desde la refinería.

El usuario con rol **Administrador de Despacho** ingresa a la pantalla **Órdenes de Entrega** para consultar y gestionar las órdenes.

La información contempla el puesto de expedición, el número de remito cuando corresponda, el cliente, la fecha de cumplimiento, el producto, el peso, el volumen, las unidades de medida y la identificación de movimientos internos de producto.

El peso y el volumen se relacionan mediante la densidad del producto. El sistema utiliza esa información para realizar las conversiones correspondientes.

La disponibilidad de producto en los tanques debe contemplar las cantidades comprometidas por otras operaciones, de acuerdo con las reglas de reserva definidas para el sistema.

La Orden de Entrega debe encontrarse en estado **Definitivo** para poder asociarse a una Orden de Transporte.

La anulación y la eliminación están sujetas a condiciones diferentes. Una orden anulada conserva su registro y el motivo informado; la eliminación solo puede realizarse cuando se cumplen las restricciones de integridad correspondientes.

### 7.3. Órdenes de Transporte

La Orden de Transporte es la entidad que organiza el traslado que se realizará con un vehículo y un conductor determinados. Puede relacionar una o más órdenes comerciales y contiene las posiciones asignadas al transporte.

El usuario con rol **Planificador de Carga** o **Planificador de Descarga** ingresa a **Órdenes de Transporte** para consultar, crear, visualizar, modificar o eliminar órdenes, según su estado y las acciones habilitadas.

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

Las fechas de planificación y ejecución son administradas por el sistema según el avance de la operación.

#### Entregas y despachos asociados

La OT puede relacionarse con una o más Autorizaciones de Descarga u Órdenes de Entrega.

Para cada documento asociado se identifica, entre otros datos:

- Número de la orden comercial.
- Tipo de documento.
- Cliente o proveedor.
- Producto.
- Peso y unidad de medida.
- Volumen y unidad de medida.

La orden comercial asociada debe encontrarse en estado **Definitivo**.

#### Posiciones asignadas al transporte

La asignación al transporte se realiza mediante posiciones. Cada posición permite identificar:

- Orden comercial relacionada.
- Número de posición.
- Cantidad planificada.
- Unidad de medida de la cantidad planificada.
- Cantidad planificada expresada en kilogramos.
- Precintos desde y hasta.

El número de posición debe ser único dentro de la Orden de Transporte. La cantidad planificada debe ser mayor que cero y respetar las cantidades de la orden comercial asociada. La suma de las cantidades asignadas debe corresponder al total de la orden comercial.

#### Plan de carga o descarga

El plan permite visualizar la distribución de las cantidades por producto y posición, incluyendo:

- Producto.
- Posición.
- Cantidad planificada.
- Cantidad no asignada.
- Cantidad asignada en tanque.

Esta información permite controlar cómo se distribuye la operación entre las posiciones y los recursos de almacenamiento involucrados.

#### Crear una Orden de Transporte

1. Ingrese a **Órdenes de Transporte**.
2. Seleccione la opción para crear una nueva OT.
3. Seleccione el transportista.
4. Seleccione el vehículo correspondiente al transportista.
5. Seleccione el conductor.
6. Asocie la Autorización de Descarga o la Orden de Entrega que se encuentre en estado Definitivo.
7. Complete las posiciones asignadas al transporte, indicando las cantidades, unidades de medida y precintos correspondientes.
8. Revise el plan de carga o descarga y la distribución de cantidades.
9. Guarde la información para continuar con la planificación o utilice **Finalizar Planificación** cuando la información esté completa y validada.

Una nueva Orden de Transporte comienza en la etapa de **Planificación**. Al finalizar la planificación, el sistema registra la fecha de fin de planificación y la orden pasa al estado **Planificado**.

La opción de guardar permite conservar el avance de la planificación sin confundirlo con la finalización de esa etapa.

#### Validaciones de la Orden de Transporte

Al crear o modificar una OT, el sistema controla, entre otros aspectos:

- El transportista debe estar registrado como una Razón Social con el rol Transportista.
- El vehículo debe pertenecer al transportista seleccionado.
- El vehículo no puede estar asignado a otra Orden de Transporte activa en los estados que impiden su reutilización.
- La orden comercial asociada debe encontrarse en estado Definitivo.
- Los números de posición no pueden repetirse dentro de la misma OT.
- Las cantidades planificadas deben ser mayores que cero.
- Las cantidades asignadas deben respetar el peso de la orden comercial.
- La cantidad total distribuida entre las posiciones debe coincidir con el peso de la orden comercial.
- La cantidad planificada en kilogramos debe respetar el límite de peso máximo del vehículo.
- Los precintos deben cumplir con el formato numérico y las condiciones requeridas.

Si alguna validación no se cumple, el sistema informa el error y no permite completar la operación.

#### Modificar y replanificar una Orden de Transporte

La modificación de una OT depende de su estado.

Durante las etapas de **Planificación** y **Replanificación**, el sistema permite continuar modificando la información y ofrece las acciones correspondientes para guardar, cancelar la modificación o finalizar la planificación.

Cuando la OT se encuentra en estado **Planificado** o **Ejecución**, se habilita la acción **Replanificar**.

La replanificación permite modificar la programación de la operación y requiere informar un motivo. El sistema registra la fecha de replanificación y el motivo para conservar la trazabilidad del cambio.

La replanificación no debe confundirse con una modificación general de los datos de la orden: es una acción específica del ciclo de vida de la OT.

#### Eliminar una Orden de Transporte

La eliminación de una OT requiere confirmación del usuario y está sujeta a las restricciones de integridad del sistema. No debe confundirse con la anulación de una Autorización de Descarga o de una Orden de Entrega.

### 7.4. Identificar el vehículo para registrar una pesada

La tarea de registro de pesadas se realiza desde **Gestión de Pesadas**.

Para identificar el vehículo se puede utilizar la patente o la detección mediante cámara.

#### Búsqueda por patente

1. Ingrese la patente del vehículo en el campo de consulta.
2. Haga clic en **Buscar por Patente**.
3. El sistema busca la Orden de Transporte pendiente correspondiente al vehículo.

#### Detección con cámara

1. Seleccione una captura disponible o utilice la opción **Última captura**.
2. Haga clic en **Detectar con cámara**.
3. El sistema procesa la imagen mediante OCR e intenta identificar la patente.
4. Si encuentra una OT pendiente para el vehículo, muestra la información correspondiente.

Si el vehículo no tiene una orden pendiente, el sistema informa la situación.

Cuando se identifica una OT, se puede iniciar el registro de la pesada correspondiente.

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

## 8. Reportes y Métricas

La pantalla **Reportes & Métricas** permite consultar información consolidada sobre las operaciones realizadas.

Las consultas disponibles se organizan en tres grupos.

### 8.1. Operaciones y Básculas (CU082 y CU083)

Incluye:

- **Duración Promedio de Orden de Transporte (CU082):** muestra el tiempo transcurrido entre la primera y la última pesada de cada OT, su distribución por rangos y el detalle por orden.
- **Frecuencia de Ocupación por Báscula (CU083):** muestra la cantidad y el porcentaje de pesadas registradas por báscula, incluyendo los ingresos manuales que no utilizaron una báscula.

### 8.2. Movimientos por Período (CU080)

1. Ingrese a la pestaña **Movimientos por Período**.
2. Complete **Fecha Desde** y **Fecha Hasta**.
3. Si lo necesita, seleccione un tipo de movimiento.
4. Puede filtrar también por la condición de replanificación.
5. Haga clic en **Filtrar Período**.

El rango de fechas debe ser válido: la fecha Desde no puede ser posterior a la fecha Hasta.

El reporte presenta los movimientos ejecutados en el período, con sus valores de tara, bruto y neto, totales y promedio diario.

### 8.3. Movimientos por Producto (CU081)

1. Ingrese a la pestaña **Por Producto**.
2. Complete el rango de fechas solicitado.
3. Ejecute la consulta.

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

### 9.1. Usuarios

La administración de usuarios corresponde al Administrador de Sistema.

Los datos contemplados incluyen:

- ID de red.
- Nombre.
- Apellido.
- Tipo de documento.
- Número de documento.
- Contraseña.

El ID de red debe ser único, incluso respecto de usuarios dados de baja.

En el alta, la contraseña es obligatoria. Al modificar un usuario, si el campo de contraseña se deja vacío, se conserva la contraseña actual.

Las contraseñas se almacenan mediante un mecanismo de hash seguro y no reversible. No se guardan en texto plano.

#### Roles asignados

En la administración del usuario se pueden asignar los roles correspondientes.

Un usuario sin roles no puede iniciar sesión. Todo usuario que tenga al menos un rol asignado debe configurar y utilizar el segundo factor de autenticación.

#### Restablecer el doble factor

La lista de usuarios permite consultar si cada persona configuró su segundo factor.

Si un usuario perdió o cambió su teléfono, el Administrador de Sistema puede utilizar la acción **Restablecer doble factor (2FA)**, previa confirmación.

En el siguiente inicio de sesión, el usuario deberá configurar nuevamente su aplicación autenticadora.

Nadie puede darse de baja a sí mismo. Tampoco se puede quitar el rol Administrador de Sistema al último usuario que lo tiene asignado.

### 9.2. Roles y Permisos

Cada rol tiene una descripción y una selección de puntos de menú que determinan las pantallas habilitadas.

El Administrador de Sistema puede modificar las asignaciones de permisos.

No se puede eliminar un rol que tenga usuarios asignados.

El rol Administrador de Sistema no puede eliminarse ni perder los accesos a las pantallas Roles y Permisos y Usuarios. Esta restricción garantiza que siempre exista un usuario habilitado para administrar el sistema.

### 9.3. Puntos de Menú

Cada punto de menú representa una pantalla del sistema.

Los puntos de menú son definidos por el sistema. Desde su administración se pueden consultar, visualizar, modificar los nombres y dar de baja cuando las reglas lo permiten.

El nombre debe ser obligatorio y único.

Al dar de baja un punto de menú, se lo quita de los roles que lo tenían asignado. Los puntos Roles y Permisos y Usuarios no pueden darse de baja.

### 9.4. Reglas de los demás maestros

Los maestros cuentan con controles para preservar la integridad de la información y evitar modificaciones que afecten operaciones registradas.

#### Conductores

Se administran el nombre, apellido, tipo de documento y número de documento.

No se puede modificar ni dar de baja un conductor que tenga Órdenes de Transporte asociadas.

#### Productos

Se administran la descripción, densidad, tolerancia de pesaje y unidad de medida.

La densidad debe encontrarse dentro del rango permitido y la tolerancia debe respetar los límites definidos por el sistema.

No se puede modificar ni dar de baja un producto que tenga órdenes asociadas.

#### Razones Sociales

Se administran la descripción, el CUIT y los roles que puede desempeñar la entidad: Cliente, Proveedor y Transportista.

No se puede modificar ni dar de baja una razón social que tenga órdenes asociadas. Tampoco se puede dar de baja ni quitar el rol Transportista mientras tenga vehículos activos asociados.

#### Tanques

Se administran el código, la descripción y el volumen máximo.

El código es obligatorio, alfanumérico, admite letras, números y guiones, y debe ser único entre los tanques activos.

El volumen máximo debe ser mayor que cero. El volumen ocupado no se edita manualmente: se actualiza mediante las operaciones que afectan las reservas.

No se puede reducir el volumen máximo por debajo del volumen ocupado ni dar de baja un tanque con volumen almacenado o con órdenes asociadas. Cuando tiene órdenes asociadas, solo se permite corregir su descripción, no su código ni su volumen máximo.

#### Básculas

Se administran los datos identificatorios, la IP y la información del certificado.

La fecha de vencimiento del certificado debe ser posterior a la fecha actual. La IP debe ser una dirección IPv4 válida y única entre las básculas activas.

Si una báscula tiene pesadas registradas, no se puede dar de baja ni cambiar su descripción, serie, lote o IP. Solo se permite renovar el certificado habilitado y su fecha de vencimiento.

#### Vehículos

Se administran los datos del vehículo, su patente, sus pesos, volumen y razón social asociada.

Los pesos y el volumen deben ser mayores que cero. El peso máximo debe superar al peso sin carga. La patente de chasis no puede repetirse entre vehículos activos y la razón social debe encontrarse activa.

No se puede modificar ni dar de baja un vehículo que tenga Órdenes de Transporte asociadas.

#### Dispositivos de Detección

Se administran la descripción y la dirección IP del dispositivo.

La descripción admite hasta 50 caracteres. La IP es obligatoria, debe ser IPv4 válida y única entre los dispositivos activos.

#### Puestos de Expedición

La descripción es obligatoria y admite hasta 50 caracteres.

No se puede modificar ni dar de baja un puesto que tenga órdenes asociadas.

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

R: La búsqueda muestra las operaciones pendientes de pesaje. Verifique que exista una Orden de Transporte asociada al vehículo, que se haya finalizado su planificación y que no esté cerrada o eliminada.

**P: Al registrar una pesada aparece «Peso fuera de tolerancia».**

R: El peso neto calculado se desvía de la cantidad planificada más allá de la tolerancia admitida para el producto. Verifique la lectura de la báscula y los datos de la operación. Si la pesada es rechazada, no queda registrada.

**P: Al registrar la pesada aparece que el peso supera el peso máximo del vehículo.**

R: El peso registrado supera el límite configurado para el vehículo. Verifique la lectura de la báscula o el valor ingresado manualmente.

**P: Aparece «El peso no coincide con una lectura reciente de la báscula».**

R: Se intentó registrar como automática una pesada cuyo valor no coincide con una lectura reciente del equipo. Vuelva a leer la báscula o realice un ingreso manual e informe el motivo.

**P: No puedo finalizar la planificación de una Orden de Transporte.**

R: Revise que se hayan completado los datos obligatorios de la cabecera, los documentos comerciales asociados y las posiciones. Controle también que las cantidades asignadas coincidan con el total de la orden comercial y que el vehículo pertenezca al transportista seleccionado.

**P: No puedo asignar un vehículo a una Orden de Transporte.**

R: Verifique que el vehículo pertenezca al transportista seleccionado y que no esté asignado a otra OT activa en un estado que impida su reutilización.

**P: No puedo asociar una Autorización de Descarga o una Orden de Entrega a una OT.**

R: La orden comercial debe encontrarse en estado Definitivo para poder asociarse a una Orden de Transporte.

**P: No puedo replanificar una Orden de Transporte.**

R: La acción depende del estado de la OT. La replanificación está habilitada para las órdenes que se encuentran en los estados previstos para esa operación. Recuerde que debe informar el motivo del cambio.

**P: Al crear o modificar una Orden de Transporte aparece un error de cantidad o capacidad.**

R: Revise las cantidades de las posiciones, la suma total asignada y el peso máximo del vehículo. Las cantidades de las posiciones deben respetar el peso de la orden comercial y la capacidad del vehículo.

**P: Al crear o modificar una Autorización de Descarga aparece un error de capacidad.**

R: El tanque seleccionado puede no tener capacidad disponible para la operación. Revise el volumen requerido y la disponibilidad del tanque.

**P: No puedo modificar o dar de baja un maestro.**

R: Es una protección del sistema para conservar la trazabilidad. Algunos registros no pueden modificarse ni darse de baja cuando tienen órdenes o pesadas asociadas. Revise el mensaje que muestra la aplicación para conocer la restricción específica.

**P: Hubo un error al guardar.**

R: El mensaje aparece en el formulario o en la pantalla correspondiente. Revise los datos indicados. Si el error persiste, informe al responsable de soporte el mensaje exacto y la operación que estaba realizando.