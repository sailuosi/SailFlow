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
        title="提交后立即启流（FormCode=TimeOff）。折合天数由服务端计算。"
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
            <el-button type="primary" :loading="saving" @click="onCreate">提交并发起</el-button>
          </el-form-item>
        </el-form>
      </el-card>
    </main>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { asOne, sailFail } from '@sail/api/bizDoc';
import { createTimeOff, TIMEOFF_DETAIL_PATH, TIMEOFF_LIST_PATH, type TimeOffRow } from '@sail/api/timeOff';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'TimeOffCreatePage' });

const router = useRouter();
const saving = ref(false);
const draft = reactive({ LeaveKind: 2, Excuse: '', BeginAt: '', FinishAt: '' });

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

async function onCreate() {
  if (!draft.BeginAt || !draft.FinishAt || !draft.Excuse.trim()) {
    ElMessage.warning('请填写起止与事由');
    return;
  }
  saving.value = true;
  try {
    const data = await createTimeOff({
      LeaveKind: draft.LeaveKind,
      Excuse: draft.Excuse.trim(),
      BeginAt: draft.BeginAt,
      FinishAt: draft.FinishAt
    });
    const packed = unpackSailResult<TimeOffRow>(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '发起失败');
      return;
    }
    const row = asOne<TimeOffRow>(packed.entity);
    ElMessage.success('已提交并发起');
    if (row?.ToffId) {
      router.push({ path: TIMEOFF_DETAIL_PATH, query: { id: String(row.ToffId) } });
    } else {
      router.push(TIMEOFF_LIST_PATH);
    }
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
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
