<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { fetchUsers, login } from '../api/oa';
import { useSession } from '../composables/useSession';

const router = useRouter();
const { setUser } = useSession();
const users = ref<{ userId: string; userName: string; orgName: string }[]>([]);
const userId = ref('demo-alice');
const error = ref('');
const loading = ref(false);

onMounted(async () => {
  const res = await fetchUsers();
  users.value = res.items || [];
  if (users.value.length) userId.value = users.value[0].userId;
});

async function onLogin() {
  loading.value = true;
  error.value = '';
  try {
    const res = await login(userId.value);
    setUser({
      userId: res.userId,
      userName: res.userName,
      orgName: res.orgName,
      token: res.token,
    });
    await router.replace('/');
  } catch (e: any) {
    error.value = e?.message || String(e);
  } finally {
    loading.value = false;
  }
}
</script>

<template>
  <div class="login">
    <form class="card" @submit.prevent="onLogin">
      <h1>sailflow · OA demo</h1>
      <p class="muted">演示登录（无真实密码）。骨架取自规划 W0。</p>
      <label>选择用户</label>
      <select v-model="userId">
        <option v-for="u in users" :key="u.userId" :value="u.userId">
          {{ u.userName }} · {{ u.orgName }} ({{ u.userId }})
        </option>
      </select>
      <button type="submit" :disabled="loading">{{ loading ? '登录中…' : '进入' }}</button>
      <p v-if="error" class="err">{{ error }}</p>
    </form>
  </div>
</template>

<style scoped>
.login {
  min-height: 100vh;
  display: grid;
  place-items: center;
  background: linear-gradient(160deg, #0f172a, #1e3a5f 45%, #e2e8f0);
}
.card {
  width: min(420px, 92vw);
  background: #fff;
  border-radius: 14px;
  padding: 1.5rem;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  box-shadow: 0 18px 40px rgba(15, 23, 42, 0.25);
}
h1 { margin: 0; font-size: 1.35rem; }
.muted { margin: 0; color: #64748b; font-size: 0.9rem; }
label { font-size: 0.85rem; color: #475569; }
select, button {
  font: inherit;
  padding: 0.55rem 0.75rem;
  border-radius: 8px;
  border: 1px solid #cbd5e1;
}
button {
  background: #2563eb;
  color: #fff;
  border-color: #2563eb;
  cursor: pointer;
}
.err { color: #b91c1c; margin: 0; }
</style>
