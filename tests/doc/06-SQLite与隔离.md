# 06 · SQLite 与隔离

> 已定：D1 SQLite；D11 **共用一个库 + 按流程实例 id 清理**。  
> 关联：[05-运转生命周期](./05-运转生命周期.md) · 引擎侧钩子自锁专题（`doc/sail/theme`）

---

## 1. 为何用 SQLite

- 无外置服务，本机与 CI 启动成本低。  
- 与引擎文档中已出现的 SQLite 路径/锁问题可同环境暴露（有利于发现自锁类回归）。

---

## 2. v1 库与隔离策略（D11）

### 2.1 一个库文件

```text
tests/scenario/.runs/                 # gitignore（**/.runs/）
  scenario.db                         # 共用库（engine / bizhooks 可同文件或分 suite 各一，见下）
  reports/{runId}.json                # 可选报告目录
```

| 项 | 约定 |
|----|------|
| 库数量 | **默认一个** `scenario.db`（整场景层共用） |
| 建表 | 文件不存在或空库时 Init 建表；已存在则复用，不每次删库重建 |
| `.runs/` | 必须 gitignore；`scenario.db` 不进仓库 |
| 可选拆分 | 若 engine / bizhooks 装配差异大，允许 `engine.db` 与 `bizhooks.db` **各一个**；仍是「套件内共用一库」，不是每用例一库 |

否决（相对早先草案）：**每 run / 每场景一个独立 `.db` 文件**——已改口径，勿再实现。

### 2.2 按流程实例 id 隔离

| 项 | 约定 |
|----|------|
| 用例边界 | 每次场景运转对应**一个（主）流程实例 id**；子流程等从属实例纳入同一清理树 |
| Init | 不换库；装定义（若尚未装入）、写种子人选/变量；**不**为隔离去删整库 |
| 数据产生 | Run 中 `start`（或快照）得到 `processInstanceId`，全程断言与清理以它为根 |
| Cleanup | **按 processInstanceId 级联删除**该实例相关行（PI、节点实例、任务、Track、旁路任务、子流程实例等） |
| `--keep` | 跳过该实例删除；报告写出 `processInstanceId` 与 `dbPath` |

清理必须幂等：实例已不存在视为成功。

### 2.3 级联删除范围（规格要求）

实现须覆盖引擎落库的实例相关表，至少包括（名称以实际表为准）：

- 流程实例  
- 节点实例  
- 任务（含打开/历史若分表则都按实例关联删）  
- 办理轨迹 / 意见等挂在实例或任务上的行  
- 子流程实例及其上述从表（先子后父或按引擎已有删除 API）

**必须调用引擎已有能力**：`ProcessInstanceManager.Delete(processInstanceId, isForced: true)`（见 [12-主骨架.md](./12-主骨架.md) §5.1）。办结实例非 forced 会删失败。禁止各场景手写散落 SQL。

定义数据、假组织种子：默认**保留**在库中供后续用例复用；仅当场景声明 `options.resetDefinitions` 等（后置）再动。

---

## 3. 建表与装配

- 优先复用产品侧「对 SQLite 已支持」的存储初始化路径（`sailflow.data` / 既有 UseXxx），避免场景层手写第二套 DDL。  
- 定义装入与正式「发布版本」语义对齐：场景固定 version，不取未发布草稿冒充。  
- 假组织/用户：可一次写入共用库；按 `userId` 幂等 upsert，避免重复 Init 冲突。

若某条生产 SQL 仅 SQL Server 可跑：

- 场景标 `requires: ["sqlserver"]` 或 `skipReason`；SQLite 套件跳过并在报告记 `skipped`。  
- **禁止**为了让场景绿而悄悄改生产语义。

---

## 4. 连接与钩子（已知风险）

引擎文档已强调：Sync 钩子内再开连接访问引擎库，易与主事务死锁（SQLite busy / locked）。

场景层要求：

1. 探针 Hook **默认只记账本（内存）**，Assert 阶段再读库；避免钩子内二次查引擎库。  
2. 若必须在钩子内读库：使用引擎允许的同事务/`kit` 能力，或标成已知风险场景。  
3. 测试 Host 配置与产品一致的超时/busy 重试时，失败要能在报告中区分「锁」与「断言不符」。

共用一库时尤须注意：**串行跑套件**可大幅降低 SQLite 锁竞争（见 §5）。

---

## 5. 并发

- v1 CLI `--all`：**串行**（共用一库 + SQLite 写锁）。  
- 后置若并行：必须保证各用例 `processInstanceId` 不碰撞，且删除器按实例、不互相 truncate；即便如此 SQLite 写并行仍易 busy，不作为 v1 目标。  
- **禁止** Cleanup 时 `DELETE` 不带实例条件或整表清空（会误伤其它用例/未 keep 的残留）。

---

## 6. 与开发库的关系

- 场景运转**默认不连接**开发用 SQL Server / 业务库。  
- 不在开发库写测试实例。  
- 排查：用 `--keep` 保留实例 id，对 `tests/scenario/.runs/scenario.db` 做 SQL 查询即可。

---

## 7. 修订

| 日期 | 说明 |
|------|------|
| 2026-12-19 | 由「每 run 一文件」改为「共用一库 + 按流程实例 id 删除」 |
