# B-2026-1224-G · 退回轨迹写成 Backward

> 状态：**已关闭**（2026-12-24；钉住场景 S08 / S94 已转绿；S45 补 tracks=`withdrawed`）  
> 发现场景：`S08-sendback-resend` · `S94-sendback-prev-three`（驳回对照 `S07-reject`）  
> 产品口径：`TransitionTypeEnum.Sendback=4` 表示退回；`Backward=14` 为含返签、退回、撤销的后退集合。`NodeSendBackTask` 调用时传入 `Sendback`

---

## 1. 触发条件

- 当前岗办理人执行退回（SendBack），命令成功。
- 同一普通任务后退路径也服务撤回（Withdraw）：已办人撤回成功后同样写 `sf_track`。
- 引擎写入后退轨迹。
- 读模型或场景按 `ti_tran_type` / 轨迹动词区分退回、撤回与驳回。

对照：驳回 `S07` 轨迹动词同为 `backward`。会签 `NodeSendBackMIP*` 走 `InsertTransitionInstance(..., transitionType)`，已能写入调用方传入的类型。

## 2. 现象

退回成功后，`sf_track.ti_tran_type` 为 **14**（`Backward`），不是 **4**（`Sendback`）。场景 Host `ListTrackVerbs` 输出枚举名小写，轨迹动词为 `backward`，与驳回 `S07` 相同。

撤回走同一 `NodeSendBackTask` 普通任务路径时，轨迹同样是 **14**（`Backward`），不是 **2**（`Withdrawed`）。`S45` 现行不断言 tracks。

场景断言已与现行落库对齐为 `backward`，避免把本缺陷重复报成断言笔误。产品上退回与驳回轨迹仍应可区分。

## 3. 影响

按 `ti_tran_type` 区分退回 / 驳回 / 撤回的读模型会把退回算成笼统后退。场景 tracks 与引擎落库一致，缺陷以本条登记。

## 4. 运行证据

`S08` / `S94` 实际 tracks：`forward, …, backward, …`。`S107` 退回轨 `ti_tran_type=14`，`ti_tran_id=SEND-BACK-UNKNOWN_GUID`。

## 5. 代码落点

`NodeSendBackTask.Execute` 调用 `CreateBackwardActivityTaskTransitionInstance(..., TransitionTypeEnum.Sendback, ...)`。基类 `NodeSendBack.CreateBackwardActivityTaskTransitionInstance` **忽略**该参数，插入时写死 `TransitionTypeEnum.Backward`。撤回也走 `NodeSendBackTask`，调用时仍传入 `Sendback`，落库同样被写成 `Backward`。

`WfRuntimeManagerReject` 经 `NodeMediatorBackward` 写 `Backward`，驳回落库与产品一致。会签后退子类把 `transitionType` 交给 `InsertTransitionInstance`，不经过上述写死插入。

## 6. 关闭结论

普通任务退回轨迹写 `Sendback=4`，撤回写 `Withdrawed=2`。`S08` / `S94` tracks 为 `sendback`；`S45` tracks 为 `withdrawed`；驳回 `S07` 仍为 `backward`。
