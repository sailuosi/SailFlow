<template>
  <div class="oa-task-pane">
    <div class="oa-task-toolbar">
      <el-input
        :model-value="keyword"
        clearable
        placeholder="搜索任务名称"
        style="width: 220px"
        @update:model-value="v => $emit('update:keyword', v)"
        @keyup.enter="$emit('search')"
      />
      <div class="oa-task-toolbar__grow" />
      <el-button type="primary" @click="$emit('create')">新建任务</el-button>
    </div>
    <div class="oa-task-body" v-loading="loading">
      <el-table :data="rows" height="100%" stripe @row-click="row => $emit('open', row)">
        <el-table-column label="任务名称" min-width="200">
          <template #default="{ row }">{{ row.title || row.Title }}</template>
        </el-table-column>
        <el-table-column label="负责人" width="120">
          <template #default="{ row }">{{ row.leaderName || row.LeaderName || row.leader || row.Leader }}</template>
        </el-table-column>
        <el-table-column label="进度" width="100">
          <template #default="{ row }">
            <el-progress :percentage="row.progress ?? row.Progress ?? 0" :stroke-width="10" />
          </template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag size="small">{{ row.status || row.Status }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="优先级" width="90">
          <template #default="{ row }">{{ priorityLabel(row.priority ?? row.Priority) }}</template>
        </el-table-column>
        <el-table-column label="截止" width="120">
          <template #default="{ row }">{{ formatDate(row.endDate || row.EndDate) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="160" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click.stop="$emit('open', row)">详情</el-button>
            <el-button link type="primary" @click.stop="$emit('edit', row)">编辑</el-button>
            <el-button link type="danger" @click.stop="$emit('delete', row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </div>
    <div class="oa-task-pager">
      <el-pagination
        background
        layout="total, prev, pager, next"
        :total="total"
        :current-page="pageIndex"
        :page-size="pageSize"
        @update:current-page="v => $emit('update:pageIndex', v)"
        @current-change="$emit('page-change')"
      />
    </div>
  </div>
</template>

<script setup>
defineOptions({ name: 'OaTaskListPane' });

defineProps({
  rows: { type: Array, default: () => [] },
  loading: { type: Boolean, default: false },
  total: { type: Number, default: 0 },
  pageIndex: { type: Number, default: 1 },
  pageSize: { type: Number, default: 20 },
  keyword: { type: String, default: '' }
});

defineEmits([
  'update:keyword',
  'update:pageIndex',
  'search',
  'create',
  'open',
  'edit',
  'delete',
  'page-change'
]);

function priorityLabel(p) {
  return ['低', '中', '高', '紧急'][p ?? 1] || '中';
}

function formatDate(v) {
  if (!v) return '';
  return String(v).slice(0, 10);
}
</script>

<style scoped>
.oa-task-pane {
  display: flex;
  flex-direction: column;
  flex: 1;
  min-height: 0;
  height: 100%;
  padding: 8px 12px 12px;
  box-sizing: border-box;
}
.oa-task-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  margin-bottom: 8px;
  flex-shrink: 0;
}
.oa-task-toolbar__grow {
  flex: 1;
}
.oa-task-body {
  flex: 1;
  min-height: 0;
  overflow: hidden;
}
.oa-task-pager {
  display: flex;
  justify-content: flex-end;
  padding-top: 8px;
  flex-shrink: 0;
}
</style>
