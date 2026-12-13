<template>
  <formcard :title="pageTitle" width="" flex stretch>
    <OaMailShell
      v-model="activeTab"
      :stats="stats"
      :compose-disabled="false"
      @compose="openCompose()"
      @update:model-value="onFolderChange"
    >
      <template #header>
        <div class="oa-mail-top">
          <el-radio-group v-if="deptMode" v-model="identity" size="small" @change="reloadAll">
            <el-radio-button label="">个人邮箱</el-radio-button>
            <el-radio-button v-for="d in deptIdentities" :key="d.value" :label="d.value">
              {{ d.label }}
            </el-radio-button>
          </el-radio-group>
          <div class="oa-mail-top__grow" />
          <el-button v-if="deptMode && currentDeptCode" size="small" @click="openAgentDlg">部门代理</el-button>
        </div>
      </template>

      <template v-if="activeTab === 'attach'">
        <OaMailAttachPane
          v-model:keyword="attachKeyword"
          :rows="attachRows"
          :loading="loading"
          @search="loadAttach"
          @open-mail="openMailByAttach"
        />
      </template>

      <template v-else>
        <OaMailToolbar
          v-model:keyword="keyword"
          v-model:selected-ids="selectedIds"
          :row-ids="rowIds"
          :total="total"
          :folder="activeTab"
          :unread-only="unreadOnly"
          :show-forward="true"
          @search="reload"
          @toggle-unread="toggleUnread"
          @mark-all-read="doMarkAllRead"
          @delete="doBatchDelete"
          @forward="doForwardSelected"
          @move="doMove"
        />
        <OaMailList
          v-model:selected-ids="selectedIds"
          :rows="rows"
          :loading="loading"
          :folder="activeTab"
          @open="onRowClick"
        />
        <div class="oa-mail-pager">
          <el-pagination
            background
            layout="total, prev, pager, next"
            :total="total"
            v-model:current-page="pageIndex"
            :page-size="pageSize"
            @current-change="reload"
          />
        </div>
      </template>
    </OaMailShell>

    <el-dialog v-model="composeVisible" :title="composeMode === 'edit' ? '编辑草稿' : '写信'" width="720px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="收件人">
          <el-input v-model="compose.receiversTo" placeholder="Account，逗号分隔" />
        </el-form-item>
        <el-form-item label="抄送">
          <el-input v-model="compose.receiversCc" placeholder="可选" />
        </el-form-item>
        <el-form-item label="主题">
          <el-input v-model="compose.title" />
        </el-form-item>
        <el-form-item label="级别">
          <el-select v-model="compose.msgLevel" style="width: 140px">
            <el-option :value="0" label="普通" />
            <el-option :value="1" label="重要" />
            <el-option :value="2" label="紧急" />
          </el-select>
        </el-form-item>
        <el-form-item label="正文">
          <el-input v-model="compose.content" type="textarea" :rows="10" />
        </el-form-item>
        <el-form-item label="附件">
          <el-upload :auto-upload="false" :show-file-list="true" multiple :on-change="onAttachChange">
            <el-button>选择文件</el-button>
          </el-upload>
          <div v-if="compose.attachFileIds?.length" class="oa-attach-tips">
            已挂 {{ compose.attachFileIds.length }} 个附件（上传后绑定 FileId）
          </div>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="composeVisible = false">取消</el-button>
        <el-button @click="doSaveDraft">存草稿</el-button>
        <el-button type="primary" :loading="saving" @click="doSend">发送</el-button>
      </template>
    </el-dialog>

    <el-drawer v-model="readVisible" size="50%" title="读信" destroy-on-close>
      <template v-if="current">
        <h3>{{ current.title || current.Title }}</h3>
        <p class="oa-meta">
          {{ current.senderName || current.SenderName || current.sender }} ·
          {{ current.sendTime || current.SendTime || current.createTime }}
        </p>
        <div class="oa-content" v-html="current.content || current.Content || ''" />
        <div class="oa-read-actions">
          <el-button type="primary" @click="replyFromCurrent">回复</el-button>
          <el-button @click="forwardFromCurrent">转发</el-button>
        </div>
      </template>
    </el-drawer>

    <el-dialog v-model="agentVisible" title="部门邮箱代理" width="480px">
      <el-form label-width="100px">
        <el-form-item label="本部门">
          <el-input v-model="agentForm.deptCode" disabled />
        </el-form-item>
        <el-form-item label="代理部门">
          <el-input v-model="agentForm.agentDeptCode" placeholder="OrgNo" />
        </el-form-item>
        <el-form-item label="代理用户">
          <el-input v-model="agentForm.agentAccount" placeholder="Account，可选" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="doCancelAgent">取消代理</el-button>
        <el-button type="primary" @click="doSetAgent">保存代理</el-button>
      </template>
    </el-dialog>
  </formcard>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue';
