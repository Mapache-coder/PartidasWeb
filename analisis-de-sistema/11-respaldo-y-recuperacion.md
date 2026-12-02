# 11. Respaldo y recuperación — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** estrategia objetivo para desarrollo y demostración de un día en Azure. Conserva RCV-01 a RCV-09. Amplía controles de integridad financiera, almacenamiento y retirada de recursos sin imponer infraestructura empresarial. Los RPO/RTO, frecuencias y retención son propuestas PD-09, AUD-12 y AUD-22; no representan garantías ni resultados medidos.

## 1. Alcance y principios

- Recuperar una aplicación MVC modular con SQL Server local o Azure SQL, archivos privados locales o Blob Storage y configuración correspondiente a la versión desplegada.
- No exigir Redis, réplica multirregional ni servicios de continuidad distribuidos. No usar datos municipales reales ni pagos reales; no copiar bases institucionales.
- Git conserva código y documentación, pero no sustituye respaldo de base de datos, archivos, secretos ni claves de protección de datos.
- Una copia válida debe permitir recuperar referencias entre cuentas, actas, solicitudes, pagos, asignaciones, devoluciones, documentos y auditoría. La copia de un único repositorio no garantiza consistencia global.

## 2. Catálogo de recuperación

| ID | Activo o actividad | Criticidad | Control | Evidencia esperada |
| --- | --- | --- | --- | --- |
| RCV-01 | Solicitudes, estados y catálogo | Alta | Copia consistente de SQL y referencias registrales. | Punto recuperable, conteos y relaciones. |
| RCV-02 | Auditoría | Alta | Copia protegida, acceso restringido y correspondencia con transacciones. | Eventos, corte UTC y resultado. |
| RCV-03 | Actas y documentos | Alta | Respaldar originales, versiones preparadas y firmadas, comprobantes y constancias; validar hash. | Inventario y verificación de archivos. |
| RCV-04 | Configuración documental | Media | Versionar reglas, catálogos, configuración no secreta y commit desplegado. | Versión de aplicación y configuración. |
| RCV-05 | Respaldo transaccional | Alta | Frecuencia acorde con entorno; cifrado, acceso y verificación de restauración. | Fecha, alcance, resultado y punto recuperable. |
| RCV-06 | Copia separada | Alta | Copia controlada fuera del destino que se pretende eliminar; protección contra borrado accidental. | Ubicación lógica, inventario y checksum. |
| RCV-07 | Prueba de restauración | Alta | Probar en entorno aislado antes de demostrar o tras cambios importantes. | Evidencia de integridad y tiempos observados. |
| RCV-08 | Recuperación ante incidente | Alta | Contener, restaurar, conciliar, verificar y autorizar retorno. | Cronología, decisiones y resultados. |
| RCV-09 | Identidad y roles | Alta | Recuperar cuentas, roles y vínculos; proteger credenciales cifradas/hasheadas según mecanismo y claves de Data Protection. | Pruebas de acceso, revocación y autorización. |
| RCV-10 | Pagos, cupos y devoluciones | Alta | Recuperar estados históricos y conciliar efectos confirmados posteriores al corte; impedir duplicaciones. | Órdenes, importes y estados cotejados. |
| RCV-11 | Configuración de integraciones | Media | Recuperar referencias y versiones; reconfigurar secretos desde fuente segura. Mantener SAT/RENIEC simulados. | Prueba de humo y ausencia de secretos en Git. |
| RCV-12 | Cierre de demo Azure | Alta | Exportar respaldo recuperable antes de retirar recursos; comprobar ausencia de consumo residual. | Inventario final, copia verificada y registro de retirada. |

## 3. Política por ambiente

| Aspecto | Local | Azure — demostración |
| --- | --- | --- |
| Base de datos | Backup de SQL Server compatible con versión; restauración en instancia o base aislada. | Comprobar recuperación a un punto en el tiempo según configuración y plan; si se requiere conservar fuera del recurso, preparar exportación o copia compatible y probar importación. |
| Archivos | Copia privada separada y manifiesto de hashes. | Blob privado; evaluar versionado y borrado temporal; exportar archivos necesarios a destino protegido independiente del grupo de demo. |
| Configuración | Commit, versión de migraciones y variables no secretas. User Secrets separados. | Registrar configuración no secreta y recursos; conservar o rotar credenciales desde origen autorizado, no exportarlas a Git. |
| Identidad | Respaldar todos los contextos persistentes necesarios y proteger claves según diseño. | Comprobar persistencia y protección de claves de Data Protection; si no se recuperan, revocar sesiones y emitir nuevos desafíos. |
| Momento | Antes de migraciones o cambios de esquema y al finalizar jornada de prueba (propuesta). | Antes de la presentación, al finalizar y antes de eliminar recursos; comprobar opciones automáticas y costes del plan elegido. |

