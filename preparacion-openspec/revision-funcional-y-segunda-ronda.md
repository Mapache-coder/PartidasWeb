# MiPartida Digital V2 · Auditoría funcional y segunda ronda manual

Revisión de `desarrollo-v2` tras verificar y archivar el incremento 14. La matriz contrasta las especificaciones consolidadas con acciones MVC, servicios y pruebas. Las recomendaciones quedan pendientes de implementación.

## Cierre del incremento 14

- El POST virtual rechaza campos ajenos a la identificación de la solicitud y antifalsificación antes de llamar al SAT. La prueba HTTP autenticada verificó ausencia de órdenes, cobros, cambios de estado, asignaciones y cambios de cupo, además del pago válido.
- La devolución revalida el motivo excepcional con hechos persistidos al evaluar, autorizar y ejecutar. El motivo tardío requiere cierre definitivo anterior al cobro. El motivo de cobro adicional conserva el pago que sostiene el trámite activo y su plazo y cupo.
- Se comprobaron las siete tareas y la evidencia previa de 16 pruebas. Pasaron otras nueve pruebas dirigidas, incluida HTTP sobre LocalDB desechable. No se añadió una migración. Pasaron la compilación, la validación estricta de las 13 especificaciones, el validador documental y `git diff --check`.
- Los tres deltas se incorporaron sin pérdida de requisitos ni escenarios. Quedaron 5 requisitos y 31 escenarios en `citizen-requests`, 5 y 21 en `simulated-sat-payments`, y 5 y 23 en `simulated-sat-refunds`. [Cambio archivado](../openspec/changes/archive/2026-12-03-v2-mejoras-pagos-virtuales/)

## Matriz de brechas

### Identidad y seguridad

| Funcionalidad | Estado | Evidencia | Riesgo | Prioridad | Recomendación |
| --- | --- | --- | --- | --- | --- |
| Consulta del perfil ciudadano | Ausente | [CuentaController](../PartidasWeb/Controllers/CuentaController.cs) tiene alta, acceso y recuperación. | El ciudadano carece de un punto para verificar sus datos de cuenta. | Media | Implementar una consulta privada e incorporarla al diseño visual. |
| Cambio autenticado de contraseña | Ausente | [CuentaController](../PartidasWeb/Controllers/CuentaController.cs) ofrece recuperación por correo. | El usuario autenticado depende del recorrido de recuperación para cambiar su contraseña. | Media | Implementar el cambio autenticado con contraseña vigente y revocación de sesiones. |
| Cambio de correo con verificación del nuevo buzón | Ausente | [CitizenIdentity](../PartidasWeb/Services/CitizenIdentity.cs) vincula desafíos al correo normalizado vigente. | Perder acceso al buzón compromete recuperación y OTP. | Alta | Implementar cambio con verificación del nuevo correo y revisión de sesiones y desafíos preexistentes. |
| Protección de datos de RENIEC simulado | Implementada | [CitizenIdentity](../PartidasWeb/Services/CitizenIdentity.cs) verifica una coincidencia booleana contra la fixture en Development y guarda la marca de verificación. | Un futuro proveedor podría ampliar accidentalmente los datos conservados. | Alta | Conservar la minimización y exigirla en el contrato de cualquier adaptador. |
| Inactividad ciudadana de 60 minutos | Implementada | [CitizenSessionStore](../PartidasWeb/Services/CitizenSessionStore.cs), [filtro de actividad](../PartidasWeb/Filters/CitizenSessionActivityFilter.cs) y pruebas HTTP de actividad y reinicio. | Una nueva consulta automática puede registrar actividad por error si se omiten las guardas. | Alta | Conservar el control durable y verificar cada nueva consulta automática. |
| Inactividad municipal de 30 minutos | Ausente | El límite figura en [flujos de seguridad](../analisis-de-sistema/10-flujos-de-seguridad.md). [IdentityRegistration](../PartidasWeb/Services/IdentityRegistration.cs) aplica el control durable solo al perfil ciudadano. | Una sesión institucional abandonada puede seguir habilitada más allá del límite aprobado. | Alta | Implementar el límite municipal y probar su persistencia y el efecto de peticiones automáticas. |
| Revocación de sesiones y permisos | Implementada | [IdentityRegistration](../PartidasWeb/Services/IdentityRegistration.cs) revalida la marca de seguridad. [PortalAccess](../PartidasWeb/Services/PortalAccess.cs) consulta roles y capacidades vigentes. [PersonalMunicipal](../PartidasWeb/Services/PersonalMunicipal.cs) actualiza la marca al cambiar el acceso. | Una ruta nueva sin política apropiada puede saltarse la revalidación. | Alta | Conservar y cubrir rutas directas con pruebas. |
| Advertencia previa al vencimiento | Ausente | [Layout](../PartidasWeb/Views/Shared/_Layout.cshtml) y filtro de actividad. | El usuario puede perder una edición al expirar la sesión. | Media | Incorporar al diseño visual previa ratificación del momento y acciones. La advertencia debe respetar el vencimiento. |

