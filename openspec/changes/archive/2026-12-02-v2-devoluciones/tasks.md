# Tareas

- [x] 1.1 Incorporar los criterios aprobados de PD-04 y la conciliación excepcional a la propuesta, al diseño y a los deltas.
- [x] 1.2 Diseñar la persistencia incremental de M04 y verificar en LocalDB desechable ambos historiales, referencias a cobros, unicidad e idempotencia SQL.
- [x] 2.1 Registrar motivo, evidencia privada y evaluación para cobros ordinarios o tardíos acreditados. Integrar autorización y denegación motivadas con concesión explícita.
- [x] 2.2 Preparar orden Code 128 de uso único y comprobante simulado. Comprobar acceso del propietario, autorización de caja y separación entre aprobador y ejecutor.
- [x] 2.3 Integrar ejecución y hecho M03 en una transacción. Verificar cupo retenido hasta la ejecución, cierre previo intacto, ausencia de cobro duplicado y carreras con firma y publicación.
- [x] 2.4 Integrar consulta del estado propio y auditoría de intentos, denegaciones y resultados con correlación y datos mínimos.
- [x] 3.1 Compilar y ejecutar pruebas dirigidas de autorización, concurrencia, conciliación, recuperación e idempotencia en entornos aislados. Validar OpenSpec y comprobar preservación del catálogo y de los documentos emitidos.

## Evidencia

- La migración `20261203034101_SimulatedSatRefundsV2` se verificó con ambos historiales en LocalDB desechable.
- Pasaron las siete pruebas relacionales nuevas de devoluciones y las ocho regresiones seleccionadas de solicitudes, pagos, Code 128 y certificación.
- En la verificación de cierre pasaron seis pruebas dirigidas en LocalDB desechable. Tres escenarios nuevos cubren ambos órdenes de devolución de cobros tardíos y recuperación concurrente tras revocar la concesión del cajero iniciador. Las tres regresiones comprueban el cupo, la reemisión y la idempotencia.
- Compilación limpia, OpenSpec estricto, validador documental y `git diff --check` satisfactorios. La base de demostración y sus documentos quedaron fuera de las pruebas.
