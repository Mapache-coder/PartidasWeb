# Requerimientos del Modulo de Registro Civil

## Alcance

| Elemento | Definicion | Referencias |
| :--- | :--- | :--- |
| Sistema | Plataforma municipal para buscar, tramitar, validar, firmar y entregar copias certificadas de actas. | C4-C1-01, DA-01 |
| Tipos de acta | Nacimiento, matrimonio y defuncion. | RF-02, RF-03 |
| Operacion documental | El ACT-02 digitaliza, escanea y revisa OCR de actas fisicas de matrimonio y defuncion. | ACT-02, RF-16 |
| Integraciones | SAT, RENIEC y Firma Digital son fronteras interoperables y tercerizadas. | ACT-05, ACT-06, ACT-07, EXT-01, EXT-02, EXT-03 |
| Limite | Alcance cerrado a actas civiles, sus expedientes, pagos, validacion, firma, OCR y entrega. | RC-05 |

## Modulos funcionales

| Modulo | Proposito | Requisitos |
| :--- | :--- | :--- |
| Acceso ciudadano | Autoregistro, inicio de sesion y recuperacion de contraseña. | RF-01, HU-13 |
| Busqueda y expedientes | Buscar actas y gestionar el ciclo del tramite. | RF-02, RF-03 |
| Pagos | Crear y conciliar la tasa municipal mediante SAT. | RF-04 |
| Validacion y OCR | Revisar documentos, procesar OCR con Azure Functions y subsanar observaciones. | RF-05, RF-14, RF-16 |
| Firma y entrega | Firmar, generar PDF/A, QR y permitir descarga. | RF-06, RF-07 |
| Reportes y auditoria | Consultar indicadores y registrar operaciones basicas. | RF-08, RF-09, RF-10, RF-13 |
| Integridad de actas | Evitar duplicados exactos y alertar coincidencias de titulares/DNI. | RF-17 |

## Requisitos funcionales modulares

| ID | Modulo | Requisito | Criterio de aceptacion | Trazabilidad |
| :--- | :--- | :--- | :--- | :--- |
| REQ-RC-01 | Acceso | Permitir autoregistro y recuperacion de contraseña para ciudadanos. | El flujo valida identidad minima, confirma el resultado y registra la operacion. | RF-01, HU-13, CU-01 |
| REQ-RC-02 | Actas | Buscar y tramitar actas de nacimiento, matrimonio y defuncion. | El expediente conserva tipo de acta, solicitante, estado y trazabilidad. | RF-02, RF-03, HU-01, HU-02 |
| REQ-RC-03 | Digitalización | Permitir a ACT-02 digitalizar actas físicas de matrimonio y defunción. La fuente de nacimiento y su alcance OCR están pendientes en AUD-19. | El original aceptado conserva origen, formato, hash, fecha y operador. | ACT-02, ALM-01, CU-08 |
| REQ-RC-04 | OCR | Ejecutar OCR mediante Azure Functions y exigir revision humana. | La confianza, campos, correcciones y revisor quedan asociados al original. | RF-16, HU-12, ALM-04 |
| REQ-RC-05 | Duplicidad | Aplicar el índice único `(TipoActa, NumeroActa, Anio)` y comparar titulares o DNI normalizados. | El duplicado exacto se bloquea. Con clave distinta, una coincidencia genera una alerta y permite continuar si el operador documenta su decisión. | RF-17, RC-03, CU-03, CU-08, ERR-04, ERR-10 |
| REQ-RC-06 | Validacion | Permitir observaciones, subsanacion y aprobacion por roles. | La decision conserva motivo, evidencia, responsable y fecha. | RF-05, RF-12, RF-14, CU-03 |
| REQ-RC-07 | Firma | Solicitar firma PKI y validar el certificado antes de entregar. | El documento final relaciona hash, firma, certificado, estado y expediente. | RF-06, ACT-07, EXT-03, CU-04 |
| REQ-RC-08 | Entrega | Incorporar el QR al PDF/A que se envía a firma y permitir la descarga protegida del artefacto final. | La copia descargada conserva la firma válida. La verificación pública divulga solo autenticidad y estado. | RF-07, CU-04, SEG-11, AUD-18 |
| REQ-RC-09 | Alertas | Mostrar alertas de estado y acciones requeridas dentro de la plataforma. | Las alertas se visualizan en pantalla y no dependen de correo, SMS o mensajeria externa. | RF-15, HU-11, CU-07 |
| REQ-RC-10 | Auditoria | Registrar autenticacion, roles, accesos, cambios de estado, OCR, pagos y firma. | Cada evento conserva actor, fecha, recurso, resultado y correlacion. | RF-13, RNF-02, ALM-05 |