### Solicitudes, atención y entrega

| Funcionalidad | Estado | Evidencia | Riesgo | Prioridad | Recomendación |
| --- | --- | --- | --- | --- | --- |
| Comunicación de imposibilidad definitiva de emisión | Parcial | [Seguimiento](../PartidasWeb/Views/RegistroCivil/Seguimiento.cshtml) muestra «Emisión no viable». [AvisosOperativos](../PartidasWeb/Services/AvisosOperativos.cs) ofrece avisos financieros, sin un evento propio para esa transición. | El ciudadano puede enterarse solo al consultar el portal o al resolverse la devolución. | Alta | Incorporar un aviso dedicado, ligado al hecho definitivo. |
| Motivo, evidencia y evaluación administrativa | Implementada | [DevolucionesSat](../PartidasWeb/Services/DevolucionesSat.cs) persiste motivos controlados, justificación, evidencia, decisión y reevaluación. | El texto libre de justificación requiere minimización en consultas y avisos. | Alta | Conservar el catálogo y la revisión privada. |
| Vínculo con devolución | Implementada | [DevolucionesSat](../PartidasWeb/Services/DevolucionesSat.cs) vincula el caso al cobro acreditado. [SolicitudesCiudadanas](../PartidasWeb/Services/SolicitudesCiudadanas.cs) consume el hecho de devolución completada. | Un cobro único anterior al cierre y acreditado después puede quedar pendiente si no encaja en los dos motivos excepcionales. | Alta | Conservar evidencia y cupo según las reglas vigentes. Elevar el caso para decisión operativa antes de cambiar elegibilidad. |
| Explicación al ciudadano | Parcial | [Seguimiento](../PartidasWeb/Views/RegistroCivil/Seguimiento.cshtml) y [estado de devolución](../PartidasWeb/Views/Devoluciones/Estado.cshtml) muestran estados y comprobante. | «Emisión no viable» no explica si el ciudadano debe actuar o esperar. | Media | Incorporar mensajes aprobados sobre el siguiente paso sin exponer evidencia privada. |
| Recuperación de expedientes detenidos | Parcial | [AtencionPagadaService](../PartidasWeb/Services/AtencionPagadaService.cs), [CatalogoRegistral](../PartidasWeb/Services/CatalogoRegistral.cs) y [CertificacionSimulada](../PartidasWeb/Services/CertificacionSimulada.cs) recuperan cola, revisión y firma. | Las incidencias que cruzan módulos requieren consultar varias bandejas para decidir el relevo o la intervención. | Alta | Conservar los reintentos y corregir la visibilidad operativa de casos detenidos. |
| Hechos y fechas para una línea de tiempo | Parcial | [HistorialAsync](../PartidasWeb/Services/SolicitudesCiudadanas.cs) presenta alta y hechos M03. Asignación, revisión y aprobación de firma conservan evidencia en sus módulos. | El historial ciudadano no reconstruye todos los hitos de atención. | Media | Consolidar la proyección por expediente con UTC de origen, presentación peruana y campos autorizados por rol. |
| Documentos y constancias desde historial | Implementada | [Seguimiento](../PartidasWeb/Views/RegistroCivil/Seguimiento.cshtml), [estado de devolución](../PartidasWeb/Views/Devoluciones/Estado.cshtml) y [ConstanciasFinancieras](../PartidasWeb/Services/ConstanciasFinancieras.cs). | Las emisiones o cargos heredados sin evidencia vinculada pueden carecer de descarga. | Media | Conservar los controles de propiedad y explicar los estados sin descarga. |

