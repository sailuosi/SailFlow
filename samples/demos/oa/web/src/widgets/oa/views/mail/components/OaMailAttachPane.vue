<template>
  <div class="oa-attach-pane">
    <div class="oa-attach-pane__bar">
      <el-input
        v-model="localKeyword"
        clearable
        size="small"
        placeholder="按附件名或主题搜索"
        style="width: 260px"
        @keyup.enter="doSearch"
      />
      <el-button size="small" type="primary" @click="doSearch">查询</el-button>
    </div>
    <el-table :data="rows" v-loading="loading" height="100%" stripe @row-click="row => $emit('open-mail', row)">
      <el-table-column label="附件名" min-width="180">
        <template #default="{ row }">{{ row.name || row.Name }}</template>
      </el-table-column>
      <el-table-column label="邮件主题" min-width="200">
        <template #default="{ row }">{{ row.title || row.Title }}</template>
      </el-table-column>
      <el-table-column label="发件人" width="140">
        <template #default="{ row }">{{ row.sender || row.Sender }}</template>
      </el-table-column>
      <el-table-column label="时间" width="160">
        <template #default="{ row }">{{ row.sendTime || row.SendTime }}</template>
      </el-table-column>
      <el-table-column label="大小" width="90">
        <template #default="{ row }">{{ formatSize(row.fileSize ?? row.FileSize) }}</template>
      </el-table-column>
    </el-table>
    <div v-if="!loading && !rows.length" class="oa-attach-pane__empty">暂无附件</div>
  </div>
</template>

<script setup>
import { ref, watch } from 'vue';

defineOptions({ name: 'OaMailAttachPane' });

const props = defineProps({
  rows: { type: Array, default: () => [] },
  loading: { type: Boolean, default: false },
  keyword: { type: String, default: '' }
});

const emit = defineEmits(['search', 'open-mail', 'update:keyword']);

const localKeyword = ref(props.keyword || '');

watch(
  () => props.keyword,
  v => {
    localKeyword.value = v || '';
  }
);

function doSearch() {
  emit('update:keyword', localKeyword.value);
  emit('search', localKeyword.value);
}

function formatSize(n) {
  const size = Number(n) || 0;
  if (size < 1024) return `${size} B`;
  if (size < 1024 * 1024) return `${(size / 1024).toFixed(1)} KB`;
  return `${(size / 1024 / 1024).toFixed(1)} MB`;
}
</script>

<style scoped>
.oa-attach-pane {
  flex: 1;
  min-height: 0;
  display: flex;
  flex-direction: column;
  padding: 8px 12px;
  position: relative;
}

.oa-attach-pane__bar {
  display: flex;
  gap: 8px;
  margin-bottom: 8px;
}

.oa-attach-pane__empty {
  position: absolute;
  inset: 80px 0 0;
  display: flex;
  align-items: center;
  justify-content: center;
  color: var(--el-text-color-secondary);
  pointer-events: none;
}
</style>
