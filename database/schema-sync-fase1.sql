USE FinancesPlatformDb;
GO

IF COL_LENGTH('RecurrenceRules', 'IntervalValue') IS NULL AND COL_LENGTH('RecurrenceRules', 'Interval') IS NOT NULL
BEGIN
    EXEC sp_rename 'RecurrenceRules.[Interval]', 'IntervalValue', 'COLUMN';
END
GO

IF COL_LENGTH('RecurrenceRules', 'SourceType') IS NULL
BEGIN
    ALTER TABLE RecurrenceRules ADD SourceType NVARCHAR(30) NOT NULL CONSTRAINT DF_RecurrenceRules_SourceType DEFAULT 'Income';
END
GO

IF COL_LENGTH('RecurrenceRules', 'ExecutionRule') IS NULL
BEGIN
    ALTER TABLE RecurrenceRules ADD ExecutionRule NVARCHAR(200) NULL;
END
GO

IF COL_LENGTH('RecurrenceRules', 'CustomIntervalUnit') IS NULL
BEGIN
    ALTER TABLE RecurrenceRules ADD CustomIntervalUnit NVARCHAR(20) NULL;
END
GO

IF COL_LENGTH('RecurrenceRules', 'AutoGeneratePendingOccurrences') IS NULL
BEGIN
    ALTER TABLE RecurrenceRules ADD AutoGeneratePendingOccurrences BIT NOT NULL CONSTRAINT DF_RecurrenceRules_AutoGenerate DEFAULT 1;
END
GO

IF COL_LENGTH('RecurrenceRules', 'IncludeInCalendar') IS NULL
BEGIN
    ALTER TABLE RecurrenceRules ADD IncludeInCalendar BIT NOT NULL CONSTRAINT DF_RecurrenceRules_IncludeCalendar DEFAULT 1;
END
GO

IF COL_LENGTH('RecurrenceRules', 'IncludeInChecklist') IS NULL
BEGIN
    ALTER TABLE RecurrenceRules ADD IncludeInChecklist BIT NOT NULL CONSTRAINT DF_RecurrenceRules_IncludeChecklist DEFAULT 1;
END
GO

IF COL_LENGTH('RecurrenceRules', 'GenerateNotification') IS NULL
BEGIN
    ALTER TABLE RecurrenceRules ADD GenerateNotification BIT NOT NULL CONSTRAINT DF_RecurrenceRules_Notifications DEFAULT 0;
END
GO

IF NOT EXISTS (SELECT 1 FROM IncomeMethods WHERE Id = '44444444-4444-4444-4444-444444444443')
BEGIN
    INSERT INTO IncomeMethods (Id, Name, Description) VALUES ('44444444-4444-4444-4444-444444444443', 'Nomina', 'Abono de nomina');
END
GO

IF NOT EXISTS (SELECT 1 FROM IncomeMethods WHERE Id = '44444444-4444-4444-4444-444444444444')
BEGIN
    INSERT INTO IncomeMethods (Id, Name, Description) VALUES ('44444444-4444-4444-4444-444444444444', 'Plataforma', 'Ingreso por plataforma o pasarela');
END
GO

IF NOT EXISTS (SELECT 1 FROM PaymentMethods WHERE Id = '55555555-5555-5555-5555-555555555553')
BEGIN
    INSERT INTO PaymentMethods (Id, Name, Description) VALUES ('55555555-5555-5555-5555-555555555553', 'Efectivo', 'Pago en efectivo');
END
GO

INSERT INTO FinancialAccounts (Id, UserId, Name, AccountType, CurrentBalance, CurrencyCode, CreatedAt, IsActive, IsDeleted)
SELECT NEWID(), U.Id, 'Cuenta principal', 'Cashflow', 0, U.PreferredCurrency, SYSUTCDATETIME(), 1, 0
FROM Users U
WHERE NOT EXISTS (
    SELECT 1 FROM FinancialAccounts F WHERE F.UserId = U.Id AND F.IsDeleted = 0
);
GO
