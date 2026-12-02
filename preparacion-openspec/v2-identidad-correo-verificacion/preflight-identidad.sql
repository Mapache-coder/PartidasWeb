-- Solo diagnóstico. Seleccionar en SSMS el catálogo autorizado.
-- No devuelve DNI, correos, hashes, stamps ni identificadores de cuentas.
SET NOCOUNT ON;

SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) AS Servidor,
       DB_NAME() AS Catalogo,
       CONVERT(int, SERVERPROPERTY('IsLocalDB')) AS EsLocalDB,
       DATABASEPROPERTYEX(DB_NAME(), 'Collation') AS Intercalacion;

SELECT s.name AS Esquema, t.name AS Tabla
FROM sys.tables AS t
JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE t.name IN (N'AspNetUsers', N'AspNetRoles', N'AspNetUserRoles', N'IdentityChallenges', N'CitizenSessions',
                 N'__IdentityMigrationsHistory', N'__EFMigrationsHistory')
ORDER BY t.name, s.name;

IF OBJECT_ID(N'dbo.__IdentityMigrationsHistory', N'U') IS NOT NULL
    SELECT MigrationId, ProductVersion FROM dbo.__IdentityMigrationsHistory ORDER BY MigrationId;

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
    SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;

IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.AspNetRoles', N'U') IS NULL
   OR OBJECT_ID(N'dbo.AspNetUserRoles', N'U') IS NULL
   OR COL_LENGTH(N'dbo.AspNetUsers', N'Dni') IS NULL
BEGIN
    SELECT N'Esquema inicial de Identity ausente o en otro esquema. Revisar el destino antes de migrar.' AS Diagnostico;
    RETURN;
END;

SELECT i.name AS Indice, i.is_unique AS EsUnico, i.is_disabled AS Deshabilitado,
       i.filter_definition AS Filtro, c.name AS Columna, ic.key_ordinal AS Posicion
FROM sys.indexes AS i
JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE i.object_id = OBJECT_ID(N'dbo.AspNetUsers')
  AND i.name IN (N'EmailIndex', N'IX_AspNetUsers_Dni', N'UserNameIndex')
ORDER BY i.name, ic.key_ordinal;

-- Usa la misma agrupación por valor almacenado del bloqueo de la migración.
SELECT N'Correo normalizado duplicado' AS Hallazgo, COUNT_BIG(*) AS Grupos,
       COALESCE(SUM(Filas), CONVERT(bigint, 0)) AS Cuentas
FROM (SELECT COUNT_BIG(*) AS Filas FROM dbo.AspNetUsers WHERE NormalizedEmail IS NOT NULL
      GROUP BY NormalizedEmail HAVING COUNT_BIG(*) > 1) AS duplicados
UNION ALL
SELECT N'DNI almacenado duplicado', COUNT_BIG(*), COALESCE(SUM(Filas), CONVERT(bigint, 0))
FROM (SELECT COUNT_BIG(*) AS Filas FROM dbo.AspNetUsers WHERE Dni IS NOT NULL
      GROUP BY Dni HAVING COUNT_BIG(*) > 1) AS duplicados
UNION ALL
-- Indicio para revisión, no reproduce exactamente el normalizador de ASP.NET Identity.
SELECT N'Posible colisión al normalizar el correo visible', COUNT_BIG(*), COALESCE(SUM(Filas), CONVERT(bigint, 0))
FROM (SELECT COUNT_BIG(*) AS Filas FROM dbo.AspNetUsers
      WHERE NULLIF(TRIM(Email), N'') IS NOT NULL
      GROUP BY UPPER(TRIM(Email)) HAVING COUNT_BIG(*) > 1) AS candidatos;

WITH Ciudadanos AS (
    SELECT u.Dni, u.UserName, u.NormalizedUserName, u.Email, u.NormalizedEmail,
           u.EmailConfirmed, u.PasswordHash, u.SecurityStamp
    FROM dbo.AspNetUsers AS u
    WHERE EXISTS (
        SELECT 1 FROM dbo.AspNetUserRoles AS ur
        JOIN dbo.AspNetRoles AS r ON r.Id = ur.RoleId
        WHERE ur.UserId = u.Id AND r.NormalizedName = N'CIUDADANO'
    )
)
SELECT COUNT_BIG(*) AS Ciudadanos,
       COUNT_BIG(CASE WHEN Dni IS NULL OR DATALENGTH(Dni) <> 16
                           OR Dni COLLATE Latin1_General_100_BIN2 LIKE N'%[^0-9]%' THEN 1 END) AS DniAusenteOInvalido,
       COUNT_BIG(CASE WHEN Dni IS NOT NULL AND
                           (DATALENGTH(Dni) <> DATALENGTH(UserName)
                            OR Dni COLLATE Latin1_General_100_BIN2 <> UserName COLLATE Latin1_General_100_BIN2
                            OR UserName IS NULL OR NormalizedUserName IS NULL
                            OR DATALENGTH(Dni) <> DATALENGTH(NormalizedUserName)
                            OR Dni COLLATE Latin1_General_100_BIN2 <> NormalizedUserName COLLATE Latin1_General_100_BIN2)
                      THEN 1 END) AS DniSinNombreDeUsuarioCoincidente,
       COUNT_BIG(CASE WHEN NULLIF(TRIM(Email), N'') IS NULL
                           OR NULLIF(TRIM(NormalizedEmail), N'') IS NULL THEN 1 END) AS CorreoIncompleto,
       COUNT_BIG(CASE WHEN EmailConfirmed = 0 THEN 1 END) AS CorreoSinConfirmar,
       COUNT_BIG(CASE WHEN NULLIF(PasswordHash, N'') IS NULL
                           OR NULLIF(TRIM(SecurityStamp), N'') IS NULL THEN 1 END) AS CredencialOStampIncompleto
FROM Ciudadanos;

SELECT COUNT_BIG(*) AS UsuariosSinRol
FROM dbo.AspNetUsers AS u
WHERE NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles AS ur WHERE ur.UserId = u.Id);

SELECT COL_LENGTH(N'dbo.AspNetUsers', N'ReniecCheckedAt') AS BytesColumnaCotejo,
       CASE WHEN OBJECT_ID(N'dbo.IdentityChallenges', N'U') IS NULL THEN 0 ELSE 1 END AS TablaDesafiosExiste,
       CASE WHEN OBJECT_ID(N'dbo.CitizenSessions', N'U') IS NULL THEN 0 ELSE 1 END AS TablaSesionesExiste,
       COL_LENGTH(N'dbo.CitizenSessions', N'LastActivityAt') AS BytesUltimaActividad;
