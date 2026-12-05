# Candidato posterior a USAB-01

Suite completa con LocalDB desechable, perfil registral inicial y Mailpit temporal en loopback. Se descubrieron 139 casos y aprobaron los 139, incluidos los tres casos SMTP. La conciliación por nombre no encontró discrepancias. El candidato agregó un caso para USAB-01 sobre los 138 de la corrida anterior. [Inventario](inventario-casos.txt) · [TRX portátil](candidato-final.trx) · [Conciliación](conciliacion.json) · [Huellas de ensamblados](ensamblados.json)

El TRX original, el fallo de reproducción, las siete regresiones aprobadas, los registros de Mailpit y el diagnóstico completo de NuGet se conservan bajo `TestResults/v2-pruebas-integrales/candidato-usab-01`. La copia portátil sustituye equipo, usuario y ruta del perfil local en los metadatos, y conserva los resultados de cada caso. [Manifiesto SHA-256](manifest-originales.json) · [Resultado de la auditoría NuGet](nuget-auditoria.txt)

El árbol de accesibilidad de Edge y Chrome expone «Trabajador disponible», la opción con nombre y usuario y la opción con solo usuario. Ambos navegadores permitieron la selección con teclado y completaron cuatro análisis axe-core cada uno, sin infracciones. La comprobación interactiva con Narrador tiene su propio registro. [Edge](usab-01-Edge.json) · [Chrome](usab-01-Chrome.json) · [Matriz de Narrador](../../matriz-narrador.md)
