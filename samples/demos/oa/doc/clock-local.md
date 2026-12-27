# OA 本地时钟与存量时间平移

sleveen-oa 宿主挂了 `UseLocalClock()`，流程运转时间按 `DateTime.Now` 写入。引擎默认仍是 UTC。

旧库里的运转时间是 UTC 钟点。切到本地时钟后，需要手工把这些列加 8 小时，否则待办页仍会早 8 小时。

## 手工步骤

1. 停止 OA API。
2. 备份 `backend/core/SleveenAdmin.Web.Api/App_Data/sailflow.sqlite`。
3. 对这份库执行 [`../backend/scripts/shift-sail-utc-to-cst.sql`](../backend/scripts/shift-sail-utc-to-cst.sql)。
4. 脚本会建标记表 `sf_clock_local_shift`。再次执行不会重复加 8 小时。
5. 启动 API，打开「我的待办」，核对发起时间和停留时长与本机时间一致。

不要在请求路径或启动时自动跑这份脚本。`/dev/dbinit.html` 也不代跑这次平移。

## 不平移的列

- 引擎日志、`wf_log_*`
- AI 配置表 `sf_act_config`、`sf_model_provider`
- 委托窗 `sf_surrogate.start_at` / `end_at`（界面按本地时间提交）
- 主库 `Sys*` 的 `DateTime.Now` 字段
