-- Yük testinde en çok CPU harcayan sorgular (Query Store).
SET NOCOUNT ON;
EXEC sp_query_store_flush_db;
SELECT TOP 10 SUM(rs.count_executions) AS N,
    CAST(SUM(rs.avg_duration * rs.count_executions) / SUM(rs.count_executions) / 1000 AS decimal(9, 1)) AS OrtMs,
    CAST(SUM(rs.avg_cpu_time * rs.count_executions) / 1000000 AS decimal(9, 1)) AS ToplamCpuSn,
    CAST(SUM(rs.avg_logical_io_reads * rs.count_executions) / SUM(rs.count_executions) AS int) AS OrtOkuma,
    REPLACE(REPLACE(SUBSTRING(MAX(qt.query_sql_text), PATINDEX('%SELECT%', MAX(qt.query_sql_text)), 250), CHAR(13), ''), CHAR(10), ' ') AS Sorgu
FROM sys.query_store_runtime_stats rs
JOIN sys.query_store_plan p ON p.plan_id = rs.plan_id
JOIN sys.query_store_query q ON q.query_id = p.query_id
JOIN sys.query_store_query_text qt ON qt.query_text_id = q.query_text_id
GROUP BY q.query_id
ORDER BY ToplamCpuSn DESC;
