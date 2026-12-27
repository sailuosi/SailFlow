<script setup lang="ts">
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  fetchAuthDutyPage,
  fetchAuthGoodsBagPage,
  fetchAuthVisitorBagPage,
  fetchAuthVisitorItemPage,
  fetchAuthWordBagPage,
  fetchAuthWordDefinePage,
  fetchAuthWordItemPage,
  fetchCleanAuthCache,
  fetchDeleteAuthDuty,
  fetchDeleteAuthGoodsBag,
  fetchDeleteAuthVisitorBag,
  fetchDeleteAuthWordBag,
  fetchDeleteAuthWordDefine,
  fetchGetMenuTree,
  fetchLoadMenuBindKeys,
  fetchSaveMenuBindKeys,
  type AuthDutyItem,
  type AuthGoodsBag,
  type AuthVisitorBag,
  type AuthVisitorItem,
  type AuthWordBag,
  type AuthWordDefine,
  type AuthWordItem
} from '@/service/api';
import DutyEditor from './components/DutyEditor.vue';
import VisitorBagEditor from './components/VisitorBagEditor.vue';
import GoodsBagEditor from './components/GoodsBagEditor.vue';
import WordBagEditor from './components/WordBagEditor.vue';
import WordDefineEditor from './components/WordDefineEditor.vue';

type TabKey = 'duty' | 'visitor' | 'goods' | 'word';
type EditorKind = 'duty' | 'visitor' | 'goods' | 'word' | 'wordDefine';
type MenuTreeNode = { key: string; label: string; children?: MenuTreeNode[] };
type VisitorCount = { people: number; dept: number; tree: number };

const activeTab = ref<TabKey>('duty');
const loading = ref(false);
const dutyKeyword = ref('');
const visitorKeyword = ref('');
const goodsKeyword = ref('');

const duties = ref<AuthDutyItem[]>([]);
const visitors = ref<AuthVisitorBag[]>([]);
const goods = ref<AuthGoodsBag[]>([]);
const wordBags = ref<AuthWordBag[]>([]);
const wordDefines = ref<AuthWordDefine[]>([]);
const visitorCounts = ref<Record<string, VisitorCount>>({});
const wordBagItems = ref<Record<string, AuthWordItem[]>>({});

const currentDutyId = ref('');
const currentVisitorId = ref('');
const currentGoodsId = ref('');
const currentWordId = ref('');
const currentDefineId = ref('');

const dutyPeople = ref<AuthVisitorItem[]>([]);
const dutyDepts = ref<AuthVisitorItem[]>([]);
const dutyTrees = ref<AuthVisitorItem[]>([]);
const dutyMenus = ref<string[]>([]);
const dutyWords = ref<AuthWordItem[]>([]);

const visitorPeople = ref<AuthVisitorItem[]>([]);
const visitorDepts = ref<AuthVisitorItem[]>([]);
const visitorTrees = ref<AuthVisitorItem[]>([]);

const menuTree = ref<MenuTreeNode[]>([]);
const goodsBindKeys = ref<string[]>([]);
const goodsTreeRef = ref<{ setCheckedKeys: (keys: string[]) => void; getCheckedKeys: (leafOnly?: boolean) => string[] } | null>(null);
const binding = ref(false);

const drawerVisible = ref(false);
const drawerTitle = ref('');
const editorKind = ref<EditorKind>('duty');
const dutyModel = ref<AuthDutyItem | null>(null);
const visitorModel = ref<AuthVisitorBag | null>(null);
const goodsModel = ref<AuthGoodsBag | null>(null);
const wordModel = ref<AuthWordBag | null>(null);
const wordDefineModel = ref<AuthWordDefine | null>(null);

const currentDuty = computed(() => duties.value.find(x => x.id === currentDutyId.value) ?? null);
const currentVisitor = computed(() => visitors.value.find(x => x.id === currentVisitorId.value) ?? null);
const currentGoods = computed(() => goods.value.find(x => x.id === currentGoodsId.value) ?? null);
const currentWord = computed(() => wordBags.value.find(x => x.id === currentWordId.value) ?? null);
const currentDefine = computed(() => wordDefines.value.find(x => x.id === currentDefineId.value) ?? null);

const filteredDuties = computed(() => filterByKeyword(duties.value, dutyKeyword.value));
const filteredVisitors = computed(() => filterByKeyword(visitors.value, visitorKeyword.value));
const filteredGoods = computed(() => filterByKeyword(goods.value, goodsKeyword.value));

const catalogsEmpty = computed(
  () => !visitors.value.length && !goods.value.length && !wordBags.value.length && !wordDefines.value.length
);
const showEmptyGuide = computed(() => activeTab.value === 'duty' && !duties.value.length && catalogsEmpty.value);

const cacheOptions = [
  { label: '清理访客/组织缓存', key: '1' },
  { label: '清理职责/角色缓存', key: '2' }
];

function filterByKeyword<T extends { name?: string; code?: string }>(list: T[], keyword: string) {
  const q = keyword.trim().toLowerCase();
  if (!q) return list;
  return list.filter(x => (x.name ?? '').toLowerCase().includes(q) || (x.code ?? '').toLowerCase().includes(q));
}

