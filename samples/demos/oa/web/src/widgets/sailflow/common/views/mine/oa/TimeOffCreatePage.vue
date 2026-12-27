<template>
  <formcard title="新建请假" width="" flex stretch>
    <template #toolbar>
      <div class="sf-toff-create-toolbar">
        <el-button @click="router.push(TIMEOFF_LIST_PATH)">返回列表</el-button>
      </div>
    </template>

    <div class="sf-toff-create">
      <div class="sf-toff-create-hero">
        <strong>填好起止和事由就能先存草稿</strong>
        <p>折合天数由服务端计算。保存后可再改，提交时再选择发起。</p>
      </div>

      <div class="sf-toff-create-card">
        <div class="sf-toff-create-label">请假类型</div>
        <div class="sf-toff-create-kinds">
          <button
            v-for="item in kinds"
            :key="item.value"
            type="button"
            class="sf-toff-create-kind"
            :class="{ 'is-active': draft.LeaveKind === item.value }"
            @click="draft.LeaveKind = item.value"
          >
            <b>{{ item.glyph }}</b>
            <span>{{ item.label }}</span>
          </button>
        </div>

        <el-form label-position="top" class="sf-toff-create-form">
          <div class="sf-toff-create-grid">
            <el-form-item label="开始" required>
              <el-date-picker
                v-model="draft.BeginAt"
                type="datetime"
                value-format="YYYY-MM-DDTHH:mm:ss"
                style="width: 100%"
              />
            </el-form-item>
            <el-form-item label="结束" required>
              <el-date-picker
                v-model="draft.FinishAt"
                type="datetime"
                value-format="YYYY-MM-DDTHH:mm:ss"
                style="width: 100%"
              />
            </el-form-item>
          </div>
          <el-form-item label="事由" required>
            <el-input v-model="draft.Excuse" type="textarea" :rows="5" maxlength="500" show-word-limit />
          </el-form-item>
          <div class="sf-toff-create-actions">
            <el-button :loading="saving" @click="onSaveDraft">保存草稿</el-button>
            <el-button type="primary" :loading="saving" @click="onSubmit">提交审批</el-button>
          </div>
        </el-form>
      </div>
    </div>

    <BizStartDialog
      v-model="startVisible"
      biz-key="TimeOff"
      :biz-pk="draftId"
      :conditions="startConditions"
      :after-start="afterTimeOffStartBind"
      @done="onStartDone"
    />
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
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
const kinds = [
  { value: 1, label: '病假', glyph: '病' },
  { value: 2, label: '事假', glyph: '事' },
  { value: 3, label: '婚假', glyph: '婚' }
];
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
.sf-toff-create-toolbar {
  display: flex;
  gap: 8px;
}
.sf-toff-create {
  max-width: 760px;
  padding: 4px 4px 16px;
}
.sf-toff-create-hero {
  margin-bottom: 14px;
  padding: 16px 18px;
  border-radius: 12px;
  background: linear-gradient(120deg, var(--oa-accent), var(--oa-accent-2) 58%, var(--oa-accent-2));
  color: #fff;
}
.sf-toff-create-hero p {
  margin: 6px 0 0;
  color: rgba(255, 255, 255, 0.78);
  font-size: 13px;
}
.sf-toff-create-card {
  padding: 18px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
}
.sf-toff-create-label {
  margin-bottom: 10px;
  font-size: 13px;
  font-weight: 600;
}
.sf-toff-create-kinds {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
  margin-bottom: 16px;
}
.sf-toff-create-kind {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-fill-color-blank);
  cursor: pointer;
  text-align: left;
}
.sf-toff-create-kind b {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: #e8f0ff;
  color: var(--oa-accent);
}
.sf-toff-create-kind.is-active {
  border-color: var(--oa-accent);
  background: #f4f7fb;
}
.sf-toff-create-kind.is-active b {
  background: var(--oa-accent);
  color: #fff;
}
.sf-toff-create-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}
.sf-toff-create-actions {
  display: flex;
  gap: 8px;
}
@media (max-width: 700px) {
  .sf-toff-create-kinds,
  .sf-toff-create-grid {
    grid-template-columns: 1fr;
  }
}
</style>