### Comunicaciones

| Funcionalidad | Estado | Evidencia | Riesgo | Prioridad | Recomendación |
| --- | --- | --- | --- | --- | --- |
| Avisos internos y correo del nuevo flujo financiero | Implementada | [AvisosOperativos](../PartidasWeb/Services/AvisosOperativos.cs) usa los hechos compartidos. Pago confirmado, devolución autorizada y completada tienen ambos canales. La denegación tiene aviso interno. | El transporte SMTP puede dejar un resultado incierto. | Alta | Conservar idempotencia interna y verificar recepción efectiva con Mailpit. |
| Avisos de incidencias, suspensión y subsanación | Parcial | [CatalogoRegistral](../PartidasWeb/Services/CatalogoRegistral.cs) deja revisión registral auditada. [AdministracionController](../PartidasWeb/Controllers/AdministracionController.cs) muestra incidencias. La lista de avisos carece de eventos específicos de suspensión y subsanación. | Una actuación necesaria puede quedar visible solo para quien abra el expediente. | Alta | Incorporar avisos por destinatario y estado tras ratificar contenido y momento. |
| Alertas de vencimiento y ausencia de personal | Implementada | [HitosComunicaciones](../PartidasWeb/Services/HitosComunicaciones.cs) procesa 24, 36 y 48 horas. [AtencionPagadaService](../PartidasWeb/Services/AtencionPagadaService.cs) y [CertificacionSimulada](../PartidasWeb/Services/CertificacionSimulada.cs) avisan por ausencia de trabajador o relevo. | Si no existe supervisor elegible, la obligación debe seguir pendiente. | Alta | Conservar resolución por destinatario vigente y pruebas de recuperación. |
| Recuperación de avisos pendientes | Implementada para trámites | [DespachoComunicaciones](../PartidasWeb/Services/DespachoComunicaciones.cs) vuelve a revisar SQL cada 60 segundos con hasta tres intentos SMTP. La cola pública de identidad es distinta. | Una interrupción SMTP puede duplicar la entrega externa aun con un único aviso interno. | Media | Conservar supervisión y trazabilidad. Revisar por separado la cola de identidad antes del despliegue. |

### Administración

| Funcionalidad | Estado | Evidencia | Riesgo | Prioridad | Recomendación |
| --- | --- | --- | --- | --- | --- |
| Recaudación, devoluciones y cumplimiento | Implementada | [ConsultasAdministrativas](../PartidasWeb/Services/ConsultasAdministrativas.cs) consulta hechos SQL, importes y plazos en el periodo filtrado. | Las cifras son simuladas y necesitan contexto para interpretarse. | Media | Conservar el origen de los indicadores y rotular periodo y alcance. |
| Exportación CSV autorizada | Ausente | [AdministracionController](../PartidasWeb/Controllers/AdministracionController.cs) ofrece consultas paginadas. [RF-10](../analisis-de-sistema/03-requisitos-funcionales.md) sigue diferido. | Los usuarios pueden copiar manualmente más datos de los necesarios. | Baja | Postergar hasta ratificar permiso, columnas, límites y auditoría. |
| Consulta informativa de parámetros operativos | Ausente | Tarifa, cupos y plazos existen en [SolicitudesCiudadanas](../PartidasWeb/Services/SolicitudesCiudadanas.cs) y en opciones operativas. El panel carece de una vista consolidada. | Personal y presentación pueden partir de valores equivocados. | Media | Incorporar una vista de solo lectura, sin secretos, que consulte los valores efectivos. |
| Supervisión y reasignación | Implementada | [AdministracionController](../PartidasWeb/Controllers/AdministracionController.cs) y [AtencionController](../PartidasWeb/Controllers/AtencionController.cs) aplican capacidades independientes para supervisar y reasignar. | Una reasignación necesita conservar responsables, motivo y plazo. | Alta | Conservar el servicio existente y comprobar la revocación de acceso del responsable anterior. |

