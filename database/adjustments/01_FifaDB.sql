USE [FifaDB]
GO

-- A reservation groups the seats held by one buyer.
CREATE TABLE [dbo].[Reservas] (
    [Id]        NVARCHAR(36)  NOT NULL CONSTRAINT [PK_Reservas] PRIMARY KEY,
    [Estado]    NVARCHAR(20)  NOT NULL, -- ACTIVA, CONFIRMADA, LIBERADA
    [Cantidad]  INT           NOT NULL,
    [CreadaEn]  DATETIME2     NOT NULL,
    [ExpiraEn]  DATETIME2     NOT NULL
);
-- Seat states: LIBRE, RESERVADO, VENDIDO
ALTER TABLE [dbo].[Asientos] ADD [ReservaId] NVARCHAR(36) NULL
    CONSTRAINT [FK_Asientos_Reservas] REFERENCES [dbo].[Reservas] ([Id]);
GO
CREATE INDEX [IX_Asientos_Localidad] ON [dbo].[Asientos] ([LocalidadPartidoCodigo]) INCLUDE ([Estado], [TimestampReserva]);
CREATE INDEX [IX_Asientos_Reserva] ON [dbo].[Asientos] ([ReservaId]);
CREATE INDEX [IX_LocalidadesPartido_Partido] ON [dbo].[LocalidadesPartido] ([PartidoCodigo]);
GO

-- Misspelled team names
UPDATE [dbo].[PartidosFutbol] SET [EquipoLocal] = N'Canadá' WHERE [EquipoLocal] LIKE N'Canadá%';
UPDATE [dbo].[PartidosFutbol] SET [EquipoLocal] = N'Haití' WHERE [EquipoLocal] LIKE N'Hait%';
UPDATE [dbo].[PartidosFutbol] SET [EquipoLocal] = N'Panamá' WHERE [EquipoLocal] LIKE N'Panam%';
UPDATE [dbo].[PartidosFutbol] SET [EquipoVisitante] = N'Canadá' WHERE [EquipoVisitante] LIKE N'Canadá%';
UPDATE [dbo].[PartidosFutbol] SET [EquipoVisitante] = N'Haití' WHERE [EquipoVisitante] LIKE N'Hait%';
UPDATE [dbo].[PartidosFutbol] SET [EquipoVisitante] = N'Panamá' WHERE [EquipoVisitante] LIKE N'Panam%';
GO