import { useRoute } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import { fetchUploadFile } from '@/service/api/sys-infra';
import * as api from '../../api/mail';
import OaMailShell from './components/OaMailShell.vue';
import OaMailToolbar from './components/OaMailToolbar.vue';
import OaMailList from './components/OaMailList.vue';
import OaMailAttachPane from './components/OaMailAttachPane.vue';
import { mailIdOf } from './components/mailTimeGroups';

defineOptions({ name: 'OaInternalMailPage' });

const route = useRoute();
const deptMode = computed(
  () => String(route.query.mode || '') === 'dept' || String(route.path || '').endsWith('/dept')
);
const pageTitle = computed(() => (deptMode.value ? '部门邮箱' : '内部邮箱'));

const activeTab = ref('inbox');
const loading = ref(false);
const saving = ref(false);
const rows = ref([]);
const total = ref(0);
const pageIndex = ref(1);
const pageSize = ref(20);
const keyword = ref('');
const unreadOnly = ref(false);
const selectedIds = ref([]);
const stats = ref({});
const identity = ref('');
const myDeptCodes = ref([]);
const deptIdentities = ref([]);

const attachKeyword = ref('');
const attachRows = ref([]);

const composeVisible = ref(false);
const composeMode = ref('new');
const compose = reactive({
  draftId: '',
  parentId: '',
  title: '',
  content: '',
  receiversTo: '',
  receiversCc: '',
  receiversBcc: '',
  msgLevel: 0,
  attachFileIds: []
});

const readVisible = ref(false);
const current = ref(null);

const agentVisible = ref(false);
const agentForm = reactive({ deptCode: '', agentDeptCode: '', agentAccount: '' });

const currentDeptCode = computed(() => {
  const id = identity.value;
  if (id && id.startsWith('dept@')) return id.slice(5);
  return '';
});

const rowIds = computed(() => rows.value.map(r => mailIdOf(r)).filter(Boolean));

function identityPayload() {
  const payload = { myDeptCodes: myDeptCodes.value };
  if (identity.value) payload.identity = identity.value;
  return payload;
}

function pickData(res) {
  return res?.data ?? res ?? {};
}

async function loadStats() {
  try {
    const res = await api.folderStats(identityPayload());
    stats.value = pickData(res) || {};
  } catch {
    stats.value = {};
  }
}

async function reload() {
  if (activeTab.value === 'attach') {
    await loadAttach();
    return;
  }
  loading.value = true;
  selectedIds.value = [];
  try {
    const q = {
      ...identityPayload(),
      pageIndex: pageIndex.value,
      pageSize: pageSize.value,
      keyword: keyword.value || undefined,
      unreadOnly: unreadOnly.value || undefined
    };
    let res;
    if (activeTab.value === 'inbox') res = await api.listInbox(q);
    else if (activeTab.value === 'draft') res = await api.listDraft(q);
    else if (activeTab.value === 'outbox') res = await api.listOutbox(q);
    else res = await api.listTrash(q);
    const data = pickData(res);
    rows.value = data?.items ?? data?.Items ?? [];
    total.value = data?.total ?? data?.Total ?? 0;
    await loadStats();
  } catch (e) {
    ElMessage.error(e?.message || '加载失败');
  } finally {
    loading.value = false;
  }
}