function itemLabel(item: { name?: string; code?: string }) {
  return item.name || item.code || '未命名';
}

function toMenuTree(list: Api.SystemManage.Menu[]): MenuTreeNode[] {
  return list.map(m => ({
    key: m.id,
    label: m.title || m.name,
    children: m.children?.length ? toMenuTree(m.children) : undefined
  }));
}

function flattenMenuLabels(nodes: MenuTreeNode[], keys: Set<string>, bag: string[] = []) {
  for (const node of nodes) {
    if (keys.has(node.key)) bag.push(node.label);
    if (node.children?.length) flattenMenuLabels(node.children, keys, bag);
  }
  return bag;
}

async function loadPage<T>(loader: (params: { page: number; pageSize: number }) => Promise<{ data: Api.Common.PaginatingQueryRecord<T> | null; error: unknown }>) {
  const { data, error } = await loader({ page: 1, pageSize: 200 });
  if (error || !data) return [] as T[];
  return data.records ?? [];
}

async function loadVisitorMembers(bagId: string) {
  const load = async (type: string) => {
    const { data, error } = await fetchAuthVisitorItemPage({ page: 1, pageSize: 500, bagId, type });
    return error ? [] : (data?.records ?? []);
  };
  const [people, depts, trees] = await Promise.all([load('1'), load('2'), load('3')]);
  return { people, depts, trees };
}

async function refreshVisitorCounts(list: AuthVisitorBag[]) {
  const next: Record<string, VisitorCount> = {};
  await Promise.all(
    list.map(async bag => {
      if (!bag.id) return;
      const members = await loadVisitorMembers(bag.id);
      next[bag.id] = { people: members.people.length, dept: members.depts.length, tree: members.trees.length };
    })
  );
  visitorCounts.value = next;
}

async function refreshWordBagItems(list: AuthWordBag[]) {
  const next: Record<string, AuthWordItem[]> = {};
  await Promise.all(
    list.map(async bag => {
      if (!bag.id) return;
      const { data, error } = await fetchAuthWordItemPage({ page: 1, pageSize: 200, bagId: bag.id });
      next[bag.id] = error ? [] : (data?.records ?? []);
    })
  );
  wordBagItems.value = next;
}

async function ensureMenuTree() {
  if (menuTree.value.length) return;
  const { data, error } = await fetchGetMenuTree();
  if (!error && data) menuTree.value = toMenuTree(data);
}

async function loadDutyDetail() {
  dutyPeople.value = [];
  dutyDepts.value = [];
  dutyTrees.value = [];
  dutyMenus.value = [];
  dutyWords.value = [];
  const duty = currentDuty.value;
  if (!duty) return;
  const jobs: Promise<void>[] = [];
  if (duty.visitorBagId) {
    jobs.push(
      loadVisitorMembers(duty.visitorBagId).then(members => {
        dutyPeople.value = members.people;
        dutyDepts.value = members.depts;
        dutyTrees.value = members.trees;
      })
    );
  }
  if (duty.goodsBagId) {
    jobs.push(
      (async () => {
        await ensureMenuTree();
        const { data, error } = await fetchLoadMenuBindKeys(duty.goodsBagId!, '1');
        if (error) return;
        const keys = new Set((data ?? []).map(x => x.oid).filter(Boolean));
        const labels = flattenMenuLabels(menuTree.value, keys);
        dutyMenus.value = labels.length ? labels : (data ?? []).map(x => x.name || x.oid).filter(Boolean);
      })()
    );
  }
  if (duty.wordBagId) {
    jobs.push(
      fetchAuthWordItemPage({ page: 1, pageSize: 200, bagId: duty.wordBagId }).then(({ data, error }) => {
        dutyWords.value = error ? [] : (data?.records ?? []);
      })
    );
  }
  await Promise.all(jobs);
}

async function loadVisitorDetail() {
  visitorPeople.value = [];
  visitorDepts.value = [];
  visitorTrees.value = [];
  if (!currentVisitorId.value) return;
  const members = await loadVisitorMembers(currentVisitorId.value);
  visitorPeople.value = members.people;
  visitorDepts.value = members.depts;
  visitorTrees.value = members.trees;
}

async function loadGoodsDetail() {
  goodsBindKeys.value = [];
  if (!currentGoodsId.value) return;
  await ensureMenuTree();
  const { data, error } = await fetchLoadMenuBindKeys(currentGoodsId.value, '1');
  goodsBindKeys.value = error ? [] : (data ?? []).map(x => x.oid).filter(Boolean);
  await nextTick();
  goodsTreeRef.value?.setCheckedKeys(goodsBindKeys.value);
}

function pickFirst<T extends { id?: string }>(list: T[], currentId: string) {
  if (currentId && list.some(x => x.id === currentId)) return currentId;
  return list[0]?.id ?? '';
}

