const assert = require('node:assert/strict');
const { test } = require('node:test');
const { LakeRooms } = require('../dist/lake.rooms.js');

function client() {
  return {
    messages: [],
    closed: false,
    send(message) {
      if (this.closed) return false;
      this.messages.push(message);
      return true;
    },
    close() {
      this.closed = true;
    },
  };
}

function send(rooms, peer, message) {
  rooms.receive(peer, JSON.stringify(message));
}

test('presence uses server slots, validates coordinates and omits repeated snapshots', () => {
  const rooms = new LakeRooms();
  const first = client();
  const second = client();
  send(rooms, first, { kind: 'join', map: 4, slot: 31 });
  send(rooms, second, { kind: 'join', map: 4 });
  assert.deepEqual(first.messages[0], { kind: 'joined', slot: 0 });

  send(rooms, first, { kind: 'state', state: 2, slot: 1, positioned: true, bank: 195, depth: -450 });
  const snapshot = {
    kind: 'presence',
    peers: [
      { slot: 0, state: 2, positioned: true, bank: 195, depth: -450 },
      { slot: 1, state: 0 },
    ],
  };
  assert.deepEqual(second.messages.at(-1), snapshot);
  const count = second.messages.length;
  send(rooms, first, { kind: 'state', state: 2, positioned: true, bank: 195, depth: -450 });
  assert.equal(second.messages.length, count);
  send(rooms, first, { kind: 'state', state: 2, positioned: true, bank: 196, depth: -450 });
  assert.deepEqual(second.messages.at(-1).peers[0], { slot: 0, state: 2 });
});

test('lobby normalizes Unicode chat, limits repeats and blocks movement state', () => {
  const rooms = new LakeRooms();
  const lobby = client();
  send(rooms, lobby, { kind: 'join', map: -1 });
  send(rooms, lobby, { kind: 'state', state: 3, positioned: true, bank: 110, depth: 200 });
  assert.deepEqual(lobby.messages.at(-1).peers, [{ slot: 0, state: 0 }]);
  send(rooms, lobby, { kind: 'chat', text: '  Cá\n\t' + '🐟'.repeat(200), slot: 9 });
  const last = lobby.messages.at(-1);
  assert.deepEqual(last, { kind: 'chat', slot: 0, text: 'Cá ' + '🐟'.repeat(157) });
  send(rooms, lobby, { kind: 'chat', text: 'too fast' });
  assert.equal(lobby.messages.at(-1), last);
});
