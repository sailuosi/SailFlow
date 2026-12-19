<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">新建请假</div>
      <div class="biz-page__actions">
        <el-button @click="router.push(TIMEOFF_LIST_PATH)">返回列表</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert
        title="先保存草稿，再打开发起弹窗提交审批。折合天数由服务端计算。"
        type="info"
        show-icon
        :closable="false"
        class="biz-page__alert"
      />
      <el-card shadow="never" class="biz-card">
        <el-form label-width="100px">
          <el-form-item label="类型">
            <el-select v-model="draft.LeaveKind" style="width: 240px">
              <el-option :value="1" label="病假" />
              <el-option :value="2" label="事假" />
              <el-option :value="3" label="婚假" />
            </el-select>
          </el-form-item>
          <el-form-item label="开始" required>
            <el-date-picker v-model="draft.BeginAt" type="datetime" value-format="YYYY-MM-DDTHH:mm:ss" />
          </el-form-item>
          <el-form-item label="结束" required>
            <el-date-picker v-model="draft.FinishAt" type="datetime" value-format="YYYY-MM-DDTHH:mm:ss" />
          </el-form-item>
          <el-form-item label="事由" required>
            <el-input v-model="draft.Excuse" type="textarea" :rows="4" style="max-width: 480px" />
          </el-form-item>
          <el-form-item>
            <el-button :loading="saving" @click="onSaveDraft">保存草稿</el-button>
            <el-button type="primary" :loading="saving" @click="onSubmit">提交审批</el-button>
          </el-form-item>
        </el-form>
      </el-card>
    </main>
    <BizStartDialog
      v-model="startVisible"
      biz-key="TimeOff"
      :biz-pk="draftId"
      :conditions="startConditions"
      :after-start="afterTimeOffStartBind"
      @done="onStartDone"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { asOne, sailFail } from '@sail/api/bizDoc';
import { saveTimeOffDraft, updateTimeOff, TIMEOFF_DETAIL_PATH, TIMEOFF_LIST_PATH, type TimeOffRow } from '@sail/api/timeOff';
import { afterTimeOffStartBind } from '@sail/api/bizStart';
import { unpackSailResult } from '@sail/utils/sailResult';
import BizStartDialog from '@sail/components/start/BizStartDialog.vue';

defineOptions({ name: 'TimeOffCreatePage' });

const router = useRouter();
const saving = ref(false);
const draftId = ref('');
const startVisible = ref(false);
const draft = reactive({ LeaveKind: 2, Excuse: '', BeginAt: '', FinishAt: '' });
const startConditions = computed(() => {
  if (!draft.BeginAt || !draft.FinishAt) return { span_days: '1' };
  const begin = new Date(String(draft.BeginAt).slice(0, 10));
  const finish = new Date(String(draft.FinishAt).slice(0, 10));
  const days = Math.floor((finish.getTime() - begin.getTime()) / 86400000) + 1;
  return { span_days: String(Math.max(1, days || 1)) };
});

function todayStamp() {
  const d = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

onMounted(() => {
  const day = todayStamp();
  draft.BeginAt = `${day}T09:00:00`;
  draft.FinishAt = `${day}T18:00:00`;
});

async function persistDraft() {
  if (!draft.BeginAt || !draft.FinishAt || !draft.Excuse.trim()) {
    ElMessage.warning('请填写起止与事由');
    return null;
  }
  saving.value = true;
  try {
    const data = draftId.value
      ? await updateTimeOff({
          Id: draftId.value,
          LeaveKind: draft.LeaveKind,
          Excuse: draft.Excuse.trim(),
          BeginAt: draft.BeginAt,
          FinishAt: draft.FinishAt
        })
      : await saveTimeOffDraft({
          LeaveKind: draft.LeaveKind,
          Excuse: draft.Excuse.trim(),
          BeginAt: draft.BeginAt,
          FinishAt: draft.FinishAt
        });
    const packed = unpackSailResult<TimeOffRow>(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return null;
    }
    const row = asOne<TimeOffRow>(packed.entity);
    draftId.value = String(row?.ToffId || '');
    return row;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
    return null;
  } finally {
    saving.value = false;
  }
}

async function onSaveDraft() {
  const row = await persistDraft();
  if (!row?.ToffId) return;
  ElMessage.success('草稿已保存');
  router.push({ path: TIMEOFF_DETAIL_PATH, query: { id: String(row.ToffId) } });
}

async function onSubmit() {
  const row = await persistDraft();
  if (!row?.ToffId) return;
  startVisible.value = true;
}

function onStartDone(payload: { processInstanceId: string }) {
  if (draftId.value) {
    router.push({ path: TIMEOFF_DETAIL_PATH, query: { id: draftId.value, pi: payload.processInstanceId } });
    return;
  }
  router.push(TIMEOFF_LIST_PATH);
}
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: var(--el-bg-color, #fff); }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
.biz-card { max-width: 720px; }
</style>
