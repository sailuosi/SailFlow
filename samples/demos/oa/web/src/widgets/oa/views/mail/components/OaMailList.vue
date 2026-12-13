<template>
  <div class="oa-mail-list" v-loading="loading">
    <div v-if="!groups.length" class="oa-mail-list__empty">暂无邮件</div>
    <div v-for="g in groups" :key="g.key" class="oa-mail-group">
      <div class="oa-mail-group__head">{{ g.label }}</div>
      <div
        v-for="row in g.items"
        :key="mailIdOf(row)"
        class="oa-mail-row"
        :class="{ 'is-unread': isMailUnread(row), 'is-selected': selectedSet.has(mailIdOf(row)) }"
        @click="emit('open', row)"
      >
        <el-checkbox
          class="oa-mail-row__check"
          :model-value="selectedSet.has(mailIdOf(row))"
          @click.stop
          @change="checked => toggle(mailIdOf(row), checked)"
        />
        <span class="oa-mail-row__icon" :title="isMailUnread(row) ? '未读' : '已读'" aria-hidden="true">
          <svg v-if="isMailUnread(row)" viewBox="0 0 24 24" width="18" height="18">
            <path
              fill="currentColor"
              d="M20 4H4c-1.1 0-2 .9-2 2v12c0 1.1.9 2 2 2h16c1.1 0 2-.9 2-2V6c0-1.1-.9-2-2-2zm0 4-8 5-8-5V6l8 5 8-5v2z"
            />
          </svg>
          <svg v-else viewBox="0 0 24 24" width="18" height="18">
            <path
              fill="currentColor"
              d="M20 4H4c-1.1 0-2 .9-2 2v12c0 1.1.9 2 2 2h16c1.1 0 2-.9 2-2V6c0-1.1-.9-2-2-2zm0 12H4V8l8 5 8-5v8zm-8-7L4 6h16l-8 3z"
            />
          </svg>
        </span>
        <span class="oa-mail-row__sender" :class="{ 'is-bold': isMailUnread(row) }">
          {{ peerOf(row) }}
        </span>
        <span class="oa-mail-row__title" :class="{ 'is-bold': isMailUnread(row) }">
          {{ mailTitleOf(row) }}
        </span>
        <span class="oa-mail-row__time">{{ formatMailTime(row) }}</span>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue';
import {
  formatMailTime,
  groupMailsByTime,
  isMailUnread,
  mailIdOf,
  mailSenderOf,
  mailTitleOf
} from './mailTimeGroups';

defineOptions({ name: 'OaMailList' });

const props = defineProps({
  rows: { type: Array, default: () => [] },
  selectedIds: { type: Array, default: () => [] },
  loading: { type: Boolean, default: false },
  /** inbox 显示发件人；outbox/draft 显示收件人 */
  folder: { type: String, default: 'inbox' }
});

const emit = defineEmits(['open', 'update:selectedIds']);

const groups = computed(() => groupMailsByTime(props.rows || []));
const selectedSet = computed(() => new Set(props.selectedIds.map(String)));

function peerOf(row) {
  if (props.folder === 'outbox' || props.folder === 'draft') {
    return String(
      row.receiversTo ?? row.ReceiversTo ?? row.receiver ?? row.Receiver ?? mailSenderOf(row)
    );
  }
  return mailSenderOf(row);
}

function toggle(id, checked) {
  if (!id) return;
  const set = new Set(props.selectedIds.map(String));
  if (checked) set.add(id);
  else set.delete(id);
  emit('update:selectedIds', [...set]);
}
</script>

<style scoped>
.oa-mail-list {
  flex: 1;
  min-height: 0;
  overflow: auto;
}

.oa-mail-list__empty {
  padding: 48px 16px;
  text-align: center;
  color: var(--el-text-color-secondary);
}

.oa-mail-group__head {
  position: sticky;
  top: 0;
  z-index: 1;
  padding: 6px 12px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  background: color-mix(in srgb, rgb(var(--layout-bg-color)) 70%, rgb(var(--container-bg-color)) 30%);
  border-bottom: 1px solid var(--el-border-color);
}

.oa-mail-row {
  display: grid;
  grid-template-columns: 36px 28px 140px minmax(0, 1fr) 110px;
  align-items: center;
  gap: 8px;
  padding: 8px 12px;
  border-bottom: 1px solid var(--el-border-color);
  cursor: pointer;
}

.oa-mail-row:hover,
.oa-mail-row.is-selected {
  background: color-mix(in srgb, rgb(var(--primary-color)) 8%, transparent);
}

.oa-mail-row.is-unread .oa-mail-row__icon {
  color: #e6a23c;
}

.oa-mail-row:not(.is-unread) .oa-mail-row__icon {
  color: var(--el-text-color-placeholder);
}

.oa-mail-row__sender,
.oa-mail-row__title {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: rgb(var(--base-text-color));
}

.oa-mail-row__title {
  color: var(--el-text-color-regular);
}

.oa-mail-row__sender.is-bold,
.oa-mail-row__title.is-bold {
  font-weight: 700;
  color: rgb(var(--base-text-color));
}

.oa-mail-row__time {
  text-align: right;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

html.dark .oa-mail-group__head,
html.dark .oa-mail-row {
  border-bottom-color: var(--el-border-color-darker);
}

html.dark .oa-mail-row.is-unread .oa-mail-row__icon {
  color: #f0c78a;
}
</style>
