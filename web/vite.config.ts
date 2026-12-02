import { defineConfig } from 'vite';

const api = 'http://127.0.0.1:' + (process.env.VAN_CAN_WEB_API_PORT ?? '8780');
const proxy = { '/api/room-live': { target: api, ws: true }, '/api': api };

export default defineConfig({
  server: { proxy },
  preview: { proxy },
});
