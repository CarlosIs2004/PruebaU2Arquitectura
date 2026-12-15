USE [TicketPremiumDB]
GO

-- Deleting master data must never delete seats, customers or invoices.
ALTER TABLE [dbo].[Estadios] DROP CONSTRAINT [FK_Estadios_Paises_PaisCodigo];
ALTER TABLE [dbo].[Estadios] ADD CONSTRAINT [FK_Estadios_Paises_PaisCodigo] FOREIGN KEY ([PaisCodigo]) REFERENCES [dbo].[Paises] ([Codigo]);
ALTER TABLE [dbo].[Localidades] DROP CONSTRAINT [FK_Localidades_Estadios_EstadioCodigo];
ALTER TABLE [dbo].[Localidades] ADD CONSTRAINT [FK_Localidades_Estadios_EstadioCodigo] FOREIGN KEY ([EstadioCodigo]) REFERENCES [dbo].[Estadios] ([Codigo]);
ALTER TABLE [dbo].[Partidos] DROP CONSTRAINT [FK_Partidos_Estadios_EstadioCodigo];
ALTER TABLE [dbo].[Partidos] ADD CONSTRAINT [FK_Partidos_Estadios_EstadioCodigo] FOREIGN KEY ([EstadioCodigo]) REFERENCES [dbo].[Estadios] ([Codigo]);
ALTER TABLE [dbo].[Asientos] DROP CONSTRAINT [FK_Asientos_Localidades_LocalidadCodigo];
ALTER TABLE [dbo].[Asientos] ADD CONSTRAINT [FK_Asientos_Localidades_LocalidadCodigo] FOREIGN KEY ([LocalidadCodigo]) REFERENCES [dbo].[Localidades] ([Codigo]);
ALTER TABLE [dbo].[Facturas] DROP CONSTRAINT [FK_Facturas_Clientes_ClienteCedula];
ALTER TABLE [dbo].[Facturas] ADD CONSTRAINT [FK_Facturas_Clientes_ClienteCedula] FOREIGN KEY ([ClienteCedula]) REFERENCES [dbo].[Clientes] ([Cedula]);
ALTER TABLE [dbo].[DetallesFactura] DROP CONSTRAINT [FK_DetallesFactura_Asientos_AsientoCodigo];
ALTER TABLE [dbo].[DetallesFactura] ADD CONSTRAINT [FK_DetallesFactura_Asientos_AsientoCodigo] FOREIGN KEY ([AsientoCodigo]) REFERENCES [dbo].[Asientos] ([Codigo]);
GO

-- Invoice states: PENDIENTE, EMITIDA, POR_ANULAR, ANULADA
ALTER TABLE [dbo].[Facturas] ADD
    [Estado]        NVARCHAR(20) NOT NULL,
    [ReservaId]     NVARCHAR(36) NOT NULL,
    [PlazoMeses]    INT NULL,
    [CreditoCodigo] INT NULL;
-- Vigente = 0 when the invoice is voided, so the seat can be sold again.
ALTER TABLE [dbo].[DetallesFactura] ADD
    [OcupanteCedula] NVARCHAR(20)  NOT NULL,
    [OcupanteNombre] NVARCHAR(200) NOT NULL,
    [Vigente]        BIT NOT NULL;
CREATE TABLE [dbo].[Sesiones] (
    [TokenHash]     NVARCHAR(64) NOT NULL CONSTRAINT [PK_Sesiones] PRIMARY KEY,
    [ClienteCedula] NVARCHAR(20) NOT NULL
        CONSTRAINT [FK_Sesiones_Clientes] REFERENCES [dbo].[Clientes] ([Cedula]) ON DELETE CASCADE,
    [ExpiraEn]      DATETIME2    NOT NULL
);
-- Who holds each FIFA reservation
CREATE TABLE [dbo].[Reservas] (
    [Id]            NVARCHAR(36) NOT NULL CONSTRAINT [PK_Reservas] PRIMARY KEY,
    [ClienteCedula] NVARCHAR(20) NOT NULL
        CONSTRAINT [FK_Reservas_Clientes] REFERENCES [dbo].[Clientes] ([Cedula]) ON DELETE CASCADE,
    [CreadaEn]      DATETIME2    NOT NULL
);
GO
CREATE UNIQUE INDEX [UX_DetallesFactura_AsientoVigente] ON [dbo].[DetallesFactura] ([AsientoCodigo]) WHERE [Vigente] = 1;
CREATE INDEX [IX_DetallesFactura_Factura] ON [dbo].[DetallesFactura] ([FacturaNumero]);
CREATE UNIQUE INDEX [UX_Facturas_ReservaVigente] ON [dbo].[Facturas] ([ReservaId]) WHERE [Estado] IN (N'PENDIENTE', N'EMITIDA');
CREATE UNIQUE INDEX [UX_Clientes_Email] ON [dbo].[Clientes] ([Email]) WHERE [Email] IS NOT NULL;
CREATE INDEX [IX_Asientos_Partido] ON [dbo].[Asientos] ([PartidoCodigo]);
GO

