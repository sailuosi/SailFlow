<template>
  <div class="crm-nav">
    <el-button
      v-for="item in links"
      :key="item.path"
      size="small"
      :type="active(item.path) ? 'primary' : 'default'"
      @click="router.push(item.path)"
    >
      {{ item.title }}
    </el-button>
  </div>
</template>

<script setup lang="ts">
import { useRoute, useRouter } from 'vue-router';

const route = useRoute();
const router = useRouter();

const links = [
  { title: '线索', path: '/crm/lead' },
  { title: '客户', path: '/crm/account' },
  { title: '公海', path: '/crm/pool' },
  { title: '联系人', path: '/crm/contact' },
  { title: '商机', path: '/crm/opp' },
  { title: '合同', path: '/crm/deal' },
  { title: '回款', path: '/crm/receipt' },
  { title: '计划', path: '/crm/plan' },
  { title: '产品', path: '/crm/sku' },
  { title: '跟进', path: '/crm/follow' },
  { title: '统计', path: '/crm/stats' }
];

function active(path: string) {
  return route.path === path || route.path.startsWith(`${path}/`);
}
</script>

<style scoped>
.crm-nav { display: flex; flex-wrap: wrap; gap: 6px; }
</style>
