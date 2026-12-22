-- Yük testi verisi: her şirket için 500 cari, 20.000 fatura (60.000 kalem), 30.000 cari hareket; tarihler son 3 yıl.
-- Satırlar run.sh'in API ile açtığı örnek kayıtlardan kopyalanır; böylece şema değişse de betik değişmez.
-- Sadece Murekkep_Load veritabanında çalışır.
SET NOCOUNT ON; SET QUOTED_IDENTIFIER ON; SET XACT_ABORT ON;
IF DB_NAME() <> 'Murekkep_Load' THROW 50000, 'Bu betik sadece Murekkep_Load veritabaninda calisir.', 1;
GO
CREATE PROCEDURE #Clone @table sysname, @from nvarchar(max), @where nvarchar(max), @overrides nvarchar(max) AS
BEGIN
    -- @overrides: {"Kolon":"ifade"}; kalan kolonlar örnek satırdan (t) gelir.
    DECLARE @cols nvarchar(max), @vals nvarchar(max), @sql nvarchar(max);
    SELECT @cols = STRING_AGG(CAST(QUOTENAME(c.name) AS nvarchar(max)), ','),
           @vals = STRING_AGG(CAST(COALESCE(o.value, 't.' + QUOTENAME(c.name)) AS nvarchar(max)), ',')
    FROM sys.columns c LEFT JOIN OPENJSON(@overrides) o ON o.[key] = c.name COLLATE Latin1_General_BIN2
    WHERE c.object_id = OBJECT_ID(@table) AND c.is_computed = 0 AND c.system_type_id <> 189;
    SET @sql = N'INSERT INTO ' + QUOTENAME(@table) + N' (' + @cols + N') SELECT ' + @vals
             + N' FROM ' + QUOTENAME(@table) + N' t ' + @from + N' WHERE ' + @where;
    EXEC sp_executesql @sql;
END
GO
SELECT CompanyId, Id AS TemplateId INTO #company FROM Cariler;
SELECT c.CompanyId, s.value AS N, NEWID() AS Id INTO #cari FROM #company c CROSS JOIN GENERATE_SERIES(1, 500) s;
SELECT c.CompanyId, s.value AS N, NEWID() AS Id, k.Id AS CariId, DATEADD(day, -(s.value * 7 % 1095), CAST(GETDATE() AS date)) AS D
INTO #inv FROM #company c CROSS JOIN GENERATE_SERIES(1, 20000) s JOIN #cari k ON k.CompanyId = c.CompanyId AND k.N = s.value % 500 + 1;
SELECT c.CompanyId, s.value AS N, k.Id AS CariId, DATEADD(day, -(s.value * 11 % 1095), CAST(GETDATE() AS date)) AS D
INTO #tx FROM #company c CROSS JOIN GENERATE_SERIES(1, 10000) s JOIN #cari k ON k.CompanyId = c.CompanyId AND k.N = s.value % 500 + 1;
SELECT CompanyId, Id AS InvoiceId, Direction INTO #template FROM Invoices;
CREATE CLUSTERED INDEX ix ON #inv (CompanyId, N);

EXEC #Clone 'Cariler', N'JOIN #cari x ON x.CompanyId = t.CompanyId', N't.Id IN (SELECT TemplateId FROM #company)',
    N'{"Id":"x.Id","Title":"CONCAT(N''Yük Cari '', x.N)","TaxNumber":"CAST(4000000000 + x.N AS nvarchar(20))"}';
-- Tek sayılı faturalar bir örnekten (satış), çiftler diğerinden (alış).
EXEC #Clone 'Invoices', N'JOIN #template m ON m.InvoiceId = t.Id JOIN #inv x ON x.CompanyId = t.CompanyId AND x.N % 2 = CASE WHEN m.Direction = (SELECT MIN(Direction) FROM #template) THEN 0 ELSE 1 END', N'1 = 1',
    N'{"Id":"x.Id","CariId":"x.CariId","InvoiceNo":"CONCAT(N''YUK'', x.N)","InvoiceDate":"x.D","DueDate":"DATEADD(day, 30, x.D)"}';
EXEC #Clone 'InvoiceLines', N'JOIN #template m ON m.InvoiceId = t.InvoiceId JOIN #inv x ON x.CompanyId = m.CompanyId AND x.N % 2 = CASE WHEN m.Direction = (SELECT MIN(Direction) FROM #template) THEN 0 ELSE 1 END', N'1 = 1',
    N'{"Id":"NEWID()","InvoiceId":"x.Id"}';
EXEC #Clone 'CariTransactions', N'JOIN #template m ON m.InvoiceId = t.SourceId JOIN #inv x ON x.CompanyId = t.CompanyId AND x.N % 2 = CASE WHEN m.Direction = (SELECT MIN(Direction) FROM #template) THEN 0 ELSE 1 END', N'1 = 1',
    N'{"Id":"NEWID()","CariId":"x.CariId","SourceId":"x.Id","DocumentNo":"CONCAT(N''YUK'', x.N)","Date":"x.D","DueDate":"DATEADD(day, 30, x.D)"}';
EXEC #Clone 'CariTransactions', N'JOIN #tx x ON x.CompanyId = t.CompanyId', N't.SourceId NOT IN (SELECT InvoiceId FROM #template) AND t.SourceId NOT IN (SELECT Id FROM #inv)',
    N'{"Id":"NEWID()","SourceId":"NEWID()","CariId":"x.CariId","Date":"x.D"}';
EXEC sp_updatestats;
-- Express'te yeni veritabanı AUTO_CLOSE açık gelir; boşta kapanınca önbellek ve istatistikler gider.
ALTER DATABASE CURRENT SET AUTO_CLOSE OFF;
ALTER DATABASE CURRENT SET QUERY_STORE = ON (QUERY_CAPTURE_MODE = ALL, OPERATION_MODE = READ_WRITE);
SELECT (SELECT COUNT(*) FROM Cariler) AS Cari, (SELECT COUNT(*) FROM Invoices) AS Fatura,
       (SELECT COUNT(*) FROM InvoiceLines) AS Kalem, (SELECT COUNT(*) FROM CariTransactions) AS Hareket;
