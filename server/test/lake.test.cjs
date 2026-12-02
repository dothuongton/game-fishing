const assert = require('node:assert/strict');
const { once } = require('node:events');
const { createConnection } = require('node:net');
const { createInterface } = require('node:readline');
const { test } = require('node:test');
const { setTimeout: delay } = require('node:timers/promises');
const { WebSocket } = require('ws');
const { startServer } = require('../dist/main.js');

const host = '127.0.0.1';

function mailbox(subscribe) {
  const messages = [];
  subscribe(text => messages.push(JSON.parse(text)));
  return {
    messages,
    async take(kind, predicate = () => true) {
      for (let attempt = 0; attempt < 200; attempt++) {
        const index = messages.findIndex(item => item.kind === kind && predicate(item));
        if (index >= 0) return messages.splice(index, 1)[0];
        await delay(5);
      }
      assert.fail('Missing message ' + kind);
    },
  };
}

async function openTcp(port, t) {
  const socket = createConnection({ host, port });
  t.after(() => socket.destroy());
  const lines = createInterface({ input: socket });
  const incoming = mailbox(callback => lines.on('line', callback));
  await once(socket, 'connect');
  return {
    ...incoming,
    send(message) {
      socket.write(JSON.stringify(message) + '\n');
    },
    socket,
  };
}

async function openWebSocket(port, t, path = '/lake') {
  const socket = new WebSocket(`ws://${host}:${port}${path}`);
  t.after(() => socket.terminate());
  const incoming = mailbox(callback => socket.on('message', data => callback(data.toString())));
  await once(socket, 'open');
  return {
    ...incoming,
    send(message) {
      socket.send(JSON.stringify(message));
    },
    socket,
  };
}

test('HTTP health and legacy Unity TCP/WS clients share the same room', async t => {
  const service = await startServer({ host, httpPort: 0, tcpPort: 0 });
  t.after(() => service.close());
  const response = await fetch(`http://${host}:${service.httpPort}/health`);
  assert.equal(response.status, 200);
  assert.equal(await response.text(), 'Van Can online\n');

  const tcp = await openTcp(service.tcpPort, t);
  tcp.socket.write('{"kind":"jo');
  tcp.socket.write('in","map":0}\r\n{"kind":"ping"}\n');
  assert.equal((await tcp.take('joined')).slot, 0);

  const online = await openWebSocket(service.httpPort, t);
  online.send({ kind: 'join', map: 0 });
  assert.equal((await online.take('joined')).slot, 1);
  await tcp.take('presence', event => event.peers.length === 2);

  const lobby = await openWebSocket(service.httpPort, t);
  lobby.send({ kind: 'join', map: -1 });
  assert.equal((await lobby.take('joined')).slot, 0);
  assert.equal((await lobby.take('presence')).peers.length, 1);

  tcp.send({ kind: 'state', slot: 1, state: 2, positioned: true, bank: 125, depth: -40 });
  const visible = await online.take('presence', event => event.peers[0].state === 2);
  assert.deepEqual(visible.peers[0], { slot: 0, state: 2, positioned: true, bank: 125, depth: -40 });

  online.send({ kind: 'chat', slot: 99, text: '  Chào   hồ! ' });
  assert.deepEqual(await tcp.take('chat'), { kind: 'chat', slot: 1, text: 'Chào hồ!' });
  await delay(30);
  assert.equal(lobby.messages.some(message => message.kind === 'chat'), false);
});

test('lake capacity, close notification and slot reuse work across transports', async t => {
  const service = await startServer({ host, httpPort: 0, tcpPort: 0 });
  t.after(() => service.close());
  const peers = [];
  for (let slot = 0; slot < 5; slot++) {
    const peer = await openWebSocket(service.httpPort, t);
    peer.send({ kind: 'join', map: 3 });
    assert.equal((await peer.take('joined')).slot, slot);
    peers.push(peer);
  }
  const overflow = await openTcp(service.tcpPort, t);
  overflow.send({ kind: 'join', map: 3 });
  assert.equal((await overflow.take('error')).text, 'Phòng đã đủ chỗ.');

  peers[2].socket.close();
  await peers[0].take('presence', event => event.peers.length === 4 &&
    event.peers.every(peer => peer.slot !== 2));
  const replacement = await openTcp(service.tcpPort, t);
  replacement.send({ kind: 'join', map: 3 });
  assert.equal((await replacement.take('joined')).slot, 2);
});

test('rejects wrong paths, oversized payloads and joins with invalid map values', async t => {
  const service = await startServer({ host, httpPort: 0, tcpPort: 0 });
  t.after(() => service.close());
  await assert.rejects(openWebSocket(service.httpPort, t, '/wrong'), /404/);

  const web = await openWebSocket(service.httpPort, t);
  const tooLarge = once(web.socket, 'close');
  web.socket.send('x'.repeat(2048));
  assert.equal((await tooLarge)[0], 1009);
  const tcp = await openTcp(service.tcpPort, t);
  const disconnected = once(tcp.socket, 'close');
  tcp.send({ kind: 'join', map: '0' });
  await disconnected;
  assert.equal(tcp.messages.length, 0);
});

test('expires idle slots and allows TCP to be disabled', async t => {
  const service = await startServer({ host, httpPort: 0, joinTimeoutMs: 60, idleTimeoutMs: 200 });
  t.after(() => service.close());
  assert.equal(service.tcpPort, undefined);

  const neverJoins = await openWebSocket(service.httpPort, t);
  await once(neverJoins.socket, 'close');
  const idle = await openWebSocket(service.httpPort, t);
  idle.send({ kind: 'join', map: -1 });
  assert.equal((await idle.take('joined')).slot, 0);
  await once(idle.socket, 'close');
  const later = await openWebSocket(service.httpPort, t);
  later.send({ kind: 'join', map: -1 });
  assert.equal((await later.take('joined')).slot, 0);
});
