<script setup lang="ts">
import { onMounted, ref } from 'vue';
import {
  loadMasters,
  saveAccount,
  saveCustomer,
  saveItem,
  saveVendor,
  saveWarehouse,
} from '../../api/erp';

const vendors = ref<any[]>([]);
const customers = ref<any[]>([]);
const warehouses = ref<any[]>([]);
const items = ref<any[]>([]);
const accounts = ref<any[]>([]);
const error = ref('');
const vendorName = ref('');
const customerName = ref('');
const whName = ref('');
const itemName = ref('');
const accountName = ref('');

async function reload() {
  const res = await loadMasters();
  vendors.value = res.vendors || [];
  customers.value = res.customers || [];
  warehouses.value = res.warehouses || [];
  items.value = res.items || [];
  accounts.value = res.accounts || [];
}

async function add(kind: string) {
  error.value = '';
  try {
    if (kind === 'vendor') {
      await saveVendor({ vendorName: vendorName.value || '新供应商' });
      vendorName.value = '';
    } else if (kind === 'customer') {
      await saveCustomer({ customerName: customerName.value || '新客户' });
      customerName.value = '';
    } else if (kind === 'wh') {
      await saveWarehouse({ whName: whName.value || '新仓库' });
      whName.value = '';
    } else if (kind === 'item') {
      await saveItem({ itemName: itemName.value || '新物料', uom: '件' });
      itemName.value = '';
    } else {
      await saveAccount({ accountName: accountName.value || '新账户' });
      accountName.value = '';
    }
    await reload();
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

onMounted(async () => {
  try {
    await reload();
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
});
</script>

<template>
  <section class="panel">
    <h2>ERP 主数据</h2>
    <p class="muted">无流程；首次打开会自动种子。</p>
    <p v-if="error" class="err">{{ error }}</p>

    <div class="grid">
      <div>
        <h3>供应商 ({{ vendors.length }})</h3>
        <div class="row">
          <input v-model="vendorName" placeholder="名称" />
          <button type="button" @click="add('vendor')">新增</button>
        </div>
        <ul><li v-for="v in vendors" :key="v.vendorId">{{ v.vendorName }} · {{ v.contact }}</li></ul>
      </div>
      <div>
        <h3>客户 ({{ customers.length }})</h3>
        <div class="row">
          <input v-model="customerName" placeholder="名称" />
          <button type="button" @click="add('customer')">新增</button>
        </div>
        <ul><li v-for="c in customers" :key="c.customerId">{{ c.customerName }} · {{ c.contact }}</li></ul>
      </div>
      <div>
        <h3>仓库 ({{ warehouses.length }})</h3>
        <div class="row">
          <input v-model="whName" placeholder="名称" />
          <button type="button" @click="add('wh')">新增</button>
        </div>
        <ul><li v-for="w in warehouses" :key="w.whId">{{ w.whName }}</li></ul>
      </div>
      <div>
        <h3>物料 ({{ items.length }})</h3>
        <div class="row">
          <input v-model="itemName" placeholder="名称" />
          <button type="button" @click="add('item')">新增</button>
        </div>
        <ul><li v-for="i in items" :key="i.itemId">{{ i.itemCode }} {{ i.itemName }} / {{ i.uom }}</li></ul>
      </div>
      <div>
        <h3>结算账户 ({{ accounts.length }})</h3>
        <div class="row">
          <input v-model="accountName" placeholder="名称" />
          <button type="button" @click="add('account')">新增</button>
        </div>
        <ul><li v-for="a in accounts" :key="a.accountId">{{ a.accountName }}</li></ul>
      </div>
    </div>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1.25rem; }
.grid { display: grid; gap: 1rem; grid-template-columns: repeat(auto-fill, minmax(240px, 1fr)); }
.row { display: flex; gap: 0.4rem; margin-bottom: 0.5rem; }
input, button { font: inherit; padding: 0.35rem 0.55rem; border-radius: 8px; border: 1px solid #cbd5e1; }
button { background: #2563eb; color: #fff; border-color: #2563eb; cursor: pointer; }
ul { margin: 0; padding-left: 1.1rem; font-size: 0.92rem; }
.muted { color: #64748b; } .err { color: #b91c1c; }
</style>
