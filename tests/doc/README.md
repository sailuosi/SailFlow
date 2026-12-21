# sailflow · 场景运转测试（tests/doc）

> 状态：**阶段 0–4 完成**（engine 85 / bizhooks 10 + xUnit 95 + CLI 增强 + WPF 壳；2026-12-21 加签四型全路径 C01/S03/S10/S18；办结/终止/取消/作废均可返签，S54/S49/S42/S48 覆盖各终态；此前含跳转全路径 S46、并行主办协办 S82、抢办 S80/S81、并行办理 S79、加权票签 S77/S78、S4/S17、信号·定时·条件捕获、条件/信号开始、startByTimer、Script/Service、XOR 复合表达式、中间·结束信号·消息 throw、MQ ConsumeMessage·ConsumeSignal、Notifier Completed/Cancelled/Entrusted、Consult 钩子、Q01–Q06 查询读模型）  
> 位置：仓库根 `tests/`（与同树下的 [`sailflow.engine.tests`](../sailflow.engine.tests/) 单元层 **勿混**）  
> 用途：可重复、可一键、可断言表状态 / 钩子调用的**场景运转层**规范；供人与 Agent 独立开聊时仍能完整接手。

---

## 0. 给新会话 / Agent 的最短路径

1. **先读本文** → 再读 [02-已定决策.md](./02-已定决策.md)（不可擅改的拍板项）。  
2. 实现阶段 1 / 主骨架前必读：[12-主骨架.md](./12-主骨架.md)（职责、时序、竖切）。  
3. 实现或扩场景前读：[03-架构与目录.md](./03-架构与目录.md) · [04-场景包规范.md](./04-场景包规范.md) · [05-运转生命周期.md](./05-运转生命周期.md)。  
4. 业务钩子层再读 [07-断言与钩子探针.md](./07-断言与钩子探针.md)。  
5. 字段真源：[11-scenario字段草案.md](./11-scenario字段草案.md)。  
6. **未写进「已定决策」/主骨架拍板的细节可商榷；已定项改口径须先改本文档再改代码。**

一句话目标：

> 用 **共用 SQLite（按流程实例 id 隔离清理）+ 进程内直调引擎**，以 **一场景一数据包（非一场景一 exe）** 驱动 Init → Run → 终态 Assert → Cleanup；共用 Runner，CLI/`dotnet test` 给 AI 与 CI，可选 WPF 只做人工壳。

---

## 1. 文档索引

| 文档 | 内容 |
|------|------|
| [01-目标与边界.md](./01-目标与边界.md) | 痛点、要解决什么、明确不做 |
| [02-已定决策.md](./02-已定决策.md) | 讨论拍板清单（SQLite、直调、双套件、场景粒度等） |
| [03-架构与目录.md](./03-架构与目录.md) | core / engine / bizhooks / CLI / 可选 WPF；与单元测试划界 |
| [04-场景包规范.md](./04-场景包规范.md) | 一场景一目录、资源布局、命名 |
| [05-运转生命周期.md](./05-运转生命周期.md) | Init / Run / Assert / Cleanup；auto 与 manual |
| [06-SQLite与隔离.md](./06-SQLite与隔离.md) | 共用一库、按流程实例 id 清理、建表与锁注意 |
| [07-断言与钩子探针.md](./07-断言与钩子探针.md) | 引擎表断言；业务层钩子账本 |
| [08-入口形态与AI操作.md](./08-入口形态与AI操作.md) | CLI、xUnit、WPF；AI/CI 怎么跑 |
| [09-与现有能力对照.md](./09-与现有能力对照.md) | 单测、专题点验、调试工作台、勿替代关系 |
| [13-调试工作台互操作.md](./13-调试工作台互操作.md) | `--keep` / snapshot / workbenchHint |
| [14-场景覆盖面.md](./14-场景覆盖面.md) | 办理动词 / Leave / 拓扑 / 专题 S1–S30 / 查询读模型 覆盖矩阵与缺口 |
| [16-查询与办理页读模型-实施规划.md](./16-查询与办理页读模型-实施规划.md) | 待办/已办 Inbox、办理页 Next/Previous 只读查询（Q01–Q06 已落地） |
| [10-落地分期.md](./10-落地分期.md) | 第一刀到可扩展的分期 |
| [11-scenario字段草案.md](./11-scenario字段草案.md) | `scenario.json` 字段级草案（实现真源） |
| [12-主骨架.md](./12-主骨架.md) | **实施专章**：职责矩阵、调用时序、引擎接法、竖切顺序 |

---

## 2. 与仓库其它文档的关系

| 区域 | 关系 |
|------|------|
| [`doc/README`](../../doc/README.md#场景测试关联) | **总关联入口**：`doc` ↔ `tests` 职责与全量场景门禁 |
| `doc/sail/` | 引擎/OA **产品与实现规范**；场景断言应对齐其语义，本树不另造动词口径 |
| `doc/sail/theme/专题测试.md` | 真人点验归档（S1–S30）；场景套件优先把其中高价值场景**脚本化** |
| `doc/sail/OA/专题-调试工作台.md` | 人连办 UX；本套件失败时可 `--keep` 留库，**不**把调试枢纽当回归主通路 |
| [`../sailflow.engine.tests`](../sailflow.engine.tests/) | 单元/局部契约；本套件是**中间场景层**，互补不替代 |
| `samples/demos/*` | 可运行宿主样例；业务钩子层可借鉴接线面，**不**要求仿完整 OA 页面 |
| 仓库根 [README](../../README.md) | 产品总览 + Logo；含场景测试门禁命令 |

**门禁（与 `doc` / 根 README 一致）：** 功能改进合并前须：

```bash
dotnet run --project tests/scenario/sailflow.scenario.cli -- run --all-suites
```

---

## 3. 代码落点

```text
tests/
├── doc/                              # 本规格（跨测试项目）
└── scenario/                         # 场景运转独立项目
    ├── sailflow.scenario.core/
    ├── sailflow.scenario.engine/
    ├── sailflow.scenario.bizhooks/
    ├── sailflow.scenario.cli/
    ├── sailflow.scenario.tests/
    ├── sailflow.scenario.wpf/        # 可选人工壳
    ├── scenarios/                    # 一场景一目录
    └── .runs/                        # 共用 SQLite（gitignore）
```

详情见 [../scenario/README.md](../scenario/README.md)。

---

## 4. 变更约定

- 改已定决策：先改 [02](./02-已定决策.md) 与本 README 状态行，再改实现。  
- 改主骨架职责/时序：先改 [12](./12-主骨架.md)，并同步 [03](./03-架构与目录.md) / [05](./05-运转生命周期.md) 若冲突。  
- 改场景字段：先改 [11](./11-scenario字段草案.md)，并在本 README「状态」旁注修订日期。  
- **改引擎/动词/插槽/表终态/钩子等功能后：必须 `run --all-suites` 通过**，再合入。  
- 本目录文档使用中文；标识符、文件名、JSON 字段名保持英文。
