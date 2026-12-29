-- sailflow 1.0.6 → 1.0.7 存量库升级（SQL Server）
-- 可重复执行：缺表建表、缺列补列、缺索引补索引。
-- 覆盖 1.0.6 之后的列与表：tk_aprv_state、ti_targets、sf_signal_consume、裂变三表及活动群令牌列。
-- OA / 开发库也可走 /dev/dbinit.html 对 sail 域增量补齐；本脚本给无 dbinit 的宿主。
-- 不回填在途数据。旧实例缺 tk_aprv_state 时，单席 Leave 可回落活动态。
-- 本次未操作生产库。

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.sf_task', N'U') IS NULL
   OR OBJECT_ID(N'dbo.sf_track', N'U') IS NULL
   OR OBJECT_ID(N'dbo.sf_act_instance', N'U') IS NULL
BEGIN
    RAISERROR(N'核心表 sf_task / sf_track / sf_act_instance 不存在，请先建 1.0.6 核心表。', 16, 1);
    RETURN;
END;
GO

CREATE OR ALTER PROCEDURE dbo.__sf_add_col
    @table sysname,
    @column sysname,
    @ddl nvarchar(400)
AS
BEGIN
    SET NOCOUNT ON;
    IF OBJECT_ID(N'dbo.' + @table, N'U') IS NULL
        RETURN;
    IF COL_LENGTH(N'dbo.' + @table, @column) IS NULL
    BEGIN
        DECLARE @sql nvarchar(800) = N'ALTER TABLE dbo.' + QUOTENAME(@table) + N' ADD ' + @ddl + N';';
        EXEC sys.sp_executesql @sql;
    END
END;
GO

CREATE OR ALTER PROCEDURE dbo.__sf_try_index
    @table sysname,
    @index sysname,
    @cols nvarchar(400),
    @unique bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    IF OBJECT_ID(N'dbo.' + @table, N'U') IS NULL
        RETURN;
    IF EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE name = @index AND object_id = OBJECT_ID(N'dbo.' + @table))
        RETURN;
    DECLARE @sql nvarchar(800) = N'CREATE '
        + CASE WHEN @unique = 1 THEN N'UNIQUE ' ELSE N'' END
        + N'INDEX ' + QUOTENAME(@index)
        + N' ON dbo.' + QUOTENAME(@table) + N' (' + @cols + N');';
    EXEC sys.sp_executesql @sql;
END;
GO

/* -------- 席位表态 -------- */
EXEC dbo.__sf_add_col N'sf_task', N'tk_aprv_state', N'tk_aprv_state smallint NULL';

DECLARE @table sysname;
DECLARE task_hist CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    WHERE t.name LIKE N'sf_task_hist_%' AND SCHEMA_NAME(t.schema_id) = N'dbo';
OPEN task_hist;
FETCH NEXT FROM task_hist INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC dbo.__sf_add_col @table, N'tk_aprv_state', N'tk_aprv_state smallint NULL';
    FETCH NEXT FROM task_hist INTO @table;
END
CLOSE task_hist;
DEALLOCATE task_hist;
GO

/* -------- 轨迹接收人快照 -------- */
EXEC dbo.__sf_add_col N'sf_track', N'ti_targets', N'ti_targets nvarchar(2000) NULL';

DECLARE @table sysname;
DECLARE track_cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    WHERE SCHEMA_NAME(t.schema_id) = N'dbo'
      AND (t.name LIKE N'sf_track__%' OR t.name LIKE N'sf_track_hist_%');
OPEN track_cur;
FETCH NEXT FROM track_cur INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC dbo.__sf_add_col @table, N'ti_targets', N'ti_targets nvarchar(2000) NULL';
    FETCH NEXT FROM track_cur INTO @table;
END
CLOSE track_cur;
DEALLOCATE track_cur;
GO

/* -------- 信号 Start 消费账本 -------- */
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
GO

EXEC dbo.__sf_add_col N'sf_signal_consume', N'sc_delivery_id', N'sc_delivery_id nvarchar(128) NULL';
EXEC dbo.__sf_add_col N'sf_signal_consume', N'sc_job_id', N'sc_job_id nvarchar(64) NULL';
EXEC dbo.__sf_add_col N'sf_signal_consume', N'sc_topic', N'sc_topic nvarchar(128) NULL';
EXEC dbo.__sf_add_col N'sf_signal_consume', N'sc_status', N'sc_status nvarchar(32) NULL';
EXEC dbo.__sf_add_col N'sf_signal_consume', N'sc_proc_instance_id', N'sc_proc_instance_id nvarchar(64) NULL';
EXEC dbo.__sf_add_col N'sf_signal_consume', N'sc_leased_until', N'sc_leased_until datetime NULL';
EXEC dbo.__sf_add_col N'sf_signal_consume', N'sc_crt_time', N'sc_crt_time datetime NULL';
EXEC dbo.__sf_add_col N'sf_signal_consume', N'sc_upd_time', N'sc_upd_time datetime NULL';
EXEC dbo.__sf_try_index N'sf_signal_consume', N'UX_sf_signal_consume_delivery_job', N'sc_delivery_id, sc_job_id', 1;
GO