Si se usa exportación lógica, detener escrituras o establecer un corte consistente; no asumir que el archivo exportado incluye todo el historial de restauración, usuarios de servidor o configuración del servicio. Un manifiesto de archivos no es copia del contenido. No eliminar origen hasta haber probado recuperación del conjunto.

## 4. Objetivos de recuperación propuestos

RPO: máxima pérdida de datos tolerada medida en tiempo. RTO: tiempo desde el incidente registrado hasta recuperar operación verificada. Ambos se medirán en escenarios definidos, no equivalen al plazo funcional de dos días calendario.

| Activo | RPO candidato demo | RTO candidato demo | Condición |
| --- | --- | --- | --- |
| SQL: identidad, catálogo, solicitudes, pagos, devoluciones y auditoría | 1 hora | 2 horas | Requiere punto recuperable común y prueba; si el plan no lo permite, ajustar explícitamente. |
| Archivos privados y metadatos | 1 hora | 2 horas | Coherencia con SQL; no entregar archivo faltante o distinto. |
| Código y configuración no secreta | Último commit/configuración aprobados | 1 hora | Reproducir despliegue y parámetros. |

Para una demostración corta se recomienda generar un respaldo base verificado y un respaldo final coherente; si no se puede alcanzar el RPO candidato durante la sesión, usar un escenario de recuperación acordado y registrar la pérdida real observada. Retención de prueba propuesta: 7 días para copias temporales, o hasta concluir validación y exposición según necesidad autorizada. No trasladar estos valores automáticamente a producción ni eliminar datos institucionales. AUD-12/AUD-22 permanecen pendientes para una instalación real.

## 5. Procedimiento de respaldo

1. Identificar ambiente, commit, versión de esquema, contextos y repositorios privados; verificar espacio, permisos y presupuesto. Registrar fecha UTC y operador.
2. Establecer una ventana sin escrituras o mecanismo de corte consistente; detener procesos de asignación, emisión, pago y devolución que puedan alterar el conjunto durante la copia. Si existe operación en curso, registrar su estado y resolverla o conciliarla antes del corte.
3. Generar copia o punto recuperable SQL. Copiar archivos y crear manifiesto con ID documental interno, versión, ruta lógica, tamaño y SHA-256; incluir originales, preparados, firmados y constancias pertinentes.
4. Guardar commit, migraciones y configuración no secreta; registrar referencias a secretos y claves necesarias, con acceso separado. No conservar PIN del DNIe ni clave privada de firma. No respaldar códigos de correo utilizables en archivos de diagnóstico.
5. Verificar legibilidad de copias, conteos y hashes; proteger el destino. Registrar correlación del conjunto, hora de corte, resultado, responsable y fecha de revisión/retención. Reanudar escrituras de forma controlada.

## 6. Protocolo de recuperación y retorno

1. Contener el incidente: registrar inicio UTC, alcance, último estado conocido y operaciones inciertas; impedir nuevas escrituras si comprometen integridad. No ejecutar migraciones destructivas ni reintentos financieros automáticos.
2. Seleccionar copia coherente y verificar su integridad. Restaurar en base y almacenamiento aislados, con configuración de demo, correo de prueba y SAT/RENIEC simulados; desactivar notificaciones o efectos no deseados durante verificación.
3. Verificar relaciones, conteos, versiones, hashes, permisos y estados. Comparar pagos y devoluciones con evidencias confirmadas fuera del punto recuperado, si existen; los simuladores y sus registros también forman parte del conjunto. Si no hay evidencia suficiente, dejar caso en revisión y no volver a cobrar ni devolver automáticamente.
4. Comprobar máximo tres activas, una asignación activa por etapa, ausencia de pagos y devoluciones duplicados, y validez de PDF emitidos. Si no se recupera un archivo, bloquear su entrega y escalar; no sustituirlo silenciosamente por otra versión.
5. Revisar usuarios y roles. Una restauración podría revivir una cuenta desactivada, token u orden consumida; invalidar sesiones y desafíos previos, reconciliar revocaciones y estados financieros/documentales posteriores al corte. La recuperación no debe permitir reutilizar código ya cobrado.
6. Ejecutar pruebas de humo y de autorización propia/ajena. Registrar RPO/RTO observados, pendientes, desviaciones y decisión. Autorizar retorno solo cuando se cumplan criterios esenciales de seguridad e integridad; si no, repetir restauración o mantener modo controlado.

