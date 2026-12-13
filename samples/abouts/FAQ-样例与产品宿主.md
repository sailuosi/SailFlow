# FAQ · 样例与产品宿主

> 旁白，不升格为能力基线。

## 为什么不是产品仓 sleveen-admin？

`demos/oa` 环境品牌为 **sleveen-oa**，只吸收 **范式**（登录壳、FormBiz 挂载、菜单分区），不整仓替代产品宿主。  
门户推送、AI、邮件、全量工作台等副作用默认不进样例。

## 业务标识怎么定？

请假 / 合同 / 回款 / ERP 等业务含义可参考常见 OA 形态；**表名、类名、流程 Key 全部自定**。  
ERP 不做「只改审核标志、不启流」，统一走真 FormBiz 审批。

## 迁到真实 Host 时看什么？

1. `doc/sail`：业务接线、审批门面、状态回写专题  
2. NuGet `sailflow.biz` 的 `UseDatabase` / `UseForm` / `UseApprovalBusiness`  
3. 样例只演示，不承诺外层 API 稳定  

## abouts 与正式文档

`samples/abouts/` = 场景走读与对照；契约与专题仍在 `doc/sail/`、`doc/helps/`。  
