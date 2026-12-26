<script setup lang="ts">
import { onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { ElBadge, ElButton, ElEmpty, ElPopover, ElScrollbar } from 'element-plus';
import { useInboxStore } from '@/store/modules/inbox';
import { noticeCategoryLabel } from '@/utils/inboxNotice';

defineOptions({ name: 'MessageBell' });

const inbox = useInboxStore();
const router = useRouter();

onMounted(() => {
  void inbox.refreshRecent();
});

function goInbox() {
  void router.push('/p1/notice-inbox');
}

function categoryText(row: Api.SystemP1.MyNotice) {
  return noticeCategoryLabel[String(row.category || 'notice')] || '通知';
}
</script>

<template>
  <ElPopover placement="bottom-end" :width="360" trigger="click" @show="inbox.refreshRecent()">
    <template #reference>
      <button type="button" class="message-bell" title="消息中心">
        <ElBadge :value="inbox.badgeText" :hidden="!inbox.badgeText" :max="99">
          <SvgIcon icon="mdi:bell-outline" class="text-18px" />
        </ElBadge>
      </button>
    </template>
    <div class="message-bell-panel">
      <div class="message-bell-panel__head">
        <span>消息中心</span>
        <div class="flex gap-8px">
          <ElButton size="small" text type="primary" @click="inbox.markAllRead()">全部已读</ElButton>
          <ElButton size="small" text @click="goInbox">查看全部</ElButton>
        </div>
      </div>
      <ElScrollbar max-height="320px">
        <ElEmpty v-if="!inbox.recent.length" description="暂无消息" :image-size="64" />
        <button
          v-for="row in inbox.recent"
          :key="row.id"
          type="button"
          class="message-bell-item"
          :class="{ 'is-unread': !row.isRead }"
          @click="inbox.openNotice(row)"
        >
          <div class="message-bell-item__title">{{ row.title }}</div>
          <div class="message-bell-item__meta">
            <span>{{ categoryText(row) }}</span>
            <span>{{ row.publishTime || row.createTime }}</span>
          </div>
        </button>
      </ElScrollbar>
    </div>
  </ElPopover>
</template>

<style scoped>
.message-bell {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 36px;
  height: 36px;
  border: none;
  background: transparent;
  color: inherit;
  cursor: pointer;
  border-radius: 8px;
}

.message-bell:hover {
  background: rgb(var(--primary-color) / 0.08);
}

.message-bell-panel__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 8px;
  font-weight: 600;
}

.message-bell-item {
  display: block;
  width: 100%;
  text-align: left;
  border: none;
  background: transparent;
  padding: 8px 4px;
  cursor: pointer;
  border-radius: 8px;
}

.message-bell-item:hover {
  background: rgb(var(--primary-color) / 0.06);
}

.message-bell-item.is-unread .message-bell-item__title {
  font-weight: 600;
}

.message-bell-item__title {
  font-size: 13px;
  line-height: 1.4;
}

.message-bell-item__meta {
  display: flex;
  justify-content: space-between;
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
