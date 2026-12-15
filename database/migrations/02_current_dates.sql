-- Moves the seed matches 27 weeks ahead: 2026-06-11..2026-07-19 becomes 2026-12-17..2027-01-24.
-- Whole weeks keep the weekday and the kick-off time. The date filter makes a second run do nothing,
-- and FIFA and TicketPremium receive exactly the same change.
USE [FifaDB]
GO
UPDATE [dbo].[PartidosFutbol] SET [FechaHora] = DATEADD(WEEK, 27, [FechaHora])
WHERE [Codigo] BETWEEN N'PAR-001' AND N'PAR-104' AND [FechaHora] >= '2026-06-11' AND [FechaHora] < '2026-07-20';
GO
USE [TicketPremiumDB]
GO
UPDATE [dbo].[Partidos] SET [FechaHora] = DATEADD(WEEK, 27, [FechaHora])
WHERE [Codigo] BETWEEN N'PAR-001' AND N'PAR-104' AND [FechaHora] >= '2026-06-11' AND [FechaHora] < '2026-07-20';
GO
