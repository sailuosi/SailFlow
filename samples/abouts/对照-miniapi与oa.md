# 对照 · miniapi vs oa

> 旁白。布局指南：[指南-样例工程布局.md](../../doc/helps/指南-样例工程布局.md)

| 维度 | miniapi | oa |
|------|---------|-----|
| 目标 | 最短路径：定义 → 发起 → 待办 → 办理 | 薄 Admin 壳 + 多业务 FormBiz |
| 登录/菜单 | 无（或极简） | 有演示用户与三分区菜单 |
| 业务 | 通用发起 / fixture | 请假、CRM、ERP 自定表与 FormCode |
| 启流形态 | API 直接 Start | 创建即启流 **或** 草稿再提交 |
| 设计器 | `shared/designer-core` + 本 demo 壳 | 同左；预置业务定义列表 |
| 非目标 | 完整 OA UI | 门户/AI/商城；不照搬源仓表名 |

先跑 miniapi 理解引擎面，再跑 oa 看业务落单与状态回写。  
