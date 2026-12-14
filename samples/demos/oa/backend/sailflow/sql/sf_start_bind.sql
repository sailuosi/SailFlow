-- sf_start_bind：业务发起绑定表注释（MS_Description）；可重复执行
-- 新库由 SailHostSchemaInitializer 按实体建表后再跑本脚本补注释

IF OBJECT_ID(N'dbo.sf_start_bind', N'U') IS NULL
BEGIN
  RAISERROR(N'sf_start_bind 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @table sysname = N'sf_start_bind';
DECLARE @props TABLE (col sysname NULL, descr nvarchar(500) NOT NULL);
INSERT INTO @props (col, descr) VALUES
  (NULL, N'业务侧发起绑定：业务键到可启动流程的连线配置；不驱动门户发起大厅'),
  (N'id', N'主键'),
  (N'biz_key', N'业务键（FormCode/BizChannel，如 CrmDeal、TimeOff）'),
  (N'process_key', N'流程键 ProcessCode（稳定）；启流时解析到启用定义的 ProcessId+Version'),
  (N'sort_no', N'排序号，升序；越小越优先（列表默认选中）'),
  (N'org_id', N'组织外键；空字符串表示不限组织（公共边）'),
  (N'match_query', N'动态匹配条件，URL 查询串形态 a=1&b=2；空表示无条件'),
  (N'alias', N'流程别名（业务启动组件单选标签；空则用流程名称）'),
  (N'enabled', N'是否启用：1=启用；0=停用'),
  (N'default_start_params', N'默认启动参数，URL 查询串；并入 StartProcess Conditions'),
  (N'tip', N'短提示（启动组件当前选中边旁展示）'),
  (N'description', N'说明（启动组件说明区，可折叠）'),
  (N'remark', N'备注'),
  (N'updated_at', N'更新时间');

DECLARE @col sysname, @descr nvarchar(500);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT col, descr FROM @props;
OPEN c;
FETCH NEXT FROM c INTO @col, @descr;
WHILE @@FETCH_STATUS = 0
BEGIN
  IF @col IS NULL
  BEGIN
    IF EXISTS (
      SELECT 1 FROM sys.extended_properties ep
      INNER JOIN sys.tables t ON ep.major_id = t.object_id
      INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
      WHERE ep.minor_id = 0 AND ep.name = N'MS_Description' AND s.name = @schema AND t.name = @table)
      EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@descr,
        @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table;
    ELSE
      EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@descr,
        @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table;
  END
  ELSE IF COL_LENGTH(QUOTENAME(@schema) + '.' + QUOTENAME(@table), @col) IS NOT NULL
  BEGIN
    IF EXISTS (
      SELECT 1 FROM sys.extended_properties ep
      INNER JOIN sys.tables t ON ep.major_id = t.object_id
      INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
      INNER JOIN sys.columns c2 ON c2.object_id = t.object_id AND c2.column_id = ep.minor_id
      WHERE ep.name = N'MS_Description' AND s.name = @schema AND t.name = @table AND c2.name = @col)
      EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@descr,
        @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table,
        @level2type=N'COLUMN', @level2name=@col;
    ELSE
      EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@descr,
        @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table,
        @level2type=N'COLUMN', @level2name=@col;
  END
  FETCH NEXT FROM c INTO @col, @descr;
END
CLOSE c; DEALLOCATE c;
GO

-- 查询常用索引（可重复）
IF NOT EXISTS (
  SELECT 1 FROM sys.indexes WHERE name = N'IX_sf_start_bind_biz_org' AND object_id = OBJECT_ID(N'dbo.sf_start_bind'))
  CREATE INDEX IX_sf_start_bind_biz_org ON dbo.sf_start_bind (biz_key, org_id, enabled, sort_no);
GO
