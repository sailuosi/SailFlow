<script setup lang="ts">
import { computed, ref } from 'vue';
import { pickField } from '@sail/utils/sailResult';

const props = defineProps<{ fission?: Record<string, unknown> | null }>();
const item = ref('');
const labels: Record<string, string> = {
  Approve: '通过', SendBack: '退回', Reject: '驳回', Hold: '暂缓', Resend: '返送', Withdraw: '撤回'
};
const rows = computed(() => {
  const f = props.fission || {};
  const items = pickField<Record<string, unknown>[]>(f, 'Items', 'items') || [];
  const keys = new Map(Object.entries(pickField<Record<string, string>>(f, 'ItemKeys', 'itemKeys') || {}));
  for (const i of items) keys.set(String(pickField(i, 'ItemId', 'itemId')), String(pickField(i, 'ItemBizPK', 'itemBizPK')));
  return (pickField<Record<string, unknown>[]>(f, 'Decisions', 'decisions') || []).map(d => {
    const id = String(pickField(d, 'FissionItemId', 'fissionItemId'));
    const verb = String(pickField(d, 'Verb', 'verb'));
    return {
      id, key: keys.get(id) || id, verb: labels[verb] || verb,
      time: String(pickField(d, 'CreatedDateTime', 'createdDateTime') || '').replace('T', ' '),
      user: pickField(d, 'CreatedUserName', 'createdUserName'),
      generation: pickField(d, 'Generation', 'generation'),
      opinion: pickField(d, 'Opinion', 'opinion'),
      sourceGroup: pickField(d, 'FissionCohortId', 'fissionCohortId'),
      targetGroup: pickField(d, 'TargetCohortId', 'targetCohortId'),
      target: pickField(d, 'ActivityId', 'activityId')
    };
  });
});
const filtered = computed(() => rows.value.filter(r => !item.value || r.id === item.value));
</script>

<template>
  <el-collapse v-if="rows.length">
    <el-collapse-item title="明细决策记录" name="history">
      <el-button v-if="item" link type="primary" @click="item = ''">查看全部明细</el-button>
      <el-table :data="filtered" max-height="360" size="small">
        <el-table-column label="明细" min-width="120">
          <template #default="{ row }">
            <el-button link type="primary" @click="item = row.id">{{ row.key }}</el-button>
          </template>
        </el-table-column>
        <el-table-column prop="time" label="时间" min-width="180" />
        <el-table-column prop="user" label="办理人" />
        <el-table-column prop="generation" label="代数" />
        <el-table-column prop="verb" label="结论" />
        <el-table-column prop="sourceGroup" label="来源群" width="120" show-overflow-tooltip />
        <el-table-column prop="targetGroup" label="分配群" width="120" show-overflow-tooltip />
        <el-table-column prop="target" label="退回目标" />
        <el-table-column prop="opinion" label="意见" min-width="180" />
      </el-table>
    </el-collapse-item>
  </el-collapse>
</template>
