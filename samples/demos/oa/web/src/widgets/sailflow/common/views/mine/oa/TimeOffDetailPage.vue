<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">请假详情</div>
      <div class="biz-page__actions">
        <el-button @click="router.push(TIMEOFF_LIST_PATH)">列表</el-button>
        <el-button
          v-if="pi"
          type="primary"
          @click="router.push({ path: '/sail/process-detail', query: { processInstanceId: pi } })"
        >
          流程办理
        </el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <TimeOffBizPanel :time-off-id="toffId" :editable="canEdit" />
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import TimeOffBizPanel from '@sail/components/handle/TimeOffBizPanel.vue';
import { asOne, canTimeOffEdit, sailFail } from '@sail/api/bizDoc';
import { getTimeOff, TIMEOFF_LIST_PATH, type TimeOffRow } from '@sail/api/timeOff';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'TimeOffDetailPage' });

const route = useRoute();
const router = useRouter();
const { userId } = useSailCurrentUser();
const toffId = computed(() => String(route.query.id || route.params.id || '').trim());
const pi = ref('');
const ownerId = ref('');
const status = ref<number | undefined>();

const canEdit = computed(() => {
  if (!canTimeOffEdit(status.value)) return false;
  if (!ownerId.value) return true;
  return !!userId.value && userId.value === ownerId.value;
});

watch(
  toffId,
  async (id) => {
    pi.value = '';
    ownerId.value = '';
    status.value = undefined;
    if (!id) return;
    try {
      const data = await getTimeOff(id);
      const packed = unpackSailResult<TimeOffRow>(data);
      if (sailFail(data)) return;
      const entity = asOne<TimeOffRow>(packed.entity);
      pi.value = String(entity?.ProcInstId || '');
      ownerId.value = String(entity?.ApplicantId || '');
      status.value = entity?.DocStatus;
    } catch {
      /* panel shows error */
    }
  },
  { immediate: true }
);
</script>

<style scoped>
.biz-page { min-height: 100vh; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: var(--el-bg-color, #fff); }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; }
.biz-page__main { padding: 16px; }
</style>
