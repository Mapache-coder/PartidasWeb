# Design

## Context

La aplicación ya usa ASP.NET Core MVC, vistas Razor, Bootstrap 5 y Bootswatch Flatly. Existen vistas ciudadanas y de Mesa de Partes, pero varias son mínimas, Home aún es la vista inicial del template y no existen las cuatro vistas CRUD solicitadas. Los controladores y view models actuales no deben sustituirse por entidades EF expuestas directamente.

## Goals / Non-Goals

**Goals:**

- Entregar una superficie Razor coherente para dashboard, operación de expedientes, OCR, duplicidades, reportes, validación y CRUD de actas.
- Mantener separación entre presentación, casos de uso y persistencia mediante view models específicos.
- Hacer visibles estados, errores, confirmaciones, accesibilidad y protección antiforgery.
- Reutilizar el layout, parciales y estilos existentes, evitando dependencias visuales adicionales.

**Non-Goals:**

- No crear una SPA ni cambiar el proveedor de autenticación.
- No modificar el esquema de AuditoriaDB ni implementar nuevos integradores externos.
- No convertir el CRUD visual en un bypass de las reglas de duplicidad, autorización o auditoría.
- No añadir imágenes binarias, fuentes externas obligatorias ni datos ficticios que parezcan reales.

## Decisions

### View models sobre entidades

Las vistas recibirán modelos de presentación para listas, formularios, métricas, OCR, duplicidad y validación. Se elegirán view models sobre entidades EF para evitar sobre-posting y acoplamiento; se descartó enlazar directamente `ActaRegistral` porque permitiría enviar propiedades no editables y rompería la separación de capas.

### Compatibilidad con acciones existentes

Cada vista se alineará primero con las acciones y rutas actuales. Cuando una pantalla solicitada necesite una operación inexistente, se añadirá una acción MVC delgada que delegue en servicios existentes, en lugar de implementar reglas en Razor. Los formularios usarán `asp-controller`, `asp-action`, `asp-route-*`, validación unobtrusive y antiforgery.

### Validación pública e interna

`MesaPartes/Validar.cshtml` se tratará como una superficie compartida: el modelo indicará si el contexto es verificación pública o revisión interna. La consulta pública solo mostrará autenticidad, estado de firma y datos mínimos; el operador podrá ver decisión, expediente y acciones internas. Se descarta duplicar la vista porque aumentaría el riesgo de inconsistencias, pero nunca se confiará en el modo enviado por el navegador: el servidor determinará los datos permitidos por ruta y rol.

### Componentes visuales

Se reutilizarán `_Alert`, `_EstadoExpediente` y el layout, y se crearán parciales solo cuando un bloque aparezca en más de una vista. Las tarjetas, tablas, badges, modales y formularios usarán clases Bootstrap/Flatly, etiquetas asociadas, mensajes para lectores de pantalla y alternativas textuales para iconos. No se introducirán scripts de negocio dentro de las vistas.

### Filtros y estados

Los filtros de bandeja se enviarán como parámetros GET para que sean reproducibles y compartibles sin datos sensibles. Las acciones mutables permanecerán en POST y devolverán el resultado mediante `TempData`/alertas seguras. Los estados se mostrarán con un mapa explícito de clases y texto, incluyendo Pendiente, En Proceso, Observado y Aprobado; estados desconocidos usarán un estilo neutral y un mensaje visible.

### Dashboard y reportes

Home y Reportes consumirán métricas agregadas de servicios o view models, no consultas directas desde Razor. Cuando no existan datos, la interfaz mostrará cero o un estado vacío claramente etiquetado, nunca datos de demostración. Las tarjetas de exportación apuntarán a acciones autorizadas existentes o quedarán deshabilitadas con explicación si aún no hay endpoint.

## Risks / Trade-offs

- **[Riesgo]** Los modelos actuales pueden no contener todos los datos de las nuevas pantallas → **Mitigación:** ampliar contratos de presentación y servicios de consulta, manteniendo compatibilidad con acciones existentes.
- **[Riesgo]** El CRUD puede confundirse con edición de actas oficiales sin workflow → **Mitigación:** restringir acciones por rol y estado, reutilizar validación de duplicidad y exigir confirmación para cambios sensibles.
- **[Riesgo]** Una vista compartida podría revelar información interna → **Mitigación:** construir el modelo en servidor según contexto y probar explícitamente la respuesta pública.
- **[Riesgo]** Métricas o exportaciones sin endpoint real → **Mitigación:** no inventar resultados; mostrar estados vacíos o controles deshabilitados con mensajes accionables.

## Migration Plan

1. Añadir o ajustar view models y acciones de consulta necesarias, sin cambiar contratos de persistencia.
2. Reemplazar Home y completar vistas de Mesa de Partes, conservando nombres de rutas y acciones compatibles.
3. Crear las cuatro vistas CRUD y conectar validación, autorización, antiforgery y alertas.
4. Añadir o actualizar pruebas de superficie MVC, compilación Razor, seguridad de rutas y ausencia de `TODO`.
5. Ejecutar build y tests; si una vista no es compatible, revertir únicamente el cambio de esa vista y mantener las vistas existentes funcionales.

## Open Questions

- La exportación de reportes puede requerir formatos adicionales en una iteración posterior; esta propuesta solo define la presentación de las opciones y enlaza los endpoints disponibles.
