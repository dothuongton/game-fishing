interface Identity {
  name: string;
  avatar: number;
}

interface Position {
  state: number;
  bank: number;
  depth: number;
  cast?: number;
}

interface Peer extends Partial<Identity> {
  slot: number;
  state: number;
  bank?: number;
  depth?: number;
  cast?: number;
}

interface RoomResponse {
  peers: Peer[];
  messages: (Partial<Identity> & { slot: number; text: string })[];
  spawn?: { bank: number; depth: number };
}

interface RoomSnapshot extends RoomResponse {
  connected: boolean;
  error: string;
  mode?: 'realtime' | 'http';
}

type Operation = 'join' | 'poll' | 'chat';
type Command = { op: Operation; id: string; map: number; text?: string } & Partial<Position & Identity>;

interface Session {
  id: string;
  map: number;
  controller: AbortController;
  socket?: RoomSocket;
  nextPoll?: number;
  queue: Promise<unknown>;
  position?: Position;
  lastSent?: string;
  lastPoll: number;
  failures: number;
  api: URL;
}

class TransportError extends Error {}
class RoomError extends Error {
  constructor(message: string, readonly status: number) {
    super(message);
  }
}

function readRoom(data: unknown): RoomResponse {
  const snapshot = data as Partial<RoomResponse> | null | undefined;
  if (!Array.isArray(snapshot?.peers) || !Array.isArray(snapshot?.messages)) {
    throw new TransportError('Phòng trả dữ liệu không hợp lệ.');
  }
  const { spawn } = snapshot;
  return {
    peers: snapshot.peers,
    messages: snapshot.messages,
    spawn: spawn && Number.isInteger(spawn.bank) && Number.isInteger(spawn.depth) ? spawn : undefined,
  };
}

function realtimeAddress(): URL | undefined {
  const configured: string | undefined = import.meta.env.VITE_VAN_CAN_REALTIME_URL;
  const local = ['localhost', '127.0.0.1', '[::1]'].includes(location.hostname);
  if (!configured && import.meta.env.PROD && !local) return undefined;

  try {
    const url = new URL(configured || '/api/room-live', location.href);
    if (url.protocol === 'http:') url.protocol = 'ws:';
    if (url.protocol === 'https:') url.protocol = 'wss:';
    if (url.protocol === 'ws:' || url.protocol === 'wss:') return url;
  } catch { /* The HTTP room remains available when the realtime URL is invalid. */ }
  return undefined;
}

function roomAddress(realtime?: URL): URL {
  if (!realtime) return new URL('/api/room', location.href);
  const url = new URL(realtime);
  url.protocol = url.protocol === 'wss:' ? 'https:' : 'http:';
  url.pathname = '/api/room';
  url.search = '';
  url.hash = '';
  return url;
}

class RoomSocket {
  private sequence = 0;
  private readonly pending = new Map<number, {
    resolve: (value: RoomResponse) => void; reject: (error: Error) => void; timer: number;
  }>();

  private constructor(private readonly socket: WebSocket, update: (value: RoomResponse) => void) {
    socket.addEventListener('message', event => {
      let frame: { type?: string; seq?: number; data?: unknown; error?: string; status?: number };
      try {
        frame = JSON.parse(event.data);
        if (frame?.type === 'snapshot') {
          update(readRoom(frame.data));
          return;
        }
      } catch {
        socket.close();
        return;
      }
      if (frame?.type !== 'reply' || typeof frame.seq !== 'number') return;
      const pending = this.pending.get(frame.seq);
      if (!pending) return;
      this.pending.delete(frame.seq);
      window.clearTimeout(pending.timer);
      if (frame.error) {
        pending.reject(new RoomError(frame.error, frame.status ?? 400));
        return;
      }
      try { pending.resolve(readRoom(frame.data)); }
      catch (error) { pending.reject(error as Error); }
    });
    socket.addEventListener('close', () => {
      for (const pending of this.pending.values()) {
        window.clearTimeout(pending.timer);
        pending.reject(new TransportError('Kết nối realtime đã mất.'));
      }
      this.pending.clear();
    });
  }

  static async open(url: URL, signal: AbortSignal, update: (value: RoomResponse) => void): Promise<RoomSocket> {
    const socket = new WebSocket(url);
    const room = new RoomSocket(socket, update);
    await new Promise<void>((resolve, reject) => {
      const fail = () => {
        cleanup();
        socket.close();
        reject(new TransportError('Không mở được kết nối realtime.'));
      };
      const ready = () => { cleanup(); resolve(); };
      const timer = window.setTimeout(fail, 1500);
      const cleanup = () => {
        window.clearTimeout(timer);
        socket.removeEventListener('open', ready);
        socket.removeEventListener('error', fail);
        socket.removeEventListener('close', fail);
        signal.removeEventListener('abort', fail);
      };
      socket.addEventListener('open', ready);
      socket.addEventListener('error', fail);
      socket.addEventListener('close', fail);
      signal.addEventListener('abort', fail);
      if (signal.aborted) fail();
    });
    return room;
  }

  request(command: Command): Promise<RoomResponse> {
    return new Promise((resolve, reject) => {
      if (this.socket.readyState !== WebSocket.OPEN) {
        reject(new TransportError('Kết nối realtime đã mất.'));
        return;
      }
      const seq = ++this.sequence;
      const timer = window.setTimeout(() => {
        this.pending.delete(seq);
        this.socket.close();
        reject(new TransportError('Quá thời gian chờ phòng realtime.'));
      }, 4000);
      this.pending.set(seq, { resolve, reject, timer });
      try {
        this.socket.send(JSON.stringify({ ...command, seq }));
      } catch {
        window.clearTimeout(timer);
        this.pending.delete(seq);
        reject(new TransportError('Kết nối realtime đã mất.'));
      }
    });
  }

