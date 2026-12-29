-- 信号 Start 消费账本。存量库执行一次；可重复执行。
-- 同一 DeliveryId + JobId 只启动一次。作业仍保持 Subscribed。

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.sf_signal_consume', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.sf_signal_consume
    (
        sc_id nvarchar(64) NOT NULL PRIMARY KEY,
        sc_delivery_id nvarchar(128) NULL,
        sc_job_id nvarchar(64) NULL,
        sc_topic nvarchar(128) NULL,
        sc_status nvarchar(32) NULL,
        sc_proc_instance_id nvarchar(64) NULL,
        sc_leased_until datetime NULL,
        sc_crt_time datetime NULL,
        sc_upd_time datetime NULL
    );
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_sf_signal_consume_delivery_job'
      AND object_id = OBJECT_ID(N'dbo.sf_signal_consume'))
BEGIN
    CREATE UNIQUE INDEX UX_sf_signal_consume_delivery_job
        ON dbo.sf_signal_consume (sc_delivery_id, sc_job_id);
END;
