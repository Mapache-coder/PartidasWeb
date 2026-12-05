# 21. Validación del análisis — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama vigente:** `main`

**Antecedente de la reconciliación:** alcance objetivo aprobado y documentación reconciliada en `desarrollo-v2`. La auditoría estática de `812f93e` aporta evidencia del código heredado. Las pruebas de aplicación y el despliegue siguen pendientes.

## 1. Baseline y alcance aprobado

| Tema | Decisión vigente |
| --- | --- |
| Producto | MiPartida Digital, solución PartidasWeb, una municipalidad (Huamanga como contexto del proyecto). |
| Arquitectura | Monolito modular con MVC en un único proyecto web, .NET 9 por decisión del responsable; ocho módulos y despliegue único. |
| Datos | Una BD física por entorno y dos contextos con historiales separados. Demo con 134 actas ficticias y 100 PDF privados. Perfil de 1.000 actas reservado para capacidad. |
| Registro civil | Nacimiento, matrimonio y defunción; consulta pública limitada; solo registros indexados y elegibles permiten solicitar. |
| Solicitante | Cualquier ciudadano registrado puede pedir partidas propias o de terceros permitidas; registrar identidad del solicitante. |
| Cobro | S/ 13.40, una copia y un pago por solicitud. Tres cupos con reserva de 15 minutos; liberar al publicar, cerrar sin pago conciliado o completar devolución. |
| Atención | Menor carga activa, mayor tiempo sin asignación como desempate y prioridad por vencimiento. Acta apta a firmante, resto a operador. Plazo de 48 horas desde pago confirmado, alertas a 24 y 36 horas. |
| Firma | Aprobación SIMULADO mediante «Firmar documento», PDF ficticio privado con QR, leyenda, evidencia y SHA-256 de bytes finales. |
| Devolución | Administrador con permiso autoriza, caja verifica beneficiario y registra un cobro simulado con Code 128 opaco de uso único. Autorización y anulación sin cobro conservan el cupo. |
| Identidad | RENIEC simulado, correo confirmado, OTP de 6 dígitos con 5 min, 5 intentos y 60 s entre reenvíos. Recuperación de 30 min de uso único, revocación y contraseña mínima de 12 caracteres. |
| Interfaz e IA | Morado, claro/oscuro, diseño minimalista; chatbot informativo, Azure preferido con respaldo. |
| Despliegue | Azure for Students, demostración de un día, crédito declarado USD 100 sujeto a disponibilidad; no producción. |
| Método | OpenSpec, Visual Studio 2022 y VS Code; rama main; conservar historial y pruebas existentes. |

No incluir en MVP: tarifa internacional, integración intermunicipal, OCR obligatorio, exportación de reportes, Redis o Azure Functions obligatorios, pagos reales ni acceso a datos civiles reales. La integración oficial con RENIEC/SAT y la base municipal quedan fuera del alcance actual. 

## 2. Decisiones aprobadas y pendientes residuales

La [aprobación normativa](../preparacion-openspec/04-decisiones-aprobadas.md) prevalece sobre los antecedentes 01–03.

| ID | Aprobado para la demo | Pendiente residual |
| --- | --- | --- |
| PD-01 | Menor carga activa, mayor tiempo sin asignación y prioridad por vencimiento. | Definición de carga por etapa, último desempate, cadencia y condiciones de reasignación. |
| PD-02 | Reserva 15 min; máximo tres; liberación al publicar, cerrar sin pago conciliado o completar devolución. | Pago tardío y reserva incierta, duplicado activo y autoridad tarifaria. |
| PD-03 | 48 horas desde pago confirmado, alertas a 24 y 36 horas. | Diseño de alertas, escalamiento, calendario de ejecución y tratamiento de casos no emitibles. |
| PD-04 | Administrador autoriza, caja consume Code 128 una vez. | Caducidad, anulación, reemisión y recuperación del código. |
| PD-05 | OTP 6 dígitos, 5 min, 5 intentos, reenvío 60 s; recuperación 30 min y contraseña mínima 12. | Vigencia de confirmación, inactividad, límites acumulados y factor institucional adicional. |
| PD-06 | 134 actas y 100 PDF existentes para la demo. Clave tipo, número y año. | Pruebas de capacidad con el perfil separado y generación futura bajo alcance aprobado. |
| PD-07 | Botón «Firmar documento» con emisión SIMULADO, privada e idempotente. | Biblioteca PDF/QR, licencia, nombres técnicos y prueba de concepto. |
| PD-08 | Mailpit local, correo autorizado en Azure y FAQ de respaldo. | Proveedor autorizado de correo, modelo IA, cuotas, región, plan Azure y presupuesto. |
| PD-09 | 50 VU, p95 < 2 s, WCAG 2.2 AA, RPO 1 h y RTO 2 h. | Mezcla, duración y método de medición; umbrales adicionales de fallos y disponibilidad. |
| PD-10 | Una BD física; conservar IdentityDbContext, AuditoriaDbContext e historiales. | Nombres físicos, estrategia de migración y destino efectivo. |