  get open(): boolean {
    return this.socket.readyState === WebSocket.OPEN;
  }

  close(): void {
    this.socket.close();
  }
}

function emptySnapshot(error = ''): RoomSnapshot {
  return { connected: false, error, peers: [], messages: [] };
}

export class RoomClient {
  private active?: Session;
  private value = emptySnapshot();
  private player?: Identity;

  identity(name: string, avatar: number): void {
    this.player = { name, avatar };
  }

  snapshot(): RoomSnapshot {
    return this.value;
  }

  async join(map: number): Promise<void> {
    this.leave();
    const id = Array.from(crypto.getRandomValues(new Uint8Array(16)),
      byte => byte.toString(16).padStart(2, '0')).join('');
    const url = realtimeAddress();
    const session: Session = {
      id, map, controller: new AbortController(), queue: Promise.resolve(), lastPoll: 0, failures: 0,
      api: roomAddress(url),
    };
    this.active = session;
    try {
      if (url) {
        try {
          session.socket = await RoomSocket.open(url, session.controller.signal, incoming => {
            this.accept(session, incoming, 'realtime');
          });
        } catch { /* The same room UI can connect over HTTP. */ }
      }
      if (this.active !== session) {
        session.socket?.close();
        return;
      }
      await this.enqueue(session, 'join');
      this.schedulePoll(session);
    } catch (error) {
      session.socket?.close();
      if (this.active === session) this.value = emptySnapshot(errorMessage(error));
    }
  }

  leave(): void {
    const session = this.active;
    this.active = undefined;
    this.value = emptySnapshot();
    if (!session) return;
    window.clearTimeout(session.nextPoll);
    session.controller.abort();
    if (session.socket) {
      session.socket.close();
      return;
    }
    void fetch(session.api, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ op: 'leave', id: session.id, map: session.map }),
      keepalive: true,
    }).catch(() => {});
  }

  position(state: number, bank: number, depth: number, cast?: number): void {
    if (!this.active || ![state, bank, depth].every(Number.isFinite)) return;
    this.active.position = {
      state: Math.max(0, Math.min(3, Math.round(state))),
      bank: Math.max(66, Math.min(195, Math.round(bank))),
      depth: Math.max(-450, Math.min(1000, Math.round(depth))),
      cast: typeof cast === 'number' && Number.isFinite(cast) ? Math.max(0, Math.min(100, Math.round(cast))) : undefined,
    };
  }

  async chat(text: string): Promise<void> {
    const session = this.active;
    if (!session || !this.value.connected) throw new Error('Bạn chưa vào phòng.');
    await this.enqueue(session, 'chat', text);
  }

  private schedulePoll(session: Session): void {
    if (this.active !== session) return;
    const delay = session.failures
      ? Math.min(800 * 2 ** (session.failures - 1), 10_000) + Math.random() * 300
      : session.socket ? 140 : 2350 + Math.random() * 300;
    session.nextPoll = window.setTimeout(async () => {
      try {
        const signature = JSON.stringify([session.position, this.player]);
        if (!session.socket?.open || signature !== session.lastSent || performance.now() - session.lastPoll >= 7000) {
          await this.enqueue(session, 'poll');
          session.lastPoll = performance.now();
          session.lastSent = signature;
        }
        session.failures = 0;
      } catch (error) {
        if (this.active !== session) return;
        session.failures = Math.min(session.failures + 1, 6);
        this.value = emptySnapshot('Đang kết nối lại. ' + errorMessage(error));
      }
      this.schedulePoll(session);
    }, delay);
  }

  private accept(session: Session, data: RoomResponse, mode: 'realtime' | 'http'): void {
    if (this.active === session) this.value = { connected: true, error: '', ...data, mode };
  }

  private enqueue(session: Session, op: Operation, text?: string): Promise<void> {
    const operation = session.queue.then(async () => {
      if (this.active !== session) return;
      const command: Command = { op, id: session.id, map: session.map };
      if (op !== 'chat') Object.assign(command, this.player);
      if (op !== 'chat') Object.assign(command, session.position);
      if (op === 'chat') command.text = text;

      if (session.socket) {
        try {
          this.accept(session, await session.socket.request(command), 'realtime');
          return;
        } catch (error) {
          if (!(error instanceof TransportError) && !(error instanceof RoomError && error.status === 410)) throw error;
          session.socket.close();
          session.socket = undefined;
          if (op === 'chat') throw new Error('Chưa xác nhận được tin nhắn. Hãy thử gửi lại khi đã kết nối.');
          command.op = 'join';
        }
      }

      try {
        this.accept(session, await this.http(session, command), 'http');
      } catch (error) {
        if (!(error instanceof RoomError && error.status === 410 && op === 'poll')) throw error;
        this.accept(session, await this.http(session, { ...command, op: 'join' }), 'http');
      }
    });
    session.queue = operation.catch(() => {});
    return operation;
  }

  private async http(session: Session, command: Command): Promise<RoomResponse> {
    const response = await fetch(session.api, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(command),
      signal: AbortSignal.any([session.controller.signal, AbortSignal.timeout(6000)]),
    });
    const payload = await response.json().catch(() => ({})) as { message?: string };
    if (!response.ok) throw new RoomError(payload.message || 'Không thể kết nối phòng trực tuyến.', response.status);
    return readRoom(payload);
  }
}

function errorMessage(error: unknown): string {
  return error instanceof Error && error.name !== 'AbortError' && error.name !== 'TimeoutError'
    ? error.message
    : 'Không thể kết nối phòng trực tuyến.';
}
