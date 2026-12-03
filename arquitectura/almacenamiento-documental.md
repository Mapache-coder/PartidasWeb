# Almacenamiento documental — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2` | **Estado:** diseño objetivo, no implementado.

## 1. Alcance y decisiones

Sustituye la especificación histórica MuniHuamanga, conservando ALM-01 a ALM-10. Aplica DEC-05, DEC-11, CT-26 y RN-22/RN-32 a RN-35. Una base SQL física por entorno contiene metadatos y referencias; los archivos permanecen fuera de la base y de `wwwroot`. No se introduce otra base de datos ni un servicio web por módulo. M02 posee originales, M05 preparados, intentos de firma y emisiones; M03 posee observaciones y controla sus evidencias autorizadas cuando corresponda. Infraestructura implementa almacenamiento, no decide elegibilidad.

Local: directorio privado configurable fuera de la raíz pública y del repositorio, con permisos mínimos. Azure: Blob Storage sin acceso anónimo, autenticación de aplicación preferentemente por identidad administrada. No usar disco temporal de App Service como repositorio definitivo. Solo datos ficticios y PDFs marcados antes de firmar como demostración sin valor oficial. No usar actas ni expedientes municipales reales.

`PrivateRegistryFiles` implementa el almacenamiento local. El adaptador de Azure continúa como objetivo y debe conservar la semántica de recuperación, versionado e integridad al sustituir al proveedor local. Ver la [evolución de proveedores](integraciones-externas.md#9-evolución-de-proveedores).

## 2. Catálogo documental

| ID | Tipo | Propiedad / referencia | Metadatos mínimos y control |
| --- | --- | --- | --- |
| ALM-01 | Original digitalizado | M02 `OriginalesDigitales` | ActaId (no ExpedienteId obligatorio), versión, estado, referencia, SHA-256, tamaño, origen y responsable; conservar fuente. |
| ALM-02 | Evidencia de subsanación | M03 `Observaciones` | Expediente, observación, actor, fecha y motivo; si se habilitan adjuntos, definir entidad/ref/hash y permiso específico antes de migrar; no inventar columnas en código. |
| ALM-03 | PDF emitido de prueba | M05 `IntentosFirma`, `Emisiones` | Versión, aprobación SIMULADO, actor interno, fecha, correlación, referencia privada y SHA-256 de bytes finales. |
| ALM-04 | Resultado OCR | M02, futuro | Diferido RF-16; fuente/versionado/confianza/revisor; no Azure Functions obligatorio. |
| ALM-05 | Evidencia de integración | M04/M01/M05 según operación; M08 auditoría | Correlación, referencia, resultado y fecha; datos minimizados, no respuesta cruda con secretos. |
| ALM-11 | PDF preparado | M05 `Certificaciones` | ExpedienteId, OriginalId, versión, código QR, referencia y hash; congelar plantilla y contenido antes de firmar. |
| ALM-12 | Comprobante u orden de devolución | M04 `PagosSat`, `Devoluciones`, `CobrosDevolucion` | Identificador, importe histórico, estado, fecha; código opaco solo al beneficiario autorizado. Generación bajo demanda desde registros inmutables o almacenamiento versionado si se aprueba; no nueva tabla obligatoria. |

No confundir original digital con emisión: una acta física puede existir sin archivo; un original no verificado no habilita ruta automática; un acta puede originar muchas certificaciones a través de solicitudes distintas. La firma de una emisión no modifica el original.

## 3. Controles de almacenamiento

| ID | Regla | Criterio / referencias |
| --- | --- | --- |
| ALM-06 | Integridad | Hash SHA-256 de bytes exactos al aceptar y validar al recuperar; discrepancia bloquea uso. RNF-07, SEG-16. |
| ALM-07 | Acceso | Rol, recurso, asignación y estado en servidor; nunca usar referencia como autorización. RF-12, SEG-11/16. |
| ALM-08 | Versionado | No sobreescribir original, preparado ni emisión; nueva versión con evidencia, concurrencia y revisión. RF-20/31. |
| ALM-09 | Retención | Política de demo y conservación autorizada; retención institucional pendiente. RCV-03/06/12. |
| ALM-10 | Recuperación | Manifiesto SQL + referencias + versiones + hashes; restaurar juntos y conciliar. RCV-01/03/07. |
| ALM-13 | Carga segura | Límites de tamaño, formato real, análisis de PDF, cuarentena y nombres opacos; no confiar en extensión/MIME del cliente. |
| ALM-14 | Consistencia | Archivo confirmado y verificado antes de publicar metadatos de disponibilidad; compensación y reconciliación de huérfanos. |
| ALM-15 | Publicación | Solo emisión validada y persistida; prohibido modificar PDF publicado o insertar el QR después de publicar. |
| ALM-16 | Descarga privada | Stream autorizado, nombre de salida saneado, tipo correcto, no caché pública; registrar resultado sin documento ni token. |
| ALM-17 | Aislamiento | Separar datos por entorno; negar listado/lectura anónima, usar permisos mínimos y HTTPS. |
| ALM-18 | Verificación pública | QR identifica emisión; consulta mínima no devuelve archivo ni implica autenticidad de cualquier PDF mostrado. RF-27. |

## 4. Organización física candidata

```text
private-documents/
  registry/{actaId}/{originalId}/{version}.pdf
  certification/{expedienteId}/{certificacionId}/prepared.pdf
  signature/{certificacionId}/{intentoId}/signed.pdf
  emissions/{emisionId}/final.pdf
  quarantine/{uploadId}.bin
```

Son claves lógicas, no rutas públicas ni datos identificatorios. En Blob pueden ser prefijos bajo contenedores privados (originales, certificaciones, emisiones, cuarentena) o una organización equivalente. En local resolver rutas bajo raíz fija; rechazar escapes, rutas absolutas y enlaces no autorizados. Prohibir nombres provenientes de DNI, nombres personales o archivos del cliente. No guardar URL SAS en SQL ni en logs. Evitar duplicar el PDF de prueba si la emisión puede referenciar de forma segura el mismo objeto inmutable; `RefFinal` y `HashFinal` deben identificar bytes validados.

Formato candidato: PDF para el flujo principal, imágenes escaneadas solo si existe conversión controlada y se conserva fuente. PDF/A es candidato, no exigencia ni conformidad certificada. Tamaño candidato 20 MiB por PDF, ajustable según archivos de prueba y límites del hospedaje; PD-06/07. Rechazar PDFs cifrados/no procesables o con contenido activo incompatible con política de emisión; verificar con parser y análisis de seguridad; la cuarentena no es garantía antimalware. Antes de exposición verificar herramienta de análisis o limitar carga a corpus controlado.

## 5. Contrato de infraestructura (CT-26)

`IPrivateDocumentStore` candidato: almacenar objeto nuevo por referencia opaca, abrir lectura, consultar existencia/metadatos, verificar integridad y eliminar únicamente temporales autorizados. El llamador propietario verifica actor y recurso. Adaptadores `LocalPrivateDocumentStore` y `AzureBlobDocumentStore` seleccionados por configuración. Contrato retorna resultado tipado y correlación, nunca ruta absoluta o secreto al navegador. El borrado de una emisión no forma parte del flujo de usuario.

## 6. Escritura, firma y publicación

```mermaid
flowchart TD
    A[Autorizar carga y recurso] --> B[Validar tamano y formato]
    B --> C[Guardar objeto privado nuevo y calcular hash]
    C --> D[Verificar existencia e integridad]
    D --> E{Archivo correcto}
    E -->|No| F[Cuarentena y error seguro]
    E -->|Si| G[Confirmar metadatos y version en SQL]
    G --> H{Commit confirmado}
    H -->|No| I[Conciliar objeto huerfano sin publicar]
    H -->|Si| J[Disponible para etapa autorizada]
```

1. Autorización, validación y escritura con identificador idempotente y sin sobreescritura. Calcular hash en streaming y verificar bytes persistidos según proveedor.
2. Confirmar metadatos del propietario con versión esperada, auditoría y trabajo durable cuando corresponda. SQL y Blob no comparten transacción distribuida. Si falla SQL, conservar objeto en estado no publicado y reconciliar antes de eliminar; si falta el archivo, bloquear entrega, conservar evidencia y no reconstruir otros bytes bajo la misma referencia.
3. M05 genera el PDF ficticio con QR y leyenda visible. El firmante asignado revisa, observa o usa «Firmar documento» mediante POST autenticado con antifalsificación.
4. Revalidar pago, asignación, versión vigente y ausencia de devolución incompatible. Guardar evidencia SIMULADO y SHA-256 de bytes finales; comprobar recuperabilidad e integridad antes de publicar una sola vez.
5. Guardar intento, verificar bytes definitivos y, en transacción SQL coordinada, confirmar emisión y estado compatible (sin devolución incompatible); habilitar QR y descarga solo tras commit. Fallo de notificación no invalida emisión. Registrar descargas sin alterar firma ni cobrar nuevamente.

## 7. Recuperación, retención y evidencias

Aplicar RCV-03/06/07/09/10/12. Copiar SQL y objetos referenciados en corte consistente: detener escrituras para respaldo de demo o usar inventario/versiones verificables. Manifiesto con fecha UTC, commit, versión de esquema, referencia lógica, bytes y SHA-256; sin secretos. Restaurar en destino aislado y validar referencias, firmas, pagos y devoluciones. Blob versioning/soft delete son candidatos sujetos a coste y configuración, no reemplazan copia independiente. No eliminar recursos hasta verificar respaldo. Si aparece archivo huérfano, conciliar con intentos y trabajos pendientes; limpieza solo por procedimiento autorizado y auditado.

## 8. Pruebas de aceptación propuestas

| ID | Escenario | Resultado esperado |
| --- | --- | --- |
| PA-ALM-01 | Acta física sin archivo | Catálogo existe, deriva a trabajador. |
| PA-ALM-02 | PDF no verificado | No deriva directo a firma. |
| PA-ALM-03 | Carga con formato inválido o excesivo | Rechazo, sin publicar referencia. |
| PA-ALM-04 | Dos cargas concurrentes | Sin reemplazo de versión vigente inadvertido. |
| PA-ALM-05 | Archivo privado por URL ajena | Acceso denegado; QR público no entrega PDF. |
| PA-ALM-06 | Fallo de SQL después de escribir | Objeto no publicado y conciliación. |
| PA-ALM-07 | PDF ajeno o versión obsoleta | Bloquear aprobación y publicación. |
| PA-ALM-08 | Alteración de PDF emitido | Detectar discrepancia e impedir entrega válida. |
| PA-ALM-09 | Restauración SQL + objetos | Referencias/hashes y estados conciliados. |
| PA-ALM-10 | Cambio proveedor local/Blob | Mismos contratos, permisos y resultados funcionales. |

Pendiente: biblioteca PDF y licencia, formatos/tamaño, validación de integridad y prueba de concepto, retención, soporte de adjuntos de subsanación y prueba de Azure (PD-06/07/08/09/10). No se han cambiado archivos C# ni ejecutado pruebas.

Referencias internas: [modelado](modelado-base-datos.md), [contratos](contratos-integracion-datos.md), [seguridad](../analisis-de-sistema/10-flujos-de-seguridad.md), [respaldo](../analisis-de-sistema/11-respaldo-y-recuperacion.md), [permisos](../analisis-de-sistema/18-matriz-de-permisos.md).
