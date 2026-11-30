-- sf_track 办理痕迹补列（批示意见区 P0）
-- 可重复执行：列不存在则添加；注释无则加、有则更新。
-- 分表 sf_track__* 须在模板表同步后按同样列补齐（或重建自模板）。

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.sf_track', N'U') IS NULL
BEGIN
    RAISERROR(N'sf_track 不存在，请先建核心表。', 16, 1);
    RETURN;
END;

/* -------- columns -------- */
IF COL_LENGTH(N'dbo.sf_track', N'ti_msg') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_msg nvarchar(500) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_unit_id') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_unit_id varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_unit_code') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_unit_code varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_unit_name') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_unit_name nvarchar(255) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_sign_pic_url') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_sign_pic_url nvarchar(500) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_task_id') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_task_id varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_verb_id') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_verb_id varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_kind') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_kind varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_group_key') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_group_key varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_group_title') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_group_title nvarchar(255) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_attitude') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_attitude varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_source') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_source varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_reply_to') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_reply_to varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_superseded_by') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_superseded_by varchar(64) NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_auth_ok') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_auth_ok tinyint NULL;
IF COL_LENGTH(N'dbo.sf_track', N'ti_mentions') IS NULL
    ALTER TABLE dbo.sf_track ADD ti_mentions nvarchar(2000) NULL;

UPDATE dbo.sf_track SET ti_kind = N'Transition' WHERE ti_kind IS NULL OR LTRIM(RTRIM(ti_kind)) = N'';

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_sf_ti_pi_group' AND object_id = OBJECT_ID(N'dbo.sf_track'))
    CREATE NONCLUSTERED INDEX IX_sf_ti_pi_group ON dbo.sf_track (ti_proc_instance_id, ti_group_key);
GO

/* -------- MS_Description -------- */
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
    WHERE ep.name = N'MS_Description' AND t.name = N'sf_track' AND SCHEMA_NAME(t.schema_id) = N'dbo')
    EXEC sys.sp_updateextendedproperty
        @name = N'MS_Description', @value = N'办理痕迹：流转连线与批示意见共用',
        @level0type = N'SCHEMA', @level0name = N'dbo',
        @level1type = N'TABLE',  @level1name = N'sf_track';
ELSE
    EXEC sys.sp_addextendedproperty
        @name = N'MS_Description', @value = N'办理痕迹：流转连线与批示意见共用',
        @level0type = N'SCHEMA', @level0name = N'dbo',
        @level1type = N'TABLE',  @level1name = N'sf_track';

EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_msg', N'办理意见与批示正文共用';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_unit_id', N'办理人单位Id';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_unit_code', N'办理人单位编码';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_unit_name', N'办理人单位名称';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_sign_pic_url', N'签名图URL';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_task_id', N'关联办结待办Id';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_verb_id', N'办理动词Id';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_kind', N'痕迹种类 Transition|Opinion';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_group_key', N'批示分组key；有值进批示墙';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_group_title', N'分组标题快照';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_attitude', N'态度短码';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_source', N'来源 User|SystemAuto|…';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_reply_to', N'回复目标轨迹Id';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_superseded_by', N'ShowLatest被盖替Id';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_auth_ok', N'Host鉴权通过标记';
EXEC dbo.__sf_set_col_desc N'sf_track', N'ti_mentions', N'@提及用户快照JSON';

DROP PROCEDURE IF EXISTS dbo.__sf_set_col_desc;
GO
