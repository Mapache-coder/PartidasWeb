BEGIN TRANSACTION;
CREATE TABLE [CitizenSessions] (
    [Id] uniqueidentifier NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [LastActivityAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_CitizenSessions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CitizenSessions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_CitizenSessions_UserId] ON [CitizenSessions] ([UserId]);

INSERT INTO [dbo].[__IdentityMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202065446_CitizenSessionInactivity', N'9.0.0');

COMMIT;
GO
