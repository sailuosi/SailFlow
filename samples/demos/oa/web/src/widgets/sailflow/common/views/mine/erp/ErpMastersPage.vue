<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">ERP 主数据</div>
      <div class="biz-page__actions">
        <el-button @click="router.push({ path: ERP_BILL_LIST_PATH, query: { kind: 'po' } })">单据</el-button>
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="open()">新建</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="无流程。首次打开由后端补演示数据。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-tabs v-model="tab">
        <el-tab-pane v-for="block in blocks" :key="block.key" :label="`${block.title} (${block.rows.length})`" :name="block.key">
          <el-table :data="block.rows" stripe border empty-text="暂无数据">
            <el-table-column v-for="col in block.cols" :key="col.prop" :prop="col.prop" :label="col.label" min-width="120" />
            <el-table-column label="操作" width="140" fixed="right">
              <template #default="{ row }">
                <el-button link type="primary" @click="open(row)">编辑</el-button>
                <el-button link type="danger" @click="remove(row)">删除</el-button>
              </template>
            </el-table-column>
          </el-table>
        </el-tab-pane>
      </el-tabs>
    </main>
    <el-dialog v-model="visible" :title="dialogTitle" width="480px" destroy-on-close>
      <el-form label-width="90px">
        <el-form-item v-for="field in active.fields" :key="field.prop" :label="field.label">
          <el-input-number v-if="field.number" v-model="form[field.prop]" :min="0" />
          <el-input v-else v-model="form[field.prop]" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="visible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { asOne, asRows, guidText, sailFail, type BizRow } from '@sail/api/bizDoc';
import {
  ERP_BILL_LIST_PATH,
  deleteAccount,
  deleteCustomer,
  deleteItem,
  deleteVendor,
  deleteWarehouse,
  erpMasters,
  saveAccount,
  saveCustomer,
  saveItem,
  saveVendor,
  saveWarehouse
} from '@sail/api/erp';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'ErpMastersPage' });

type Field = { prop: string; label: string; number?: boolean };
type Block = {
  key: string;
  title: string;
  id: string;
  rows: BizRow[];
  cols: Field[];
  fields: Field[];
  save: (row: BizRow) => Promise<any>;
  remove: (id: string) => Promise<any>;
};

const router = useRouter();
const loading = ref(false);
const saving = ref(false);
const err = ref('');
const tab = ref('vendors');
const bag = ref<BizRow>({});
const visible = ref(false);
const editingId = ref('');
const form = reactive<BizRow>({});

const blocks = computed<Block[]>(() => {
  const d = bag.value || {};
  return [
    {
      key: 'vendors',
      title: '供应商',
      id: 'VendorId',
      rows: asRows(d.Vendors),
      cols: [
        { prop: 'VendorName', label: '名称' },
        { prop: 'Contact', label: '联系人' },
        { prop: 'Mobile', label: '手机' }
      ],
      fields: [
        { prop: 'VendorName', label: '名称' },
        { prop: 'Contact', label: '联系人' },
        { prop: 'Mobile', label: '手机' }
      ],
      save: saveVendor,
      remove: deleteVendor
    },
    {
      key: 'customers',
      title: '客户',
      id: 'CustomerId',
      rows: asRows(d.Customers),
      cols: [
        { prop: 'CustomerName', label: '名称' },
        { prop: 'Contact', label: '联系人' },
        { prop: 'Mobile', label: '手机' }
      ],
      fields: [
        { prop: 'CustomerName', label: '名称' },
        { prop: 'Contact', label: '联系人' },
        { prop: 'Mobile', label: '手机' }
      ],
      save: saveCustomer,
      remove: deleteCustomer
    },
    {
      key: 'warehouses',
      title: '仓库',
      id: 'WhId',
      rows: asRows(d.Warehouses),
      cols: [
        { prop: 'WhName', label: '名称' },
        { prop: 'WhCode', label: '编码' }
      ],
      fields: [
        { prop: 'WhName', label: '名称' },
        { prop: 'WhCode', label: '编码' }
      ],
      save: saveWarehouse,
      remove: deleteWarehouse
    },
    {
      key: 'items',
      title: '物料',
      id: 'ItemId',
      rows: asRows(d.Items),
      cols: [
        { prop: 'ItemCode', label: '编码' },
        { prop: 'ItemName', label: '名称' },
        { prop: 'Uom', label: '单位' },
        { prop: 'Price', label: '单价' }
      ],
      fields: [
        { prop: 'ItemCode', label: '编码' },
        { prop: 'ItemName', label: '名称' },
        { prop: 'Uom', label: '单位' },
        { prop: 'Price', label: '单价', number: true }
      ],
      save: saveItem,
      remove: deleteItem
    },
    {
      key: 'accounts',
      title: '账户',
      id: 'AccountId',
      rows: asRows(d.Accounts),
      cols: [
        { prop: 'AccountName', label: '名称' },
        { prop: 'AccountNo', label: '账号' }
      ],
      fields: [
        { prop: 'AccountName', label: '名称' },
        { prop: 'AccountNo', label: '账号' }
      ],
      save: saveAccount,
      remove: deleteAccount
    }
  ];
});

const active = computed(() => blocks.value.find((b) => b.key === tab.value) || blocks.value[0]);
const dialogTitle = computed(() => `${editingId.value ? '编辑' : '新建'}${active.value?.title || ''}`);

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await erpMasters();
    const packed = unpackSailResult<BizRow>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      bag.value = {};
      return;
    }
    bag.value = asOne(packed.entity) || {};
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function open(row?: BizRow) {
  const block = active.value;
  editingId.value = guidText(row?.[block.id]) || '';
  for (const key of Object.keys(form)) delete form[key];
  for (const field of block.fields) {
    form[field.prop] = row ? row[field.prop] ?? (field.number ? 0 : '') : field.number ? 0 : '';
  }
  visible.value = true;
}

async function save() {
  const block = active.value;
  saving.value = true;
  try {
    const body: BizRow = { ...form };
    if (editingId.value) body[block.id] = editingId.value;
    const data = await block.save(body);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return;
    }
    ElMessage.success('已保存');
    visible.value = false;
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function remove(row: BizRow) {
  const block = active.value;
  const id = guidText(row[block.id]);
  if (!id) return;
  try {
    await ElMessageBox.confirm('删除该主数据？', '确认', { type: 'warning' });
  } catch {
    return;
  }
  const data = await block.remove(id);
  const packed = unpackSailResult(data);
  if (sailFail(data)) {
    ElMessage.error(packed.message || '删除失败');
    return;
  }
  ElMessage.success('已删除');
  await load();
}

onMounted(load);
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: #fff; flex-wrap: wrap; }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
</style>
