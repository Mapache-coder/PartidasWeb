BEGIN TRANSACTION;
IF EXISTS (
    SELECT 1 FROM [AspNetUsers]
    WHERE [NormalizedEmail] IS NOT NULL
    GROUP BY [NormalizedEmail]
    HAVING COUNT(*) > 1
)
    THROW 51000, 'Hay colisiones de correo normalizado. Se requiere revisión autorizada.', 1;

DROP INDEX [EmailIndex] ON [AspNetUsers];

ALTER TABLE [AspNetUsers] ADD [ReniecCheckedAt] datetimeoffset NULL;

CREATE TABLE [IdentityChallenges] (
    [UserId] nvarchar(450) NOT NULL,
    [Purpose] int NOT NULL,
    [FlowId] uniqueidentifier NOT NULL,
    [Revision] uniqueidentifier NOT NULL,
    [SecurityStamp] nvarchar(256) NOT NULL,
    [NormalizedEmail] nvarchar(256) NOT NULL,
    [ProtectedCode] nvarchar(max) NULL,
    [ExpiresAt] datetimeoffset NOT NULL,
    [SentAt] datetimeoffset NOT NULL,
    [AttemptsRemaining] int NOT NULL,
    [BlockedUntil] datetimeoffset NULL,
    [Consumed] bit NOT NULL,
    CONSTRAINT [PK_IdentityChallenges] PRIMARY KEY ([UserId], [Purpose]),
    CONSTRAINT [FK_IdentityChallenges_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE UNIQUE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL;

CREATE UNIQUE INDEX [IX_IdentityChallenges_FlowId] ON [IdentityChallenges] ([FlowId]);

INSERT INTO [dbo].[__IdentityMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202060821_CitizenIdentityV2', N'9.0.0');

COMMIT;
GO
