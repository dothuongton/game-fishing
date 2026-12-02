import { createHash } from 'node:crypto';
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const dist = new URL('../dist/', import.meta.url);
const files = readdirSync(dist, { recursive: true, withFileTypes: true })
  .filter(entry => entry.isFile() && entry.name !== 'sw.js' && !entry.name.endsWith('.map'))
  .map(entry => '/' + relative(fileURLToPath(dist), join(entry.parentPath, entry.name))
    .split(sep).map(encodeURIComponent).join('/'))
  .sort();
const hash = createHash('sha256');
for (const file of files) hash.update(file).update(readFileSync(new URL(file.slice(1), dist)));

writeFileSync(new URL('sw.js', dist), `const CACHE = 'van-can-${hash.digest('hex').slice(0, 16)}';
const FILES = ${JSON.stringify(files)};
self.addEventListener('install', event => {
  event.waitUntil(caches.open(CACHE).then(cache => cache.addAll(FILES)).then(() => self.skipWaiting()));
});
self.addEventListener('activate', event => {
  event.waitUntil(caches.keys().then(keys => Promise.all(keys
    .filter(key => key.startsWith('van-can-') && key !== CACHE)
    .map(key => caches.delete(key)))).then(() => self.clients.claim()));
});

async function cachedAsset(request, pathname) {
  const cache = await caches.open(CACHE);
  const cached = await cache.match(pathname);
  if (!cached) return fetch(request);
  const range = request.headers.get('range');
  if (!range || !pathname.endsWith('.mp3')) return cached;
  const match = /^bytes=(\\d*)-(\\d*)$/.exec(range);
  if (!match || (!match[1] && !match[2])) return fetch(request);
  const blob = await cached.blob();
  const start = match[1] ? Number(match[1]) : Math.max(0, blob.size - Number(match[2]));
  const end = match[1] && match[2] ? Math.min(Number(match[2]), blob.size - 1) : blob.size - 1;
  if (start >= blob.size || start > end) {
    return new Response(null, { status: 416, headers: { 'Content-Range': 'bytes */' + blob.size } });
  }
  const body = blob.slice(start, end + 1);
  return new Response(body, { status: 206, headers: {
    'Content-Type': cached.headers.get('Content-Type') || 'audio/mpeg',
    'Content-Length': String(body.size),
    'Content-Range': 'bytes ' + start + '-' + end + '/' + blob.size,
    'Accept-Ranges': 'bytes',
  } });
}

self.addEventListener('fetch', event => {
  const url = new URL(event.request.url);
  if (event.request.method !== 'GET' || url.origin !== location.origin || url.pathname.startsWith('/api/')) return;
  if (event.request.mode === 'navigate') {
    event.respondWith(fetch(event.request).catch(async () => {
      const cache = await caches.open(CACHE);
      return await cache.match('/index.html') || Response.error();
    }));
  } else if (FILES.includes(url.pathname)) {
    event.respondWith(cachedAsset(event.request, url.pathname));
  }
});
`);
