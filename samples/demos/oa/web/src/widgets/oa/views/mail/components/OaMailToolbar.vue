<template>
  <div class="oa-mail-bar">
    <el-checkbox
      :model-value="allChecked"
      :indeterminate="indeterminate"
      @change="onToggleAll"
    >
      全选
    </el-checkbox>

    <el-button size="small" :disabled="!hasSel" @click="emit('delete')">删除</el-button>
    <el-button
      v-if="showForward"
      size="small"
      :disabled="selectedIds.length !== 1"
      @click="emit('forward')"
    >
      转发
    </el-button>
    <el-button
      size="small"
      :type="unreadOnly ? 'primary' : 'default'"
      plain
      @click="emit('toggle-unread')"
    >
      {{ unreadOnly ? '全部邮件' : '只看未读' }}
    </el-button>
    <el-button size="small" @click="emit('mark-all-read')">全部已读</el-button>

    <el-dropdown trigger="click" :disabled="!hasSel" @command="cmd => emit('move', cmd)">
      <el-button size="small" :disabled="!hasSel">
        移动到
        <span class="oa-mail-bar__caret">▾</span>
      </el-button>
      <template #dropdown>
        <el-dropdown-menu>
          <el-dropdown-item v-if="folder !== 'inbox'" command="inbox">收件箱</el-dropdown-item>
          <el-dropdown-item v-if="folder !== 'draft'" command="draft">草稿箱</el-dropdown-item>
          <el-dropdown-item v-if="folder !== 'outbox'" command="outbox">已发送</el-dropdown-item>
          <el-dropdown-item v-if="folder !== 'trash'" command="trash">垃圾箱</el-dropdown-item>
        </el-dropdown-menu>
      </template>
    </el-dropdown>

    <div class="oa-mail-bar__grow" />

    <el-input
      :model-value="keyword"
      clearable
      size="small"
      placeholder="搜索主题"
      style="width: 180px"
      @update:model-value="v => emit('update:keyword', v)"
      @keyup.enter="emit('search')"
    />
    <span class="oa-mail-bar__total">共 {{ total }} 封</span>
  </div>
</template>

<script setup>
import { computed } from 'vue';

defineOptions({ name: 'OaMailToolbar' });

const props = defineProps({
  selectedIds: { type: Array, default: () => [] },
  rowIds: { type: Array, default: () => [] },
  total: { type: Number, default: 0 },
  folder: { type: String, default: 'inbox' },
  unreadOnly: { type: Boolean, default: false },
  keyword: { type: String, default: '' },
  showForward: { type: Boolean, default: true }
});

const emit = defineEmits([
  'delete',
  'forward',
  'toggle-unread',
  'mark-all-read',
  'move',
  'update:keyword',
  'search',
  'update:selectedIds'
]);

const hasSel = computed(() => props.selectedIds.length > 0);
const allChecked = computed(
  () => props.rowIds.length > 0 && props.selectedIds.length === props.rowIds.length
);
const indeterminate = computed(
  () => props.selectedIds.length > 0 && props.selectedIds.length < props.rowIds.length
);

function onToggleAll(checked) {
  emit('update:selectedIds', checked ? [...props.rowIds] : []);
}
</script>

<style scoped>
.oa-mail-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  padding: 8px 12px;
  border-bottom: 1px solid var(--el-border-color);
  background: color-mix(in srgb, rgb(var(--container-bg-color)) 92%, rgb(var(--layout-bg-color)) 8%);
}

.oa-mail-bar__grow {
  flex: 1;
}

.oa-mail-bar__total {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.oa-mail-bar__caret {
  margin-left: 4px;
  font-size: 10px;
}

html.dark .oa-mail-bar {
  border-bottom-color: var(--el-border-color-darker);
}
</style>
