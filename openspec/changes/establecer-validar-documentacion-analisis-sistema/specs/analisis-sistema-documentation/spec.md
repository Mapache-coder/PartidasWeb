# Spec Delta

## Purpose

Define una documentación de análisis del sistema completa, consistente y verificable para la plataforma MuniHuamanga. La capacidad establece los siete archivos Markdown como fuente documental oficial y permite validar su estructura y cobertura antes de usarlos como base de diseño.

## ADDED Requirements

### Requirement: Conjunto documental completo
El repositorio SHALL contener exactamente los siete documentos de análisis definidos para la capacidad, con nombres estables dentro de `analisis-de-sistema/`.

#### Scenario: Validación de archivos requeridos
- **WHEN** se ejecuta la validación documental
- **THEN** se confirma la presencia de `01-actores.md`, `02-historias-de-usuario.md`, `03-requisitos-funcionales.md`, `04-atributos-de-calidad.md`, `05-restricciones.md`, `06-drivers-arquitectonicos.md` y `07-requisitos-no-funcionales.md`
- **AND** se reporta cada archivo faltante o inesperado sin presentar la validación como exitosa

### Requirement: Estructura tabular por categoría
Cada documento SHALL presentar su contenido principal en una tabla Markdown con encabezados coherentes con su categoría y sin depender de listas narrativas duplicadas para expresar los mismos registros.

#### Scenario: Lectura estructurada de un documento
- **WHEN** una persona o herramienta procesa cualquiera de los siete archivos
- **THEN** encuentra al menos un encabezado de tabla Markdown y filas con datos de la categoría correspondiente
- **AND** los encabezados y columnas permiten distinguir los registros sin interpretar párrafos libres

### Requirement: Identificación y trazabilidad
Los registros que requieran seguimiento SHALL usar identificadores únicos dentro de su categoría y las relaciones entre categorías SHALL poder rastrearse mediante una matriz de cobertura documentada.

#### Scenario: Detección de identificadores duplicados
- **WHEN** la validación analiza los identificadores de actores, historias, requisitos, restricciones, drivers o requisitos no funcionales
- **THEN** rechaza duplicados, identificadores vacíos o formatos inconsistentes con la categoría

#### Scenario: Consulta de cobertura
- **WHEN** se revisa la matriz de cobertura
- **THEN** cada historia de usuario se relaciona con al menos un requisito funcional
- **AND** los requisitos funcionales y no funcionales relevantes se relacionan con uno o más atributos de calidad, restricciones o drivers
- **AND** toda relación no resoluble se reporta como pendiente de análisis

### Requirement: Consistencia semántica
Los siete documentos SHALL conservar una terminología común para roles, estados del trámite, tipos de acta, tecnologías, métricas y restricciones legales, resolviendo contradicciones entre versiones narrativas y tabulares.

#### Scenario: Validación de términos compartidos
- **WHEN** la validación compara referencias cruzadas entre los documentos
- **THEN** no encuentra nombres alternativos para el mismo actor, estado o tipo de acta sin una equivalencia explícita
- **AND** las métricas y restricciones se expresan con valores y unidades verificables cuando se especifican

### Requirement: Validación reproducible
La documentación SHALL contar con una comprobación reproducible que valide existencia, sintaxis tabular, identificadores, cobertura y consistencia, y SHALL producir errores accionables cuando una condición no se cumpla.

#### Scenario: Validación exitosa
- **WHEN** los siete archivos cumplen las reglas documentales
- **THEN** la comprobación finaliza exitosamente y resume las verificaciones realizadas

#### Scenario: Validación fallida
- **WHEN** falta un archivo, una tabla es inválida, existe una referencia sin destino o hay una contradicción semántica
- **THEN** la comprobación finaliza con estado de error e identifica archivo, regla y corrección esperada
