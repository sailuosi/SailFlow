# 规划：Sailflow 接线层 common / dialect 目录隔离

> 状态：目录约定已定稿；bidaibuddy / sleveen-admin 均已按此落地（2026-12-02）  
> 日期：2026-12-02  
> 目的：在**不抽独立 NuGet/npm、不改 C# 命名空间**的前提下，约定接线层一级 `common`/`dialect`，二级后端 core + manager/design/runtime、前端设计器·办理·三类 views，便于多 admin 回灌与接入。  
> 关联：[最佳实践-宿主能力包UseXxx.md](./最佳实践-宿主能力包UseXxx.md) · [架构设计-项目依赖与分层.md](./架构设计-项目依赖与分层.md) · [theme/专题-主键与设计键发号契约.md](./theme/专题-主键与设计键发号契约.md) · [目录-扩展插件.md](./目录-扩展插件.md)  
> 落地示例：sleveen-admin `backend/sailflow/src/{common,dialect}` · bidaibuddy `api10/sailflow/src/{common,dialect}`

---

## 0. 与引擎边界

| 侧 | 职责 |
|----|------|
| **本仓 sailflow（pure/ext/biz）** | 引擎能力、UseXxx 管道、发号契约；**不**承载 admin 组织表 / 门户通道 |
| **admin 仓接线层** | 目录隔离的 `common` + `dialect`；`AddSailflowHost` 组装引擎 + 本方言 |

本文**不改引擎内核**。`UseXxx` 挂载仍遵 [最佳实践-宿主能力包UseXxx.md](./最佳实践-宿主能力包UseXxx.md)。

---

## 1. 一句话

1. **`common/`** = 多 admin 可同步的产品面（含产品表主键策略、等效规约、办理/设计/管理能力）。
2. **`dialect/`** = 关乎**业务设计、换 admin 大概率不同** 的接线（组织主数据、身份桥、组合根、门户通道、选人 SQL）。
3. 二级：后端 **`core`（引擎方面）** + manager / design / runtime；前端 components 分 designer / handle，views 分 mine / design / manager。

---

## 2. 决策摘要（D1～D11）

| # | 项 | 结论 |
|---|----|------|
| D1 | 一级隔离 | 仅目录：`common` + `dialect`（不拆仓、不发包） |
| D2 | 产品主干 | 功能更全侧回灌进 **common** |
| D3 | 主键 | 产品表 `Guid?` + `Tag=sail.id` 进 **common**；与引擎 [发号契约](./theme/专题-主键与设计键发号契约.md) 边界：引擎 Entity 可为 `string`，接线层产品表锁定 Guid |
| D4 | Assignee/Resource | 含组织 SQL 的实现过渡整包进 **dialect** |
| D5 | 命名空间 | **不动**（物理搬家即可；常见仍为 `SleveenAdmin.Sailflow.*`） |
| D6～D8 | 后端二级 | `core` = 引擎接线/Operations/Hook/Job；组合根与组织 SQL 在 dialect |
| D9 | dialect 判定 | 仅业务设计必异项；等效规约禁止 dialect 双轨 |
| D10 | runtime | 运行时 **门面**；引擎实现进 `core` |
| D11 | 菜单 Component | 出具新旧对照清单，人工改挂 |

---

## 3. 推荐目录形态

```text
{admin}/sailflow/src/          # 例：backend/sailflow/src 或 api10/sailflow/src
├── common/
│   ├── core/                  # SailCash、Operations、Hooks、Timeout、Jobs…
│   ├── manager/ · design/ · runtime/ · shared/
└── dialect/
    ├── Hosting/               # AddSailflowHost
    ├── HostOrg/ · Auth/ · Compat/
    ├── Assignee/ · Resource/
    └── Integration/           # 门户等

{admin}/widgets/sailflow/      # 例：web/... 或 pcweb/...
├── common/
│   ├── components/{designer,handle,shared}/
│   ├── views/{mine,design,manager}/
│   └── install.ts · api/ · bpmn/ …
└── dialect/adapters/          # hostUsers · currentUser
```

依赖（禁止反向）：

```text
dialect → common → sailflow.biz
Startup / Program → dialect/Hosting.AddSailflowHost
  └─ 内部：UseXxx（引擎）+ dialect 组织/身份
```

---

## 4. common / dialect 口诀

| 进 common | 进 dialect |
|-----------|------------|
| 主键 / Entity；core 引擎实现；runtime 门面；manager/design 产品 API | 组织人事表、单位树、Claim、密码校验落点 |
| 等效规约的同一种实现 | `AddSailflowHost`、DbPosition、门户通道、选人 SQL |
| 「换个 admin 仍应一样」 | 「换个 admin 业务设计上多半会变」 |

`common/` 内禁止散落具体组织/用户表名与 Auth 实现细节；表名只允许出现在 `dialect/`。

---

## 5. 新 admin 接入（只改 dialect + 壳）

1. 身份键（常见 Account）
2. 组织双树 + HostOrg / Assignee / Resource SQL
3. 密码二次确认
4. `AddSailflowHost`：DbPosition、Schema、Jobs（挂载方式见 UseXxx 最佳实践）
5. 门户通道（若有）
6. 前端 `dialect/adapters`
7. **直接使用 common 主键规约**，禁止 dialect 再定义一套 Id
8. 菜单 Component 对照清单人工改挂

推广时：`common/` 从权威源单向同步；差异应只出现在 `dialect/`。

---

## 6. 与本仓文档关系

| 文档 | 关系 |
|------|------|
| [最佳实践-宿主能力包UseXxx.md](./最佳实践-宿主能力包UseXxx.md) | dialect/Hosting 内如何链式 `UseXxx` |
| [theme/专题-主键与设计键发号契约.md](./theme/专题-主键与设计键发号契约.md) | 引擎发号；common Entity 的 `sail.id` 对齐方式 |
| [架构设计-项目依赖与分层.md](./架构设计-项目依赖与分层.md) | pure/ext/biz 分层；接线层在 admin，不进 pure |
| [目录-扩展插件.md](./目录-扩展插件.md) | 插件落点索引 |

完整规划与菜单清单见 bidaibuddy / sleveen-admin 的 `doc/…/规划-common与dialect目录隔离.md`。

返回 [doc/sail README](./README.md)。
