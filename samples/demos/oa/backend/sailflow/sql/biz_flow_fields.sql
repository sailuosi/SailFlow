-- 业务表流程套件字段：FlowNo / FlowProgress / FlowBizState / FlowStarted（可重复执行）
-- 正式库在实体 InitTables 补列后跑本脚本写 MS_Description；若列尚无则先 ALTER

SET NOCOUNT ON;

DECLARE @tables TABLE (
  tbl sysname NOT NULL,
  flow_no sysname NOT NULL,
  flow_progress sysname NOT NULL,
  flow_biz_state sysname NOT NULL,
  flow_started sysname NOT NULL
);

INSERT INTO @tables (tbl, flow_no, flow_progress, flow_biz_state, flow_started) VALUES
  (N'Sa_CrmDeal', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_CrmReceipt', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpPo', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpPin', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpPr', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpSo', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpSout', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpSr', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpXin', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpXout', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpMove', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpCheck', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpPay', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'Sa_ErpCollect', N'FlowNo', N'FlowProgress', N'FlowBizState', N'FlowStarted'),
  (N'oa_timeoff', N'flow_no', N'flow_progress', N'flow_biz_state', N'flow_started'),
  (N'sf_demo_leave', N'flow_no', N'flow_progress', N'flow_biz_state', N'flow_started'),
  (N'Oa_PermRequest', N'Pr_FlowNo', N'Pr_FlowProgress', N'Pr_FlowBizState', N'Pr_FlowStarted');

DECLARE @tbl sysname, @c1 sysname, @c2 sysname, @c3 sysname, @c4 sysname;
DECLARE t CURSOR LOCAL FAST_FORWARD FOR SELECT tbl, flow_no, flow_progress, flow_biz_state, flow_started FROM @tables;
OPEN t;
FETCH NEXT FROM t INTO @tbl, @c1, @c2, @c3, @c4;
WHILE @@FETCH_STATUS = 0
BEGIN
  IF OBJECT_ID(QUOTENAME(N'dbo') + N'.' + QUOTENAME(@tbl), N'U') IS NOT NULL
  BEGIN
    IF COL_LENGTH(QUOTENAME(N'dbo') + N'.' + QUOTENAME(@tbl), @c1) IS NULL
      EXEC(N'ALTER TABLE dbo.' + QUOTENAME(@tbl) + N' ADD ' + QUOTENAME(@c1) + N' nvarchar(64) NULL');
    IF COL_LENGTH(QUOTENAME(N'dbo') + N'.' + QUOTENAME(@tbl), @c2) IS NULL
      EXEC(N'ALTER TABLE dbo.' + QUOTENAME(@tbl) + N' ADD ' + QUOTENAME(@c2) + N' nvarchar(200) NULL');
    IF COL_LENGTH(QUOTENAME(N'dbo') + N'.' + QUOTENAME(@tbl), @c3) IS NULL
      EXEC(N'ALTER TABLE dbo.' + QUOTENAME(@tbl) + N' ADD ' + QUOTENAME(@c3) + N' int NULL');
    IF COL_LENGTH(QUOTENAME(N'dbo') + N'.' + QUOTENAME(@tbl), @c4) IS NULL
      EXEC(N'ALTER TABLE dbo.' + QUOTENAME(@tbl) + N' ADD ' + QUOTENAME(@c4) + N' int NULL');

    DECLARE @cols TABLE (col sysname, descr nvarchar(200));
    DELETE FROM @cols;
    INSERT INTO @cols VALUES
      (@c1, N'流程编号（启流写入 ProcessCode）'),
      (@c2, N'流程进度文字，如【运行中】部门领导审批'),
      (@c3, N'节点 sf:bizState 业务状态码；不复用 DocStatus'),
      (@c4, N'是否已启动流程：1=已启；0/空=未启');

    DECLARE @col sysname, @descr nvarchar(200);
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT col, descr FROM @cols;
    OPEN c;
    FETCH NEXT FROM c INTO @col, @descr;
    WHILE @@FETCH_STATUS = 0
    BEGIN
      IF COL_LENGTH(QUOTENAME(N'dbo') + N'.' + QUOTENAME(@tbl), @col) IS NOT NULL
      BEGIN
        IF EXISTS (
          SELECT 1 FROM sys.extended_properties ep
          INNER JOIN sys.tables tb ON ep.major_id = tb.object_id
          INNER JOIN sys.schemas s ON tb.schema_id = s.schema_id
          INNER JOIN sys.columns c2 ON c2.object_id = tb.object_id AND c2.column_id = ep.minor_id
          WHERE ep.name = N'MS_Description' AND s.name = N'dbo' AND tb.name = @tbl AND c2.name = @col)
          EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@descr,
            @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@tbl,
            @level2type=N'COLUMN', @level2name=@col;
        ELSE
          EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@descr,
            @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=@tbl,
            @level2type=N'COLUMN', @level2name=@col;
      END
      FETCH NEXT FROM c INTO @col, @descr;
    END
    CLOSE c; DEALLOCATE c;
  END
  FETCH NEXT FROM t INTO @tbl, @c1, @c2, @c3, @c4;
END
CLOSE t; DEALLOCATE t;
GO