## 3. Hallazgos y reconciliación documental

| ID | Estado | Evidencia | Resultado o pendiente |
| --- | --- | --- | --- |
| VAL-01 | Resuelto documentalmente | REQ-NF-04 | Estilo de monolito modular MVC en un único proyecto web. |
| VAL-02 | Resuelto documentalmente | REQ-RC-03 / RF-20 / ALM-01 / CU-08 | Digitalización manual vinculada a RF-20; RF-16 queda diferido. |
| VAL-03 | Resuelto documentalmente | REQ-RC-14/16/17 | Enlaces RF y CU completos en requisitos generales. |
| VAL-04 | Resuelto documentalmente | REQ-RC-15/19 y REQ-NF-06/07/08 | Enlaces reconciliados con matriz 20. |
| VAL-05 | Resuelto documentalmente | ACT-04 / PER-34 / PER-42 | Autorización de devolución expresa y separada de caja. Autoridad de tarifa sigue candidata. |
| VAL-06 | Resuelto documentalmente | RN-14 / RN-27 / SOL-DEVOLUCION | Retención hasta cobro simulado, también tras anulación sin cobro. Conciliación tardía sigue pendiente de diseño. |
| VAL-07 | Decisión residual | RN-20 / RN-23 / PD-06 | Clave de demo aprobada. Restricciones, mantenimiento y aptitud pendientes. |
| VAL-08 | Inventario estático; brecha técnica | Auditoría 812f93e / PD-10 | Dos contextos, destino lógico común y dependencia acta-expediente confirmados. Adecuación y migración pendientes. |
| VAL-09 | Validador reconciliado; OpenSpec pendiente | Script documental / OpenSpec heredado | Resultado de validación en sección 4. Reconciliación de OpenSpec planificada, sin alterar historial. |
| VAL-10 | Pendiente de prueba | RF-06 / RN-33 / DEC-03 | Simulación sustituye DNIe obligatorio. Prueba de concepto pendiente. |
| VAL-11 | Pendiente de implementación y prueba | SEG-13 / SEG-14 / RF-34 | Parámetros aprobados, proveedor Azure y recorridos aún sin demostrar. |
| VAL-12 | Pendiente de comprobación | RC-01 / DEC-07 | Conservar .NET 9 solo para demo restringida; verificar compatibilidad Azure. |
| VAL-13 | Pendiente de medición | PD-09 / CP-NF-01 / RNF-05 | Metas aprobadas. Medir carga, accesibilidad y recuperación. |
| VAL-14 | Reconciliado en documentos | README / DEC-03 / C4 / mapeo EF | Documentación objetivo actualizada y auditoría estática registrada. Despliegue pendiente. |
| VAL-15 | Resuelto documentalmente | HU-04 / HU-18 / HU-31 / matrices 07 y 20 | Enlaces explícitos revisados; 20 rige reciprocidad HU/RF. |
| VAL-16 | Brecha técnica abierta | RF-27 / RN-34 / UI-03 | QR de emisión de prueba documentado. El código heredado todavía presenta OCR como validez de firma. |

