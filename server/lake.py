"""Shared lake presence and room chat for the Unity client."""
import argparse
import asyncio
import json
import time

ROOM_CAPACITY = 5
rooms = [{} for _ in range(6)]
lobby = {}


def send(writer, **message):
    writer.write((json.dumps(message, ensure_ascii=False) + "\n").encode())


def broadcast(room, **message):
    for writer in room:
        if not writer.is_closing():
            if writer.transport.get_write_buffer_size() > 65536:
                writer.close()
            else:
                send(writer, **message)


def presence(room):
    broadcast(room, kind="presence", peers=list(room.values()))


async def connect(reader, writer):
    room = None
    slot = None
    last_chat = float("-inf")
    try:
        while True:
            line = await asyncio.wait_for(reader.readline(), timeout=30 if slot is not None else 8)
            if not line:
                break
            message = json.loads(line)
            if not isinstance(message, dict):
                break

            kind = message.get("kind")
            if slot is None:
                map_id = message.get("map")
                if kind != "join" or type(map_id) is not int or not -1 <= map_id < len(rooms):
                    break
                room = lobby if map_id == -1 else rooms[map_id]
                capacity = 40 if map_id == -1 else ROOM_CAPACITY
                occupied = {peer["slot"] for peer in room.values()}
                slot = next((index for index in range(capacity) if index not in occupied), None)
                if slot is None:
                    send(writer, kind="error", text="Phòng đã đủ chỗ.")
                    await writer.drain()
                    break
                room[writer] = {"slot": slot, "state": 0}
                send(writer, kind="joined", slot=slot)
                presence(room)
            elif kind == "chat" and isinstance(message.get("text"), str):
                now = time.monotonic()
                chat = " ".join(message["text"].split())[:160]
                if chat and now - last_chat >= 1:
                    last_chat = now
                    broadcast(room, kind="chat", slot=slot, text=chat)
            elif kind == "state":
                state = message.get("state")
                if room is not lobby and type(state) is int and 0 <= state <= 3:
                    peer = {"slot": slot, "state": state}
                    bank, depth = message.get("bank"), message.get("depth")
                    if (message.get("positioned") is True and type(bank) is int and 66 <= bank <= 195
                            and type(depth) is int and -450 <= depth <= 1000):
                        peer.update(positioned=True, bank=bank, depth=depth)
                    if peer != room[writer]:
                        room[writer] = peer
                        presence(room)
            await writer.drain()
    except (ValueError, OSError, asyncio.TimeoutError):
        pass
    finally:
        if room is not None and writer in room:
            del room[writer]
            presence(room)
        writer.close()
        try:
            await writer.wait_closed()
        except OSError:
            pass


async def run(host, port):
    server = await asyncio.start_server(connect, host, port, limit=2048)
    async with server:
        await server.serve_forever()


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=8765)
    args = parser.parse_args()
    asyncio.run(run(args.host, args.port))
