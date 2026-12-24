# Agent / 新会话接手卡

> 打开本文件即可在无聊天历史时接手「场景运转测试」工作。细节以同目录其它文档为准。

## 这是什么

仓库根 **`tests/`** 下规划的 **场景运转测试层**（SQLite + 进程内直调引擎 + 一场景一数据包）。  
与同树 **`tests/sailflow.engine.tests`（单测）** 不同；也不是完整 OA 手工点验。

## 已定（勿擅自改）

1. 库：**SQLite 共用一个库文件**；每用例独立 **流程实例 id**；Cleanup **按实例 id 级联删除**（可 `--keep` 跳过删除）。  
2. 调用：**进程内直调**引擎 API。  
3. 三套件：`engine`（表终态）+ `bizhooks`（回写钩子账本；形式不定死）+ `oahost`（OA 宿主委托/超时/同人跳过；net10）。  
4. **一场景一目录数据包**，**不是**一场景一 exe。  
5. 每场景 **一次终态断言**（不默认逐步 Assert）。  
6. 主入口：**CLI / xUnit**；WPF 仅可选壳。  
7. 规格目录：`tests/doc/`（本树）。  
8. 主骨架：**Runner 只编排；Host 包办引擎；Assertor 纯比较；Cleanup 用 forced Delete；进程级单例 Client** → [12-主骨架.md](./12-主骨架.md)。

完整拍板表 → [02-已定决策.md](./02-已定决策.md)

## 当前进度

- **规格已写**（含主骨架专章）。  
- **引擎套件可跑**（`--all` 138 场景）：含 S13 Prepare、S19 综合复杂路由、S31–S115 认领/Leave/生命周期/网关/撤回跳转/驳回四态/串行会签/并行办理/抢办/主办协办/主办协办知会自选/加权票签/加签四型全路径/修订返签/办结终止取消作废后返签/消息·信号·定时·条件捕获/XOR 默认支·复合表达式/定时·条件·信号开始/Script·Service/中间·结束信号·消息 throw/MQ ConsumeMessage·ConsumeSignal、**Q01–Q06 查询读模型**、OA 可配置行为 S94–S115、分支条件与办理人钩子 S116–S131、办理特点缺口 S132–S136 等（另 S01b experimental）。  
- **bizhooks**（H01–H31）；**oahost**（O01–O07，net10）；engine+bizhooks xUnit 场景包装 **169**；oahost 另跑 `sailflow.scenario.oahost.tests`。  
- 引擎缺陷登记：[doc/sail/bugs](../../doc/sail/bugs/README.md)。B-2026-1224-A 至 G 已关闭。  
- 条件/办理人钩子：Host 挂 Prepare、`S120_FILTER` NextStep Filter、`ScenarioDuty` 回调、S128 办理人 Filter。未点名下一岗时仍写入 `NextActivityPerformers` 键（空名单），供 Fixed 等设计期 Resolve；引擎用 `ContainsKey` 决定是否走该出口。
- **阶段 4**：`--tag` / `--parallel` / `validate` / 快照 / WPF / `workbenchHint`。  
- **覆盖面**：[14-场景覆盖面.md](./14-场景覆盖面.md)（下一刀：S14/S26 点验向、边界事件、调度器 cron、S01b 升格；查询第二期见 16）。  
- **查询读模型**：[16-查询与办理页读模型-实施规划.md](./16-查询与办理页读模型-实施规划.md)（Q01–Q06 已落地）。  
- CLI：  
  `dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all`  
  `dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all --tag signforward`  
  `dotnet run --project tests/scenario/sailflow.scenario.cli -- run --suite engine --all --tag query`  
  `dotnet run --project tests/scenario/sailflow.scenario.cli -- validate --all-suites`  
  `dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites`

## 必读顺序

1. [README.md](./README.md)  
2. [02-已定决策.md](./02-已定决策.md)  
3. 写阶段 1 代码前：[12-主骨架.md](./12-主骨架.md)  
4. 做事再读：[03](./03-架构与目录.md) · [04](./04-场景包规范.md) · [05](./05-运转生命周期.md) · [11](./11-scenario字段草案.md)

## 改代码时

- 先改文档再改行为（尤其 02 / 11 / 12）。  
- 场景包放 `tests/scenario/scenarios/{suite}/{id}/`。  
- 探针钩子默认只写内存账本，钩子内不要再查引擎库。  
- AI 验证用 CLI 退出码 + JSON 报告，不要依赖点 WPF。  
- **功能改进后必须** `run --all-suites` 通过再合入（与 [../../doc/README.md#场景测试关联](../../doc/README.md#场景测试关联) 一致）。  
- 竖切 1 只做 S01 + start/approve；不提前铺满全部动词空壳。
