## Why

La ejecución integral del respaldo `2e82cf5` dejó 12 fallos de 124 pruebas. Hay que recuperar evidencia reproducible de las garantías de V2 y corregir los defectos que impidan cumplirlas.

## What Changes

- Aislar las pruebas relacionales en catálogos LocalDB desechables y verificar la clave registral normalizada en EF Core y SQL.
- Verificar mediante HTTP la corrección registral autorizada, la privacidad del seguimiento y la revocación de sesiones.
- Corregir el guardado de nuevas revisiones de participantes y el tratamiento de altas duplicadas rechazadas por SQL.
- Comprobar la recepción única de avisos por imposibilidad definitiva de emisión y por ausencia de trabajador, además de los hitos.
- Repetir las pruebas dirigidas y la suite integral con Mailpit local y destinatarios ficticios. Conservar ambos TRX fuera de Git.

## Capabilities

### Modified Capabilities

- `registry-catalog-management`: precisar el escenario de corrección de un participante y conservación de su historial.

## Impact

El cambio se limita al mantenimiento registral y a sus comprobaciones de regresión. Conserva la bitácora inmutable, la arquitectura, las dependencias y las migraciones vigentes. La base y los PDF de demostración quedan fuera del entorno de pruebas.
