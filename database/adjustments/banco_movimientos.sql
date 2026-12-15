-- Movements are relative to the day this runs. Run it again when the demo data
-- is more than a month old, otherwise every credit is rejected.
USE [BancoDB]
GO
DELETE FROM [dbo].[Movimientos] WHERE [CuentaNumero] LIKE N'CTA-17%';
-- Maximum credit with these values: (1500 - 300) * 30% * 6 = 2160.00
INSERT INTO [dbo].[Movimientos] ([CuentaNumero], [Tipo], [Monto], [Fecha])
SELECT c.[Numero], m.Tipo, m.Monto, DATEADD(DAY, -m.Dias, SYSDATETIME())
FROM [dbo].[Cuentas] c
CROSS JOIN (VALUES
    (N'DEPOSITO', 1500.00, 5), (N'DEPOSITO', 1400.00, 35), (N'DEPOSITO', 1600.00, 65),
    (N'RETIRO',    300.00, 3), (N'RETIRO',    250.00, 33), (N'RETIRO',    350.00, 63)
) m (Tipo, Monto, Dias)
WHERE c.[Numero] LIKE N'CTA-17%';
-- Carlos Ruiz has no deposit in the last month.
DELETE FROM [dbo].[Movimientos]
WHERE [CuentaNumero] = N'CTA-1712345682' AND [Tipo] = N'DEPOSITO' AND [Fecha] >= DATEADD(MONTH, -1, SYSDATETIME());
GO
