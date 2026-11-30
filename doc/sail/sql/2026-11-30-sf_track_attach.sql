-- 批示/痕迹附件旁表（P2）
-- 可重复执行：表不存在则建；注释无则加、有则更新。

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.sf_track_attach', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.sf_track_attach
    (
        ta_id               varchar(64)   NOT NULL,
        ta_track_id         varchar(64)   NOT NULL,
        ta_proc_instance_id varchar(64)   NULL,
        ta_file_id          varchar(64)   NULL,
        ta_file_name        nvarchar(255) NULL,
        ta_url              nvarchar(500) NULL,
        ta_size_kb          int           NULL,
        ta_created_user_id  varchar(64)   NULL,
        ta_created_user_name nvarchar(64) NULL,
        ta_created_dt       datetime2(0)  NULL,
        CONSTRAINT PK_sf_track_attach PRIMARY KEY (ta_id)
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_sf_ta_track' AND object_id = OBJECT_ID(N'dbo.sf_track_attach'))
    CREATE NONCLUSTERED INDEX IX_sf_ta_track ON dbo.sf_track_attach (ta_track_id);

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_sf_ta_pi' AND object_id = OBJECT_ID(N'dbo.sf_track_attach'))
    CREATE NONCLUSTERED INDEX IX_sf_ta_pi ON dbo.sf_track_attach (ta_proc_instance_id);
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

IF EXISTS (
    SELECT 1 FROM sys.extended_properties ep
    INNER JOIN sys.tables t ON ep.major_id = t.object_id AND ep.minor_id = 0
    WHERE ep.name = N'MS_Description' AND t.name = N'sf_track_attach' AND SCHEMA_NAME(t.schema_id) = N'dbo')
    EXEC sys.sp_updateextendedproperty
        @name = N'MS_Description', @value = N'批示/痕迹附件旁表：挂在 sf_track.ti_id',
        @level0type = N'SCHEMA', @level0name = N'dbo',
        @level1type = N'TABLE',  @level1name = N'sf_track_attach';
ELSE
    EXEC sys.sp_addextendedproperty
        @name = N'MS_Description', @value = N'批示/痕迹附件旁表：挂在 sf_track.ti_id',
        @level0type = N'SCHEMA', @level0name = N'dbo',
        @level1type = N'TABLE',  @level1name = N'sf_track_attach';

EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_id', N'附件行主键';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_track_id', N'关联轨迹Id（sf_track.ti_id）';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_proc_instance_id', N'流程实例Id冗余';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_file_id', N'宿主文件Id';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_file_name', N'原始文件名';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_url', N'公开访问URL';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_size_kb', N'文件大小KB';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_created_user_id', N'上传人Id';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_created_user_name', N'上传人姓名';
EXEC dbo.__sf_set_col_desc N'sf_track_attach', N'ta_created_dt', N'上传时间';

DROP PROCEDURE IF EXISTS dbo.__sf_set_col_desc;
GO