```mermaid
flowchart TD
    A[Incidente detectado] --> B[Contener y registrar alcance]
    B --> C{Requiere restauracion?}
    C -- No --> D[Resolver y verificar]
    C -- Si --> E[Seleccionar conjunto coherente]
    E --> F[Restaurar en entorno aislado]
    F --> G[Verificar SQL archivos roles y estados]
    G --> H[Conciliar operaciones y revocar sesiones]
    H --> I{Integridad y pruebas correctas?}
    I -- No --> J[Registrar diferencia y escalar]
    J --> E
    I -- Si --> K[Autorizar retorno y registrar cierre]
    D --> K
```

## 7. Casos de prueba y evidencia

| Caso | Comprobación | Aceptación |
| --- | --- | --- |
| PR-RCV-01 | Restaurar copia SQL y repositorio privado en entorno aislado. | Referencias completas y hashes válidos para archivos requeridos. |
| PR-RCV-02 | Recuperar identidad, cuentas y roles. | Acceso propio permitido y ajeno denegado; sesiones y tokens anteriores invalidados según política. |
| PR-RCV-03 | Simular pago confirmado antes/después del corte. | No duplicar cobro ni derivación; reconciliar estado o bloquear por incertidumbre. |
| PR-RCV-04 | Recuperar orden de devolución utilizada. | No permitir nuevo cobro, incluyendo prueba de concurrencia. |
| PR-RCV-05 | Archivo firmado alterado, ausente o vinculado a otra solicitud. | Detectar fallo e impedir descarga como válido. |
| PR-RCV-06 | Restaurar y ejecutar recorrido de prueba. | Acceso, búsqueda, pago, asignación, firma, entrega, devolución y auditoría verificables con datos ficticios; medir RPO/RTO. |
| PR-RCV-07 | Restaurar copia final independiente antes de retirar Azure. | Abrir datos y archivos necesarios sin depender del recurso a eliminar. |

Evidencia mínima: ID de respaldo/incidente, operador, ambiente, commit, esquema, punto recuperable UTC, inventario SQL/archivos, resultado de hashes, conteos, tiempos, conciliación, prueba de autorización, desviaciones y decisión. Nunca adjuntar secretos ni documentos personales reales.

## 8. Cierre de demostración y presupuesto

- Inventariar App Service, plan, Azure SQL, Storage, servicios de IA/correo, telemetría y cualquier recurso facturable asociado. Comprobar dependencias compartidas antes de eliminar.
- Guardar solo evidencia y datos ficticios necesarios, realizar copia final y verificar recuperación independiente. Eliminar o deshabilitar recursos específicos de la demo según autorización; revisar si existe coste residual y si hay recursos en otros grupos.
- No confiar en apagar únicamente App Service ni en alertas de presupuesto como límite automático. Revocar credenciales temporales y accesos de prueba; no eliminar recursos ajenos ni el repositorio Git.

## 9. Responsabilidad y trazabilidad

Para la demo, el desarrollador/operador ejecuta las copias y documenta evidencias; administrador valida acceso y estados, y responsables de trámite y caja verifican casos críticos. Son responsabilidades propuestas, no nuevos roles obligatorios en la interfaz. En producción se definirán custodios y aprobación institucional. Referencias: RNF-03, RNF-04, RNF-06, RNF-07, RNF-11, RC-02, RC-03, RC-08, RF-13, RF-26, PD-09, AUD-12 y AUD-22. No se ha realizado una restauración ni comprobado cuotas, planes o retención real de Azure.
