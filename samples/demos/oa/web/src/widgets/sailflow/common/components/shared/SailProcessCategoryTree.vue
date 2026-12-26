<template>
  <OrgTreeSidePane :storage-key="storageKey" title="流程分类" :default-expanded="true" :default-width="260">
    <el-input
      :model-value="keyword"
      clearable
      placeholder="搜索分类或流程"
      class="sf-todo-tree-search"
      @update:model-value="emit('update:keyword', $event)"
    />
    <button
      type="button"
      class="sf-todo-tree-all"
      :class="{ 'is-active': selectedCategory == null && !selectedProcessId }"
      @click="emit('select-all')"
    >
      <span>全部</span>
      <em>{{ total }}</em>
    </button>
    <div v-if="!categories.length" class="sf-todo-tree-empty">暂无分类</div>
    <div v-for="cat in categories" :key="cat.code || '__none__'" class="sf-todo-tree-cat">
      <button
        type="button"
        class="sf-todo-tree-node"
        :class="{ 'is-active': selectedCategory === cat.code && !selectedProcessId }"
        @click="emit('select-category', cat.code)"
      >
        <span class="sf-todo-tree-node__name">{{ cat.name }}</span>
        <em>{{ cat.count }}</em>
      </button>
      <button
        v-for="proc in cat.processes"
        :key="proc.processId"
        type="button"
        class="sf-todo-tree-node is-child"
        :class="{ 'is-active': selectedProcessId === proc.processId }"
        @click="emit('select-process', cat.code, proc.processId)"
      >
        <span class="sf-todo-tree-node__name">{{ proc.processName }}</span>
        <em>{{ proc.count }}</em>
      </button>
    </div>
  </OrgTreeSidePane>
</template>

<script setup lang="ts">
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';

defineOptions({ name: 'SailProcessCategoryTree' });

withDefaults(
  defineProps<{
    storageKey?: string;
    keyword?: string;
    total?: number;
    categories?: Array<{
      code: string;
      name: string;
      count: number;
      processes: Array<{ processId: string; processName: string; count: number }>;
    }>;
    selectedCategory?: string | null;
    selectedProcessId?: string;
  }>(),
  {
    storageKey: 'sail-workbench',
    keyword: '',
    total: 0,
    categories: () => [],
    selectedCategory: null,
    selectedProcessId: ''
  }
);

const emit = defineEmits<{
  'update:keyword': [value: string];
  'select-all': [];
  'select-category': [code: string];
  'select-process': [code: string, processId: string];
}>();
</script>

<style scoped>
.sf-todo-tree-search {
  margin-bottom: 8px;
}
.sf-todo-tree-all,
.sf-todo-tree-node {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
  border: none;
  background: transparent;
  padding: 7px 8px;
  border-radius: 6px;
  cursor: pointer;
  color: inherit;
  text-align: left;
}
.sf-todo-tree-all {
  font-weight: 600;
  margin-bottom: 4px;
}
.sf-todo-tree-all em,
.sf-todo-tree-node em {
  font-style: normal;
  color: #3b82f6;
  font-size: 12px;
}
.sf-todo-tree-all.is-active,
.sf-todo-tree-node.is-active {
  background: #e8f1ff;
  color: #1d4ed8;
}
.sf-todo-tree-node.is-child {
  padding-left: 20px;
  font-size: 13px;
}
.sf-todo-tree-node__name {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  margin-right: 8px;
}
.sf-todo-tree-empty {
  padding: 16px 8px;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}
</style>
