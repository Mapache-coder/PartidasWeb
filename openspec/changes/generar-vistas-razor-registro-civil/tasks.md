# Tasks

## 1. Contratos de presentación y base visual

- [x] 1.1 Definir view models específicos para dashboard, bandeja filtrable, OCR, duplicidades, reportes, validación pública/interna y CRUD de actas, evitando exponer entidades EF; verificar que compilen y cubran los campos usados por las vistas.
- [x] 1.2 Ajustar acciones MVC y consultas para poblar los nuevos view models, respetando autorización, reglas de duplicidad, auditoría y estados existentes; verificar con pruebas de controlador o servicio que cada ruta devuelve el modelo esperado.
- [x] 1.3 Crear o ajustar parciales compartidos para alertas, badges de estado, validación y confirmaciones modales; verificar que se rendericen sin referencias inexistentes y que no contengan `TODO`.

## 2. Dashboard institucional

- [x] 2.1 Reemplazar `Views/Home/Index.cshtml` con hero institucional, accesos rápidos a Bandeja, OCR, Registro de Actas, Validar Firmas y Reportes, además de métricas agregadas y estado vacío seguro; verificar la presencia de enlaces autorizados, etiquetas accesibles y clases Flatly.
- [x] 2.2 Añadir pruebas de superficie para Home y verificar que el dashboard no muestra datos protegidos a visitantes ni datos ficticios cuando no hay métricas.

## 3. Vistas de Mesa de Partes

- [x] 3.1 Completar `Bandeja.cshtml` con búsqueda por DNI/expediente, filtros de estado y fechas, tabla responsive y badges Pendiente, En Proceso, Observado y Aprobado; verificar que los filtros se conservan en la URL y que la vista compila.
- [x] 3.2 Completar `Duplicidad.cshtml` con comparación lado a lado, datos mínimos de titulares/DNI, origen de cada acta y acciones confirmables; verificar que no se presentan coincidencias sin datos y que los POST tienen antiforgery.
- [x] 3.3 Completar `Observaciones.cshtml` con formulario de subsanación, plazo, nota operativa, resumen del expediente y alertas de resultado; verificar validación de campos, antiforgery y mensajes de error.
- [x] 3.4 Completar `Ocr.cshtml` con previsualización accesible del escaneo, imagen de soporte, campos extraídos, confianza y correcciones humanas; verificar que fallos del integrador se muestran como alerta y no como éxito.
- [x] 3.5 Completar `Reportes.cshtml` con KPIs, estadísticas, estado vacío y tarjetas de exportación enlazadas solo a acciones autorizadas; verificar que no inventa métricas ni descarga datos sin autorización.
- [x] 3.6 Adaptar `Validar.cshtml` al contexto público e interno mediante modelo construido en servidor; verificar que visitantes solo ven autenticidad/firma y que operadores ven acciones internas autorizadas.
- [x] 3.7 Ampliar las pruebas MVC para las seis vistas de Mesa de Partes, incluyendo roles, estados, antiforgery, textos de error y ausencia de `TODO`.

## 4. CRUD de Registro Civil

- [x] 4.1 Crear `Views/RegistroCivil/Index.cshtml` con listado, filtros por tipo de acta/estado, acciones autorizadas y alertas; verificar que maneja lista vacía y enlaces de detalle/edición correctamente.
- [x] 4.2 Crear `Create.cshtml` con selector de nacimiento, matrimonio y defunción, campos específicos, validación, resumen de titulares y confirmación; verificar que el formulario usa antiforgery y no permite sobre-posting.
- [x] 4.3 Crear `Edit.cshtml` con campos editables según rol/estado, control de concurrencia y advertencia de cambios sensibles; verificar que los errores conservan valores seguros y que la edición respeta las reglas de duplicidad.
- [x] 4.4 Crear `Details.cshtml` con datos de acta, expediente relacionado, auditoría visible permitida, estado y acciones autorizadas; verificar que no revela información interna en contexto ciudadano.
- [x] 4.5 Añadir pruebas de superficie y autorización para Index/Create/Edit/Details y verificar compilación Razor para los tres tipos de acta.

## 5. Integración y documentación

- [x] 5.1 Ejecutar `dotnet build PartidasWeb.sln --no-restore` y `dotnet test PartidasWeb.Tests`; verificar que las vistas, controladores y pruebas existentes siguen compilando y pasando.
- [x] 5.2 Ejecutar `openspec validate "generar-vistas-razor-registro-civil" --type change --strict` y `git diff --check`; verificar que la delta, el diseño y las tareas cumplen el formato OpenSpec y que no hay errores de whitespace.
- [x] 5.3 Actualizar `README.md` únicamente si las nuevas rutas o requisitos de configuración quedan expuestos al operador; verificar que la documentación coincide con las rutas implementadas.

## Workflow follow-up

- Archivar el cambio después de completar y revisar todas las tareas.
- Validar las especificaciones archivadas y las pruebas finales.