async function reloadAll() {
  pageIndex.value = 1;
  await reload();
}

async function onFolderChange() {
  pageIndex.value = 1;
  unreadOnly.value = false;
  selectedIds.value = [];
  await reload();
}

function toggleUnread() {
  unreadOnly.value = !unreadOnly.value;
  pageIndex.value = 1;
  reload();
}

async function loadAttach() {
  loading.value = true;
  try {
    const res = await api.queryAttach({
      ...identityPayload(),
      keyword: attachKeyword.value || undefined,
      pageIndex: 1,
      pageSize: 100
    });
    const data = pickData(res);
    attachRows.value = data?.items ?? data?.Items ?? [];
  } catch (e) {
    ElMessage.error(e?.message || '附件加载失败');
  } finally {
    loading.value = false;
  }
}

async function openMailByAttach(row) {
  const id = row.mailId || row.MailId;
  if (!id) return;
  try {
    const res = await api.showMail({ id, ...identityPayload() });
    const data = pickData(res);
    current.value = data?.mail || data?.Mail || data;
    readVisible.value = true;
  } catch (e) {
    ElMessage.error(e?.message || '打开失败');
  }
}

function openCompose(seed = {}) {
  composeMode.value = seed.draftId ? 'edit' : 'new';
  Object.assign(compose, {
    draftId: '',
    parentId: '',
    title: '',
    content: '',
    receiversTo: '',
    receiversCc: '',
    receiversBcc: '',
    msgLevel: 0,
    attachFileIds: [],
    ...seed
  });
  composeVisible.value = true;
}

async function onAttachChange(uploadFile) {
  const file = uploadFile.raw;
  if (!file) return;
  try {
    const { data, error } = await fetchUploadFile(file);
    if (error) throw error;
    const id = data?.id || data?.Id || data?.fileId;
    compose.attachFileIds.push({
      fileId: id,
      name: file.name,
      fileSize: file.size
    });
  } catch (e) {
    ElMessage.error(e?.message || '附件上传失败');
  }
}

async function doSend() {
  saving.value = true;
  try {
    await api.sendMail({ ...compose, ...identityPayload() });
    ElMessage.success('已发送');
    composeVisible.value = false;
    activeTab.value = 'outbox';
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '发送失败');
  } finally {
    saving.value = false;
  }
}

async function doSaveDraft() {
  try {
    await api.saveDraft({ ...compose, ...identityPayload() });
    ElMessage.success('草稿已保存');
    composeVisible.value = false;
    activeTab.value = 'draft';
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '保存失败');
  }
}

async function onRowClick(row) {
  const id = mailIdOf(row);
  if (activeTab.value === 'draft') {
    openCompose({
      draftId: id,
      title: row.title || row.Title,
      content: row.content || row.Content,
      receiversTo: row.receiversTo || row.ReceiversTo,
      receiversCc: row.receiversCc || row.ReceiversCc,
      receiversBcc: row.receiversBcc || row.ReceiversBcc,
      msgLevel: row.msgLevel ?? row.MsgLevel ?? 0
    });
    return;
  }
  try {
    const res = await api.showMail({ id, ...identityPayload() });
    const data = pickData(res);
    current.value = data?.mail || data?.Mail || data;
    readVisible.value = true;
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '打开失败');
  }
}

function replyFromCurrent() {
  const m = current.value || {};
  openCompose({
    parentId: m.id || m.Id,
    title: m.title || m.Title,
    receiversTo: m.sender || m.Sender,
    content: `<p><br/></p><hr/><blockquote>${m.content || m.Content || ''}</blockquote>`
  });
  readVisible.value = false;
}

function forwardFromCurrent() {
  const m = current.value || {};
  openCompose({
    parentId: m.id || m.Id,
    title: `Fw: ${m.title || m.Title || ''}`,
    content: m.content || m.Content || ''
  });
  readVisible.value = false;
}