/* -------- 活动实例群令牌 -------- */
EXEC dbo.__sf_add_col N'sf_act_instance', N'ai_fission_cohort_id', N'ai_fission_cohort_id nvarchar(64) NULL';

DECLARE @table sysname;
DECLARE ai_hist CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    WHERE t.name LIKE N'sf_act_instance_hist_%' AND SCHEMA_NAME(t.schema_id) = N'dbo';
OPEN ai_hist;
FETCH NEXT FROM ai_hist INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC dbo.__sf_add_col @table, N'ai_fission_cohort_id', N'ai_fission_cohort_id nvarchar(64) NULL';
    FETCH NEXT FROM ai_hist INTO @table;
END
CLOSE ai_hist;
DEALLOCATE ai_hist;
GO

/* -------- 裂变明细 -------- */
IF OBJECT_ID(N'dbo.sf_fission_item', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.sf_fission_item
    (
        fi_id nvarchar(64) NOT NULL PRIMARY KEY,
        fi_proc_instance_id nvarchar(64) NULL,
        fi_process_id nvarchar(64) NULL,
        fi_item_biz_pk nvarchar(128) NULL,
        fi_item_biz_code nvarchar(64) NULL,
        fi_title nvarchar(255) NULL,
        fi_fission_cohort_id nvarchar(64) NULL,
        fi_state nvarchar(32) NULL,
        fi_frozen tinyint NULL,
        fi_generation int NULL,
        fi_crt_time datetime NULL,
        fi_upd_time datetime NULL
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.__sf_ensure_fission_item_cols
    @table sysname
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.__sf_add_col @table, N'fi_proc_instance_id', N'fi_proc_instance_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fi_process_id', N'fi_process_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fi_item_biz_pk', N'fi_item_biz_pk nvarchar(128) NULL';
    EXEC dbo.__sf_add_col @table, N'fi_item_biz_code', N'fi_item_biz_code nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fi_title', N'fi_title nvarchar(255) NULL';
    EXEC dbo.__sf_add_col @table, N'fi_fission_cohort_id', N'fi_fission_cohort_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fi_state', N'fi_state nvarchar(32) NULL';
    EXEC dbo.__sf_add_col @table, N'fi_frozen', N'fi_frozen tinyint NULL';
    EXEC dbo.__sf_add_col @table, N'fi_generation', N'fi_generation int NULL';
    EXEC dbo.__sf_add_col @table, N'fi_crt_time', N'fi_crt_time datetime NULL';
    EXEC dbo.__sf_add_col @table, N'fi_upd_time', N'fi_upd_time datetime NULL';
END;
GO

EXEC dbo.__sf_ensure_fission_item_cols N'sf_fission_item';
EXEC dbo.__sf_try_index N'sf_fission_item', N'IX_sf_fi_pi', N'fi_proc_instance_id', 0;
EXEC dbo.__sf_try_index N'sf_fission_item', N'IX_sf_fi_cohort', N'fi_fission_cohort_id', 0;
EXEC dbo.__sf_try_index N'sf_fission_item', N'UX_sf_fi_pi_biz', N'fi_proc_instance_id, fi_item_biz_pk', 1;
GO

DECLARE @table sysname;
DECLARE item_cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    WHERE SCHEMA_NAME(t.schema_id) = N'dbo'
      AND (t.name LIKE N'sf_fission_item__%' OR t.name LIKE N'sf_fission_item_hist_%');
OPEN item_cur;
FETCH NEXT FROM item_cur INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC dbo.__sf_ensure_fission_item_cols @table;
    EXEC dbo.__sf_try_index @table, N'IX_sf_fi_pi', N'fi_proc_instance_id', 0;
    EXEC dbo.__sf_try_index @table, N'IX_sf_fi_cohort', N'fi_fission_cohort_id', 0;
    EXEC dbo.__sf_try_index @table, N'UX_sf_fi_pi_biz', N'fi_proc_instance_id, fi_item_biz_pk', 1;
    FETCH NEXT FROM item_cur INTO @table;
END
CLOSE item_cur;
DEALLOCATE item_cur;
GO

/* -------- 裂变群 -------- */
IF OBJECT_ID(N'dbo.sf_fission_cohort', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.sf_fission_cohort
    (
        fc_id nvarchar(64) NOT NULL PRIMARY KEY,
        fc_parent_id nvarchar(64) NULL,
        fc_proc_instance_id nvarchar(64) NULL,
        fc_process_id nvarchar(64) NULL,
        fc_act_instance_id nvarchar(64) NULL,
        fc_branch_id nvarchar(64) NULL,
        fc_direction nvarchar(16) NULL,
        fc_state nvarchar(16) NULL,
        fc_item_count int NULL,
        fc_generation int NULL,
        fc_s_act_instance_id nvarchar(64) NULL,
        fc_join_hold tinyint NULL,
        fc_crt_time datetime NULL,
        fc_upd_time datetime NULL
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.__sf_ensure_fission_cohort_cols
    @table sysname
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.__sf_add_col @table, N'fc_parent_id', N'fc_parent_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fc_proc_instance_id', N'fc_proc_instance_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fc_process_id', N'fc_process_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fc_act_instance_id', N'fc_act_instance_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fc_branch_id', N'fc_branch_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fc_direction', N'fc_direction nvarchar(16) NULL';
    EXEC dbo.__sf_add_col @table, N'fc_state', N'fc_state nvarchar(16) NULL';
    EXEC dbo.__sf_add_col @table, N'fc_item_count', N'fc_item_count int NULL';
    EXEC dbo.__sf_add_col @table, N'fc_generation', N'fc_generation int NULL';
    EXEC dbo.__sf_add_col @table, N'fc_s_act_instance_id', N'fc_s_act_instance_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fc_join_hold', N'fc_join_hold tinyint NULL';
    EXEC dbo.__sf_add_col @table, N'fc_crt_time', N'fc_crt_time datetime NULL';
    EXEC dbo.__sf_add_col @table, N'fc_upd_time', N'fc_upd_time datetime NULL';
END;
GO

EXEC dbo.__sf_ensure_fission_cohort_cols N'sf_fission_cohort';
EXEC dbo.__sf_try_index N'sf_fission_cohort', N'IX_sf_fc_pi', N'fc_proc_instance_id', 0;
GO

DECLARE @table sysname;
DECLARE cohort_hist CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    WHERE t.name LIKE N'sf_fission_cohort_hist_%' AND SCHEMA_NAME(t.schema_id) = N'dbo';
OPEN cohort_hist;
FETCH NEXT FROM cohort_hist INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC dbo.__sf_ensure_fission_cohort_cols @table;
    EXEC dbo.__sf_try_index @table, N'IX_sf_fc_pi', N'fc_proc_instance_id', 0;
    FETCH NEXT FROM cohort_hist INTO @table;
END
CLOSE cohort_hist;
DEALLOCATE cohort_hist;
GO

/* -------- 裂变决策 -------- */
IF OBJECT_ID(N'dbo.sf_fission_decision', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.sf_fission_decision
    (
        fd_id nvarchar(64) NOT NULL PRIMARY KEY,
        fd_process_id nvarchar(64) NULL,
        fd_proc_instance_id nvarchar(64) NULL,
        fd_fission_item_id nvarchar(64) NULL,
        fd_fission_cohort_id nvarchar(64) NULL,
        fd_target_cohort_id nvarchar(64) NULL,
        fd_verb nvarchar(16) NULL,
        fd_activity_id nvarchar(64) NULL,
        fd_opinion nvarchar(500) NULL,
        fd_generation int NULL,
        fd_crt_user_id nvarchar(64) NULL,
        fd_crt_user_name nvarchar(128) NULL,
        fd_crt_time datetime NULL
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.__sf_ensure_fission_decision_cols
    @table sysname
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.__sf_add_col @table, N'fd_process_id', N'fd_process_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_proc_instance_id', N'fd_proc_instance_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_fission_item_id', N'fd_fission_item_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_fission_cohort_id', N'fd_fission_cohort_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_target_cohort_id', N'fd_target_cohort_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_verb', N'fd_verb nvarchar(16) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_activity_id', N'fd_activity_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_opinion', N'fd_opinion nvarchar(500) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_generation', N'fd_generation int NULL';
    EXEC dbo.__sf_add_col @table, N'fd_crt_user_id', N'fd_crt_user_id nvarchar(64) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_crt_user_name', N'fd_crt_user_name nvarchar(128) NULL';
    EXEC dbo.__sf_add_col @table, N'fd_crt_time', N'fd_crt_time datetime NULL';
END;
GO

EXEC dbo.__sf_ensure_fission_decision_cols N'sf_fission_decision';
EXEC dbo.__sf_try_index N'sf_fission_decision', N'IX_sf_fd_item', N'fd_fission_item_id', 0;
GO

DECLARE @table sysname;
DECLARE decision_cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    WHERE SCHEMA_NAME(t.schema_id) = N'dbo'
      AND (t.name LIKE N'sf_fission_decision__%' OR t.name LIKE N'sf_fission_decision_hist_%');
OPEN decision_cur;
FETCH NEXT FROM decision_cur INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC dbo.__sf_ensure_fission_decision_cols @table;
    EXEC dbo.__sf_try_index @table, N'IX_sf_fd_item', N'fd_fission_item_id', 0;
    FETCH NEXT FROM decision_cur INTO @table;
END
CLOSE decision_cur;
DEALLOCATE decision_cur;
GO

DROP PROCEDURE IF EXISTS dbo.__sf_ensure_fission_decision_cols;
DROP PROCEDURE IF EXISTS dbo.__sf_ensure_fission_cohort_cols;
DROP PROCEDURE IF EXISTS dbo.__sf_ensure_fission_item_cols;
DROP PROCEDURE IF EXISTS dbo.__sf_try_index;
DROP PROCEDURE IF EXISTS dbo.__sf_add_col;
GO
