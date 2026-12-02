const assert = require('node:assert/strict');
const { once } = require('node:events');
const { test } = require('node:test');
const { WebSocket } = require('ws');
const { startWebRoomServer } = require('../dist/web-room.js');

function connect(port, origin = 'http://127.0.0.1:' + port) {
  return new WebSocket('ws://127.0.0.1:' + port + '/api/room-live', { origin });
}

async function waitFrame(socket, predicate) {
  const timeout = AbortSignal.timeout(2000);
  while (true) {
    const [raw] = await once(socket, 'message', { signal: timeout });
    const frame = JSON.parse(raw.toString());
    if (predicate(frame)) return frame;
  }
}

function command(socket, map, id, op, seq, data) {
  const reply = waitFrame(socket, frame => frame.type === 'reply' && frame.seq === seq);
  socket.send(JSON.stringify({ op, map, id, seq, ...data }));
  return reply;
}

test('room sockets push names, chat, position, and departure without HTTP polling', async t => {
  const { port, close } = await startWebRoomServer(0, '127.0.0.1');
  t.after(close);
  const first = connect(port);
  const second = connect(port);
  await Promise.all([once(first, 'open'), once(second, 'open')]);
  const one = 'a'.repeat(32);
  const two = 'b'.repeat(32);
  const map = 0;

  const a = await command(first, map, one, 'join', 1, { name: '  Bảo   An  ', avatar: 2 });
  assert.equal(a.data.slot, 0);
  const presence = waitFrame(first, frame => frame.type === 'snapshot' && frame.data.peers.length === 1);
  const b = await command(second, map, two, 'join', 1, { name: 'Chị Mai', avatar: 4 });
  assert.notEqual(a.data.spawn.depth, b.data.spawn.depth);
  assert.equal(b.data.peers[0].depth, a.data.spawn.depth);
  assert.equal(b.data.peers[0].name, 'Bảo An');
  assert.equal(b.data.peers[0].avatar, 2);
  assert.equal((await presence).data.peers[0].name, 'Chị Mai');

  const chat = waitFrame(second, frame => frame.type === 'snapshot' && frame.data.messages.length === 1);
  await command(first, map, one, 'chat', 2, { text: 'Chào hồ' });
  assert.deepEqual((await chat).data.messages[0], { slot: 0, text: 'Chào hồ', name: 'Bảo An', avatar: 2 });

  const movement = waitFrame(second, frame => frame.type === 'snapshot' && frame.data.peers[0]?.state === 2);
  await command(first, map, one, 'poll', 3, { state: 2, bank: 155, depth: 36, cast: 42 });
  assert.deepEqual((await movement).data.peers[0], {
    slot: 0, state: 2, bank: 155, depth: 36, name: 'Bảo An', avatar: 2, cast: 42,
  });
  assert.equal((await command(first, map, one, 'poll', 4, { name: 'A', avatar: 99 })).status, 400);

  const departed = waitFrame(second, frame => frame.type === 'snapshot' && frame.data.peers.length === 0);
  first.close();
  await departed;
});

test('HTTP and sockets share room coordinates and a socket close cannot remove an HTTP takeover', async t => {
  const origin = 'https://fishing.example.test';
  const { port, close } = await startWebRoomServer(0, '127.0.0.1', [origin]);
  t.after(close);
  const socket = connect(port, origin);
  await once(socket, 'open');
  const socketId = 'a'.repeat(32);
  const httpId = 'b'.repeat(32);
  const map = 2;
  const url = 'http://127.0.0.1:' + port + '/api/room';
  const preflight = await fetch(url, {
    method: 'OPTIONS',
    headers: { Origin: origin, 'Access-Control-Request-Method': 'POST', 'Access-Control-Request-Headers': 'content-type' },
  });
  assert.equal(preflight.headers.get('Access-Control-Allow-Origin'), origin);

  async function httpRoom(op, id, details, room = map) {
    const result = await fetch(url, {
      method: 'POST',
      headers: { Origin: origin, 'Content-Type': 'application/json' },
      body: JSON.stringify({ op, map: room, id, ...details }),
    });
    assert.equal(result.status, 200);
    return result.json();
  }

  const socketJoin = await command(socket, map, socketId, 'join', 1, { name: 'Bảo An', avatar: 2 });
  const httpPeerArrived = waitFrame(socket, frame => frame.type === 'snapshot' && frame.data.peers.length === 1);
  const httpJoin = await httpRoom('join', httpId, { name: 'Chị Mai', avatar: 4 });
  assert.equal(httpJoin.peers[0].depth, socketJoin.data.spawn.depth);
  assert.equal((await httpPeerArrived).data.peers[0].depth, httpJoin.spawn.depth);
  assert.deepEqual((await httpRoom('join', 'c'.repeat(32), {}, 3)).peers, []);

  const position = { state: 3, bank: 105, depth: 600, cast: 24 };
  const takeover = await httpRoom('join', socketId, position);
  assert.equal(takeover.slot, socketJoin.data.slot);
  const socketClosed = once(socket, 'close');
  socket.close();
  await socketClosed;
  assert.equal((await httpRoom('poll', socketId)).slot, takeover.slot);
  const peers = (await httpRoom('poll', httpId)).peers;
  assert.equal(peers.length, 1);
  assert.deepEqual(peers[0], { slot: takeover.slot, ...position, name: 'Bảo An', avatar: 2 });
});

test('room socket requires matching or configured browser origin', async t => {
  const { port, close } = await startWebRoomServer(0, '127.0.0.1', ['https://fishing.example.test']);
  t.after(close);
  const denied = connect(port, 'https://elsewhere.example.test');
  await assert.rejects(once(denied, 'open'), /403/);
  const allowed = connect(port, 'https://fishing.example.test');
  await once(allowed, 'open');
  allowed.close();
});
