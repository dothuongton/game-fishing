import 'reflect-metadata';
import {
  Body, Controller, Header, HttpCode, HttpException, Module, Post,
  type DynamicModule,
} from '@nestjs/common';
import { NestFactory } from '@nestjs/core';
import { randomUUID } from 'node:crypto';
import type { RequestListener, Server } from 'node:http';
import { WebSocket, WebSocketServer } from 'ws';

const memberLifetimeMs = 25_000;
const keyLifetimeSeconds = 90;
const maxMessages = 24;
const lakeSpawns = [-360, -110, 140, 390, 640] as const;
const cas = `local old = redis.call('GET', KEYS[1])
if (old or '') ~= ARGV[1] then return 0 end
redis.call('SET', KEYS[1], ARGV[2], 'EX', ARGV[3])
return 1`;

type Operation = 'join' | 'poll' | 'chat' | 'leave';
interface Position { state: number; bank: number; depth: number; cast?: number }
interface Identity { name: string; avatar: number }
interface Member extends Position, Partial<Identity> {
  id: string; slot: number; seen: number; lastChat: number; joined: number; owner?: string;
}
interface Message extends Partial<Identity> { slot: number; text: string; sequence: number }
interface Room { members: Member[]; messages: Message[]; sequence: number }
interface Command { op: Operation; map: number; id: string; position?: Position; text?: string; identity?: Identity }

function fail(status: number, message: string): never {
  throw new HttpException({ message }, status);
}

function isInteger(value: unknown, min: number, max: number): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value >= min && value <= max;
}

