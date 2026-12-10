import { onMounted, ref } from 'vue';
import { listUsers, type DemoUser } from '../api/demo';

const STORAGE_KEY = 'sailflow.miniapi.userId';

const users = ref<DemoUser[]>([]);
const userId = ref(localStorage.getItem(STORAGE_KEY) || 'demo-alice');
let loaded = false;

export function useDemoSession() {
  async function ensureUsers() {
    if (loaded && users.value.length) return;
    users.value = (await listUsers()).items || [];
    loaded = true;
    if (!users.value.some((u) => u.userId === userId.value) && users.value[0]) {
      userId.value = users.value[0].userId;
      localStorage.setItem(STORAGE_KEY, userId.value);
    }
  }

  function setUserId(id: string) {
    userId.value = id;
    localStorage.setItem(STORAGE_KEY, id);
  }

  function currentUser(): DemoUser {
    return (
      users.value.find((u) => u.userId === userId.value) || {
        userId: userId.value,
        userName: userId.value,
      }
    );
  }

  onMounted(() => {
    void ensureUsers();
  });

  return { users, userId, ensureUsers, setUserId, currentUser };
}
