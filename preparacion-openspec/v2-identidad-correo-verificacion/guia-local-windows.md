# Pruebas manuales de identidad y correo en Windows

Abre `PartidasWeb.sln` en Visual Studio 2022, en la rama `desarrollo-v2`. El perfil **http** de `PartidasWeb` usa `Development` y `http://localhost:5210`. Utiliza una base local aislada ya preparada y autorizada, con ambos esquemas y el historial de Identity hasta `20261202065446_CitizenSessionInactivity`. [Perfil de ejecución](../../PartidasWeb/Properties/launchSettings.json) · [DDL preparado](CitizenSessionInactivity.sql)

## Iniciar Mailpit

El bloque para PowerShell selecciona y verifica el ZIP oficial de Mailpit 1.34.1 según la arquitectura. Ejecuta el binario en primer plano desde una carpeta temporal. [ZIP y hashes publicados](https://github.com/axllent/mailpit/releases/expanded_assets/v1.34.1) · [Opciones de ejecución](https://mailpit.axllent.org/docs/configuration/runtime-options/)

~~~powershell
$architecture = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString()
switch ($architecture) {
    'X64' {
        $asset = 'mailpit-windows-amd64.zip'
        $sha256 = '6a562cb4d37d5806fa024e0614de7513e0b132934d47bd9b249bed1ff31eced3'
    }
    'Arm64' {
        $asset = 'mailpit-windows-arm64.zip'
        $sha256 = '068687040bb9eb7deaf626406e73cec0ad139bd34079de10b5c8a7c2d737c822'
    }
    default { throw "Arquitectura sin ZIP en esta guía ($architecture)." }
}

$mailpitFolder = Join-Path ([IO.Path]::GetTempPath()) ('PartidasWeb-Mailpit-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $mailpitFolder -ErrorAction Stop | Out-Null
$zip = Join-Path $mailpitFolder $asset
$download = "https://github.com/axllent/mailpit/releases/download/v1.34.1/$asset"
Invoke-WebRequest -UseBasicParsing -Uri $download -OutFile $zip -ErrorAction Stop
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $sha256) {
    throw 'El SHA-256 del archivo difiere del oficial.'
}
Expand-Archive -LiteralPath $zip -DestinationPath $mailpitFolder -ErrorAction Stop

# Limpia los ajustes heredados de Mailpit solo en esta consola, incluidos relay y forwarding.
Get-ChildItem Env: | Where-Object Name -like 'MP_*' | ForEach-Object {
    [Environment]::SetEnvironmentVariable($_.Name, $null, 'Process')
}
$env:MP_SMTP_ALLOWED_RECIPIENTS = '@example\.test$'
$mailpitExe = Join-Path $mailpitFolder 'mailpit.exe'
& $mailpitExe --listen 127.0.0.1:8025 --smtp 127.0.0.1:1025 --disable-version-check --smtp-disable-rdns
~~~

Abre [http://localhost:8025](http://localhost:8025). Si el navegador resuelve `localhost` por IPv6, usa [http://127.0.0.1:8025](http://127.0.0.1:8025). La consola de Mailpit indica los puertos enlazados a `127.0.0.1`. La bandeja temporal admite solo destinatarios `@example.test`.

## Configurar PartidasWeb y depurar

Abre **Developer PowerShell for VS 2022** en la raíz del repositorio. Sustituye el catálogo del ejemplo por el catálogo local aislado y ya preparado. Si la solución está abierta, cierra esa instancia de Visual Studio. Abre una nueva desde esta consola para que herede la configuración. [Opciones de correo y validación](../../PartidasWeb/Services/IdentityMail.cs)

~~~powershell
$env:IdentityMail__Enabled = 'true'
$env:IdentityMail__Provider = 'Mailpit'
$env:IdentityMail__Host = '127.0.0.1'
$env:IdentityMail__Port = '1025'
$env:IdentityMail__Sender = 'mipartida@example.test'
$env:IdentityMail__PublicOrigin = 'http://localhost:5210'
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=PartidasWeb_Identidad_Demo;Integrated Security=True;Encrypt=False'
devenv.exe .\PartidasWeb.sln
~~~

Selecciona `PartidasWeb` como proyecto de inicio, el perfil **http**, y pulsa **F5**. Comprueba que el navegador abre `http://localhost:5210`. `PublicOrigin` corresponde al portal y se usa para generar los enlaces. Mailpit local funciona sin usuario ni contraseña. Desde la terminal del IDE también puedes definir las mismas variables y usar `dotnet run --project .\PartidasWeb\PartidasWeb.csproj --launch-profile http`. Las variables con `__` vinculan las propiedades anidadas. [Configuración de ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/)

## Datos ficticios y recorridos

| DNI de prueba | Fecha de emisión | Nombre para el formulario | Destinatario sugerido |
| --- | --- | --- | --- |
| `99999991` | `2020-01-15` | Persona de Prueba Uno | `identidad1@example.test` |
| `99999992` | `2021-02-16` | Persona de Prueba Dos | `identidad2@example.test` |

Usa un DNI todavía libre. El cotejo simulado valida DNI y fecha. Como contraseñas ficticias puedes usar `DemoLocal!2026A` para el alta y `DemoRenovada!2026B` después de recuperar el acceso. [Fixture del simulador](../../PartidasWeb/Services/CitizenIdentity.cs)

1. **Alta.** Abre `/Cuenta/Register`, completa DNI, fecha, nombre, correo y ambas contraseñas. El POST registra la cuenta pendiente y la bandeja recibe «Confirmación de correo».
2. **Confirmación.** En Mailpit sigue el enlace completo, incluido su fragmento `#token=…`. El GET `/Cuenta/ConfirmEmail` presenta el formulario. **Confirmar mi correo** envía el POST a la misma ruta. El navegador usa JavaScript para transferir el fragmento al formulario. Para otro enlace, abre `/Cuenta/ResendConfirmation` y espera al menos 60 segundos desde el último envío.
3. **Inicio con OTP.** En `/Cuenta/Login` selecciona **Acceso Ciudadano** e ingresa DNI y contraseña. El POST muestra el formulario de código. Abre «Código de acceso» en Mailpit e ingrésalo dentro de cinco minutos. **Verificar código** envía un POST a `/Cuenta/VerifyCode`. **Reenviar código** envía un POST a `/Cuenta/ResendCode`, disponible tras 60 segundos.
4. **OTP incorrecto.** Cierra sesión desde la interfaz, inicia otro acceso y escribe seis dígitos distintos del código recién recibido. Debe aparecer el rechazo. En una prueba separada, cinco fallos bloquean el flujo 15 minutos. Al vencer el plazo, vuelve a `/Cuenta/Login` e ingresa las credenciales para iniciar otro desafío.
5. **Recuperación.** Abre `/Cuenta/ForgotPassword` en una ventana privada y envía el correo. En Mailpit abre «Recuperación de contraseña». El enlace lleva a `/Cuenta/ResetPassword`. Ingresa y confirma la nueva contraseña y envía el formulario antes de 30 minutos. Si mantenías otra ventana con sesión anterior, su siguiente acceso a `/RegistroCivil/Solicitar` debe llevar al acceso.
6. **Nueva contraseña.** Usa el mismo DNI con la nueva contraseña en `/Cuenta/Login`. Completa el nuevo OTP para abrir sesión. La contraseña antigua debe recibir el mensaje genérico de rechazo.
7. **Ruta protegida antes del OTP.** Usa un perfil de navegador limpio o cierra todas las ventanas privadas antes de abrir una nueva. Ingresa solo DNI y contraseña en `/Cuenta/Login`. Deja abierto el formulario de código y navega en otra pestaña a `/RegistroCivil/Solicitar`. Debe redirigir a `/Cuenta/Login` con retorno local. Tras completar el OTP la ruta queda sujeta a las reglas del trámite vigente.

Para terminar, detén la depuración con **Mayús+F5** y pulsa **Ctrl+C** en la consola de Mailpit. Cierra la consola de configuración y Visual Studio para descartar las variables de esa sesión. El ZIP y el ejecutable quedan en `$mailpitFolder` fuera del repositorio y se pueden borrar una vez detenido el proceso. Conserva los enlaces, códigos y capturas de la bandeja fuera de Git.

## Comprobaciones posteriores a la corrección

- La respuesta de `/Cuenta/ForgotPassword` y la redirección de `/Cuenta/ResendConfirmation` pueden llegar antes que el correo a Mailpit. Espera a que el trabajador local procese la solicitud. Con Mailpit detenido, las mismas rutas conservan su respuesta pública.
- Para comprobar la renovación, inicia sesión y abre **Alertas** desde el portal antes de 60 minutos. La navegación ciudadana interactiva y exitosa reinicia el plazo. Una visita a la consulta pública, un recurso estático o una petición automática sin señal de navegación no lo reinicia.
- Para comprobar la expiración, deja la sesión ciudadana sin actividad válida durante 60 minutos y abre `/RegistroCivil/Alertas`. Debe volver a `/Cuenta/Login` y exigir DNI, contraseña y OTP. Al reiniciar desde Visual Studio, conserva el catálogo aislado y el mismo entorno de Data Protection para verificar que la cookie todavía legible respeta el tiempo guardado en SQL. Si cambian las claves, la cookie previa se rechaza.