async function reloadAll() {
  loading.value = true;
  try {
    const [dutyRows, visitorRows, goodsRows, wordRows, defineRows] = await Promise.all([
      loadPage(fetchAuthDutyPage),
      loadPage(fetchAuthVisitorBagPage),
      loadPage(fetchAuthGoodsBagPage),
      loadPage(fetchAuthWordBagPage),
      loadPage(fetchAuthWordDefinePage)
    ]);
    duties.value = [...dutyRows].sort((a, b) => (a.idx ?? 0) - (b.idx ?? 0));
    visitors.value = visitorRows;
    goods.value = goodsRows;
    wordBags.value = wordRows;
    wordDefines.value = defineRows;
    currentDutyId.value = pickFirst(duties.value, currentDutyId.value);
    currentVisitorId.value = pickFirst(visitors.value, currentVisitorId.value);
    currentGoodsId.value = pickFirst(goods.value, currentGoodsId.value);
    currentWordId.value = pickFirst(wordBags.value, currentWordId.value);
    currentDefineId.value = pickFirst(wordDefines.value, currentDefineId.value);
    await Promise.all([
      refreshVisitorCounts(visitors.value),
      refreshWordBagItems(wordBags.value),
      loadDutyDetail(),
      loadVisitorDetail(),
      loadGoodsDetail()
    ]);
  } finally {
    loading.value = false;
  }
}

function openDuty(row?: AuthDutyItem | null) {
  editorKind.value = 'duty';
  dutyModel.value = row ? { ...row } : null;
  drawerTitle.value = row ? '编辑职责' : '新增职责';
  drawerVisible.value = true;
}

function openVisitor(row?: AuthVisitorBag | null) {
  editorKind.value = 'visitor';
  visitorModel.value = row ? { ...row } : null;
  drawerTitle.value = row ? '编辑访客集合' : '新增访客集合';
  drawerVisible.value = true;
}

function openGoods(row?: AuthGoodsBag | null) {
  editorKind.value = 'goods';
  goodsModel.value = row ? { ...row } : null;
  drawerTitle.value = row ? '编辑资源集合' : '新增资源集合';
  drawerVisible.value = true;
}

function openWord(row?: AuthWordBag | null) {
  editorKind.value = 'word';
  wordModel.value = row ? { ...row } : null;
  drawerTitle.value = row ? '编辑词条集合' : '新增词条集合';
  drawerVisible.value = true;
}

function openWordDefine(row?: AuthWordDefine | null) {
  editorKind.value = 'wordDefine';
  wordDefineModel.value = row ? { ...row } : null;
  drawerTitle.value = row ? '编辑词条定义' : '新增词条定义';
  drawerVisible.value = true;
}

async function onEditorSaved() {
  drawerVisible.value = false;
  await reloadAll();
}

async function onEditorChanged() {
  await reloadAll();
}

async function confirmRemove(title: string, action: () => Promise<unknown>) {
  try {
    await ElMessageBox.confirm(title, '确认删除', { type: 'warning', confirmButtonText: '删除', cancelButtonText: '取消' });
  } catch {
    return;
  }
  await action();
  await reloadAll();
}

async function handleCleanCache(key: string) {
  const { data, error } = await fetchCleanAuthCache(key);
  if (error) return;
  ElMessage.success(`已清理 ${data?.count ?? 0} 项缓存`);
}

async function saveGoodsBinds() {
  if (!currentGoodsId.value) return;
  binding.value = true;
  try {
    const keys = (goodsTreeRef.value?.getCheckedKeys(false) ?? []) as string[];
    const { error } = await fetchSaveMenuBindKeys({ goodsBagId: currentGoodsId.value, type: '1', checkMenus: keys });
    if (error) return;
    ElMessage.success('菜单绑定已保存');
    await reloadAll();
  } finally {
    binding.value = false;
  }
}

function jumpFromDuty(tab: TabKey) {
  const duty = currentDuty.value;
  if (tab === 'visitor' && duty?.visitorBagId) currentVisitorId.value = duty.visitorBagId;
  if (tab === 'goods' && duty?.goodsBagId) currentGoodsId.value = duty.goodsBagId;
  if (tab === 'word' && duty?.wordBagId) currentWordId.value = duty.wordBagId;
  activeTab.value = tab;
}

watch(currentDutyId, () => {
  loadDutyDetail();
});
watch(currentVisitorId, () => {
  loadVisitorDetail();
});
watch(currentGoodsId, () => {
  loadGoodsDetail();
});

onMounted(() => {
  reloadAll();
});
</script>

