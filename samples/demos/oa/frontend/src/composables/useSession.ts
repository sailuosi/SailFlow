import { computed, ref } from 'vue';

const STORAGE_KEY = 'sailflow-oa-demo-session';

export type DemoUser = {
  userId: string;
  userName: string;
  orgName?: string;
  token?: string;
};

const user = ref<DemoUser | null>(read());

function read(): DemoUser | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as DemoUser) : null;
  } catch {
    return null;
  }
}

export function useSession() {
  const isLoggedIn = computed(() => !!user.value?.userId);

  function setUser(next: DemoUser | null) {
    user.value = next;
    if (next) localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
    else localStorage.removeItem(STORAGE_KEY);
  }

  function headers(): Record<string, string> {
    if (!user.value) return {};
    return {
      'X-Demo-User': user.value.userId,
      'X-Demo-User-Name': user.value.userName || user.value.userId,
    };
  }

  return { user, isLoggedIn, setUser, headers };
}
