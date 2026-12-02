import type { IncomingMessage, Server as HttpServer } from 'node:http';
import { createServer, type Server as TcpServer, type Socket } from 'node:net';
import type { Duplex } from 'node:stream';
import { WebSocket, WebSocketServer } from 'ws';
import { LakeRooms, type LakePeer } from './lake.rooms.js';

const MAX_PAYLOAD = 2_047;
const MAX_BACKLOG = 65_536;
const utf8 = new TextDecoder('utf-8', { fatal: true });

export class LakeTransport {
  private readonly ws = new WebSocketServer({
    noServer: true,
    maxPayload: MAX_PAYLOAD,
    perMessageDeflate: false,
  });
  private readonly tcpSockets = new Set<Socket>();
  private http?: HttpServer;
  private tcp?: TcpServer;

  constructor(
    private readonly rooms: LakeRooms,
    private readonly options: { joinTimeoutMs: number; idleTimeoutMs: number },
  ) {}

  private readonly upgrade = (request: IncomingMessage, socket: Duplex, head: Buffer) => {
      if (request.url !== '/lake') {
        socket.end('HTTP/1.1 404 Not Found\r\nConnection: close\r\nContent-Length: 0\r\n\r\n');
        return;
      }
      this.ws.handleUpgrade(request, socket, head, connection => this.handleWebSocket(connection));
    };

  attachHttp(server: HttpServer): void {
    this.http = server;
    server.on('upgrade', this.upgrade);
  }

  async listenTcp(host: string, port: number): Promise<number> {
    const tcp = createServer(socket => this.handleTcp(socket));
    this.tcp = tcp;
    await new Promise<void>((resolve, reject) => {
      tcp.once('error', reject);
      tcp.listen(port, host, () => {
        tcp.off('error', reject);
        resolve();
      });
    });
    const bound = tcp.address();
    if (!bound || typeof bound === 'string') throw new Error('TCP address unavailable.');
    return bound.port;
  }

  async close(): Promise<void> {
    this.http?.off('upgrade', this.upgrade);
    for (const socket of this.ws.clients) socket.terminate();
    for (const socket of this.tcpSockets) socket.destroy();
    const stopWebSocket = new Promise<void>(resolve => this.ws.close(() => resolve()));
    const tcp = this.tcp;
    const stopTcp = tcp?.listening
      ? new Promise<void>(resolve => tcp.close(() => resolve()))
      : Promise.resolve();
    await Promise.all([stopWebSocket, stopTcp]);
  }

  private handleWebSocket(socket: WebSocket): void {
    let closing = false;
    const peer: LakePeer = {
      send: message => {
        if (closing || socket.readyState !== WebSocket.OPEN || socket.bufferedAmount > MAX_BACKLOG) return false;
        socket.send(JSON.stringify(message), error => { if (error) socket.terminate(); });
        return true;
      },
      close: () => {
        closing = true;
        socket.close();
      },
    };
    const session = this.session(peer);
    socket.on('close', session.finish);
    socket.on('error', () => socket.terminate());
    socket.on('message', (data, isBinary) => {
      if (closing) return;
      if (isBinary) {
        closing = true;
        socket.close(1003);
        return;
      }
      const text = data.toString();
      if (text.includes('\n') || text.includes('\r')) {
        closing = true;
        socket.close(1003);
        return;
      }
      session.receive(text);
    });
  }

  private handleTcp(socket: Socket): void {
    this.tcpSockets.add(socket);
    socket.setNoDelay(true);
    let closing = false;
    let buffer: Buffer<ArrayBufferLike> = Buffer.alloc(0);
    const peer: LakePeer = {
      send: message => {
        if (closing || socket.destroyed || socket.writableLength > MAX_BACKLOG) return false;
        socket.write(JSON.stringify(message) + '\n');
        return true;
      },
      close: () => {
        closing = true;
        socket.end(() => socket.destroy());
      },
    };
    const session = this.session(peer);
    socket.on('error', () => socket.destroy());
    socket.on('close', () => {
      this.tcpSockets.delete(socket);
      session.finish();
    });
    socket.on('data', chunk => {
      let offset = 0;
      while (!closing && offset < chunk.length) {
        const newline = chunk.indexOf(10, offset);
        const end = newline === -1 ? chunk.length : newline;
        if (buffer.length + end - offset > MAX_PAYLOAD) {
          socket.destroy();
          return;
        }
        buffer = Buffer.concat([buffer, chunk.subarray(offset, end)]);
        if (newline === -1) return;
        let line: string;
        try {
          line = utf8.decode(buffer);
        } catch {
          socket.destroy();
          return;
        }
        buffer = Buffer.alloc(0);
        session.receive(line);
        offset = newline + 1;
      }
    });
  }

  private session(peer: LakePeer) {
    const timeout = () => {
      peer.close();
      this.rooms.disconnect(peer);
    };
    let clock = setTimeout(timeout, this.options.joinTimeoutMs);
    return {
      receive: (payload: string) => {
        this.rooms.receive(peer, payload);
        if (!this.rooms.joined(peer)) return;
        clearTimeout(clock);
        clock = setTimeout(timeout, this.options.idleTimeoutMs);
      },
      finish: () => {
        clearTimeout(clock);
        this.rooms.disconnect(peer);
      },
    };
  }
}
