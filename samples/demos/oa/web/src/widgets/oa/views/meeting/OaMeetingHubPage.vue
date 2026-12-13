<template>
  <div class="oa-meet-page">
    <menupanel title="会议管理" v-model="section" :nav-groups="navGroups" :keep-alive="false">
      <template #apply>
        <div class="oa-meet-pane">
          <div class="oa-meet-toolbar">
            <el-input
              v-model="keyword"
              clearable
              placeholder="搜索会议名称"
              style="width: 220px"
              @keyup.enter="reload"
            />
            <div class="oa-meet-toolbar__grow" />
            <el-button type="primary" @click="openEdit()">新建会议</el-button>
          </div>
          <div class="oa-meet-body" v-loading="loading">
            <el-table :data="rows" height="100%" stripe @row-click="openDetail">
              <el-table-column label="会议名称" min-width="180">
                <template #default="{ row }">{{ row.title || row.Title }}</template>
              </el-table-column>
              <el-table-column label="会议室" width="120">
                <template #default="{ row }">{{ row.roomName || row.RoomName }}</template>
              </el-table-column>
              <el-table-column label="开始" width="160">
                <template #default="{ row }">{{ row.startAt || row.StartAt }}</template>
              </el-table-column>
              <el-table-column label="结束" width="160">
                <template #default="{ row }">{{ row.endAt || row.EndAt }}</template>
              </el-table-column>
              <el-table-column label="状态" width="90">
                <template #default="{ row }">
                  <el-tag size="small">{{ statusLabel(row.status || row.Status) }}</el-tag>
                </template>
              </el-table-column>
              <el-table-column label="操作" width="260" fixed="right">
                <template #default="{ row }">
                  <el-button link type="primary" @click.stop="openDetail(row)">详情</el-button>
                  <el-button v-if="canEdit(row)" link @click.stop="openEdit(row)">编辑</el-button>
                  <el-button v-if="canSubmit(row)" link type="success" @click.stop="doSubmit(row)">提交</el-button>
                  <el-button link type="danger" @click.stop="doDelete(row)">删除</el-button>
                </template>
              </el-table-column>
            </el-table>
          </div>
          <div class="oa-meet-pager">
            <el-pagination
              background
              layout="total, prev, pager, next"
              :total="total"
              v-model:current-page="pageIndex"
              :page-size="pageSize"
              @current-change="reload"
            />
          </div>
        </div>
      </template>

      <template #attend>
        <div class="oa-meet-pane">
          <div class="oa-meet-toolbar">
            <el-input
              v-model="keyword"
              clearable
              placeholder="搜索会议名称"
              style="width: 220px"
              @keyup.enter="reload"
            />
            <div class="oa-meet-toolbar__grow" />
            <el-button type="primary" @click="openEdit()">新建会议</el-button>
          </div>
          <div class="oa-meet-body" v-loading="loading">
            <el-table :data="rows" height="100%" stripe @row-click="openDetail">
              <el-table-column label="会议名称" min-width="180">
                <template #default="{ row }">{{ row.title || row.Title }}</template>
              </el-table-column>
              <el-table-column label="会议室" width="120">
                <template #default="{ row }">{{ row.roomName || row.RoomName }}</template>
              </el-table-column>
              <el-table-column label="开始" width="160">
                <template #default="{ row }">{{ row.startAt || row.StartAt }}</template>
              </el-table-column>
              <el-table-column label="结束" width="160">
                <template #default="{ row }">{{ row.endAt || row.EndAt }}</template>
              </el-table-column>
              <el-table-column label="状态" width="90">
                <template #default="{ row }">
                  <el-tag size="small">{{ statusLabel(row.status || row.Status) }}</el-tag>
                </template>
              </el-table-column>
              <el-table-column label="操作" width="260" fixed="right">
                <template #default="{ row }">
                  <el-button link type="primary" @click.stop="openDetail(row)">详情</el-button>
                  <el-button v-if="canEdit(row)" link @click.stop="openEdit(row)">编辑</el-button>
                  <el-button v-if="canSubmit(row)" link type="success" @click.stop="doSubmit(row)">提交</el-button>
                  <el-button link type="danger" @click.stop="doDelete(row)">删除</el-button>
                </template>
              </el-table-column>
            </el-table>
          </div>
          <div class="oa-meet-pager">
            <el-pagination
              background
              layout="total, prev, pager, next"
              :total="total"
              v-model:current-page="pageIndex"
              :page-size="pageSize"
              @current-change="reload"
            />
          </div>
        </div>
      </template>

      <template #all>
        <div class="oa-meet-pane">
          <div class="oa-meet-toolbar">
            <el-input
              v-model="keyword"
              clearable
              placeholder="搜索会议名称"
              style="width: 220px"
              @keyup.enter="reload"
            />
            <div class="oa-meet-toolbar__grow" />
            <el-button type="primary" @click="openEdit()">新建会议</el-button>
          </div>
          <div class="oa-meet-body" v-loading="loading">
            <el-table :data="rows" height="100%" stripe @row-click="openDetail">
              <el-table-column label="会议名称" min-width="180">
                <template #default="{ row }">{{ row.title || row.Title }}</template>
              </el-table-column>
              <el-table-column label="会议室" width="120">
                <template #default="{ row }">{{ row.roomName || row.RoomName }}</template>
              </el-table-column>
              <el-table-column label="开始" width="160">
                <template #default="{ row }">{{ row.startAt || row.StartAt }}</template>
              </el-table-column>
              <el-table-column label="结束" width="160">
                <template #default="{ row }">{{ row.endAt || row.EndAt }}</template>
              </el-table-column>
              <el-table-column label="状态" width="90">
                <template #default="{ row }">
                  <el-tag size="small">{{ statusLabel(row.status || row.Status) }}</el-tag>
                </template>
              </el-table-column>
              <el-table-column label="操作" width="320" fixed="right">
                <template #default="{ row }">
                  <el-button link type="primary" @click.stop="openDetail(row)">详情</el-button>
                  <el-button v-if="canEdit(row)" link @click.stop="openEdit(row)">编辑</el-button>
                  <el-button v-if="canSubmit(row)" link type="success" @click.stop="doSubmit(row)">提交</el-button>
                  <el-button link type="success" @click.stop="doApprove(row)">批准</el-button>
                  <el-button link type="warning" @click.stop="doReject(row)">驳回</el-button>
                  <el-button link type="danger" @click.stop="doDelete(row)">删除</el-button>
                </template>
              </el-table-column>
            </el-table>
          </div>
          <div class="oa-meet-pager">
            <el-pagination
              background
              layout="total, prev, pager, next"
              :total="total"
              v-model:current-page="pageIndex"
              :page-size="pageSize"
              @current-change="reload"
            />
          </div>
        </div>
      </template>

      <template #receipts>
        <div class="oa-meet-pane">
          <div class="oa-meet-body" v-loading="loading">
            <el-table :data="receipts" height="100%" stripe>
              <el-table-column label="会议Id" min-width="220">
                <template #default="{ row }">{{ row.meetingId || row.MeetingId }}</template>
              </el-table-column>
              <el-table-column label="是否参加" width="100">
                <template #default="{ row }">{{ attendLabel(row.isAttend ?? row.IsAttend) }}</template>
              </el-table-column>
              <el-table-column label="备注" min-width="140">
                <template #default="{ row }">{{ row.remark || row.Remark }}</template>
              </el-table-column>
              <el-table-column label="操作" width="200">
                <template #default="{ row }">
                  <el-button link type="success" @click="doReply(row, 1)">参加</el-button>
                  <el-button link type="warning" @click="doReply(row, 0)">不参加</el-button>
                </template>
              </el-table-column>
            </el-table>
          </div>
        </div>
      </template>

      <template #rooms>
        <div class="oa-meet-pane">
          <div class="oa-meet-toolbar">
            <div class="oa-meet-toolbar__grow" />
            <el-button type="primary" @click="openRoom()">新建会议室</el-button>
          </div>
          <div class="oa-meet-body" v-loading="loading">
            <el-table :data="rooms" height="100%" stripe>
              <el-table-column label="名称" min-width="160">
                <template #default="{ row }">{{ row.name || row.Name }}</template>
              </el-table-column>
              <el-table-column label="容量" width="90">
                <template #default="{ row }">{{ row.capacity ?? row.Capacity }}</template>
              </el-table-column>
              <el-table-column label="设备" min-width="160">
                <template #default="{ row }">{{ row.equipment || row.Equipment }}</template>
              </el-table-column>
              <el-table-column label="启用" width="80">
                <template #default="{ row }">
                  <el-tag :type="(row.enabled ?? row.Enabled) === 1 ? 'success' : 'info'" size="small">
                    {{ (row.enabled ?? row.Enabled) === 1 ? '是' : '否' }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column label="操作" width="140">
                <template #default="{ row }">
                  <el-button link type="primary" @click="openRoom(row)">编辑</el-button>
                  <el-button link type="danger" @click="doDeleteRoom(row)">删除</el-button>
                </template>
              </el-table-column>
            </el-table>
          </div>
        </div>
      </template>

      <template #schedule>
        <div class="oa-meet-pane">
          <div class="oa-meet-toolbar">
            <el-date-picker v-model="scheduleRange" type="daterange" value-format="YYYY-MM-DD" />
            <el-select v-model="scheduleRoomId" clearable placeholder="全部会议室" style="width: 180px">
              <el-option
                v-for="r in rooms"
                :key="r.id || r.Id"
                :label="r.name || r.Name"
                :value="r.id || r.Id"
              />
            </el-select>
            <el-button type="primary" @click="loadSchedule">查询</el-button>
          </div>
          <div class="oa-meet-body" v-loading="loading">
            <el-table :data="scheduleItems" height="100%" stripe>
              <el-table-column label="会议" min-width="160">
                <template #default="{ row }">{{ row.title || row.Title }}</template>
              </el-table-column>
              <el-table-column label="会议室" width="140">
                <template #default="{ row }">{{ row.roomName || row.RoomName }}</template>
              </el-table-column>
              <el-table-column label="开始" width="170">
                <template #default="{ row }">{{ row.startAt || row.StartAt }}</template>
              </el-table-column>
              <el-table-column label="结束" width="170">
                <template #default="{ row }">{{ row.endAt || row.EndAt }}</template>
              </el-table-column>
              <el-table-column label="申请人" width="120">
                <template #default="{ row }">
                  {{ row.applicantName || row.ApplicantName || row.applicant }}
                </template>
              </el-table-column>
              <el-table-column label="状态" width="100">
                <template #default="{ row }">{{ statusLabel(row.status || row.Status) }}</template>
              </el-table-column>
            </el-table>
          </div>
        </div>
      </template>
    </menupanel>

    <el-dialog v-model="roomVisible" :title="roomForm.id ? '编辑会议室' : '新建会议室'" width="480px">
      <el-form label-width="90px">
        <el-form-item label="名称"><el-input v-model="roomForm.name" /></el-form-item>
        <el-form-item label="容量"><el-input-number v-model="roomForm.capacity" :min="0" /></el-form-item>
        <el-form-item label="设备"><el-input v-model="roomForm.equipment" /></el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="roomForm.enabled" :active-value="1" :inactive-value="0" />
        </el-form-item>
        <el-form-item label="备注"><el-input v-model="roomForm.remark" type="textarea" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="roomVisible = false">取消</el-button>
        <el-button type="primary" @click="doSaveRoom">保存</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="editVisible" :title="form.id ? '编辑会议' : '新建会议'" width="720px" destroy-on-close>
      <el-form label-width="100px">
        <el-form-item label="会议名称" required><el-input v-model="form.title" /></el-form-item>
        <el-form-item label="会议室" required>
          <el-select v-model="form.roomId" style="width: 100%">
            <el-option
              v-for="r in enabledRooms"
              :key="r.id || r.Id"
              :label="r.name || r.Name"
              :value="r.id || r.Id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="起止时间" required>
          <el-date-picker
            v-model="timeRange"
            type="datetimerange"
            value-format="YYYY-MM-DDTHH:mm:ss"
            start-placeholder="开始"
            end-placeholder="结束"
          />
        </el-form-item>
        <el-form-item label="参会人">
          <el-input v-model="attendeeText" placeholder="Account，逗号分隔" />
        </el-form-item>
        <el-form-item label="议题"><el-input v-model="form.topic" type="textarea" :rows="2" /></el-form-item>
        <el-form-item label="内容"><el-input v-model="form.content" type="textarea" :rows="3" /></el-form-item>
        <el-form-item label="布置要求"><el-input v-model="form.setupReq" type="textarea" :rows="2" /></el-form-item>
        <el-form-item label="附件">
          <el-upload :auto-upload="false" multiple :on-change="onAttachChange">
            <el-button>选择文件</el-button>
          </el-upload>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="doSave">保存草稿</el-button>
      </template>
    </el-dialog>

    <el-drawer v-model="detailVisible" size="52%" title="会议详情" destroy-on-close>
      <template v-if="detail?.meeting || detail?.Meeting">
        <h3>{{ mField('title') }}</h3>
        <p class="oa-meta">
          {{ mField('roomName') }} · {{ statusLabel(mField('status')) }} ·
          {{ mField('startAt') }} ~ {{ mField('endAt') }}
        </p>
        <p><b>议题</b> {{ mField('topic') }}</p>
        <div class="oa-content" v-html="mField('content') || ''" />

        <h4>参会人</h4>
        <el-tag v-for="a in detailAttendees" :key="a.account || a.Account" size="small" class="oa-tag">
          {{ a.displayName || a.DisplayName || a.account || a.Account }}
        </el-tag>

        <h4>回执</h4>
        <el-table :data="detailReceipts" size="small">
          <el-table-column label="人">
            <template #default="{ row }">{{ row.displayName || row.DisplayName || row.account }}</template>
          </el-table-column>
          <el-table-column label="参加" width="90">
            <template #default="{ row }">{{ attendLabel(row.isAttend ?? row.IsAttend) }}</template>
          </el-table-column>
        </el-table>

        <h4>参会记录</h4>
        <el-button size="small" @click="doAddRecord">登记本人到场</el-button>
        <el-table :data="detailRecords" size="small" style="margin-top: 8px">
          <el-table-column label="人">
            <template #default="{ row }">{{ row.displayName || row.DisplayName || row.account }}</template>
          </el-table-column>
          <el-table-column label="时间" width="170">
            <template #default="{ row }">{{ row.attendTime || row.AttendTime }}</template>
          </el-table-column>
        </el-table>
      </template>
    </el-drawer>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import menupanel from '@/ui/panels/menupanel.vue';
import { fetchUploadFile } from '@/service/api/sys-infra';
import * as api from '../../api/meeting';

defineOptions({ name: 'OaMeetingHubPage' });

const section = ref('apply');
const navGroups = [
  {
    key: 'meetings',
    label: '会议',
    items: [
      { key: 'apply', label: '我发起的' },
      { key: 'attend', label: '我参与的' },
      { key: 'all', label: '全部' },
      { key: 'receipts', label: '我的回执' }
    ]
  },
  {
    key: 'rooms-group',
    label: '会议室',
    items: [
      { key: 'rooms', label: '会议室' },
      { key: 'schedule', label: '会议室占用' }
    ]
  }
];

const loading = ref(false);
const saving = ref(false);
const rows = ref([]);
const rooms = ref([]);
const receipts = ref([]);
const scheduleItems = ref([]);
const total = ref(0);
const pageIndex = ref(1);
const pageSize = ref(20);
const keyword = ref('');
const scheduleRange = ref([]);
const scheduleRoomId = ref('');

const editVisible = ref(false);
const form = reactive(emptyForm());
const attendeeText = ref('');
const timeRange = ref(null);

const roomVisible = ref(false);
const roomForm = reactive({ id: '', name: '', capacity: 10, equipment: '', enabled: 1, remark: '' });

const detailVisible = ref(false);
const detail = ref(null);

const enabledRooms = computed(() => rooms.value.filter(r => (r.enabled ?? r.Enabled ?? 1) === 1));
const detailAttendees = computed(() => detail.value?.attendees || detail.value?.Attendees || []);
const detailReceipts = computed(() => detail.value?.receipts || detail.value?.Receipts || []);
const detailRecords = computed(() => detail.value?.attendRecords || detail.value?.AttendRecords || []);

function emptyForm() {
  return {
    id: '',
    title: '',
    roomId: '',
    topic: '',
    content: '',
    setupReq: '',
    attachFileIds: []
  };
}

function statusLabel(s) {
  return (
    {
      draft: '草稿',
      pending: '待审批',
      approved: '已批准',
      rejected: '已驳回',
      cancelled: '已取消'
    }[s] ||
    s ||
    ''
  );
}

function attendLabel(v) {
  if (v === 1) return '参加';
  if (v === 0) return '不参加';
  return '未回';
}

function canEdit(row) {
  const s = row.status || row.Status;
  return s === 'draft' || s === 'rejected';
}
function canSubmit(row) {
  return canEdit(row);
}

function mField(name) {
  const t = detail.value?.meeting || detail.value?.Meeting || {};
  const pascal = name[0].toUpperCase() + name.slice(1);
  return t[name] ?? t[pascal];
}

watch(section, () => {
  pageIndex.value = 1;
  reload();
});

async function loadRooms() {
  const res = await api.listRooms({ enabledOnly: false });
  rooms.value = res?.data ?? res ?? [];
}

async function loadSchedule() {
  loading.value = true;
  try {
    let from = scheduleRange.value?.[0];
    let to = scheduleRange.value?.[1];
    if (!from || !to) {
      const d = new Date();
      from = d.toISOString().slice(0, 10);
      const e = new Date(d.getTime() + 7 * 86400000);
      to = e.toISOString().slice(0, 10);
      scheduleRange.value = [from, to];
    }
    const res = await api.schedule({
      from: `${from}T00:00:00`,
      to: `${to}T23:59:59`,
      roomId: scheduleRoomId.value || undefined
    });
    scheduleItems.value = res?.data ?? res ?? [];
  } catch (e) {
    ElMessage.error(e?.message || '加载会议室占用失败');
  } finally {
    loading.value = false;
  }
}

async function reload() {
  if (section.value === 'rooms') {
    loading.value = true;
    try {
      await loadRooms();
    } catch (e) {
      ElMessage.warning(e?.message || '加载会议室失败（可能需管理员权限保存）');
      try {
        const res = await api.listRooms({ enabledOnly: true });
        rooms.value = res?.data ?? res ?? [];
      } catch {
        rooms.value = [];
      }
    } finally {
      loading.value = false;
    }
    return;
  }
  if (section.value === 'schedule') {
    await loadRooms();
    await loadSchedule();
    return;
  }
  if (section.value === 'receipts') {
    loading.value = true;
    try {
      const res = await api.myReceipts();
      receipts.value = res?.data ?? res ?? [];
    } catch (e) {
      ElMessage.error(e?.message || '加载回执失败');
    } finally {
      loading.value = false;
    }
    return;
  }

  loading.value = true;
  try {
    const q = { pageIndex: pageIndex.value, pageSize: pageSize.value, keyword: keyword.value || undefined };
    let res;
    if (section.value === 'apply') res = await api.listMineApply(q);
    else if (section.value === 'attend') res = await api.listMineAttend(q);
    else res = await api.listAll(q);
    const data = res?.data ?? res;
    rows.value = data?.items ?? data?.Items ?? [];
    total.value = data?.total ?? data?.Total ?? 0;
  } catch (e) {
    if (section.value === 'all') {
      ElMessage.warning(e?.message || '全部会议仅管理员可看');
      rows.value = [];
      total.value = 0;
    } else ElMessage.error(e?.message || '加载失败');
  } finally {
    loading.value = false;
  }
}

function openRoom(row) {
  Object.assign(roomForm, { id: '', name: '', capacity: 10, equipment: '', enabled: 1, remark: '' });
  if (row) {
    roomForm.id = row.id || row.Id;
    roomForm.name = row.name || row.Name;
    roomForm.capacity = row.capacity ?? row.Capacity ?? 10;
    roomForm.equipment = row.equipment || row.Equipment || '';
    roomForm.enabled = row.enabled ?? row.Enabled ?? 1;
    roomForm.remark = row.remark || row.Remark || '';
  }
  roomVisible.value = true;
}

async function doSaveRoom() {
  try {
    await api.saveRoom({ ...roomForm });
    ElMessage.success('已保存');
    roomVisible.value = false;
    await loadRooms();
  } catch (e) {
    ElMessage.error(e?.message || '保存失败');
  }
}

async function doDeleteRoom(row) {
  await ElMessageBox.confirm('确认删除会议室？', '确认');
  await api.deleteRoom({ id: row.id || row.Id });
  await loadRooms();
}

async function openEdit(row) {
  await loadRooms();
  Object.assign(form, emptyForm());
  attendeeText.value = '';
  timeRange.value = null;
  if (row) {
    form.id = row.id || row.Id;
    form.title = row.title || row.Title;
    form.roomId = row.roomId || row.RoomId;
    form.topic = row.topic || row.Topic;
    form.content = row.content || row.Content;
    form.setupReq = row.setupReq || row.SetupReq;
    const s = row.startAt || row.StartAt;
    const e = row.endAt || row.EndAt;
    if (s && e) timeRange.value = [s, e];
    try {
      const res = await api.getMeeting({ id: form.id });
      const data = res?.data ?? res;
      const list = data?.attendees || data?.Attendees || [];
      attendeeText.value = list.map(a => a.account || a.Account).filter(Boolean).join(',');
    } catch {
      /* ignore */
    }
  }
  editVisible.value = true;
}

async function onAttachChange(uploadFile) {
  const file = uploadFile.raw;
  if (!file) return;
  try {
    const { data, error } = await fetchUploadFile(file);
    if (error) throw error;
    form.attachFileIds.push({
      fileId: data?.id || data?.Id || data?.fileId,
      name: file.name,
      fileSize: file.size
    });
  } catch (e) {
    ElMessage.error(e?.message || '附件上传失败');
  }
}

async function doSave() {
  if (!timeRange.value?.[0] || !timeRange.value?.[1]) {
    ElMessage.warning('请选择起止时间');
    return;
  }
  saving.value = true;
  try {
    const attendees = attendeeText.value
      .split(/[,，;；\s]+/)
      .map(s => s.trim())
      .filter(Boolean)
      .map(account => ({ account, displayName: account }));
    await api.saveMeeting({
      ...form,
      id: form.id || undefined,
      startAt: timeRange.value[0],
      endAt: timeRange.value[1],
      attendees,
      attachFileIds: form.attachFileIds?.length ? form.attachFileIds : undefined
    });
    ElMessage.success('已保存');
    editVisible.value = false;
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '保存失败');
  } finally {
    saving.value = false;
  }
}