<template>
  <div class="ab-page">
    <section v-loading="loading" class="ab-card">
      <header class="ab-head">
        <div>
          <h1>权限配置</h1>
          <p v-if="activeTab === 'duty'">选一条职责，右侧同时看到人员、菜单和数据范围。</p>
          <p v-else-if="activeTab === 'visitor'">集合是“谁”。可含指定人员、部门、部门及下级，也可挂父级集合。</p>
          <p v-else-if="activeTab === 'goods'">集合是“能进什么”。勾选菜单后，登录时装填对应权限码。</p>
          <p v-else>词条定义是范围语义，词条集合把若干词条装配给职责。</p>
        </div>
        <div class="ab-toolbar">
          <ElDropdown v-if="activeTab === 'duty'" @command="handleCleanCache">
            <ElButton>缓存清理</ElButton>
            <template #dropdown>
              <ElDropdownMenu>
                <ElDropdownItem v-for="item in cacheOptions" :key="item.key" :command="item.key">
                  {{ item.label }}
                </ElDropdownItem>
              </ElDropdownMenu>
            </template>
          </ElDropdown>
          <ElButton v-if="activeTab === 'duty'" type="primary" @click="openDuty()">新增职责</ElButton>
          <ElButton v-else-if="activeTab === 'visitor'" type="primary" @click="openVisitor()">新增访客集合</ElButton>
          <ElButton v-else-if="activeTab === 'goods'" type="primary" @click="openGoods()">新增资源集合</ElButton>
          <template v-else>
            <ElButton @click="openWordDefine()">新增词条定义</ElButton>
            <ElButton type="primary" @click="openWord()">新增词条集合</ElButton>
          </template>
        </div>
      </header>

      <nav class="ab-tabs">
        <button type="button" :class="{ 'is-on': activeTab === 'duty' }" @click="activeTab = 'duty'">职责授予</button>
        <button type="button" :class="{ 'is-on': activeTab === 'visitor' }" @click="activeTab = 'visitor'">访客集合</button>
        <button type="button" :class="{ 'is-on': activeTab === 'goods' }" @click="activeTab = 'goods'">资源集合</button>
        <button type="button" :class="{ 'is-on': activeTab === 'word' }" @click="activeTab = 'word'">词条与定义</button>
      </nav>

      <div v-if="showEmptyGuide" class="ab-empty">
        <h2>先备集合，再装配职责</h2>
        <p>按三步准备：访客决定谁、资源决定能进哪些菜单、词条决定数据范围，最后合成一条职责。访客集合保存后才能加人；资源集合保存后才能保存菜单绑定。</p>
        <div class="ab-steps">
          <div class="ab-step"><b>1. 访客集合</b><span>加入人员或部门。未保存前不能加人。</span></div>
          <div class="ab-step"><b>2. 资源集合</b><span>勾选菜单。保存集合后再保存绑定。</span></div>
          <div class="ab-step"><b>3. 词条集合</b><span>从词条定义装配范围，再挂到职责。</span></div>
        </div>
        <div class="ab-toolbar ab-empty__actions">
          <ElButton @click="activeTab = 'visitor'">去建访客集合</ElButton>
          <ElButton @click="activeTab = 'goods'">去建资源集合</ElButton>
          <ElButton type="primary" @click="openDuty()">直接新增职责</ElButton>
        </div>
      </div>

      <template v-else-if="activeTab === 'duty'">
        <div class="ab-formula">
          <div class="ab-slot"><b>谁</b><span>访客集合：人员、部门、部门及下级</span></div>
          <div class="ab-op">×</div>
          <div class="ab-slot"><b>能进什么</b><span>资源集合：绑定菜单后解析为权限码</span></div>
          <div class="ab-op">×</div>
          <div class="ab-slot"><b>看到什么</b><span>词条集合：本人、本部门、本单位等范围</span></div>
        </div>
        <div class="ab-duty">
          <aside class="ab-duty__list">
            <ElInput v-model="dutyKeyword" clearable placeholder="搜索职责名称 / 编号" />
            <button
              v-for="item in filteredDuties"
              :key="item.id"
              type="button"
              class="ab-duty__item"
              :class="{ 'is-on': item.id === currentDutyId }"
              @click="currentDutyId = item.id!"
            >
              <strong>{{ item.name }}</strong>
              <em>{{ item.code || '无编号' }} · 排序 {{ item.idx ?? 0 }}</em>
              <div class="ab-tags">
                <span class="ab-tag who">{{ item.visitorBagName || '未选访客' }}</span>
                <span class="ab-tag what">{{ item.goodsBagName || '未选资源' }}</span>
                <span class="ab-tag scope">{{ item.wordBagName || '未选词条' }}</span>
              </div>
            </button>
            <p v-if="!filteredDuties.length" class="ab-hint">还没有职责。先备好集合，再新增一条授予。</p>
          </aside>
          <div v-if="currentDuty" class="ab-duty__detail">
            <div class="ab-duty__title">
              <div>
                <h2>{{ currentDuty.name }}</h2>
                <p>{{ currentDuty.note || '未填写说明' }}</p>
                <div class="ab-meta">
                  <span>编号 {{ currentDuty.code || '无' }}</span>
                  <span>排序 {{ currentDuty.idx ?? 0 }}</span>
                </div>
              </div>
              <div class="ab-toolbar">
                <ElButton @click="openDuty(currentDuty)">编辑职责</ElButton>
                <ElButton type="danger" plain @click="confirmRemove('确认删除该职责？', () => fetchDeleteAuthDuty(currentDuty!.id!))">
                  删除
                </ElButton>
              </div>
            </div>
            <div class="ab-tri">
              <article class="ab-pane who">
                <header>
                  <h3>谁 · {{ currentDuty.visitorBagName || '未选访客' }}</h3>
                  <ElButton size="small" @click="jumpFromDuty('visitor')">维护</ElButton>
                </header>
                <div class="ab-pane__body">
                  <div class="ab-group">
                    <h4>包含人员</h4>
                    <div class="ab-pills">
                      <span v-for="m in dutyPeople" :key="m.id" class="ab-pill">{{ itemLabel(m) }}</span>
                      <span v-if="!dutyPeople.length" class="ab-pill">无</span>
                    </div>
                  </div>
                  <div class="ab-group">
                    <h4>包含部门</h4>
                    <div class="ab-pills">
                      <span v-for="m in dutyDepts" :key="m.id" class="ab-pill">{{ itemLabel(m) }}</span>
                      <span v-if="!dutyDepts.length" class="ab-pill">无</span>
                    </div>
                  </div>
                  <div class="ab-group">
                    <h4>部门及下级</h4>
                    <div class="ab-pills">
                      <span v-for="m in dutyTrees" :key="m.id" class="ab-pill">{{ itemLabel(m) }}</span>
                      <span v-if="!dutyTrees.length" class="ab-pill">无</span>
                    </div>
                  </div>
                </div>
              </article>
              <article class="ab-pane what">
                <header>
                  <h3>能进什么 · {{ currentDuty.goodsBagName || '未选资源' }}</h3>
                  <ElButton size="small" @click="jumpFromDuty('goods')">维护</ElButton>
                </header>
                <div class="ab-pane__body">
                  <div v-if="dutyMenus.length" class="ab-menu-list">
                    <div v-for="name in dutyMenus" :key="name">{{ name }}</div>
                  </div>
                  <p v-else class="ab-hint">尚未绑定菜单</p>
                </div>
              </article>
              <article class="ab-pane scope">
                <header>
                  <h3>看到什么 · {{ currentDuty.wordBagName || '未选词条' }}</h3>
                  <ElButton size="small" @click="jumpFromDuty('word')">维护</ElButton>
                </header>
                <div class="ab-pane__body">
                  <div v-for="item in dutyWords" :key="item.id" class="ab-word-row">
                    <b>{{ itemLabel(item) }}</b>
                    <span>{{ item.code || item.type || '' }}</span>
                  </div>
                  <p v-if="!dutyWords.length" class="ab-hint">尚未装配词条</p>
                </div>
              </article>
            </div>
          </div>
          <div v-else class="ab-duty__detail ab-duty__detail--empty">
            <p class="ab-hint">还没有职责。集合备好后，点右上角新增职责。</p>
            <ElButton type="primary" @click="openDuty()">新增职责</ElButton>
          </div>
        </div>
      </template>

      <div v-else-if="activeTab === 'visitor'" class="ab-catalog ab-split">
        <div>
          <div class="ab-tools">
            <ElInput v-model="visitorKeyword" clearable placeholder="搜索名称 / 编号" />
          </div>
          <div class="ab-grid">
            <button
              v-for="item in filteredVisitors"
              :key="item.id"
              type="button"
              class="ab-bag"
              :class="{ 'is-on': item.id === currentVisitorId }"
              @click="currentVisitorId = item.id!"
            >
              <h3>{{ item.name }}</h3>
              <p>{{ item.note || '未填写描述' }}</p>
              <div class="ab-bag__foot">
                <span>{{ item.code || '无编号' }}</span>
                <span>
                  人 {{ visitorCounts[item.id!]?.people ?? 0 }} · 部门 {{ visitorCounts[item.id!]?.dept ?? 0 }} · 下级
                  {{ visitorCounts[item.id!]?.tree ?? 0 }}
                </span>
              </div>
            </button>
          </div>
          <p v-if="!filteredVisitors.length" class="ab-hint">还没有访客集合。</p>
        </div>
        <div class="ab-plain">
          <h3>
            {{ currentVisitor?.name || '访客集合' }}
            <span class="ab-toolbar">
              <ElButton v-if="currentVisitor" size="small" @click="openVisitor(currentVisitor)">编辑集合</ElButton>
              <ElButton
                v-if="currentVisitor"
                size="small"
                type="danger"
                plain
                @click="confirmRemove('确认删除该访客集合？', () => fetchDeleteAuthVisitorBag(currentVisitor!.id!))"
              >
                删除
              </ElButton>
            </span>
          </h3>
          <div class="ab-plain__body">
            <div class="ab-group">
              <h4>包含人员</h4>
              <div class="ab-pills">
                <span v-for="m in visitorPeople" :key="m.id" class="ab-pill">{{ itemLabel(m) }}</span>
                <span v-if="!visitorPeople.length" class="ab-pill">无</span>
              </div>
            </div>
            <div class="ab-group">
              <h4>包含部门</h4>
              <div class="ab-pills">
                <span v-for="m in visitorDepts" :key="m.id" class="ab-pill">{{ itemLabel(m) }}</span>
                <span v-if="!visitorDepts.length" class="ab-pill">无</span>
              </div>
            </div>
            <div class="ab-group">
              <h4>部门及下级</h4>
              <div class="ab-pills">
                <span v-for="m in visitorTrees" :key="m.id" class="ab-pill">{{ itemLabel(m) }}</span>
                <span v-if="!visitorTrees.length" class="ab-pill">无</span>
              </div>
            </div>
          </div>
        </div>
      </div>

      <div v-else-if="activeTab === 'goods'" class="ab-catalog ab-split">
        <div>
          <div class="ab-tools">
            <ElInput v-model="goodsKeyword" clearable placeholder="搜索名称 / 编号" />
          </div>
          <div class="ab-grid">
            <button
              v-for="item in filteredGoods"
              :key="item.id"
              type="button"
              class="ab-bag"
              :class="{ 'is-on': item.id === currentGoodsId }"
              @click="currentGoodsId = item.id!"
            >
              <h3>{{ item.name }}</h3>
              <p>{{ item.note || '未填写说明' }}</p>
              <div class="ab-bag__foot">
                <span>{{ item.code || '无编号' }}</span>
                <span>已绑菜单 {{ item.menuBindCount ?? 0 }}</span>
              </div>
            </button>
          </div>
          <p v-if="!filteredGoods.length" class="ab-hint">还没有资源集合。</p>
        </div>
        <div class="ab-plain">
          <h3>
            已绑菜单 · {{ currentGoods?.name || '资源集合' }}
            <span class="ab-toolbar">
              <ElButton v-if="currentGoods" size="small" @click="openGoods(currentGoods)">编辑集合</ElButton>
              <ElButton
                v-if="currentGoods"
                size="small"
                type="danger"
                plain
                @click="confirmRemove('确认删除该资源集合？', () => fetchDeleteAuthGoodsBag(currentGoods!.id!))"
              >
                删除
              </ElButton>
            </span>
          </h3>
          <div class="ab-plain__body">
            <ElTree
              v-if="currentGoods"
              :key="currentGoodsId"
              ref="goodsTreeRef"
              node-key="key"
              show-checkbox
              :data="menuTree"
              :default-checked-keys="goodsBindKeys"
              style="max-height: 420px; overflow: auto"
            />
            <p v-else class="ab-hint">选择左侧集合后勾选菜单。</p>
            <div v-if="currentGoods" class="ab-toolbar ab-plain__actions">
              <ElButton type="primary" :loading="binding" @click="saveGoodsBinds">保存绑定</ElButton>
            </div>
          </div>
        </div>
      </div>

      <div v-else class="ab-catalog ab-split">
        <div class="ab-plain">
          <h3>
            词条集合
            <span class="ab-toolbar">
              <ElButton v-if="currentWord" size="small" @click="openWord(currentWord)">编辑所选</ElButton>
              <ElButton
                v-if="currentWord"
                size="small"
                type="danger"
                plain
                @click="confirmRemove('确认删除该词条集合？', () => fetchDeleteAuthWordBag(currentWord!.id!))"
              >
                删除
              </ElButton>
            </span>
          </h3>
          <ElTable
            :data="wordBags"
            highlight-current-row
            :row-class-name="({ row }: { row: AuthWordBag }) => (row.id === currentWordId ? 'is-current' : '')"
            @row-click="(row: AuthWordBag) => (currentWordId = row.id!)"
          >
            <ElTableColumn prop="name" label="名称" min-width="120" />
            <ElTableColumn prop="code" label="编号" width="120" />
            <ElTableColumn label="词条" min-width="160">
              <template #default="{ row }">
                {{ (wordBagItems[row.id] ?? []).map(itemLabel).join('、') || '未装配' }}
              </template>
            </ElTableColumn>
            <ElTableColumn prop="type" label="类型" width="80" />
          </ElTable>
        </div>
        <div class="ab-plain">
          <h3>
            词条定义
            <span class="ab-toolbar">
              <ElButton v-if="currentDefine" size="small" @click="openWordDefine(currentDefine)">编辑所选</ElButton>
              <ElButton
                v-if="currentDefine"
                size="small"
                type="danger"
                plain
                @click="confirmRemove('确认删除该词条定义？', () => fetchDeleteAuthWordDefine(currentDefine!.id!))"
              >
                删除
              </ElButton>
            </span>
          </h3>
          <ElTable
            :data="wordDefines"
            highlight-current-row
            :row-class-name="({ row }: { row: AuthWordDefine }) => (row.id === currentDefineId ? 'is-current' : '')"
            @row-click="(row: AuthWordDefine) => (currentDefineId = row.id!)"
          >
            <ElTableColumn prop="name" label="名称" min-width="120" />
            <ElTableColumn prop="code" label="编号" width="120" />
            <ElTableColumn label="启用" width="80">
              <template #default="{ row }">
                <span :class="row.isOn ? 'ab-on' : 'ab-off'">{{ row.isOn ? '启用' : '停用' }}</span>
              </template>
            </ElTableColumn>
          </ElTable>
          <pre class="ab-parser">{{ currentDefine?.parser || '选择一条词条定义后查看 Parser' }}</pre>
        </div>
      </div>
    </section>

    <ElDrawer v-model="drawerVisible" size="640px" direction="rtl" :title="drawerTitle">
      <DutyEditor v-if="editorKind === 'duty'" :model="dutyModel" @saved="onEditorSaved" @cancel="drawerVisible = false" />
      <VisitorBagEditor
        v-else-if="editorKind === 'visitor'"
        :model="visitorModel"
        @saved="onEditorSaved"
        @changed="onEditorChanged"
        @cancel="drawerVisible = false"
      />
      <GoodsBagEditor
        v-else-if="editorKind === 'goods'"
        :model="goodsModel"
        @saved="onEditorSaved"
        @changed="onEditorChanged"
        @cancel="drawerVisible = false"
      />
      <WordBagEditor
        v-else-if="editorKind === 'word'"
        :model="wordModel"
        @saved="onEditorSaved"
        @changed="onEditorChanged"
        @cancel="drawerVisible = false"
      />
      <WordDefineEditor
        v-else-if="editorKind === 'wordDefine'"
        :model="wordDefineModel"
        @saved="onEditorSaved"
        @cancel="drawerVisible = false"
      />
    </ElDrawer>
  </div>
