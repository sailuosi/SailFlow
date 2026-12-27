<template>
  <formcard title="我的常用语" width="" flex stretch>
    <template #toolbar>
      <div class="sf-phrase-toolbar">
        <el-button type="primary" @click="openEdit()">新建</el-button>
        <el-button :loading="loading" @click="reload">刷新</el-button>
      </div>
    </template>

    <div class="sf-phrase">
      <OrgTreeSidePane
        storage-key="sail-phrases"
        title="常用语筛选"
        :default-expanded="true"
        :default-width="240"
      >
        <div class="sf-phrase-side">
          <div>
            <div class="sf-phrase-side__label">启用状态</div>
            <button
              v-for="item in statusFilters"
              :key="item.code"
              type="button"
              class="sf-phrase-side__item"
              :class="{ 'is-active': statusFilter === item.code }"
              @click="statusFilter = item.code"
            >
              <span>{{ item.name }}</span>
              <em>{{ item.count }}</em>
            </button>
          </div>
          <p class="sf-phrase-note">办理通过或驳回时可点选填入。仅本人可见。未配置时办理条使用内置默认短语。</p>
        </div>
      </OrgTreeSidePane>

      <div class="sf-phrase-main">
        <div class="sf-phrase-hero">
          <div>
            <strong>批示时少打几个字</strong>
            <p>启用中的常用语会出现在办理意见旁。排序越靠前，点选时越先看到。</p>
          </div>
          <el-input
            v-model="keyword"
            clearable
            placeholder="搜索常用语内容"
            class="sf-phrase-search"
          />
        </div>

        <div class="sf-phrase-stats">
          <div class="sf-phrase-stat"><span>全部</span><b>{{ rows.length }}</b></div>
          <div class="sf-phrase-stat"><span>启用</span><b>{{ enabledCount }}</b></div>
          <div class="sf-phrase-stat"><span>停用</span><b>{{ disabledCount }}</b></div>
        </div>

        <div v-loading="loading" class="sf-phrase-list">
          <article
            v-for="row in filtered"
            :key="row.Id || row.Content"
            class="sf-phrase-card"
            :class="{ 'is-off': row.Enabled === 0 }"
          >
            <div class="sf-phrase-card__order">{{ orderOf(row) }}</div>
            <div class="sf-phrase-card__body">
              <div class="sf-phrase-card__text">{{ row.Content }}</div>
              <div class="sf-phrase-card__meta">
                <span class="sf-phrase-card__label">排序：</span>
                <span class="sf-phrase-card__value">{{ row.SortOrder || orderOf(row) }}</span>
                <span class="sf-phrase-tag" :class="row.Enabled === 0 ? 'is-off' : 'is-on'">
                  {{ row.Enabled === 0 ? '停用' : '启用' }}
                </span>
              </div>
            </div>
            <div class="sf-phrase-card__ops">
              <el-button
                type="primary"
                class="sf-phrase-card__main"
                @click="openEdit(row)"
              >
                编辑
              </el-button>
              <div class="sf-phrase-card__links">
                <button
                  type="button"
                  class="sf-phrase-card__link"
                  :disabled="indexOf(row) <= 0"
                  @click="move(indexOf(row), -1)"
                >
                  上移
                </button>
                <button
                  type="button"
                  class="sf-phrase-card__link"
                  :disabled="indexOf(row) >= rows.length - 1"
                  @click="move(indexOf(row), 1)"
                >
                  下移
                </button>
                <button type="button" class="sf-phrase-card__link is-danger" @click="onDelete(row)">删除</button>
              </div>
            </div>
          </article>
          <el-empty
            v-if="!loading && !filtered.length"
            :description="rows.length ? '没有符合条件的常用语' : '暂无常用语'"
            :image-size="72"
          />
        </div>
      </div>
    </div>

    <el-drawer
      v-model="dlg"
      :title="draft.Id ? '编辑常用语' : '新建常用语'"
      size="420px"
      destroy-on-close
    >
      <p class="sf-phrase-drawer__lead">内容会原样填入办理意见，最多 500 字。</p>
      <el-form label-position="top">
        <el-form-item label="内容" required>
          <el-input v-model="draft.Content" type="textarea" :rows="5" maxlength="500" show-word-limit />
        </el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="draftEnabled" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dlg = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
      </template>
    </el-drawer>
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import {
  deleteApprovalPhrase,
  listMyApprovalPhrases,
  saveApprovalPhrase,
  updateApprovalPhraseSort,
  type ApprovalPhraseRow
} from '@sail/api/approvalPhrase';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'SailApprovalPhrasePage' });

