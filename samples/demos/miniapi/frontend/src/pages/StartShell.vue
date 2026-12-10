<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import {
  ensureSchema,
  importFixture,
  listFixtures,
  startProcess,
  type DemoFixture,
} from '../api/demo';
import { useDemoSession } from '../composables/useDemoSession';

const router = useRouter();
const { users, userId, ensureUsers, setUserId, currentUser } = useDemoSession();

const fixtures = ref<DemoFixture[]>([]);
const fixtureKey = ref('demo-linear');
const processId = ref('b1e0e001-5eed-4000-8000-0000000000d1');
const version = ref('1');
const message = ref('');
const error = ref('');

const selectedFixture = computed(() => fixtures.value.find((f) => f.key === fixtureKey.value));

const fixtureGroups = computed(() => {
  const map = new Map<string, DemoFixture[]>();
  for (const f of fixtures.value) {
    const list = map.get(f.group) || [];
    list.push(f);
    map.set(f.group, list);
  }
  return [...map.entries()];
});

function onFixtureChange() {
  const f = selectedFixture.value;
  if (f) processId.value = f.processId;
}

async function onEnsure() {
  error.value = '';
  const res = await ensureSchema();
  message.value = `schema ok, seeded=${res.seeded}`;
}

async function onImport() {
  error.value = '';
  try {
    const res = await importFixture(fixtureKey.value);
    processId.value = res.processId;
    version.value = res.version;
    message.value = `imported [${res.key}] ${res.title} → ${res.processId} / ${res.version}`;
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

async function onStart() {
  error.value = '';
  try {
    const user = currentUser();
    const res = await startProcess({
      processId: processId.value,
      version: version.value,
      userId: user.userId,
      userName: user.userName,
      assigneeUserId: user.userId,
      assigneeUserName: user.userName,
    });
    message.value = res.ok
      ? `started pi=${res.processInstanceId}`
      : `start failed: ${res.status} ${res.message || ''}`;
    if (res.ok) await router.push('/todo');
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

onMounted(async () => {
  await ensureUsers();
  fixtures.value = (await listFixtures()).items || [];
  onFixtureChange();
});
</script>

<template>
  <div>
    <section class="panel">
      <h2>发起流程</h2>
      <div class="row">
        <label>当前用户</label>
        <select :value="userId" @change="setUserId(($event.target as HTMLSelectElement).value)">
          <option v-for="u in users" :key="u.userId" :value="u.userId">
            {{ u.userName }} ({{ u.userId }})
          </option>
        </select>
        <button class="secondary" type="button" @click="onEnsure">Ensure Schema</button>
      </div>
      <div class="row">
        <label>流程样例</label>
        <select v-model="fixtureKey" @change="onFixtureChange">
          <optgroup v-for="[group, items] in fixtureGroups" :key="group" :label="group">
            <option
              v-for="f in items"
              :key="f.key"
              :value="f.key"
              :disabled="!f.available"
            >
              {{ f.title }} ({{ f.key }})
            </option>
          </optgroup>
        </select>
        <button class="secondary" type="button" @click="onImport">导入选中样例</button>
      </div>
      <div class="row">
        <label>ProcessId</label>
        <input v-model="processId" style="min-width: 18rem" />
        <label>Version</label>
        <input v-model="version" style="width: 4rem" />
        <button type="button" @click="onStart">发起</button>
        <button class="secondary" type="button" @click="router.push('/todo')">去待办</button>
      </div>
      <p class="msg">{{ message }}</p>
      <p v-if="error" class="msg err">{{ error }}</p>
    </section>
  </div>
</template>
