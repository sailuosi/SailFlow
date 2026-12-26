import { computed, ref } from 'vue';
import { defineStore } from 'pinia';
import { ElNotification } from 'element-plus';
import {
  fetchGetMyNoticeRecent,
  fetchGetNoticeUnreadCount,
  fetchMarkNoticeRead,
  fetchMarkNoticeReadAll
} from '@/service/api';
import { SetupStoreId } from '@/enum';
import { router } from '@/router';
import { pickField } from '@/utils/apiCase';
import { normalizeMyNotice } from '@/utils/inboxNotice';
import {
  ensureMessageHub,
  isMessageHubConnected,
  onInboxChanged,
  stopMessageHub,
  type InboxChangedPayload
} from '@/utils/signalR/messageHub';

export const useInboxStore = defineStore(SetupStoreId.Inbox, () => {
  const unreadCount = ref(0);
  const recent = ref<Api.SystemP1.MyNotice[]>([]);
  const loading = ref(false);
  let pollTimer: ReturnType<typeof setInterval> | undefined;
  let offHub: (() => void) | undefined;
  let started = false;

  const badgeText = computed(() => {
    if (unreadCount.value <= 0) return '';
    return unreadCount.value > 99 ? '99+' : String(unreadCount.value);
  });

  async function refreshUnread() {
    try {
      const { data, error } = await fetchGetNoticeUnreadCount();
      if (!error) unreadCount.value = Number(pickField(data as any, 'count', 'Count') ?? 0);
    } catch {
      /* keep last */
    }
  }

  async function refreshRecent() {
    loading.value = true;
    try {
      const { data, error } = await fetchGetMyNoticeRecent(8);
      if (!error) recent.value = (Array.isArray(data) ? data : []).map(normalizeMyNotice);
    } finally {
      loading.value = false;
    }
  }

  function toast(payload: InboxChangedPayload) {
    const batch = Number(payload.batchCount ?? 1);
    const title = batch > 1 ? `你有 ${batch} 条新待办` : payload.title || '新消息';
    const notify = ElNotification({
      title: '消息中心',
      message: title,
      type: 'info',
      position: 'bottom-right',
      duration: 5000,
      onClick: () => {
        notify.close();
        void openNotice({
          id: String(payload.id || ''),
          title,
          content: '',
          type: 2,
          isRead: false,
          publishTime: null,
          createTime: '',
          category: payload.category,
          link: payload.link
        });
      }
    });
  }

  async function handleHub(payload: InboxChangedPayload) {
    if (typeof payload.unreadCount === 'number' && Number.isFinite(payload.unreadCount)) {
      unreadCount.value = payload.unreadCount;
    } else {
      await refreshUnread();
    }
    await refreshRecent();
    toast(payload);
  }

  async function openNotice(row: Api.SystemP1.MyNotice) {
    if (row.id && !row.isRead) {
      await fetchMarkNoticeRead(row.id);
      row.isRead = true;
      await refreshUnread();
    }
    const link = String(row.link || '').trim();
    if (link) {
      await router.push(link);
      return;
    }
    await router.push('/p1/notice-inbox');
  }

  async function markAllRead() {
    await fetchMarkNoticeReadAll();
    unreadCount.value = 0;
    recent.value = recent.value.map(item => ({ ...item, isRead: true }));
  }

  function startPoll() {
    if (pollTimer) return;
    pollTimer = setInterval(() => {
      if (!isMessageHubConnected()) void refreshUnread();
    }, 30000);
  }

  async function start() {
    if (started) {
      await ensureMessageHub();
      return;
    }
    started = true;
    offHub = onInboxChanged(payload => {
      void handleHub(payload);
    });
    await refreshUnread();
    await refreshRecent();
    await ensureMessageHub();
    startPoll();
  }

  async function stop() {
    started = false;
    offHub?.();
    offHub = undefined;
    if (pollTimer) {
      clearInterval(pollTimer);
      pollTimer = undefined;
    }
    unreadCount.value = 0;
    recent.value = [];
    await stopMessageHub();
  }

  return {
    unreadCount,
    recent,
    loading,
    badgeText,
    refreshUnread,
    refreshRecent,
    openNotice,
    markAllRead,
    start,
    stop
  };
});
