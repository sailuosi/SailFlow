import * as SignalR from '@microsoft/signalr';
import { getServiceBaseURL } from '@/utils/service';
import { getToken } from '@/store/modules/auth/shared';
import { pickField } from '@/utils/apiCase';

export type InboxChangedPayload = {
  id?: string | null;
  title?: string | null;
  category?: string | null;
  link?: string | null;
  unreadCount?: number;
  batchCount?: number;
};

type InboxHandler = (payload: InboxChangedPayload) => void;

let connection: SignalR.HubConnection | null = null;
let starting = false;
let retryTimer: ReturnType<typeof setTimeout> | undefined;
const handlers = new Set<InboxHandler>();

function hubUrl() {
  const isHttpProxy = import.meta.env.DEV && import.meta.env.VITE_HTTP_PROXY === 'Y';
  const { baseURL } = getServiceBaseURL(import.meta.env, isHttpProxy);
  return `${baseURL}/hubs/message`;
}

function normalizePayload(raw: InboxChangedPayload | Record<string, unknown> | null | undefined): InboxChangedPayload {
  const row = (raw || {}) as Record<string, unknown>;
  return {
    id: (pickField<string>(row, 'id', 'Id') as string) || null,
    title: (pickField<string>(row, 'title', 'Title') as string) || null,
    category: (pickField<string>(row, 'category', 'Category') as string) || null,
    link: (pickField<string>(row, 'link', 'Link') as string) || null,
    unreadCount: Number(pickField(row, 'unreadCount', 'UnreadCount') ?? NaN),
    batchCount: Number(pickField(row, 'batchCount', 'BatchCount') ?? 1)
  };
}

function resolveAccessToken() {
  return String(getToken() || '')
    .replace(/^Bearer\s+/i, '')
    .trim();
}

function scheduleRetry() {
  if (retryTimer) clearTimeout(retryTimer);
  retryTimer = setTimeout(() => {
    void ensureMessageHub();
  }, 5000);
}

function ensureConnection(): SignalR.HubConnection | null {
  if (connection) return connection;

  connection = new SignalR.HubConnectionBuilder()
    .withUrl(hubUrl(), {
      accessTokenFactory: () => resolveAccessToken(),
      transport:
        SignalR.HttpTransportType.WebSockets |
        SignalR.HttpTransportType.ServerSentEvents |
        SignalR.HttpTransportType.LongPolling
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000])
    .build();

  connection.on('inboxChanged', (payload: InboxChangedPayload) => {
    handlers.forEach(handler => handler(normalizePayload(payload)));
  });

  connection.onclose(() => {
    starting = false;
    if (resolveAccessToken()) scheduleRetry();
  });

  return connection;
}

export function onInboxChanged(handler: InboxHandler) {
  handlers.add(handler);
  return () => handlers.delete(handler);
}

export function isMessageHubConnected() {
  return connection?.state === SignalR.HubConnectionState.Connected;
}

export async function ensureMessageHub(): Promise<void> {
  if (!resolveAccessToken()) return;

  const conn = ensureConnection();
  if (!conn) return;

  if (conn.state === SignalR.HubConnectionState.Connected) return;
  if (
    conn.state === SignalR.HubConnectionState.Connecting ||
    conn.state === SignalR.HubConnectionState.Reconnecting ||
    starting
  ) {
    return;
  }

  starting = true;
  try {
    await conn.start();
  } catch (err) {
    console.warn('[messageHub] connect failed:', err);
    scheduleRetry();
  } finally {
    starting = false;
  }
}

export async function stopMessageHub(): Promise<void> {
  if (retryTimer) {
    clearTimeout(retryTimer);
    retryTimer = undefined;
  }
  if (!connection) return;
  try {
    await connection.stop();
  } catch {
    /* ignore */
  }
  connection = null;
  starting = false;
}