</template>

<style scoped>
.ab-page {
  padding: 16px;
}
.ab-card {
  overflow: hidden;
  background: #fff;
  border: 1px solid #d9e1ec;
  border-radius: 14px;
  box-shadow: 0 10px 28px rgba(22, 50, 92, 0.08);
}
.ab-head {
  position: relative;
  display: flex;
  justify-content: space-between;
  gap: 12px;
  align-items: center;
  min-height: 64px;
  padding: 12px 18px;
  overflow: hidden;
  background:
    var(--oa-head, linear-gradient(90deg, rgba(22, 50, 92, 0.12), rgba(255, 255, 255, 0.22) 46%, rgba(150, 190, 240, 0.18))),
    var(--oa-pattern, url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='120' height='56' viewBox='0 0 120 56'%3E%3Cpath d='M0 40 C20 28 40 48 60 36 C80 24 100 44 120 32' fill='none' stroke='%2316325c' stroke-opacity='.20' stroke-width='1.2'/%3E%3Cpath d='M0 18 C24 8 46 26 70 16 C90 8 108 20 120 14' fill='none' stroke='%2316325c' stroke-opacity='.14' stroke-width='1'/%3E%3C/svg%3E")),
    rgba(255, 255, 255, 0.28);
  background-size: auto, var(--oa-pattern-size, 160px 64px), auto;
  border-bottom: 1px solid color-mix(in srgb, var(--oa-accent, #16325c) 16%, transparent);
}
.ab-head::after {
  content: "";
  position: absolute;
  right: 18%;
  top: -18px;
  width: 120px;
  height: 120px;
  border-radius: 50%;
  background: radial-gradient(circle, var(--oa-accent-soft, rgba(22, 50, 92, 0.14)), transparent 70%);
  pointer-events: none;
}
.ab-head > * {
  position: relative;
  z-index: 1;
}
.ab-head h1 {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 10px;
  font-size: 18px;
  color: var(--oa-accent, #16325c);
}
.ab-head h1::before {
  content: "";
  width: 4px;
  height: 22px;
  border-radius: 3px;
  background: linear-gradient(180deg, var(--oa-accent-2, #2f5a96), var(--oa-accent, #16325c));
  box-shadow: 0 0 0 4px var(--oa-accent-soft, rgba(22, 50, 92, 0.14));
}
.ab-head p {
  margin: 4px 0 0 14px;
  color: #7b8798;
  font-size: 12px;
}
.ab-toolbar {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
  align-items: center;
}
.ab-tabs {
  display: flex;
  gap: 4px;
  padding: 12px 16px 0;
  border-bottom: 1px solid #e8eef5;
}
.ab-tabs button {
  border: 0;
  background: transparent;
  color: #4d5b70;
  padding: 8px 12px 10px;
  border-bottom: 2px solid transparent;
  margin-bottom: -1px;
  cursor: pointer;
}
.ab-tabs button.is-on {
  color: var(--oa-accent, #16325c);
  font-weight: 700;
  border-bottom-color: var(--oa-accent, #16325c);
}
.ab-formula {
  display: grid;
  grid-template-columns: 1fr auto 1fr auto 1fr;
  gap: 8px;
  padding: 12px 16px 0;
}
.ab-slot {
  border: 1px solid #e8eef5;
  background: #f6f8fb;
  border-radius: 10px;
  padding: 10px 12px;
}
.ab-slot b {
  display: block;
  margin-bottom: 4px;
  color: #7b8798;
  font-size: 12px;
}
.ab-op {
  align-self: center;
  color: #7b8798;
  font-weight: 700;
}
.ab-duty {
  display: grid;
  grid-template-columns: 280px 1fr;
  min-height: 560px;
}
.ab-duty__list {
  border-right: 1px solid #e8eef5;
  padding: 12px;
}
.ab-duty__list .el-input {
  margin-bottom: 10px;
}
.ab-duty__item,
.ab-bag {
  width: 100%;
  text-align: left;
  border: 1px solid transparent;
  background: transparent;
  border-radius: 10px;
  padding: 10px;
  margin-bottom: 6px;
  cursor: pointer;
}
.ab-duty__item:hover,
.ab-bag:hover {
  background: #f6f8fb;
}
.ab-duty__item.is-on {
  background: #e8f0ff;
  border-color: #c9d9fb;
}
.ab-duty__item strong,
.ab-bag h3 {
  display: block;
  margin: 0 0 4px;
  font-size: 14px;
}
.ab-duty__item em {
  font-style: normal;
  color: #7b8798;
  font-size: 12px;
}
.ab-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 4px;
  margin-top: 6px;
}
.ab-tag {
  border-radius: 999px;
  padding: 2px 8px;
  font-size: 11px;
  border: 1px solid #d9e1ec;
}
.ab-tag.who { background: #e8f0ff; color: #16325c; border-color: #c9d9fb; }
.ab-tag.what { background: #e5f5f1; color: #0f7a6c; border-color: #c5e6df; }
.ab-tag.scope { background: #fff3e2; color: #b86a12; border-color: #f0d7b0; }
.ab-duty__detail {
  padding: 14px 16px 18px;
}
.ab-duty__detail--empty {
  display: grid;
  place-content: center;
  gap: 12px;
  text-align: center;
}
.ab-duty__title {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 12px;
}
.ab-duty__title h2 {
  margin: 0;
  font-size: 18px;
}
.ab-duty__title p,
.ab-meta,
.ab-hint {
  color: #7b8798;
  font-size: 12px;
}
.ab-duty__title p {
  margin: 4px 0 0;
  color: #4d5b70;
  font-size: 13px;
}
.ab-meta {
  display: flex;
  gap: 10px;
  margin-top: 6px;
}
.ab-tri {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 10px;
}
.ab-pane {
  border: 1px solid #d9e1ec;
  border-radius: 12px;
  overflow: hidden;
  min-height: 320px;
  display: flex;
  flex-direction: column;
}
.ab-pane header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 10px 12px;
  border-bottom: 1px solid #e8eef5;
}
.ab-pane header h3 {
  margin: 0;
  font-size: 13px;
}
.ab-pane.who header { background: #e8f0ff; }
.ab-pane.what header { background: #e5f5f1; }
.ab-pane.scope header { background: #fff3e2; }
.ab-pane__body,
.ab-plain__body {
  padding: 10px 12px;
}
.ab-group { margin-bottom: 12px; }
.ab-group h4 {
  margin: 0 0 6px;
  color: #7b8798;
  font-size: 12px;
}
.ab-pills {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}
.ab-pill {
  border: 1px solid #d9e1ec;
  background: #f6f8fb;
  border-radius: 999px;
  padding: 4px 9px;
  font-size: 12px;
}
.ab-menu-list {
  display: grid;
  gap: 6px;
  font-size: 13px;
}
.ab-word-row {
  display: flex;
  justify-content: space-between;
  gap: 8px;
  border-bottom: 1px solid #e8eef5;
  padding: 7px 0;
  font-size: 13px;
}
.ab-word-row span { color: #7b8798; font-size: 12px; }
.ab-catalog { padding: 14px 16px 18px; }
.ab-split {
  display: grid;
  grid-template-columns: 1.1fr 0.9fr;
  gap: 12px;
}
.ab-tools { margin-bottom: 12px; max-width: 280px; }
.ab-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 10px;
}
.ab-bag {
  border-color: #d9e1ec;
  background: #fff;
}
.ab-bag.is-on {
  border-color: #9bb6f5;
  box-shadow: 0 0 0 3px #e8f0ff;
}
.ab-bag p {
  margin: 0 0 8px;
  min-height: 32px;
  color: #4d5b70;
  font-size: 12px;
}
.ab-bag__foot {
  display: flex;
  justify-content: space-between;
  color: #7b8798;
  font-size: 12px;
}
.ab-plain {
  border: 1px solid #d9e1ec;
  border-radius: 12px;
  overflow: hidden;
  background: #fff;
}
.ab-plain h3 {
  margin: 0;
  padding: 10px 12px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  background: #f6f8fb;
  border-bottom: 1px solid #e8eef5;
  font-size: 13px;
}
.ab-plain__actions {
  justify-content: flex-end;
  margin-top: 12px;
}
.ab-parser {
  margin: 0;
  padding: 12px;
  min-height: 160px;
  background: #0f1a2b;
  color: #d7e3f4;
  font: 12px/1.5 Consolas, "Courier New", monospace;
  white-space: pre-wrap;
}
.ab-on { color: #0f7a6c; }
.ab-off { color: #7b8798; }
.ab-empty {
  padding: 28px 24px 32px;
  text-align: center;
}
.ab-empty h2 { margin: 0 0 8px; }
.ab-empty p {
  margin: 0 auto 18px;
  max-width: 560px;
  color: #4d5b70;
  font-size: 13px;
  line-height: 1.6;
}
.ab-steps {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 10px;
  text-align: left;
}
.ab-step {
  border: 1px solid #d9e1ec;
  border-radius: 12px;
  padding: 14px;
  background: #f6f8fb;
}
.ab-step b { display: block; margin-bottom: 6px; }
.ab-step span { color: #4d5b70; font-size: 12px; line-height: 1.5; }
.ab-empty__actions {
  justify-content: center;
  margin-top: 18px;
}
@media (max-width: 1100px) {
  .ab-duty,
  .ab-split,
  .ab-tri,
  .ab-formula,
  .ab-steps {
    grid-template-columns: 1fr;
  }
  .ab-op { display: none; }
}
</style>