## 4. Comprobaciones documentales de este bloque

Se revisaron 35 Markdown de objetivo. `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\validate-analisis-sistema.ps1` devolvió código 0: 35 documentos (README, 22 de análisis, 9 de arquitectura y 3 vistas C4), 34 RF, 32 HU y 18 CU reconciliados. El resultado acredita controles documentales. Las pruebas de aplicación y el renderizado de diagramas siguen pendientes.

## 5. Puertas de cierre por etapa

| Puerta | Criterios verificables | Estado actual |
| --- | --- | --- |
| G-01 Elaboración de análisis | README, requerimientos y 01–21 preparados; matriz y pendientes registrados. | Documentación reconciliada en rama local. |
| G-02 Aprobación de análisis | Registrar aprobación de alcance y resolver pendientes residuales en las propuestas dependientes. | Alcance aprobado en 04; detalles residuales pendientes. |
| G-03 Arquitectura | Decisiones, C4 y diseño de datos coherentes; contratos, seguridad, almacenamiento y despliegue definidos; revisar código existente. | Diseño objetivo reconciliado; transición técnica pendiente. |
| G-04 Baseline OpenSpec | Reconciliar capacidades y contexto con V2, preservando cambios y archivos heredados. | Inventario completado y plan propuesto; actualización pendiente. |
| G-05 Implementación | Propuestas aprobadas, compilación y pruebas por funcionalidad; cambios incrementales y trazabilidad. | No verificada. |
| G-06 Demo | Recorridos críticos, emisión simulada por botón, correo, seguridad, SAT simulado, IA/fallback, Azure y retirada de recursos; evidencias y costes. | Pendiente de ejecución. |

No declarar listo para producción a partir de una demo. No declarar completado un requisito por cobertura documental ni cambiar estados de trámite solo para mostrar un resultado exitoso.

## 6. Bloques de arquitectura y próximos pasos

La carpeta `arquitectura/` conserva documentos de enfoque, C4, persistencia, integración y despliegue reconciliados. Los bloques siguientes sirven como referencias de revisión técnica e implementación.

| Bloque | Documentos | Objetivo |
| --- | --- | --- |
| A-01 | arquitectura-inicial, enfoque-arquitectonico, estilo-arquitectonico | Confirmar estilo, MVC, límites de módulos, drivers y decisiones. |
| A-02 | C4/c1-contexto, C4/c2-contenedores, C4/c3-componentes | Modelar actores, aplicación única, datos, almacenamiento y servicios; no representar módulos como microservicios. |
| A-03 | modelado-base-datos, mapeo-ef-core, contratos-integracion-datos | Catálogo independiente de trámites, claves, estados y persistencia; revisar código/DbContext antes de mapear. |
| A-04 | almacenamiento-documental, integraciones-externas, nuevo despliegue Azure (si procede) | Adaptadores locales/nube, aprobación simulada interna, simulaciones, correo, IA y costes. |

El orden puede ajustarse a dependencias y a la revisión PD-10. No introducir nuevas capas, bibliotecas o infraestructura sin justificación.

## 7. Control de cambios y validación local

Desde la raíz, verificar la rama y revisar los cambios de documentación. El README original indica el script `scripts/validate-analisis-sistema.ps1`; si existe, inspeccionarlo y ejecutar `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\validate-analisis-sistema.ps1` únicamente tras comprobar su contenido y alcance. Registrar salida y código de retorno; no ocultar fallos ni desactivar controles solo para obtener éxito. Revisar diagramas Mermaid en el editor y vínculos de archivos. La ejecución puede detectar referencias obsoletas que deberán corregirse explícitamente.

La reconciliación original conservó las ramas `master` y `respaldo-version-anterior`. La línea estable se mantiene en `main`, con el historial previo y el respaldo `v2-pre-despliegue`. Las instrucciones siguientes corresponden a aquella etapa documental. No modificar C#, migraciones, paquetes ni bases de datos durante esta etapa. Reconciliar el README y requerimientos en un commit documental específico antes de generar propuestas de implementación. El cierre requiere revisión del responsable, no solo la generación de los documentos.