-- Misspelled team names
UPDATE [dbo].[Partidos] SET [EquipoLocal] = N'Canadá' WHERE [EquipoLocal] LIKE N'Canadá%';
UPDATE [dbo].[Partidos] SET [EquipoLocal] = N'Haití' WHERE [EquipoLocal] LIKE N'Hait%';
UPDATE [dbo].[Partidos] SET [EquipoLocal] = N'Panamá' WHERE [EquipoLocal] LIKE N'Panam%';
UPDATE [dbo].[Partidos] SET [EquipoVisitante] = N'Canadá' WHERE [EquipoVisitante] LIKE N'Canadá%';
UPDATE [dbo].[Partidos] SET [EquipoVisitante] = N'Haití' WHERE [EquipoVisitante] LIKE N'Hait%';
UPDATE [dbo].[Partidos] SET [EquipoVisitante] = N'Panamá' WHERE [EquipoVisitante] LIKE N'Panam%';
GO

-- Knockout matches: use the dates and stadiums published by FIFA
UPDATE p SET [FechaHora] = v.Fecha, [EstadioCodigo] = v.Estadio
FROM [dbo].[Partidos] p JOIN (VALUES
    (N'PAR-073', '2026-06-28T20:00:00', N'EST-009'),
    (N'PAR-074', '2026-06-30T20:00:00', N'EST-016'),
    (N'PAR-075', '2026-06-30T20:00:00', N'EST-008'),
    (N'PAR-076', '2026-06-30T20:00:00', N'EST-014'),
    (N'PAR-077', '2026-06-28T20:00:00', N'EST-003'),
    (N'PAR-078', '2026-06-29T20:00:00', N'EST-016'),
    (N'PAR-079', '2026-06-30T20:00:00', N'EST-004'),
    (N'PAR-080', '2026-06-30T20:00:00', N'EST-003'),
    (N'PAR-081', '2026-06-30T20:00:00', N'EST-012'),
    (N'PAR-082', '2026-06-29T20:00:00', N'EST-003'),
    (N'PAR-083', '2026-06-29T20:00:00', N'EST-003'),
    (N'PAR-084', '2026-06-29T20:00:00', N'EST-008'),
    (N'PAR-085', '2026-06-28T20:00:00', N'EST-001'),
    (N'PAR-086', '2026-06-29T20:00:00', N'EST-012'),
    (N'PAR-087', '2026-06-30T20:00:00', N'EST-005'),
    (N'PAR-088', '2026-06-30T20:00:00', N'EST-009'),
    (N'PAR-089', '2026-07-06T20:00:00', N'EST-005'),
    (N'PAR-090', '2026-07-05T20:00:00', N'EST-011'),
    (N'PAR-091', '2026-07-06T20:00:00', N'EST-008'),
    (N'PAR-092', '2026-07-05T20:00:00', N'EST-003'),
    (N'PAR-093', '2026-07-06T20:00:00', N'EST-014'),
    (N'PAR-094', '2026-07-05T20:00:00', N'EST-010'),
    (N'PAR-095', '2026-07-07T20:00:00', N'EST-012'),
    (N'PAR-096', '2026-07-04T20:00:00', N'EST-013'),
    (N'PAR-097', '2026-07-09T20:00:00', N'EST-004'),
    (N'PAR-098', '2026-07-09T20:00:00', N'EST-011'),
    (N'PAR-099', '2026-07-10T20:00:00', N'EST-008'),
    (N'PAR-100', '2026-07-10T20:00:00', N'EST-014'),
    (N'PAR-101', '2026-07-15T20:00:00', N'EST-005'),
    (N'PAR-102', '2026-07-15T20:00:00', N'EST-004'),
    (N'PAR-103', '2026-07-18T20:00:00', N'EST-003'),
    (N'PAR-104', '2026-07-19T20:00:00', N'EST-014')
) v (Codigo, Fecha, Estadio) ON v.Codigo = p.[Codigo];
-- Seat codes look like AS-L-PAR-073-1-A1; character 14 is the locality number.
UPDATE a SET [LocalidadCodigo] = N'L-' + REPLACE(p.[EstadioCodigo], N'EST-', N'') + N'-' + SUBSTRING(a.[Codigo], 14, 1)
FROM [dbo].[Asientos] a JOIN [dbo].[Partidos] p ON p.[Codigo] = a.[PartidoCodigo]
WHERE p.[Codigo] >= N'PAR-073';
GO

-- Demo passwords (the original ones are unknown): see README.md
UPDATE [dbo].[Clientes] SET [PasswordHash] = N'$2a$11$g.BF6LBeqOkP2szQOVVSgeitG6wPa3FN7Ekj/o0ERBifQPQcVzXha' WHERE [Rol] = N'ADMIN';
UPDATE [dbo].[Clientes] SET [PasswordHash] = N'$2a$11$k34pneYE4v5Ogs637ae/o.v5UkWeUT1oynWX.6098qE8DgKVs6Y76' WHERE [Rol] = N'CLIENTE';
GO
