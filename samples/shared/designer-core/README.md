# designer-core（各 demo 共用）

可跨 demo 复用的 **BPMN 设计器核心**：`vue-bpmn` 画布 + `designer` 引擎类型 + `bpmn` 描述符/工具。

| 含 | 不含 |
|----|------|
| `vue-bpmn/` 画布 | 产品全屏页 `SailDesigner*Page` / Dialog 壳 |
| `designer/` · `openSailConfig` | 宿主业务 API 实现（demo 用 `api/` stub） |
| `bpmn/` descriptors · loadSave · events | dialect 组织适配、产品菜单壳 |
| `components/designer` 节点/连线配置弹窗 | 完整办理条 / 运维页 |

## 上游

精选拷贝自 `sleveen-admin/web/src/widgets/sailflow/common/` 的：

- `vue-bpmn/`
- `designer/`
- `bpmn/{descriptors,utils,nodeConfig,transitionConfig,elementConfig,ui}` 及少量辅助 ts

同步：从产品仓覆盖上述目录后，核对本目录无 `@/utils`、`@sail/api`、登录态硬依赖。产品侧 Sail 配置弹窗（含选人/表单选择）仍留在产品 `components/designer`；demo 页面壳可只用 `BpmnModeler` 完成拓扑编辑与 XML 读写。

## 引用

各 demo 的 Vite：

```ts
resolve: {
  alias: {
    '@sailflow/designer-core': path.resolve(__dirname, '../../../shared/designer-core'),
    '@vue-bpmn/core': path.resolve(__dirname, '../../../shared/designer-core/vue-bpmn/core'),
    '@vue-bpmn/vue': path.resolve(__dirname, '../../../shared/designer-core/vue-bpmn/vue'),
  }
}
```

```ts
import { BpmnModeler, EMPTY_BPMN_XML } from '@sailflow/designer-core';
```