async function doForwardSelected() {
  const id = selectedIds.value[0];
  const row = rows.value.find(r => mailIdOf(r) === id);
  if (!row) return;
  try {
    const res = await api.showMail({ id, ...identityPayload() });
    const data = pickData(res);
    current.value = data?.mail || data?.Mail || data;
    forwardFromCurrent();
  } catch (e) {
    ElMessage.error(e?.message || '转发失败');
  }
}

async function doBatchDelete() {
  if (!selectedIds.value.length) return;
  try {
    if (activeTab.value === 'trash' || activeTab.value === 'draft') {
      await ElMessageBox.confirm('彻底删除后不可恢复', '确认');
      for (const id of selectedIds.value) {
        await api.purgeMail({ id, ...identityPayload() });
      }
    } else {
      for (const id of selectedIds.value) {
        await api.toTrash({ id, ...identityPayload() });
      }
    }
    ElMessage.success('已处理');
    await reload();
  } catch (e) {
    if (e !== 'cancel') ElMessage.error(e?.message || '操作失败');
  }
}

async function doMarkAllRead() {
  try {
    await api.markAllRead({ ...identityPayload(), folder: activeTab.value === 'trash' ? 'trash' : 'inbox' });
    ElMessage.success('已全部标为已读');
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '操作失败');
  }
}

async function doMove(target) {
  if (!selectedIds.value.length) return;
  try {
    await api.moveTo({ ...identityPayload(), ids: selectedIds.value, target });
    ElMessage.success('已移动');
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '移动失败');
  }
}

async function openAgentDlg() {
  agentForm.deptCode = currentDeptCode.value;
  agentForm.agentDeptCode = '';
  agentForm.agentAccount = '';
  try {
    const res = await api.getAgent({ deptCode: agentForm.deptCode });
    const list = res?.data ?? res ?? [];
    const first = Array.isArray(list) ? list[0] : null;
    if (first) {
      agentForm.agentDeptCode = first.agentDeptCode || first.AgentDeptCode || '';
      agentForm.agentAccount = first.agentAccount || first.AgentAccount || '';
    }
  } catch {
    /* ignore */
  }
  agentVisible.value = true;
}

async function doSetAgent() {
  await api.setAgent({ ...agentForm, myDeptCodes: myDeptCodes.value });
  ElMessage.success('代理已保存');
  agentVisible.value = false;
  await loadDeptIdentities();
}

async function doCancelAgent() {
  await api.cancelAgent({ deptCode: agentForm.deptCode, myDeptCodes: myDeptCodes.value });
  ElMessage.success('已取消代理');
  agentVisible.value = false;
  await loadDeptIdentities();
}

async function loadDeptIdentities() {
  if (!deptMode.value) return;
  try {
    const res = await api.listAgentDepts({ myDeptCodes: myDeptCodes.value });
    const list = res?.data ?? res ?? [];
    const codes = new Set(myDeptCodes.value);
    for (const row of list) {
      const c = row.deptCode || row.DeptCode;
      if (c) codes.add(c);
    }
    deptIdentities.value = [...codes].map(c => ({ value: `dept@${c}`, label: `部门 ${c}` }));
  } catch {
    deptIdentities.value = myDeptCodes.value.map(c => ({ value: `dept@${c}`, label: `部门 ${c}` }));
  }
}

onMounted(async () => {
  const qDepts = route.query.deptCodes;
  if (typeof qDepts === 'string' && qDepts) {
    myDeptCodes.value = qDepts.split(',').map(s => s.trim()).filter(Boolean);
  }
  await loadDeptIdentities();
  await reload();
});
</script>

<style scoped>
.oa-mail-top {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.oa-mail-top__grow {
  flex: 1;
}
.oa-mail-pager {
  display: flex;
  justify-content: flex-end;
  padding: 8px 12px;
  border-top: 1px solid var(--el-border-color);
}
.oa-meta {
  color: var(--el-text-color-secondary);
  font-size: 13px;
}
.oa-content {
  margin-top: 12px;
  line-height: 1.6;
  word-break: break-word;
}
.oa-read-actions {
  margin-top: 16px;
  display: flex;
  gap: 8px;
}
.oa-attach-tips {
  margin-top: 6px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
