# Proposal

## Why

Las vistas Razor existentes cubren solo una parte de los flujos y no ofrecen un portal visual completo para MuniHuamanga. Se necesita consolidar Home, Mesa de Partes y Registro Civil con componentes Bootstrap 5/Bootswatch Flatly, estados visibles, formularios operativos y CRUD de actas sin introducir lógica de persistencia en las vistas.

## What Changes

- Completar `Views/Home/Index.cshtml` como dashboard institucional con hero, accesos rápidos, métricas y navegación a los módulos existentes.
- Completar las vistas de `Views/MesaPartes/` con bandeja filtrable, comparación de duplicidades, observaciones, revisión OCR, reportes y validación pública de actas y firmas.
- Crear las vistas CRUD `Index`, `Create`, `Edit` y `Details` en `Views/RegistroCivil/` para actas de nacimiento, matrimonio y defunción.
- Incorporar modales, alertas, badges de estado, formularios antiforgery y componentes reutilizables manteniendo los view models existentes y el idioma español.
- Mantener Bootstrap 5 y Bootswatch Flatly como base visual, con diseño responsive, accesibilidad y ausencia de marcadores `TODO`.
- Añadir pruebas de compilación/renderizado o validaciones estructurales para las vistas y sus rutas.

## Capabilities

### New Capabilities

<!-- No se introduce una capacidad de negocio nueva; se completa una capacidad MVC existente. -->

### Modified Capabilities

- `registro-civil-mvc-flows`: ampliar la navegación institucional, los flujos visuales de Mesa de Partes y las operaciones CRUD de actas con vistas Razor completas.

## Impact

- **Vistas:** `PartidasWeb/Views/Home`, `PartidasWeb/Views/MesaPartes` y `PartidasWeb/Views/RegistroCivil`.
- **Modelos de vista:** podrían requerirse modelos específicos para métricas, filtros, comparación, OCR, reportes y CRUD, sin exponer entidades EF directamente.
- **Controladores:** las vistas deberán alinearse con acciones existentes y señalar cualquier acción requerida que quede fuera de este cambio.
- **Estilos y dependencias:** se reutilizarán Bootstrap 5 y Bootswatch Flatly ya configurados; no se añadirá una SPA ni una librería de componentes adicional.
- **Pruebas:** se ampliará la cobertura de compilación Razor, navegación, antiforgery, estados y ausencia de `TODO`.
