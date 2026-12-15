USE [BancoDB]
GO

ALTER TABLE [dbo].[Amortizaciones] ADD
    [InteresPagado] DECIMAL(18,2) NOT NULL,
    [CapitalPagado] DECIMAL(18,2) NOT NULL,
    [Saldo]         DECIMAL(18,2) NOT NULL,
    CONSTRAINT [UQ_Amortizaciones_Cuota] UNIQUE ([CreditoCodigo], [NumeroCuota]);
-- Invoice number of the store; makes repeated requests safe.
ALTER TABLE [dbo].[Creditos] ADD
    [Referencia] NVARCHAR(50) NOT NULL CONSTRAINT [UQ_Creditos_Referencia] UNIQUE;
GO
-- A customer can have only one active credit.
CREATE UNIQUE INDEX [UX_Creditos_Activo] ON [dbo].[Creditos] ([ClienteId]) WHERE [Estado] = N'ACTIVO';
CREATE INDEX [IX_Movimientos_Cuenta] ON [dbo].[Movimientos] ([CuentaNumero], [Fecha]);
GO

-- TicketPremium customers that also bank here
INSERT INTO [dbo].[Clientes] ([Cedula], [Nombre], [Apellido], [FechaNacimiento], [Genero], [Estado]) VALUES
(N'1718765439', N'Maria',  N'Garcia',  '1985-10-20', N'FEMENINO',  N'ACTIVO'),
(N'1709876542', N'Carlos', N'Lopez',   '1995-03-08', N'MASCULINO', N'ACTIVO'),
(N'1712345683', N'Ana',    N'Clienta', '1998-07-22', N'FEMENINO',  N'ACTIVO');
INSERT INTO [dbo].[Cuentas] ([Numero], [ClienteId], [Tipo], [Saldo])
SELECT N'CTA-' + [Cedula], [Id], N'AHORROS', 2500.00 FROM [dbo].[Clientes];
GO