### Arquitectura e infraestructura

| Funcionalidad | Estado | Evidencia | Riesgo | Prioridad | Recomendación |
| --- | --- | --- | --- | --- | --- |
| Desacoplamiento de RENIEC | Implementada para la simulación | [IReniecSimulator](../PartidasWeb/Services/CitizenIdentity.cs) encapsula la fixture. | Una futura API necesitará latencia, errores y autorización contractual. | Media | Conservar el contrato mínimo y adaptar al proveedor cuando exista. |
| Desacoplamiento del SAT | Parcial | [PagosSatV2](../PartidasWeb/Services/PagosSatV2.cs) usa el simulador local y los contratos M03–M04. [ISatPaymentService](../PartidasWeb/Services/ExternalIntegrationServices.cs) existe como cliente separado. | Conectar el cliente heredado al flujo V2 sin reconciliar contratos puede romper idempotencia o plazos. | Alta | Conservar guardas y evidencia. Posponer el adaptador real hasta disponer de un contrato autorizado. |
| Desacoplamiento del catálogo | Parcial | [CatalogoRegistral](../PartidasWeb/Services/CatalogoRegistral.cs) centraliza consultas, con dependencia directa de EF y SQL propios. | Una fuente externa no puede sustituirse solo con configuración. | Media | Aislar consultas y sincronización mediante contratos cuando exista una fuente autorizada. |
| Desacoplamiento del almacenamiento | Parcial | [PrivateRegistryFiles](../PartidasWeb/Services/PrivateRegistryFiles.cs) centraliza operaciones, con inyección del tipo concreto y directorio local. | Cambiar el backend exige preservar referencias, verificaciones, concurrencia y recuperación. | Alta | Introducir un contrato de almacenamiento antes del despliegue remoto, reutilizando las comprobaciones existentes. |
| Sustitución efectiva de proveedores | No verificable | [Inventario de adaptadores](../arquitectura/integraciones-externas.md#9-evolución-de-proveedores). No se acreditaron endpoints municipales ni pruebas de contrato sobre servicios autorizados. | La disponibilidad y equivalencia funcional de un proveedor real son desconocidas. | Media | Postergar conexiones y exigir pruebas de contrato sin cambiar reglas de negocio. |
| Compatibilidad con Azure Blob privado | Parcial | [Diseño de almacenamiento](../arquitectura/almacenamiento-documental.md) y referencias opacas con hash en SQL. Solo está implementado el proveedor local. | Publicación y reintentos pueden divergir si un futuro adaptador sirve blobs incompletos o públicos. | Alta antes de Azure | Probar un adaptador privado con identidad administrada, hashes y recuperación, en entorno separado. |
| Oportunidades de IMemoryCache | Ausente como implementación | [Política de caché en proceso](../arquitectura/enfoque-arquitectonico.md#caché-en-el-proceso). La inspección no encontró caché de aplicación configurada. | Cachear datos vivos del catálogo puede omitir suspensiones o permisos revocados. | Baja | Postergar hasta medir. Candidatos, FAQ pública y catálogos estáticos sin datos sensibles. |
| Independencia de caché volátil en operaciones críticas | Implementada | Sesiones, desafíos, cupos, cobros, devoluciones, avisos de trámite e historial usan SQL. El límite de consultas y la cola de correo de identidad tienen partes locales al proceso. | Reiniciar el proceso puede perder un envío de identidad en cola o reiniciar un límite local, aunque el desafío persistente conserve su validez. | Alta antes de producción | Conservar SQL como autoridad y verificar recuperación de correo y abuso en el entorno objetivo. |
| Asistencia inteligente M07 | Ausente | [Módulo M07](../analisis-de-sistema/14-modulos-funcionales.md) documenta el alcance. [HomeController](../PartidasWeb/Controllers/HomeController.cs) sirve inicio y privacidad. | La orientación queda fuera del recorrido actual. | Baja | Postergar al incremento previsto. |

## Segunda ronda manual en Visual Studio 2022

La inspección fue estática. La lista efectiva de migraciones pendientes de `MiPartidaDigitalV2_Demo` se determinará al iniciar la ronda autorizada. La base, sus expedientes y los PDF no se consultaron ni se modificaron.

### Preparar una copia de trabajo

1. Detener la aplicación. Desde SQL Server Object Explorer, conectar a `(localdb)\MSSQLLocalDB`, respaldar `MiPartidaDigitalV2_Demo` con `COPY_ONLY` y `CHECKSUM`, verificar el respaldo con `RESTORE VERIFYONLY` y restaurarlo con rutas de datos distintas en un catálogo local separado, por ejemplo `MiPartidaDigitalV2_Ronda2`. Copiar el directorio privado completo a otra ubicación fuera del repositorio y comparar el inventario y SHA-256 de los PDF. Conservar juntos respaldo SQL, copia de archivos y manifiesto, y mantener la configuración local aparte.
2. Consultar `dbo.__EFMigrationsHistory` y `dbo.__IdentityMigrationsHistory` en la copia. Comparar con las migraciones del proyecto. Las últimas esperadas de Auditoria son `RegistryParticipantsV2`, `CertificateDisplayIdentityV2` y `20261203194759_VirtualSatV2`; la última de Identity es `20261203044255_MunicipalStaffV2`. Aplicar las faltantes en orden mediante ambos contextos sobre el mismo catálogo de la copia. Las anteriores también se aplican si su historial las muestra pendientes.

   En la Developer PowerShell del IDE, usar herramientas EF 9 y sustituir el directorio indicado por la copia privada:

   ```powershell
   $rondaDb = 'Server=(localdb)\MSSQLLocalDB;Database=MiPartidaDigitalV2_Ronda2;Integrated Security=True;Encrypt=False'
   $env:ConnectionStrings__DefaultConnection = $rondaDb
   $env:AUDITORIADB_MIGRATION_CONNECTION = $rondaDb
   $env:RegistryCatalog__PrivateRoot = 'C:\ruta-privada\MiPartidaDigitalV2_Ronda2'
   $env:RegistryCatalog__FictionalCitizenSearch = 'true'
   $env:Certificacion__UrlPublicaBase = 'http://localhost:5210'
   $env:IdentityMail__Enabled = 'true'
   $env:IdentityMail__Provider = 'Mailpit'
   $env:IdentityMail__Host = '127.0.0.1'
   $env:IdentityMail__Port = '1025'
   $env:IdentityMail__Sender = 'mipartida@example.test'
   $env:IdentityMail__PublicOrigin = 'http://localhost:5210'
   foreach ($contexto in 'IdentityDbContext','AuditoriaDbContext') {
       dotnet ef migrations list --context $contexto --project PartidasWeb --startup-project PartidasWeb --connection $rondaDb
       if ($LASTEXITCODE -ne 0) { throw 'No se pudo revisar el historial.' }
   }
   ```

   Cuando la copia y el destino estén confirmados, usar `dotnet ef database update --context <contexto> --project PartidasWeb --startup-project PartidasWeb --connection $rondaDb` para cada contexto. Después comprobar la lista otra vez. Abrir Visual Studio desde esa misma consola, elegir `PartidasWeb`, perfil **http** y **F5**. Usar Mailpit en loopback, SMTP 1025 y bandeja 8025, con destinatarios `@example.test`. Detenerlo al terminar. [Guía local de Mailpit](v2-identidad-correo-verificacion/guia-local-windows.md)
3. Reutilizar ciudadanos ficticios confirmados. Si hace falta registrar uno, usar las parejas del simulador `99999991 / 15-01-2020` y `99999992 / 01-06-2021` con buzones de prueba. En `/Personal`, verificar administrador con facultades de gestión y autorización de devolución, trabajador con atención y aptitud registral cuando corresponda, firmante con aprobación simulada y Cajero SAT con ejecución de devolución distinto del administrador aprobador. Conceder `CajaSatPago` solo al rol de caja que vaya a comprobar operaciones históricas. Verificar administración, supervisión, finanzas, incidencias y auditoría con sus capacidades separadas. Usar activación por Mailpit o el aprovisionamiento existente con contraseña fuera de Git. [Capacidades vigentes](../PartidasWeb/Services/PersonalMunicipal.cs)
4. Reutilizar las 134 actas y los 100 PDF existentes. Buscar por tipo, número y año registral 2000. Candidatos del perfil inicial, si aparecen en la copia, `DEMO-0-A-0001` nacimiento apto, `DEMO-1-F-0001` matrimonio físico y `DEMO-2-N-0001` defunción con original no apto. En `/RegistroCivil/BuscarAutenticada` comprobar DNI ficticio `09999901`, año del hecho 1999 y las coincidencias de matrimonio. Si faltan participantes o año del hecho, enriquecer únicamente registros elegidos de la copia, por mantenimiento autorizado y con evidencia ficticia. Evitar reimportar la fixture y conservar los expedientes y documentos previos. [Distribución y generador](../analisis-de-sistema/19-datos-de-prueba.md#2-perfiles-de-datos-de-prueba) · [Claves sintéticas](../scripts/preparar-catalogo-ficticio.ps1)

### Ejecutar los recorridos

| Recorrido | Evidencia esperada |
| --- | --- |
| Identidad y catálogo | Confirmación y OTP en `/Cuenta`. Búsqueda pública por clave sin datos personales. Búsqueda autenticada por DNI y año con ambos contrayentes autorizados. |
| Solicitud y pago | En `/RegistroCivil/Solicitar` y `/RegistroCivil/Seguimiento`, abrir tres solicitudes, rechazar la cuarta y cancelar una sin pago acreditado. En `/PagosSat/Orden/{id}`, pagar una vez, repetir y verificar que conserva referencia, importe PEN, reserva de 15 minutos y plazo de 48 horas desde acreditación. Desde otra cuenta, verificar denegación. |
| Atención y subsanación | En `/Atencion/Bandeja`, el nacimiento apto sigue ruta directa. El matrimonio físico requiere preparación y carga privada. En la defunción no apta, observar, subsanar y aprobar la versión vigente. Comparar asignación, versiones y plazo original. |
| Emisión y doble cara | En `/Certificacion/Bandeja`, abrir vista previa como firmante asignado distinto del preparador. Firmar y descargar desde seguimiento. Escanear QR en `/MesaPartes/Validar` y comprobar respuesta mínima. Imprimir físicamente un original de una página a doble cara y comprobar original al frente, constancia al reverso, escala y orientación. |
| Devoluciones y constancias | Proponer una devolución con evidencia ficticia desde atención. Autorizar en `/Devoluciones/Administracion` y ejecutar con otra cuenta en `/Devoluciones/Bandeja`. Comprobar unicidad, cupo y constancias privadas de pago y devolución, con leyenda y hora peruana. Revisar visibilidad en el historial. |
| Control y comunicaciones | En `/Administracion`, cotejar indicadores, auditoría, incidencias, permisos y reasignación. En `/Notificaciones` y Mailpit, cotejar pago confirmado, documento disponible y devolución autorizada y completada. Registrar el expediente, resultado y correlación con datos ficticios. Para probar hitos a 24, 36 y 48 horas, usar expedientes de prueba ya vencidos en la copia o esperar el plazo original. |

## Respaldo del trabajo de Git

El árbol tenía 56 rutas rastreadas con cambios y 10 entradas sin seguimiento, incluidas las carpetas de archivo de certificación PDF y pagos virtuales, el informe, la prueba SQL de pagos virtuales, la migración existente y sus vistas, JavaScript y servicio de constancias. La retirada de la carpeta activa de certificación PDF corresponde al archivado anterior. La revisión detectó avisos de normalización LF a CRLF. `git diff --check` terminó correctamente. No se observaron credenciales incrustadas en los cambios revisados ni bases o PDF privados en las rutas pendientes.

Antes de integrar, guardar fuera del repositorio una copia local del árbol de trabajo con los archivos nuevos de OpenSpec y de implementación, junto con el estado corto y un manifiesto. Excluir `.vs`, `bin`, `obj`, variables y perfiles locales, secretos, llaves de Data Protection, exportaciones, bases, respaldos SQL, PDF privados y correos de Mailpit. Conservar aparte los respaldos de datos y archivos privados. El punto de respaldo debe incluir los nuevos directorios de archivo aunque aún no figuren en `git diff --stat`.
