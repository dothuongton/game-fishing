import 'reflect-metadata';
import { Controller, Get, Header, Module } from '@nestjs/common';
import { NestFactory } from '@nestjs/core';
import type { Server } from 'node:http';
import { LakeRooms } from './lake.rooms.js';
import { LakeTransport } from './lake.transport.js';
import { WebRoomsModule } from './web-room.js';

@Controller()
class HealthController {
  @Get('health')
  @Header('Content-Type', 'text/plain; charset=utf-8')
  health(): string {
    return 'Van Can online\n';
  }
}

@Module({ imports: [WebRoomsModule.register(false)], controllers: [HealthController], providers: [LakeRooms] })
class LakeModule {}

export interface ServerOptions {
  host: string;
  httpPort: number;
  tcpPort?: number;
  joinTimeoutMs?: number;
  idleTimeoutMs?: number;
}

export async function startServer(options: ServerOptions) {
  const app = await NestFactory.create(LakeModule, { logger: false, abortOnError: false });
  const transport = new LakeTransport(app.get(LakeRooms), {
    joinTimeoutMs: options.joinTimeoutMs ?? 8_000,
    idleTimeoutMs: options.idleTimeoutMs ?? 30_000,
  });
  const http = app.getHttpServer() as Server;
  transport.attachHttp(http);

  let closing: Promise<void> | undefined;
  const close = () => closing ??= transport.close().finally(() => app.close());

  try {
    await app.listen(options.httpPort, options.host);
    const address = http.address();
    if (!address || typeof address === 'string') throw new Error('HTTP address unavailable.');
    const tcpPort = options.tcpPort === undefined
      ? undefined
      : await transport.listenTcp(options.host, options.tcpPort);
    return { httpPort: address.port, tcpPort, close };
  } catch (error) {
    await close();
    throw error;
  }
}

function readPort(name: string, fallback: number): number {
  const raw = process.env[name];
  const port = raw === undefined ? fallback : Number(raw);
  if (!/^\d+$/.test(String(raw ?? fallback)) || !Number.isInteger(port) || port < 1 || port > 65_535) {
    throw new Error(name + ' must be an integer from 1 to 65535.');
  }
  return port;
}

async function main(): Promise<void> {
  const host = process.env.LAKE_HOST ?? '127.0.0.1';
  const server = await startServer({
    host,
    httpPort: readPort('LAKE_HTTP_PORT', 8766),
    tcpPort: process.env.LAKE_DISABLE_TCP === '1' ? undefined : readPort('LAKE_TCP_PORT', 8765),
  });

  console.log(`Lake HTTP/WebSocket on ${host}:${server.httpPort}; TCP ${server.tcpPort ?? 'disabled'}.`);
  const shutdown = () => {
    server.close().catch(error => {
      console.error(error);
      process.exitCode = 1;
    });
  };
  process.once('SIGTERM', shutdown);
  process.once('SIGINT', shutdown);
}

if (require.main === module) {
  main().catch(error => {
    console.error(error);
    process.exitCode = 1;
  });
}
