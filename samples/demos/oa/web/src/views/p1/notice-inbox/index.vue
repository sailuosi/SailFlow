<script setup lang="tsx">
import { ElButton, ElTag } from 'element-plus';
import type { FlatResponseData } from '@sa/axios';
import { fetchGetMyNoticePage, fetchMarkNoticeRead, fetchMarkNoticeReadAll } from '@/service/api';
import { useNaivePaginatedTable } from '@/hooks/common/table';
import { useInboxStore } from '@/store/modules/inbox';
import { pickPagedRows, pickPagedTotal } from '@/utils/apiCase';
import { normalizeMyNotice, noticeCategoryLabel } from '@/utils/inboxNotice';
import { useRouter } from 'vue-router';

const inbox = useInboxStore();
const router = useRouter();
const searchParams = reactive({
  page: 1,
  pageSize: 10,
  keyword: null as string | null,
  category: null as string | null,
  unreadOnly: false
});
const detailVisible = ref(false);
const current = ref<Api.SystemP1.MyNotice | null>(null);

const categoryOptions = [
  { label: '全部', value: null },
  { label: '通知', value: 'notice' },
  { label: '待办', value: 'todo' },
  { label: '抄送', value: 'copyto' },
  { label: '提及', value: 'mention' }
];

function transformInbox(response: FlatResponseData<any, any>) {
  const { data, error } = response;
  if (error || !data) {
    return { data: [], pageNum: 1, pageSize: 10, total: 0 };
  }
  const rows = pickPagedRows(data).map(normalizeMyNotice);
  return {
    data: rows,
    pageNum: Number(data.current ?? data.Current ?? searchParams.page),
    pageSize: Number(data.size ?? data.Size ?? searchParams.pageSize),
    total: pickPagedTotal(data)
  };
}

const { columns, columnChecks, data, loading, getData, mobilePagination } = useNaivePaginatedTable<
  FlatResponseData<any, Api.Common.PaginatingQueryRecord<Api.SystemP1.MyNotice>>,
  Api.SystemP1.MyNotice
>({
  api: () => fetchGetMyNoticePage(searchParams),
  transform: transformInbox as any,
  onPaginationParamsChange: ({ page, pageSize }) => {
    searchParams.page = page ?? 1;
    searchParams.pageSize = pageSize ?? 10;
  },
  columns: () => [
    { key: 'title', title: '标题', minWidth: 160 },
    {
      key: 'category',
      title: '分类',
      width: 90,
      render: (row: Api.SystemP1.MyNotice) => noticeCategoryLabel[String(row.category || 'notice')] || '通知'
    },
    {
      key: 'isRead',
      title: '状态',
      width: 90,
      render: (row: Api.SystemP1.MyNotice) => (
        <ElTag type={row.isRead ? 'info' : 'warning'}>{row.isRead ? '已读' : '未读'}</ElTag>
      )
    },
    { key: 'publishTime', title: '时间', minWidth: 160 },
    {
      key: 'operate',
      title: '操作',
      width: 160,
      render: (row: Api.SystemP1.MyNotice) => (
        <div class="flex gap-8px">
          <ElButton size="small" type="primary" plain onClick={() => openDetail(row)}>
            查看
          </ElButton>
          {row.link ? (
            <ElButton size="small" plain onClick={() => openLink(row)}>
              办理
            </ElButton>
          ) : null}
        </div>
      )
    }
  ]
});

async function openDetail(row: Api.SystemP1.MyNotice) {
  current.value = row;
  detailVisible.value = true;
  if (!row.isRead) {
    await fetchMarkNoticeRead(row.id);
    row.isRead = true;
    await inbox.refreshUnread();
    await getData();
  }
}

async function openLink(row: Api.SystemP1.MyNotice) {
  if (!row.isRead) {
    await fetchMarkNoticeRead(row.id);
    await inbox.refreshUnread();
  }
  if (row.link) await router.push(row.link);
}

async function markAll() {
  await fetchMarkNoticeReadAll();
  await inbox.refreshUnread();
  await getData();
}

function setCategory(value: string | null) {
  searchParams.category = value;
  searchParams.page = 1;
  void getData();
}

watch(
  () => inbox.unreadCount,
  () => {
    void getData();
  }
);

onMounted(() => {
  void inbox.refreshUnread();
});
</script>

<template>
  <div class="min-h-500px flex-col-stretch gap-16px overflow-hidden lt-sm:overflow-auto">
    <ElCard shadow="never" size="small" class="card-wrapper sm:flex-1-hidden">
      <template #header>
        <div class="flex w-full items-center justify-between gap-12px flex-wrap">
          <span class="font-medium">消息中心</span>
          <div class="flex items-center gap-8px flex-wrap">
            <ElButton
              v-for="opt in categoryOptions"
              :key="String(opt.value)"
              size="small"
              :type="searchParams.category === opt.value ? 'primary' : 'default'"
              @click="setCategory(opt.value)"
            >
              {{ opt.label }}
            </ElButton>
            <ElButton size="small" :type="searchParams.unreadOnly ? 'primary' : 'default'" @click="searchParams.unreadOnly = !searchParams.unreadOnly; getData()">
              {{ searchParams.unreadOnly ? '全部状态' : '只看未读' }}
            </ElButton>
            <ElButton size="small" @click="markAll">全部已读</ElButton>
            <TableHeaderOperation v-model:columns="columnChecks" :loading="loading" @refresh="getData" />
          </div>
        </div>
      </template>
      <TableData
        :columns="columns"
        :data="data"
        :loading="loading"
        :pagination="mobilePagination"
        :row-key="(row: Api.SystemP1.MyNotice) => row.id"
        size="small"
        class="sm:h-full"
      />
    </ElCard>
    <ElDialog v-model="detailVisible" :title="current?.title ?? '消息详情'" width="640px">
      <div class="whitespace-pre-wrap">{{ current?.content }}</div>
      <template #footer>
        <ElButton v-if="current?.link" type="primary" @click="current && openLink(current)">去办理</ElButton>
        <ElButton @click="detailVisible = false">关闭</ElButton>
      </template>
    </ElDialog>
  </div>
</template>