async function openDetail(row) {
  const id = row.id || row.Id;
  try {
    const res = await api.getMeeting({ id });
    detail.value = res?.data ?? res;
    detailVisible.value = true;
  } catch (e) {
    ElMessage.error(e?.message || '打开失败');
  }
}

async function doSubmit(row) {
  try {
    await api.submitMeeting({ id: row.id || row.Id });
    ElMessage.success('已提交');
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '提交失败');
  }
}

async function doApprove(row) {
  await api.approveMeeting({ id: row.id || row.Id });
  ElMessage.success('已批准');
  await reload();
}

async function doReject(row) {
  const { value } = await ElMessageBox.prompt('驳回意见', '驳回');
  await api.rejectMeeting({ id: row.id || row.Id, remark: value });
  ElMessage.success('已驳回');
  await reload();
}

async function doDelete(row) {
  await ElMessageBox.confirm('确认删除？', '确认');
  try {
    await api.deleteMeeting({ id: row.id || row.Id });
    ElMessage.success('已删除');
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '删除失败');
  }
}

async function doReply(row, isAttend) {
  await api.replyReceipt({ id: row.id || row.Id, isAttend });
  ElMessage.success('已回复');
  await reload();
}

async function doAddRecord() {
  const id = mField('id');
  await api.addAttendRecord({ meetingId: id });
  ElMessage.success('已登记');
  await openDetail({ id });
}

onMounted(async () => {
  try {
    await loadRooms();
  } catch {
    /* ignore */
  }
  await reload();
});
</script>

<style scoped>
.oa-meet-page {
  height: 100%;
  min-height: 0;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.oa-meet-page :deep(.menupanel) {
  flex: 1;
  min-height: 0;
  height: 100%;
}

.oa-meet-pane {
  display: flex;
  flex-direction: column;
  flex: 1;
  min-height: 0;
  height: 100%;
  padding: 8px 12px 12px;
  box-sizing: border-box;
}

.oa-meet-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  margin-bottom: 8px;
  flex-wrap: wrap;
  flex-shrink: 0;
}
.oa-meet-toolbar__grow {
  flex: 1;
}
.oa-meet-body {
  flex: 1;
  min-height: 0;
  overflow: hidden;
}
.oa-meet-pager {
  display: flex;
  justify-content: flex-end;
  padding-top: 8px;
  flex-shrink: 0;
}
.oa-meta {
  color: var(--el-text-color-secondary);
  font-size: 13px;
}
.oa-content {
  margin: 8px 0 16px;
  line-height: 1.6;
}
.oa-tag {
  margin-right: 6px;
}
h4 {
  margin: 16px 0 8px;
}
</style>
