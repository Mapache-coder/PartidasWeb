# Tareas

## 1. Base técnica y permisos

- [x] 1.1 Validar los componentes y licencias de PDF/QR y la URL canónica por entorno. Comprobar preservación de páginas y decodificación con documentos ficticios (PD-07, CP-06/27).
- [x] 1.2 Preparar persistencia incremental de aprobaciones, intentos y emisiones con unicidad y revisión. Verificar ambos historiales y recuperación en LocalDB desechable (RNF-06, CP-06/07).
- [x] 1.3 Habilitar bandeja y aprobación simulada para el firmante asignado, separado del preparador. Verificar concesión, antifalsificación y revalidación de pago, aptitud, versión y SHA-256 al firmar y antes de publicar (CT-17/18, CP-06/12/31).

## 2. Emisión y entrega

- [x] 2.1 Generar el PDF final con leyenda y QR, calcular su hash final y verificar recuperación privada sin alterar el original (CT-26, RN-11/32, CP-06).
- [x] 2.2 Confirmar publicación y liberación de cupo idempotentes. Probar carreras, fallos de archivo/SQL, reconciliación de intentos y conservación del plazo original (RN-35, CP-07/23).
- [x] 2.3 Habilitar descarga propia y consulta pública mínima. Probar sesiones incompletas, accesos ajenos, archivos alterados, QR desconocido y ausencia de datos personales o enlaces privados (CT-19, CP-07/12/27).

## 3. Auditoría y verificación

- [x] 3.1 Verificar auditoría y resultados, compilar, ejecutar pruebas dirigidas y validar OpenSpec estrictamente. Confirmar catálogo intacto y exclusión de firma real, OCR y devoluciones (RF-13, RNF-06/10).

## Evidencia

- Una prueba unitaria verifica la portada, la leyenda, la URL canónica, la decodificación del QR y la preservación de la página original.
- Dos pruebas HTTP verifican sesión completa, concesión, antifalsificación, respuesta pública neutral y auditoría.
- Cuatro pruebas en LocalDB desechable verifican ambos historiales, concurrencia, idempotencia, propiedad, revalidación, recuperación ante fallos, integridad y liberación de cupo.
- Compilación limpia, validación estricta de OpenSpec, validador documental y `git diff --check` satisfactorios. El catálogo de demostración no se regeneró.
