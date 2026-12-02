import { Injectable } from '@nestjs/common';
import { performance } from 'node:perf_hooks';

export interface LakePeer {
  send(message: object): boolean;
  close(): void;
}

type Presence = {
  slot: number;
  state: number;
  positioned?: true;
  bank?: number;
  depth?: number;
};

type Member = {
  map: number;
  presence: Presence;
  lastChat: number;
};

const LOBBY = -1;
const LAKE_COUNT = 6;

@Injectable()
export class LakeRooms {
  private readonly rooms = new Map<number, Map<LakePeer, Member>>();
  private readonly members = new Map<LakePeer, Member>();

  joined(peer: LakePeer): boolean {
    return this.members.has(peer);
  }

  receive(peer: LakePeer, payload: string): void {
    let message: unknown;
    try {
      message = JSON.parse(payload);
    } catch {
      peer.close();
      return;
    }

    if (!message || typeof message !== 'object' || Array.isArray(message)) {
      peer.close();
      return;
    }

    const data = message as Record<string, unknown>;
    const member = this.members.get(peer);
    if (!member) {
      if (data.kind !== 'join' || !inRange(data.map, LOBBY, LAKE_COUNT - 1)) {
        peer.close();
        return;
      }
      this.join(peer, data.map);
      return;
    }

    if (data.kind === 'chat' && typeof data.text === 'string') {
      const text = Array.from(data.text.trim().replace(/\s+/gu, ' ')).slice(0, 160).join('');
      const now = performance.now();
      if (text && now - member.lastChat >= 1_000) {
        member.lastChat = now;
        this.broadcast(member.map, { kind: 'chat', slot: member.presence.slot, text });
      }
    } else if (data.kind === 'state' && member.map !== LOBBY && inRange(data.state, 0, 3)) {
      this.updatePresence(member, data.state, data);
    }
  }

  disconnect(peer: LakePeer): void {
    const member = this.members.get(peer);
    if (!member) return;

    this.members.delete(peer);
    const room = this.rooms.get(member.map)!;
    room.delete(peer);
    if (room.size === 0) this.rooms.delete(member.map);
    else this.broadcastPresence(member.map);
  }

  private join(peer: LakePeer, map: number): void {
    const room = this.rooms.get(map) ?? new Map<LakePeer, Member>();
    const capacity = map === LOBBY ? 40 : 5;
    if (room.size >= capacity) {
      peer.send({ kind: 'error', text: 'Phòng đã đủ chỗ.' });
      peer.close();
      return;
    }

    const occupied = new Set(Array.from(room.values(), member => member.presence.slot));
    let slot = 0;
    while (occupied.has(slot)) slot++;

    const member = { map, presence: { slot, state: 0 }, lastChat: -Infinity };
    room.set(peer, member);
    this.rooms.set(map, room);
    this.members.set(peer, member);
    if (!peer.send({ kind: 'joined', slot })) {
      peer.close();
      return;
    }
    this.broadcastPresence(map);
  }

  private updatePresence(member: Member, state: number, data: Record<string, unknown>): void {
    const current = member.presence;
    const next: Presence = { slot: current.slot, state };
    if (data.positioned === true && inRange(data.bank, 66, 195) && inRange(data.depth, -450, 1000)) {
      next.positioned = true;
      next.bank = data.bank;
      next.depth = data.depth;
    }
    if (current.state === next.state && current.bank === next.bank && current.depth === next.depth) return;

    member.presence = next;
    this.broadcastPresence(member.map);
  }

  private broadcastPresence(map: number): void {
    const peers = Array.from(this.rooms.get(map)?.values() ?? [], member => member.presence);
    this.broadcast(map, { kind: 'presence', peers });
  }

  private broadcast(map: number, message: object): void {
    for (const peer of this.rooms.get(map)?.keys() ?? []) {
      if (!peer.send(message)) peer.close();
    }
  }
}

function inRange(value: unknown, min: number, max: number): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value >= min && value <= max;
}
