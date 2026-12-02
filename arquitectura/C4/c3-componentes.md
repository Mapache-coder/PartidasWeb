# C4 - Nivel C3: Componentes

Esta vista muestra componentes logicos de la aplicacion de Registro Civil. No prescribe clases ni cambios en codigo.

| ID | Componente | Contenedor | Responsabilidad | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| C4-C3-01 | Coordinador de expedientes | Aplicacion | Coordinar estados, solicitudes y subsanaciones. | RF-03, RF-14 |
| C4-C3-02 | Coordinador de pagos | Aplicacion | Crear ordenes, confirmar y conciliar pagos SAT. | RF-04 |
| C4-C3-03 | Validador documental | Aplicacion | Revisar actas, observaciones y duplicidad. | RF-05, RF-17 |
| C4-C3-04 | Coordinador de firma y entrega | Aplicación | Preparar el PDF/A con QR, solicitar y validar la firma y habilitar descarga autorizada. | RF-06, RF-07, CU-04 |
| C4-C3-05 | Gestor de alertas | Aplicacion | Mostrar alertas de estado y acciones dentro de la plataforma. | RF-15 |
| C4-C3-06 | Servicio de roles | Identidad y roles | Validar cuenta, sesion y rol. | RF-11, RF-12 |
| C4-C3-07 | Registro de auditoria | Identidad y roles | Registrar accesos y decisiones basicas. | RF-13, RNF-02 |
| C4-C3-08 | Generador de indicadores | Reportes y OCR | Calcular reportes con periodo y filtros. | RF-08, RF-09 |
| C4-C3-09 | Exportador controlado | Reportes y OCR | Exportar resultados y registrar alcance. | RF-10 |
| C4-C3-10 | Procesador OCR Azure Functions | Reportes y OCR | Extraer campos y confianza para revision humana. | RF-16, EXT-04 |
| C4-C3-11 | Repositorio de expedientes | Persistencia | Persistir actas, estados, pagos y versiones. | RF-03, RF-17, RC-03 |
| C4-C3-12 | Repositorio de auditoria y documentos | Auditoria y documentos | Conservar eventos, archivos, firmas y OCR. | RF-07, RF-13, RF-16 |
| C4-C3-13 | Adaptador RENIEC | Adaptadores externos | Consultar identidad y normalizar errores. | EXT-01, ERR-03 |
| C4-C3-14 | Adaptador SAT | Adaptadores externos | Confirmar y conciliar pagos. | RF-04, EXT-02 |
| C4-C3-15 | Adaptador Firma Digital | Adaptadores externos | Solicitar firma y validar certificado. | RF-06, EXT-03 |
| C4-C3-16 | Gestor de archivos | Auditoria y documentos | Validar formato, hash, metadatos y versionado. | ALM-01, ALM-06 |
| C4-C3-17 | Gestor de respaldos | Auditoria y documentos | Incluir documentos y evidencias en copias. | RCV-03, RCV-07 |

| ID | Origen | Destino | Interaccion |
| :--- | :--- | :--- | :--- |
| C4-C3-18 | Coordinador de expedientes | Validador documental | Solicita revision y recibe decision. |
| C4-C3-19 | Coordinador de expedientes | Coordinador de pagos | Verifica que el pago habilite revision. |
| C4-C3-20 | Validador documental | Procesador OCR | Solicita extraccion y recibe confianza. |
| C4-C3-21 | Coordinador de expedientes | Gestor de alertas | Muestra estados y acciones requeridas. |
| C4-C3-22 | Aplicacion | Servicio de roles | Valida rol antes de operaciones protegidas. |
| C4-C3-23 | Servicio de roles | Registro de auditoria | Registra decision y resultado. |
| C4-C3-24 | Coordinador de firma y entrega | Adaptador Firma Digital | Solicita y valida firma. |
| C4-C3-25 | Coordinador de pagos | Adaptador SAT | Gestiona confirmacion y conciliacion. |
| C4-C3-26 | Coordinador de expedientes | Adaptador RENIEC | Solicita validacion de identidad. |
| C4-C3-27 | Validador documental | Gestor de archivos | Lee actas y evidencias con control. |
| C4-C3-28 | Gestor de archivos | Repositorio de documentos | Conserva hash, versiones y metadatos. |

```mermaid
flowchart LR
    expedientes[C4-C3-01 Expedientes]
    pagos[C4-C3-02 Pagos]
    validador[C4-C3-03 Validador]
    entrega[C4-C3-04 Firma y entrega]
    alertas[C4-C3-05 Alertas]
    roles[C4-C3-06 Roles]
    auditoria[C4-C3-07 Auditoria]
    ocr[C4-C3-10 OCR Azure Functions]
    repo[(C4-C3-11 Expedientes)]
    docs[(C4-C3-12 Documentos)]
    reniec[C4-C3-13 RENIEC]
    sat[C4-C3-14 SAT]
    firma[C4-C3-15 Firma Digital]
    expedientes --> pagos
    expedientes --> validador
    expedientes --> alertas
    expedientes --> repo
    validador --> ocr
    expedientes --> roles
    roles --> auditoria
    entrega --> firma
    pagos --> sat
    expedientes --> reniec
    validador --> docs
    entrega --> docs
```
