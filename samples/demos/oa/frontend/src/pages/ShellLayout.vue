<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { fetchMenu, type MenuGroup } from '../api/oa';
import { useSession } from '../composables/useSession';

const router = useRouter();
const { user, setUser } = useSession();
const groups = ref<MenuGroup[]>([]);

onMounted(async () => {
  const res = await fetchMenu();
  groups.value = res.groups || [];
});

function logout() {
  setUser(null);
  router.replace('/login');
}
</script>

<template>
  <div class="shell">
    <aside class="side">
      <div class="brand">sailflow OA</div>
      <nav v-for="g in groups" :key="g.key" class="group">
        <div class="gtitle">{{ g.title }}</div>
        <RouterLink
          v-for="c in g.children"
          :key="c.path"
          :to="c.path"
          class="item"
          :class="{ muted: !c.ready }"
        >
          {{ c.title }}
        </RouterLink>
      </nav>
    </aside>
    <div class="main">
      <header class="top">
        <span>{{ user?.userName }} · {{ user?.orgName }}</span>
        <button type="button" class="link" @click="logout">退出</button>
      </header>
      <main class="body">
        <RouterView />
      </main>
    </div>
  </div>
</template>

<style scoped>
.shell { min-height: 100vh; display: grid; grid-template-columns: 240px 1fr; }
.side {
  background: #0f172a;
  color: #e2e8f0;
  padding: 1rem 0.75rem;
}
.brand { font-weight: 700; padding: 0.25rem 0.75rem 1rem; }
.group { margin-bottom: 1rem; }
.gtitle {
  font-size: 0.75rem;
  text-transform: uppercase;
  letter-spacing: 0.04em;
  color: #94a3b8;
  padding: 0.35rem 0.75rem;
}
.item {
  display: block;
  padding: 0.45rem 0.75rem;
  border-radius: 8px;
  color: #cbd5e1;
  margin-bottom: 2px;
}
.item.router-link-active { background: #1e293b; color: #fff; font-weight: 600; }
.item.muted { opacity: 0.65; }
.main { display: flex; flex-direction: column; min-width: 0; }
.top {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0.75rem 1.25rem;
  background: #fff;
  border-bottom: 1px solid #e5e7eb;
}
.body { padding: 1rem 1.25rem; }
.link {
  border: 0;
  background: transparent;
  color: #2563eb;
  cursor: pointer;
  font: inherit;
}
@media (max-width: 800px) {
  .shell { grid-template-columns: 1fr; }
  .side { display: none; }
}
</style>
