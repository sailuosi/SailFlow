-- sf_track 办理接收人快照补列（轨迹时光机 P3）
-- 可重复执行：列不存在则添加；注释无则加、有则更新。
-- 分表 sf_track__* 随模板补列。

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.sf_track', N'U') IS NULL
BEGIN
    RAISERROR(N'sf_track 不存在，请先建核心表。', 16, 1);
    RETURN;
END;

IF COL_LENGTH(N'dbo.sf_track', N'ti_targets') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_targets nvarchar(2000) NULL;

DECLARE @table sysname;
DECLARE shard_cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.name
    FROM sys.tables t
    WHERE t.name LIKE N'sf_track__%' AND SCHEMA_NAME(t.schema_id) = N'dbo';
OPEN shard_cur;
FETCH NEXT FROM shard_cur INTO @table;
WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @sql nvarchar(500) = N'IF COL_LENGTH(N''dbo.' + @table + N''', N''ti_targets'') IS NULL ALTER TABLE dbo.' + QUOTENAME(@table) + N' ADD ti_targets nvarchar(2000) NULL;';
    EXEC sys.sp_executesql @sql;
    FETCH NEXT FROM shard_cur INTO @table;
END
CLOSE shard_cur;
DEALLOCATE shard_cur;
GO

CREATE OR ALTER PROCEDURE dbo.__sf_set_col_desc
    @table sysname,
    @column sysname,
    @desc nvarchar(500)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (
        SELECT 1
        FROM sys.columns c
        INNER JOIN sys.tables t ON c.object_id = t.object_id
        WHERE t.name = @table AND SCHEMA_NAME(t.schema_id) = N'dbo' AND c.name = @column)
        RETURN;

    IF EXISTS (
        SELECT 1
        FROM sys.extended_properties ep
        INNER JOIN sys.columns c ON ep.major_id = c.object_id AND ep.minor_id = c.column_id
        INNER JOIN sys.tables t ON c.object_id = t.object_id
        WHERE ep.name = N'MS_Description'
          AND t.name = @table AND SCHEMA_NAME(t.schema_id) = N'dbo' AND c.name = @column)
        EXEC sys.sp_updateextendedproperty
            @name = N'MS_Description', @value = @desc,
            @level0type = N'SCHEMA', @level0name = N'dbo',
            @level1type = N'TABLE',  @level1name = @table,
            @level2type = N'COLUMN', @level2name = @column;
    ELSE
        EXEC sys.sp_addextendedproperty
            @name = N'MS_Description', @value = @desc,
            @level0type = N'SCHEMA', @level0name = N'dbo',
            @level1type = N'TABLE',  @level1name = @table,
            @level2type = N'COLUMN', @level2name = @column;
END;
GO

EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_targets', N'办理接收人快照JSON';

DROP PROCEDURE IF EXISTS dbo.__sf_set_col_desc;
GO
