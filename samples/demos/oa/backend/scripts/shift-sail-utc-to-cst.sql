-- 将 OA sail 库中按 UTC 写入的运转时间平移到东八区本地时间。
-- 仅手工执行。执行前备份 App_Data/sailflow.sqlite。
-- 可重复执行：已写入标记表 sf_clock_local_shift 则跳过。
-- 不平移：日志表、AI 表、委托窗 start_at/end_at（界面按本地墙钟提交）。

CREATE TABLE IF NOT EXISTS sf_clock_local_shift (
    id INTEGER PRIMARY KEY,
    shifted_at TEXT NOT NULL,
    hours INTEGER NOT NULL
);

-- 已平移则不再改数据。
-- sqlite3 执行时若标记已存在，后续 UPDATE 仍会跑；请先检查：
-- SELECT * FROM sf_clock_local_shift;

UPDATE sf_task SET
    tk_read_at = CASE WHEN tk_read_at IS NULL THEN NULL ELSE datetime(tk_read_at, '+8 hours') END,
    tk_crt_time = CASE WHEN tk_crt_time IS NULL THEN NULL ELSE datetime(tk_crt_time, '+8 hours') END,
    tk_send_at = CASE WHEN tk_send_at IS NULL THEN NULL ELSE datetime(tk_send_at, '+8 hours') END,
    tk_got_at = CASE WHEN tk_got_at IS NULL THEN NULL ELSE datetime(tk_got_at, '+8 hours') END,
    tk_active_at = CASE WHEN tk_active_at IS NULL THEN NULL ELSE datetime(tk_active_at, '+8 hours') END,
    tk_due_at = CASE WHEN tk_due_at IS NULL THEN NULL ELSE datetime(tk_due_at, '+8 hours') END,
    tk_upd_time = CASE WHEN tk_upd_time IS NULL THEN NULL ELSE datetime(tk_upd_time, '+8 hours') END,
    tk_completed_at = CASE WHEN tk_completed_at IS NULL THEN NULL ELSE datetime(tk_completed_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_proc_instance SET
    pi_dueat = CASE WHEN pi_dueat IS NULL THEN NULL ELSE datetime(pi_dueat, '+8 hours') END,
    pi_doneat = CASE WHEN pi_doneat IS NULL THEN NULL ELSE datetime(pi_doneat, '+8 hours') END,
    pi_crt_time = CASE WHEN pi_crt_time IS NULL THEN NULL ELSE datetime(pi_crt_time, '+8 hours') END,
    pi_upd_time = CASE WHEN pi_upd_time IS NULL THEN NULL ELSE datetime(pi_upd_time, '+8 hours') END,
    pi_end_time = CASE WHEN pi_end_time IS NULL THEN NULL ELSE datetime(pi_end_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_act_instance SET
    ai_dueat = CASE WHEN ai_dueat IS NULL THEN NULL ELSE datetime(ai_dueat, '+8 hours') END,
    ai_job_doneat = CASE WHEN ai_job_doneat IS NULL THEN NULL ELSE datetime(ai_job_doneat, '+8 hours') END,
    ai_crt_time = CASE WHEN ai_crt_time IS NULL THEN NULL ELSE datetime(ai_crt_time, '+8 hours') END,
    ai_upd_time = CASE WHEN ai_upd_time IS NULL THEN NULL ELSE datetime(ai_upd_time, '+8 hours') END,
    ai_end_time = CASE WHEN ai_end_time IS NULL THEN NULL ELSE datetime(ai_end_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_track SET
    ti_crt_time = CASE WHEN ti_crt_time IS NULL THEN NULL ELSE datetime(ti_crt_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_proc_variable SET
    pv_upd_time = CASE WHEN pv_upd_time IS NULL THEN NULL ELSE datetime(pv_upd_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_variable SET
    v_crt_time = CASE WHEN v_crt_time IS NULL THEN NULL ELSE datetime(v_crt_time, '+8 hours') END,
    v_upd_time = CASE WHEN v_upd_time IS NULL THEN NULL ELSE datetime(v_upd_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_hook_outbox SET
    ho_nxt_retry_at = CASE WHEN ho_nxt_retry_at IS NULL THEN NULL ELSE datetime(ho_nxt_retry_at, '+8 hours') END,
    ho_crt_time = CASE WHEN ho_crt_time IS NULL THEN NULL ELSE datetime(ho_crt_time, '+8 hours') END,
    ho_upd_time = CASE WHEN ho_upd_time IS NULL THEN NULL ELSE datetime(ho_upd_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_job_detail SET
    jb_crt_time = CASE WHEN jb_crt_time IS NULL THEN NULL ELSE datetime(jb_crt_time, '+8 hours') END,
    jb_upd_time = CASE WHEN jb_upd_time IS NULL THEN NULL ELSE datetime(jb_upd_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_job_log SET
    jl_crt_time = CASE WHEN jl_crt_time IS NULL THEN NULL ELSE datetime(jl_crt_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_process SET
    p_crt_time = CASE WHEN p_crt_time IS NULL THEN NULL ELSE datetime(p_crt_time, '+8 hours') END,
    p_upd_time = CASE WHEN p_upd_time IS NULL THEN NULL ELSE datetime(p_upd_time, '+8 hours') END,
    p_delete_time = CASE WHEN p_delete_time IS NULL THEN NULL ELSE datetime(p_delete_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_rule_set SET
    rs_crt_time = CASE WHEN rs_crt_time IS NULL THEN NULL ELSE datetime(rs_crt_time, '+8 hours') END,
    rs_upd_time = CASE WHEN rs_upd_time IS NULL THEN NULL ELSE datetime(rs_upd_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_form SET
    ff_crt_time = CASE WHEN ff_crt_time IS NULL THEN NULL ELSE datetime(ff_crt_time, '+8 hours') END,
    ff_upd_time = CASE WHEN ff_upd_time IS NULL THEN NULL ELSE datetime(ff_upd_time, '+8 hours') END,
    ff_delete_time = CASE WHEN ff_delete_time IS NULL THEN NULL ELSE datetime(ff_delete_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_process_category SET
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END,
    delete_time = CASE WHEN delete_time IS NULL THEN NULL ELSE datetime(delete_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_process_meta SET
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_published_release SET
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_process_alert_log SET
    fired_at = CASE WHEN fired_at IS NULL THEN NULL ELSE datetime(fired_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_surrogate SET
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END,
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_proc_copyto SET
    ct_crt_time = CASE WHEN ct_crt_time IS NULL THEN NULL ELSE datetime(ct_crt_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_copyto_read SET
    read_time = CASE WHEN read_time IS NULL THEN NULL ELSE datetime(read_time, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_proc_relation SET
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_approval_phrase SET
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END,
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_start_bind SET
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_process_auth SET
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_process_favorite SET
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_picked_assignee SET
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_preselect_assignee SET
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_effective_source SET
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_process_id_seq SET
    updated_at = CASE WHEN updated_at IS NULL THEN NULL ELSE datetime(updated_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_admin_operation SET
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_todo_portal_record SET
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

UPDATE sf_users_choose SET
    last_used_at = CASE WHEN last_used_at IS NULL THEN NULL ELSE datetime(last_used_at, '+8 hours') END,
    created_at = CASE WHEN created_at IS NULL THEN NULL ELSE datetime(created_at, '+8 hours') END
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);

INSERT INTO sf_clock_local_shift (id, shifted_at, hours)
SELECT 1, datetime('now', 'localtime'), 8
WHERE NOT EXISTS (SELECT 1 FROM sf_clock_local_shift);
