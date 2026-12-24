# B-2026-1224-G · 退回轨迹写成 Backward

> 状态：**未修复**（2026-12-24 场景核对；按约定暂不改引擎）  
> 发现场景：`S08-sendback-resend` · `S94-sendback-prev-three`（驳回对照 `S07-reject`）  
> 产品口径：`TransitionTypeEnum.Sendback=4` 表示退回；`Backward=14` 为含返签、退回、撤销的后退集合。`NodeSendBackTask` 调用时传入 `Sendback`

---

## 1. 触发条件

- 当前岗办理人执行退回（SendBack），命令成功。
- 引擎写入 `sf_track` 后退轨迹。
- 读模型或场景按 `ti_tran_type` / 轨迹动词区分退回与驳回。

对照：驳回 `S07` 轨迹动词同为 `backward`。

## 2. 现象

退回成功后，`sf_track.ti_tran_type` 为 **14**（`Backward`），不是 **4**（`Sendback`）。场景 Host `ListTrackVerbs` 输出枚举名小写，轨迹动词为 `backward`，与驳回 `S07` 相同。

场景断言已与现行落库对齐为 `backward`，避免把本缺陷重复报成断言笔误。产品上退回与驳回轨迹仍应可区分。

## 3. 影响

按 `ti_tran_type` 区分退回 / 驳回 / 撤回的读模型会把退回算成笼统后退。场景 tracks 与引擎落库一致，缺陷以本条登记。

## 4. 运行证据

`S08` / `S94` 实际 tracks：`forward, …, backward, …`。`S107` 退回轨 `ti_tran_type=14`，`ti_tran_id=SEND-BACK-UNKNOWN_GUID`。

## 5. 代码落点

`NodeSendBackTask.Execute` 调用 `CreateBackwardActivityTaskTransitionInstance(..., TransitionTypeEnum.Sendback, ...)`。基类 `NodeSendBack.CreateBackwardActivityTaskTransitionInstance` **忽略**该参数，插入时写死 `TransitionTypeEnum.Backward`。

`WfRuntimeManagerReject` 同样写 `Backward`。
