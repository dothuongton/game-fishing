const assert = require('node:assert/strict');
const { createServer } = require('node:http');
const { test } = require('node:test');

const { startServer } = require('../dist/main.js');

function member(index) {
  return index.toString(16).padStart(32, '0');
}

async function call(url, op, map, id, details) {
  const response = await fetch(url + '/api/room', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ op, map, id, ...details }),
  });
  return { status: response.status, body: await response.json() };
}

test('web rooms validate presence and chat and reuse a freed seat', async t => {
  const server = await startServer({ host: '127.0.0.1', httpPort: 0 });
  t.after(() => server.close());
  const url = 'http://127.0.0.1:' + server.httpPort;

  assert.equal((await call(url, 'join', 6, member(1))).status, 400);
  assert.equal((await call(url, 'join', 0, 'invalid')).status, 400);
  for (let index = 1; index <= 5; index++) {
    const result = await call(url, 'join', 0, member(index));
    assert.equal(result.status, 200);
    assert.equal(result.body.slot, index - 1);
  }
  assert.equal((await call(url, 'join', 0, member(6))).status, 409);
  assert.equal((await call(url, 'join', 1, member(6))).body.slot, 0);
  assert.equal((await call(url, 'poll', 0, member(1), { state: 2, bank: 300, depth: 0 })).status, 400);
  assert.equal((await call(url, 'poll', 0, member(1), { state: 2, bank: 125, depth: -40 })).status, 200);
  assert.equal((await call(url, 'chat', 0, member(1), { text: '  chào\n  cả nhà 🎣 ' })).status, 200);
  assert.equal((await call(url, 'chat', 0, member(1), { text: 'tin thứ hai' })).status, 429);

  const result = await call(url, 'poll', 0, member(2));
  assert.deepEqual(result.body.peers[0], { slot: 0, state: 2, bank: 125, depth: -40 });
  assert.deepEqual(result.body.messages, [{ slot: 0, text: 'chào cả nhà 🎣' }]);
  assert.deepEqual((await call(url, 'poll', 1, member(6))).body.messages, []);
  await call(url, 'leave', 0, member(1));
  assert.equal((await call(url, 'poll', 0, member(1))).status, 410);
  const replacement = await call(url, 'join', 0, member(6));
  assert.equal(replacement.body.slot, 0);
  assert.deepEqual(replacement.body.messages, []);
});

test('hosting adapters use shared Redis state and handle concurrent seats', async t => {
  const redisUrl = 'https://redis.example.test';
  const redisToken = 'test-token';
  process.env.UPSTASH_REDIS_REST_URL = redisUrl;
  process.env.UPSTASH_REDIS_REST_TOKEN = redisToken;
  t.after(() => {
    delete process.env.UPSTASH_REDIS_REST_URL;
    delete process.env.UPSTASH_REDIS_REST_TOKEN;
  });

  const stored = new Map();
  const originalFetch = global.fetch;
  t.mock.method(global, 'fetch', async (url, options) => {
    if (url !== redisUrl) return originalFetch(url, options);
    assert.equal(options.headers.Authorization, 'Bearer ' + redisToken);
    const args = JSON.parse(options.body);
    if (args[0] === 'GET') return Response.json({ result: stored.get(args[1]) ?? null });
    assert.equal(args[0], 'EVAL');
    const [, , , key, previous, next, expiry] = args;
    assert.equal(expiry, 90);
    if ((stored.get(key) ?? '') !== previous) return Response.json({ result: 0 });
    stored.set(key, next);
    return Response.json({ result: 1 });
  });

  const vercel = createServer(require('../../api/room.js'));
  t.after(() => vercel.close());
  await new Promise(resolve => vercel.listen(0, '127.0.0.1', resolve));
  const url = 'http://127.0.0.1:' + vercel.address().port;
  const { handler } = require('../../netlify/functions/room.js');

  async function netlify(op, id) {
    return handler({
      httpMethod: 'POST',
      path: '/.netlify/functions/room',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ op, id, map: 2 }),
    }, {});
  }

  const [first, second] = await Promise.all([
    call(url, 'join', 2, member(1)),
    netlify('join', member(2)),
  ]);
  assert.equal(first.status, 200);
  assert.equal(second.statusCode, 200);
  assert.deepEqual([first.body.slot, JSON.parse(second.body).slot].sort(), [0, 1]);
  assert.equal((await call(url, 'poll', 2, member(1))).body.peers.length, 1);
  await netlify('leave', member(2));
  assert.equal((await call(url, 'poll', 2, member(1))).body.peers.length, 0);
});