const loading = ref(false);
const saving = ref(false);
const rows = ref<ApprovalPhraseRow[]>([]);
const dlg = ref(false);
const keyword = ref('');
const statusFilter = ref('all');
const draft = reactive<ApprovalPhraseRow>({ Content: '', Enabled: 1 });

const draftEnabled = computed({
  get: () => draft.Enabled !== 0,
  set: v => {
    draft.Enabled = v ? 1 : 0;
  }
});

const enabledCount = computed(() => rows.value.filter(r => r.Enabled !== 0).length);
const disabledCount = computed(() => rows.value.filter(r => r.Enabled === 0).length);

const statusFilters = computed(() => [
  { code: 'all', name: '全部', count: rows.value.length },
  { code: 'on', name: '启用', count: enabledCount.value },
  { code: 'off', name: '停用', count: disabledCount.value }
]);

const filtered = computed(() => {
  const kw = keyword.value.trim().toLowerCase();
  return rows.value.filter(row => {
    if (statusFilter.value === 'on' && row.Enabled === 0) return false;
    if (statusFilter.value === 'off' && row.Enabled !== 0) return false;
    if (kw && !String(row.Content || '').toLowerCase().includes(kw)) return false;
    return true;
  });
});

function normalize(raw: Record<string, unknown>): ApprovalPhraseRow {
  return {
    Id: String(pickField(raw, 'Id', 'id') || ''),
    Content: String(pickField(raw, 'Content', 'content') || ''),
    SortOrder: Number(pickField(raw, 'SortOrder', 'sortOrder') || 0),
    Enabled: Number(pickField(raw, 'Enabled', 'enabled') ?? 1)
  };
}

function indexOf(row: ApprovalPhraseRow) {
  if (row.Id) {
    const byId = rows.value.findIndex(item => item.Id === row.Id);
    if (byId >= 0) return byId;
  }
  return rows.value.findIndex(item => item === row || (item.Content === row.Content && item.SortOrder === row.SortOrder));
}

function orderOf(row: ApprovalPhraseRow) {
  const i = indexOf(row);
  return i < 0 ? '-' : i + 1;
}

async function reload() {
  loading.value = true;
  try {
    const data = await listMyApprovalPhrases(false);
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    const list = Array.isArray(r.entity) ? r.entity : [];
    rows.value = list.map(x => normalize(x));
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
    rows.value = [];
  } finally {
    loading.value = false;
  }
}

function openEdit(row?: ApprovalPhraseRow) {
  draft.Id = row?.Id || '';
  draft.Content = row?.Content || '';
  draft.Enabled = row?.Enabled === 0 ? 0 : 1;
  dlg.value = true;
}

