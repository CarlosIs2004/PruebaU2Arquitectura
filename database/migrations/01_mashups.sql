-- Runs on every start, so each step checks whether it was already applied.
USE [TicketPremiumDB]
GO
IF COL_LENGTH('dbo.Estadios', 'Latitud') IS NULL
    ALTER TABLE [dbo].[Estadios] ADD [Latitud] DECIMAL(10,7) NULL, [Longitud] DECIMAL(10,7) NULL;
-- Random code printed in the QR of each ticket; seat codes are easy to guess.
IF COL_LENGTH('dbo.DetallesFactura', 'CodigoQr') IS NULL
    ALTER TABLE [dbo].[DetallesFactura] ADD [CodigoQr] NVARCHAR(36) NOT NULL
        CONSTRAINT [DF_DetallesFactura_CodigoQr] DEFAULT LOWER(CONVERT(NVARCHAR(36), NEWID()));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_DetallesFactura_CodigoQr')
    CREATE UNIQUE INDEX [UX_DetallesFactura_CodigoQr] ON [dbo].[DetallesFactura] ([CodigoQr]);
GO
UPDATE e SET [Latitud] = v.Latitud, [Longitud] = v.Longitud
FROM [dbo].[Estadios] e JOIN (VALUES
    (N'EST-001', 40.8135, -74.0745),
    (N'EST-002', 32.7473, -97.0945),
    (N'EST-003', 39.0489, -94.4839),
    (N'EST-004', 29.6847, -95.4107),
    (N'EST-005', 33.7554, -84.4009),
    (N'EST-006', 33.9535, -118.3392),
    (N'EST-007', 39.9008, -75.1675),
    (N'EST-008', 47.5952, -122.3316),
    (N'EST-009', 37.403, -121.97),
    (N'EST-010', 42.0909, -71.2643),
    (N'EST-011', 25.958, -80.2389),
    (N'EST-012', 19.3029, -99.1505),
    (N'EST-013', 25.6692, -100.2444),
    (N'EST-014', 20.6819, -103.4626),
    (N'EST-015', 49.2768, -123.112),
    (N'EST-016', 43.6332, -79.4186)
) v (Codigo, Latitud, Longitud) ON v.Codigo = e.[Codigo]
WHERE e.[Latitud] IS NULL;
GO