function readCommand(body: unknown): Command {
  if (!body || typeof body !== 'object') fail(400, 'Yêu cầu phòng không hợp lệ.');
  const data = body as Record<string, unknown>;
  const { op, map, id, state, bank, depth, cast } = data;
  if ((op !== 'join' && op !== 'poll' && op !== 'chat' && op !== 'leave')
    || !isInteger(map, -1, 5) || typeof id !== 'string' || !/^[a-f0-9]{32}$/.test(id)) {
    fail(400, 'Yêu cầu phòng không hợp lệ.');
  }
  const command: Command = { op, map, id };
  if ((op === 'join' || op === 'poll') && (data.name !== undefined || data.avatar !== undefined)) {
    const name = typeof data.name === 'string' && data.name.length <= 96
      ? data.name.normalize('NFC').trim().replace(/\s+/g, ' ') : '';
    if (!isInteger(Array.from(name).length, 3, 24)
      || !/^[\p{L}\p{N}][\p{L}\p{M}\p{N} _.'-]*$/u.test(name)
      || !isInteger(data.avatar, 0, 5)) fail(400, 'Tên hoặc ảnh đại diện không hợp lệ.');
    command.identity = { name, avatar: data.avatar };
  }
  if ((op === 'join' || op === 'poll') && (state !== undefined || bank !== undefined || depth !== undefined || cast !== undefined)) {
    if (!isInteger(state, 0, 3) || !isInteger(bank, 66, 195) || !isInteger(depth, -450, 1000)
      || (cast !== undefined && !isInteger(cast, 0, 100))) {
      fail(400, 'Vị trí câu không hợp lệ.');
    }
    command.position = { state, bank, depth, cast: state > 0 ? cast as number | undefined : undefined };
  }
  if (op === 'chat') {
    if (typeof data.text !== 'string' || data.text.length > 640) fail(400, 'Tin nhắn không hợp lệ.');
    const text = data.text.replace(/[\u0000-\u001f\u007f]/g, ' ').replace(/\s+/g, ' ').trim();
    if (!text || Array.from(text).length > 160) fail(400, 'Tin nhắn cần có từ 1 đến 160 ký tự.');
    command.text = text;
  }
  return command;
}

function snapshot(room: Room, member: Member) {
  return {
    slot: member.slot,
    spawn: { bank: member.bank, depth: member.depth },
    peers: room.members.filter(other => other.id !== member.id)
      .map(({ slot, state, bank, depth, name, avatar, cast }) => ({ slot, state, bank, depth, name, avatar, cast })),
    messages: room.messages.filter(message => message.sequence > member.joined)
      .map(({ slot, text, name, avatar }) => ({ slot, text, name, avatar })),
  };
}

function updateRoom(room: Room, command: Command, now: number, owner?: string) {
  room.members = room.members.filter(member => now - member.seen < memberLifetimeMs);
  let member = room.members.find(other => other.id === command.id);
  if (command.op === 'leave') {
    if (member?.owner === owner) room.members = room.members.filter(other => other.id !== command.id);
    return { peers: [], messages: [] };
  }

  if (command.op === 'join' && !member) {
    const limit = command.map < 0 ? 40 : lakeSpawns.length;
    const occupied = new Set(room.members.map(other => other.slot));
    let slot = 0;
    while (occupied.has(slot)) slot++;
    if (slot >= limit) fail(409, 'Phòng đã đầy.');
    member = {
      id: command.id, slot, seen: now, lastChat: 0, joined: room.sequence, state: 0,
      bank: 92, depth: command.map < 0 ? 0 : lakeSpawns[slot],
    };
    room.members.push(member);
  }

  if (!member || command.op !== 'join' && member.owner !== owner) fail(410, 'Phiên phòng đã hết hạn.');
  if (command.op === 'join') member.owner = owner;
  member.seen = now;
  if (command.position) Object.assign(member, command.position);
  if (command.identity) Object.assign(member, command.identity);
  if (command.text) {
    if (now - member.lastChat < 1_000) fail(429, 'Hãy đợi một giây trước khi gửi tiếp.');
    member.lastChat = now;
    room.messages.push({ slot: member.slot, text: command.text, sequence: ++room.sequence, name: member.name, avatar: member.avatar });
    room.messages = room.messages.slice(-maxMessages);
  }

  return snapshot(room, member);
}

class WebRoomService {
  private readonly memory = new Map<number, string>();
  private readonly listeners = new Map<number, Set<(room: Room, sender: string) => void>>();
  private readonly url = process.env.UPSTASH_REDIS_REST_URL;
  private readonly token = process.env.UPSTASH_REDIS_REST_TOKEN;

  constructor(private readonly requireSharedStore: boolean) {}

  get realtime(): boolean {
    return !this.requireSharedStore && !this.url && !this.token;
  }

  watch(map: number, listener: (room: Room, sender: string) => void): () => void {
    const listeners = this.listeners.get(map) ?? new Set();
    this.listeners.set(map, listeners);
    listeners.add(listener);
    return () => {
      listeners.delete(listener);
      if (!listeners.size) this.listeners.delete(map);
    };
  }

  async execute(body: unknown, owner?: string) {
    const command = readCommand(body);
    if (!this.url || !this.token) {
      if (this.requireSharedStore || this.url || this.token) fail(503, 'Phòng trực tuyến chưa được cấu hình.');
      const { next, result, room, changed } = this.apply(this.memory.get(command.map), command, owner);
      this.memory.set(command.map, next);
      if (changed) this.listeners.get(command.map)?.forEach(listener => listener(room, command.id));
      return result;
    }

    const key = 'van-can:web-room:v1:' + command.map;
    for (let attempt = 0; attempt < 6; attempt++) {
      const prior = await this.redis<string | null>(['GET', key]);
      const { next, result } = this.apply(prior, command, owner);
      const written = await this.redis<number>(['EVAL', cas, 1, key, prior ?? '', next, keyLifetimeSeconds]);
      if (written === 1) return result;
    }
    return fail(503, 'Phòng đang bận. Vui lòng thử lại.');
  }

  private apply(prior: string | undefined | null, command: Command, owner?: string) {
    const room: Room = prior ? JSON.parse(prior) : { members: [], messages: [], sequence: 0 };
    const count = room.members.length;
    const previous = room.members.find(member => member.id === command.id);
    const positionChanged = command.position && (!previous || previous.state !== command.position.state
      || previous.bank !== command.position.bank || previous.depth !== command.position.depth
      || previous.cast !== command.position.cast);
    const identityChanged = command.identity && (!previous || previous.name !== command.identity.name
      || previous.avatar !== command.identity.avatar);
    const result = updateRoom(room, command, Date.now(), owner);
    const changed = count !== room.members.length || !previous && command.op === 'join'
      || !!command.text || positionChanged || identityChanged;
    return { next: JSON.stringify(room), result, room, changed };
  }

  private async redis<T>(args: Array<string | number>): Promise<T> {
    try {
      if (!this.url?.startsWith('https://')) throw new Error('Redis requires HTTPS.');
      const response = await fetch(this.url, {
        method: 'POST',
        headers: { Authorization: 'Bearer ' + this.token, 'Content-Type': 'application/json' },
        body: JSON.stringify(args),
        signal: AbortSignal.timeout(3_500),
      });
      const payload = await response.json() as { result: T; error?: string };
      if (!response.ok || payload.error || !('result' in payload)) throw new Error('Redis request failed.');
      return payload.result;
    } catch {
      return fail(503, 'Phòng trực tuyến đang mất kết nối.');
    }
  }
}

function attachRealtime(server: Server, rooms: WebRoomService, allowedOrigins: string[]) {
  const sockets = new WebSocketServer({ noServer: true, maxPayload: 4096, perMessageDeflate: false });
  const claims = new Set<string>();
  server.on('upgrade', (request, stream, head) => {
    let sameHost = false;
    const origin = request.headers.origin ?? '';
    try {
      const parsed = new URL(origin);
      sameHost = (parsed.protocol === 'http:' || parsed.protocol === 'https:') && parsed.host === request.headers.host;
    } catch { /* An Origin header is required for a room socket. */ }
    if (request.url !== '/api/room-live' || sockets.clients.size >= 128
      || (!sameHost && !allowedOrigins.includes(origin))) {
      stream.end('HTTP/1.1 403 Forbidden\r\nConnection: close\r\n\r\n');
      return;
    }
    sockets.handleUpgrade(request, stream, head, socket => sockets.emit('connection', socket));
  });

  sockets.on('connection', socket => {
    const owner = randomUUID();
    let claim: { map: number; id: string; key: string } | undefined;
    let unwatch: (() => void) | undefined;
    let startedAt = Date.now();
    let frames = 0;
    const lease = setTimeout(() => socket.terminate(), memberLifetimeMs).unref();
    const joinDeadline = setTimeout(() => socket.close(1008, 'Join timeout'), 5000).unref();
    const send = (payload: unknown) => {
      if (socket.readyState !== WebSocket.OPEN) return;
      if (socket.bufferedAmount > 65_536) socket.terminate();
      else socket.send(JSON.stringify(payload));
    };

    socket.on('message', async (raw, binary) => {
      if (binary) return socket.close(1003, 'JSON required');
      if (Date.now() - startedAt >= 1000) {
        startedAt = Date.now();
        frames = 0;
      }
      if (++frames > 30) return socket.close(1008, 'Too many requests');

      let seq: number | undefined;
      try {
        const data = JSON.parse(raw.toString()) as Record<string, unknown>;
        if (!data || !isInteger(data.seq, 1, Number.MAX_SAFE_INTEGER)) fail(400, 'Yêu cầu phòng không hợp lệ.');
        seq = data.seq;
        const command = readCommand(data);
        if (claim && (command.map !== claim.map || command.id !== claim.id)
          || !claim && command.op !== 'join') fail(400, 'Phiên phòng không hợp lệ.');
        if (!claim) {
          const key = command.map + ':' + command.id;
          if (claims.has(key)) fail(409, 'Phiên đã kết nối.');
          const initial = { map: command.map, id: command.id, key };
          claim = initial;
          claims.add(key);
          try {
            const result = await rooms.execute(data, owner);
            if (socket.readyState !== WebSocket.OPEN) return;
            clearTimeout(joinDeadline);
            unwatch = rooms.watch(command.map, (room, sender) => {
              if (sender === initial.id) return;
              const member = room.members.find(other => other.id === initial.id);
              if (member?.owner === owner) send({ type: 'snapshot', data: snapshot(room, member) });
            });
            lease.refresh();
            send({ type: 'reply', seq, data: result });
          } catch (error) {
            claims.delete(key);
            claim = undefined;
            throw error;
          }
          return;
        }

        const result = await rooms.execute(data, owner);
        lease.refresh();
        send({ type: 'reply', seq, data: result });
        if (command.op === 'leave') socket.close(1000);
      } catch (error) {
        if (seq === undefined) return socket.close(1008, 'Invalid command');
        const status = error instanceof HttpException ? error.getStatus() : 400;
        const message = error instanceof HttpException ? error.message : 'Yêu cầu phòng không hợp lệ.';
        send({ type: 'reply', seq, error: message, status });
        if (status === 410) socket.close(1008, 'Expired session');
      }
    });
    socket.on('error', () => socket.terminate());
    socket.on('close', () => {
      clearTimeout(lease);
      clearTimeout(joinDeadline);
      unwatch?.();
      if (!claim) return;
      claims.delete(claim.key);
      void rooms.execute({ op: 'leave', map: claim.map, id: claim.id }, owner).catch(() => {});
    });
  });

  return () => {
    for (const socket of sockets.clients) socket.terminate();
    sockets.close();
  };
}

@Controller('api')
class WebRoomController {
  constructor(private readonly rooms: WebRoomService) {}

  @Post('room')
  @HttpCode(200)
  @Header('Cache-Control', 'no-store')
  room(@Body() body: unknown) {
    return this.rooms.execute(body);
  }
}

@Module({})
export class WebRoomsModule {
  static register(requireSharedStore: boolean): DynamicModule {
    return {
      module: WebRoomsModule,
      controllers: [WebRoomController],
      providers: [{ provide: WebRoomService, useFactory: () => new WebRoomService(requireSharedStore) }],
    };
  }
}

async function initializeWebRoomApp(requireSharedStore: boolean, allowedOrigins: string[] = []) {
  const app = await NestFactory.create(WebRoomsModule.register(requireSharedStore), { logger: false, abortOnError: false });
  if (allowedOrigins.length) app.enableCors({ origin: allowedOrigins, methods: ['POST', 'OPTIONS'], allowedHeaders: ['content-type'] });
  await app.init();
  return app;
}

export async function createWebRoomApp(requireSharedStore = true): Promise<RequestListener> {
  const app = await initializeWebRoomApp(requireSharedStore);
  return app.getHttpAdapter().getInstance() as RequestListener;
}

export async function startWebRoomServer(port: number, host: string, allowedOrigins: string[] = []) {
  const app = await initializeWebRoomApp(false, allowedOrigins);
  const server = app.getHttpServer() as Server;
  const rooms = app.get(WebRoomService);
  const stopRealtime = rooms.realtime ? attachRealtime(server, rooms, allowedOrigins) : undefined;
  const close = async () => {
    stopRealtime?.();
    await app.close();
  };
  try {
    await app.listen(port, host);
    const address = server.address();
    if (!address || typeof address === 'string') throw new Error('Web room address unavailable.');
    return { port: address.port, close };
  } catch (error) {
    await close();
    throw error;
  }
}

if (require.main === module) {
  const port = Number(process.env.VAN_CAN_WEB_API_PORT ?? process.env.PORT ?? 8780);
  if (!isInteger(port, 1, 65_535)) throw new Error('VAN_CAN_WEB_API_PORT must be a valid TCP port.');
  const host = process.env.VAN_CAN_WEB_HOST ?? '127.0.0.1';
  const origins = (process.env.VAN_CAN_WEB_ALLOWED_ORIGIN ?? '').split(',').map(origin => origin.trim()).filter(Boolean);
  startWebRoomServer(port, host, origins).then(() => {
    console.log(`Web room API on http://${host}:${port}`);
  }).catch(error => {
    console.error(error);
    process.exitCode = 1;
  });
}