async function onSave() {
  if (!String(draft.Content || '').trim()) {
    ElMessage.warning('请填写内容');
    return;
  }
  saving.value = true;
  try {
    await saveApprovalPhrase({
      Id: draft.Id || undefined,
      Content: draft.Content,
      Enabled: draft.Enabled
    });
    ElMessage.success('已保存');
    dlg.value = false;
    await reload();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function onDelete(row: ApprovalPhraseRow) {
  const id = String(row.Id || '');
  if (!id) return;
  try {
    await ElMessageBox.confirm('确认删除该常用语？', '提示', { type: 'warning' });
    await deleteApprovalPhrase(id);
    ElMessage.success('已删除');
    await reload();
  } catch {
    /* cancel */
  }
}

async function move(index: number, delta: number) {
  const next = index + delta;
  if (index < 0 || next < 0 || next >= rows.value.length) return;
  const copy = [...rows.value];
  const [item] = copy.splice(index, 1);
  copy.splice(next, 0, item!);
  rows.value = copy;
  try {
    await updateApprovalPhraseSort(copy.map(x => String(x.Id || '')).filter(Boolean));
    await reload();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
    await reload();
  }
}

onMounted(() => {
  void reload();
});
</script>

<style scoped>
.sf-phrase-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-phrase {
  display: flex;
  min-height: 0;
  flex: 1;
  height: 100%;
}
.sf-phrase-side {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-height: 0;
  overflow: auto;
}
.sf-phrase-side__label {
  margin-bottom: 8px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-text-color-regular);
}
.sf-phrase-side__item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
  margin-top: 4px;
  padding: 8px 10px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-regular);
  cursor: pointer;
  font-size: 13px;
  text-align: left;
}
.sf-phrase-side__item em {
  font-style: normal;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-phrase-side__item.is-active {
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-weight: 600;
}
.sf-phrase-note {
  margin: 0;
  padding: 10px 12px;
  border-radius: 10px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.55;
}
.sf-phrase-main {
  flex: 1;
  min-width: 0;
  min-height: 0;
  padding: 0 4px 12px 12px;
  overflow: auto;
}
.sf-phrase-hero {
  display: grid;
  grid-template-columns: minmax(0, 1.2fr) minmax(220px, 280px);
  gap: 12px;
  align-items: center;
  margin-bottom: 14px;
  padding: 16px 18px;
  border-radius: 12px;
  background: linear-gradient(120deg, var(--oa-accent), var(--oa-accent-2) 58%, var(--oa-accent-2));
  color: #fff;
}
.sf-phrase-hero p {
  margin: 6px 0 0;
  color: rgba(255, 255, 255, 0.78);
  font-size: 13px;
}
.sf-phrase-search { width: 100%; }
.sf-phrase-hero :deep(.el-input__wrapper) {
  background: #fff;
  box-shadow: none;
}
.sf-phrase-hero :deep(.el-input__inner) {
  color: var(--el-text-color-primary);
}
.sf-phrase-stats {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
  margin-bottom: 14px;
}
.sf-phrase-stat {
  padding: 12px 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-fill-color-blank);
}
.sf-phrase-stat span {
  display: block;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-phrase-stat b {
  display: block;
  margin-top: 4px;
  font-size: 22px;
}
.sf-phrase-list {
  display: flex;
  flex-direction: column;
  gap: 10px;
  min-height: 120px;
}
.sf-phrase-card {
  display: grid;
  grid-template-columns: 42px minmax(0, 1fr) auto;
  gap: 12px;
  align-items: start;
  padding: 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
}
.sf-phrase-card.is-off { opacity: 0.72; }
.sf-phrase-card__order {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  background: var(--oa-accent);
  color: #fff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 700;
}
.sf-phrase-card.is-off .sf-phrase-card__order { background: #7b8798; }
.sf-phrase-card__text {
  font-size: 15px;
  font-weight: 600;
  line-height: 1.5;
  color: var(--el-text-color-primary);
}
.sf-phrase-card__meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  margin-top: 8px;
  font-size: 12px;
}
.sf-phrase-card__label { color: var(--el-text-color-secondary); }
.sf-phrase-card__value { color: #666; }
.sf-phrase-tag {
  padding: 2px 7px;
  border-radius: 999px;
  font-size: 11px;
}
.sf-phrase-tag.is-on { background: #e5f5f1; color: #0f7a6c; }
.sf-phrase-tag.is-off { background: #eef1f5; color: #7b8798; }
.sf-phrase-card__ops {
  display: flex;
  flex-direction: column;
  align-items: stretch;
  gap: 8px;
  min-width: 88px;
}
.sf-phrase-card__main { width: 88px; }
.sf-phrase-card__links {
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 2px;
}
.sf-phrase-card__link {
  border: 0;
  background: transparent;
  color: var(--el-color-primary);
  cursor: pointer;
  font-size: 12px;
  padding: 0;
}
.sf-phrase-card__link:disabled {
  color: var(--el-text-color-placeholder);
  cursor: not-allowed;
}
.sf-phrase-card__link.is-danger { color: var(--el-color-danger); }
.sf-phrase-drawer__lead {
  margin: 0 0 12px;
  color: var(--el-text-color-secondary);
  font-size: 13px;
}
@media (max-width: 900px) {
  .sf-phrase-hero,
  .sf-phrase-stats,
  .sf-phrase-card {
    grid-template-columns: 1fr;
  }
  .sf-phrase-card__ops { align-items: flex-start; }
  .sf-phrase-card__links { align-items: flex-start; flex-direction: row; gap: 10px; }
}
</style>