## Requisitos no funcionales y calidad

| ID | Categoria | Requisito | Evidencia | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| REQ-NF-01 | Seguridad | Proteger datos civiles mediante autenticacion estandar, roles, minimo privilegio y cifrado. | Eventos de acceso y decisiones de rol auditables. | AC-01, RF-11, RF-12, RC-04 |
| REQ-NF-02 | Rendimiento | Mantener el percentil 95 inferior a 2 s bajo la carga acordada para las operaciones de RNF-01. | Medición por operación con volumen, concurrencia y resultados registrados. | AC-02, RNF-01, AUD-21 |
| REQ-NF-03 | Disponibilidad | Conservar expedientes, archivos y estados ante fallos transitorios y restauraciones. | Pruebas de respaldo, restauracion e integridad. | AC-03, RNF-03, RCV-01 |
| REQ-NF-04 | Mantenibilidad | Mantener modulos documentados y contratos externos sustituibles. | Diagramas C4, tablas y validador documental. | AC-04, RNF-04, DA-03 |
| REQ-NF-05 | Accesibilidad | Comprobar que los recorridos principales pueden operarse con teclado y controles identificables. | Evidencia por recorrido, perfil y dispositivo aprobado. | AC-05, RNF-05, DA-04, AUD-21 |

## Integraciones externas

| ID | Frontera | Proposito | Datos minimos | Control |
| :--- | :--- | :--- | :--- | :--- |
| INT-RC-01 | SAT | Procesar y conciliar la tasa de la solicitud conforme a CU-02 y al [contrato SAT](../arquitectura/contratos-integracion-datos.md#contrato-sat). | Correlación, concepto, importe, moneda, estado y referencia. | Idempotencia y auditoría. Tarifa, vigencia y excepciones sujetas a AUD-17. |
| INT-RC-02 | RENIEC | Verificar identidad en el alta cuando la política aprobada lo exija. Otros usos requieren finalidad y aprobación según AUD-16. | Identificador admitido, datos mínimos, finalidad, resultado y correlación. | Ante respuesta no concluyente mantener verificación pendiente y aplicar SEG-12 y EXT-10. |
| INT-RC-03 | Firma Digital PKI | Firmar y validar documentos aprobados. | Documento/hash, firmante, certificado, resultado y correlacion. | Servicio tercerizado, integridad, vigencia y estado de firma. |

## Control SDD y futuras extensiones

| Paso | Regla | Criterio de aceptacion |
| :--- | :--- | :--- |
| Proponer | Toda extension declara problema, modulo, impacto y fuera de alcance. | Existe cambio OpenSpec asociado. |
| Identificar | Usar identificadores nuevos sin renumerar RF, HU o ACT existentes. | No hay duplicados ni referencias invalidas. |
| Trazar | Enlazar actores, historias, requisitos, casos de uso y arquitectura. | La cobertura se actualiza y valida. |
| Revisar | Revisar impacto en datos civiles, seguridad, OCR, pagos y firma. | Riesgos y decisiones quedan documentados. |
| Aceptar | Marcar version, estado, responsable y evidencia de validacion. | El validador documental finaliza correctamente. |
