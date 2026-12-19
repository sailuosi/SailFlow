<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">请假申请</div>
      <div class="biz-page__actions">
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button @click="router.push('/sail/task-todo')">待办</el-button>
        <el-button type="primary" @click="router.push(TIMEOFF_CREATE_PATH)">新建请假</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert
        title="先保存草稿，再提交审批。草稿或驳回可再发起；审批中不可再次发起。禁止业务页 Complete。"
        type="info"
        show-icon
        :closable="false"
        class="biz-page__alert"
      />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无请假单">
        <el-table-column prop="ToffId" label="单号" min-width="160" show-overflow-tooltip />
        <el-table-column prop="ApplicantName" label="申请人" width="100" />
        <el-table-column label="类型" width="80">
          <template #default="{ row }">{{ timeOffKindLabel(row.LeaveKind) }}</template>
        </el-table-column>
        <el-table-column prop="SpanDays" label="天数" width="70" />
        <el-table-column prop="Excuse" label="事由" min-width="160" show-overflow-tooltip />
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="流程进度" min-width="140" show-overflow-tooltip>
          <template #default="{ row }">{{ row.FlowProgress || '-' }}</template>
        </el-table-column>
        <el-table-column label="申请时间" width="170">
          <template #default="{ row }">{{ fmtTime(row.AppliedAt) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="200" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="goDetail(row)">详情</el-button>
            <el-button v-if="canSubmitBill(row)" link type="success" @click="submitRow(row)">提交</el-button>
            <el-button v-if="row.ProcInstId" link type="primary" @click="goFlow(row)">流程</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>
    <BizStartDialog
      v-model="startVisible"
      biz-key="TimeOff"
      :biz-pk="startId"
      :conditions="startConditions"
      :after-start="afterTimeOffStartBind"
      @done="onStartDone"
    />
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { asRows, docStatusLabel, docStatusType, fmtTime, sailFail } from '@sail/api/bizDoc';
import { listTimeOff, TIMEOFF_CREATE_PATH, TIMEOFF_DETAIL_PATH, timeOffKindLabel, type TimeOffRow } from '@sail/api/timeOff';
import { afterTimeOffStartBind, canSubmitBill } from '@sail/api/bizStart';
import { unpackSailResult } from '@sail/utils/sailResult';
import BizStartDialog from '@sail/components/start/BizStartDialog.vue';

defineOptions({ name: 'TimeOffListPage' });

const router = useRouter();
const loading = ref(false);
const err = ref('');
const rows = ref<TimeOffRow[]>([]);
const startVisible = ref(false);
const startId = ref('');
const startConditions = ref<Record<string, string>>({ span_days: '1' });

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listTimeOff();
    const packed = unpackSailResult<TimeOffRow[]>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      rows.value = [];
      return;
    }
    rows.value = asRows<TimeOffRow>(packed.entity);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    rows.value = [];
  } finally {
    loading.value = false;
  }
}

function goDetail(row: TimeOffRow) {
  router.push({ path: TIMEOFF_DETAIL_PATH, query: { id: String(row.ToffId || '') } });
}

function goFlow(row: TimeOffRow) {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String(row.ProcInstId) } });
}

function submitRow(row: TimeOffRow) {
  if (!row.ToffId) return;
  if (!canSubmitBill(row)) {
    err.value = '请假已发起审批，不能再次发起';
    return;
  }
  startId.value = String(row.ToffId);
  startConditions.value = { span_days: String(row.SpanDays ?? 1) };
  startVisible.value = true;
}

function onStartDone() {
  load();
}

onMounted(load);
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: var(--el-bg-color, #fff); flex-wrap: wrap; }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; flex-wrap: wrap; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
</style>
