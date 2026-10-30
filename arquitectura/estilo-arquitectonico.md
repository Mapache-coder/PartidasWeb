# Estilo arquitectonico - MuniHuamanga

El estilo documentado es un monolito modular: una unidad de despliegue con modulos internos separados por responsabilidades y contratos. Esta descripcion no exige cambios en archivos C#.

## Modulos y responsabilidades

| ID | Modulo | Responsabilidad | Datos / eventos principales |
| :--- | :--- | :--- | :--- |
| MOD-01 | Identidad y acceso | Gestionar cuentas, sesiones, roles y permisos. | Identidad, roles, accesos. |
| MOD-02 | Catalogo y busqueda | Localizar actas y presentar resultados. | Criterios y resultados de busqueda. |
| MOD-03 | Expedientes | Gestionar estados y datos del tramite. | Borrador, pago, revision, firma y entrega. |
| MOD-04 | Pagos | Coordinar ordenes, confirmaciones y conciliacion SAT. | Ordenes, pagos y webhooks. |
| MOD-05 | Validacion y firma | Revisar expedientes y generar firma PKI. | Observaciones, aprobaciones y documentos. |
| MOD-06 | Entrega y verificacion | Publicar PDF/A y validar QR. | Documento, codigo y vigencia. |
| MOD-07 | Auditoria | Registrar operaciones criticas y administrar soporte. | Eventos, respaldos y evidencias. |

## Dependencias permitidas

| Origen | Puede depender de | Regla |
| :--- | :--- | :--- |
| Identidad y acceso | Auditoria | Todo acceso administrativo relevante deja evidencia. |
| Catalogo y busqueda | Expedientes, Auditoria | Las consultas no modifican datos sin un flujo de expediente. |
| Expedientes | Identidad, Catalogo, Pagos, Auditoria | El ciclo de vida es la coordinacion central del tramite. |
| Pagos | Expedientes, Auditoria, Pasarela SAT | La pasarela se consume mediante contrato, no mediante persistencia compartida. |
| Validacion y firma | Expedientes, Identidad, Auditoria | Solo roles autorizados validan o firman. |
| Entrega y verificacion | Validacion y firma, Auditoria | Solo documentos aprobados se entregan. |

## Reglas de separacion

| ID | Regla | Motivo | Cualidad protegida |
| :--- | :--- | :--- | :--- |
| EST-01 | Cada modulo expone solo contratos necesarios. | Evitar acoplamiento accidental. | Mantenibilidad. |
| EST-02 | Ningun modulo accede directamente a la persistencia interna de otro. | Preservar invariantes del dominio. | Integridad. |
| EST-03 | Integraciones externas pasan por una frontera explicita. | Aislar cambios de proveedores. | Interoperabilidad. |
| EST-04 | Auditoria se registra en operaciones criticas. | Mantener evidencia verificable. | Seguridad y trazabilidad. |

## Vista modular

```mermaid
flowchart TB
    acceso[MOD-01 Identidad y acceso]
    catalogo[MOD-02 Catalogo y busqueda]
    expedientes[MOD-03 Expedientes]
    pagos[MOD-04 Pagos]
    firma[MOD-05 Validacion y firma]
    entrega[MOD-06 Entrega y verificacion]
    auditoria[MOD-07 Auditoria]
    sat[(Pasarela SAT)]
    acceso --> expedientes
    catalogo --> expedientes
    expedientes --> pagos
    expedientes --> firma
    firma --> entrega
    pagos --> sat
    acceso --> auditoria
    expedientes --> auditoria
    firma --> auditoria
    entrega --> auditoria
```

## Cualidades esperadas

| Cualidad | Aplicacion del estilo | Indicador documental |
| :--- | :--- | :--- |
| Seguridad | Roles y fronteras para operaciones sensibles. | AC-01, RNF-02 |
| Rendimiento | Separacion de busqueda, cache y ciclo de tramite. | AC-02, RNF-01 |
| Disponibilidad | Modulos con fallos y reintentos aislables. | AC-03, RNF-03 |
| Mantenibilidad | Responsabilidades y dependencias explicitas. | AC-04, RNF-04 |
