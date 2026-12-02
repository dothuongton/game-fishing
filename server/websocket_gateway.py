"""WebSocket gateway for the lake server. Terminate TLS at the public proxy."""
import argparse
import asyncio
import http

from websockets.asyncio.server import serve
from websockets.exceptions import ConnectionClosed


async def relay(socket, lake_port):
    reader, writer = await asyncio.open_connection("127.0.0.1", lake_port)

    async def to_lake():
        async for message in socket:
            if not isinstance(message, str) or "\n" in message or "\r" in message:
                await socket.close(code=1003)
                break
            writer.write(message.encode("utf-8") + b"\n")
            await writer.drain()

    async def to_socket():
        while line := await reader.readline():
            await socket.send(line.rstrip(b"\n").decode("utf-8"))

    tasks = {asyncio.create_task(to_lake()), asyncio.create_task(to_socket())}
    try:
        await asyncio.wait(tasks, return_when=asyncio.FIRST_COMPLETED)
    finally:
        for task in tasks:
            task.cancel()
        await asyncio.gather(*tasks, return_exceptions=True)
        writer.close()
        await writer.wait_closed()


def route(connection, request):
    if request.path == "/health":
        return connection.respond(http.HTTPStatus.OK, "Van Can online\n")
    if request.path != "/lake":
        return connection.respond(http.HTTPStatus.NOT_FOUND, "Not found\n")


async def run(port, lake_port):
    async def handle(socket):
        try:
            await relay(socket, lake_port)
        except (ConnectionClosed, OSError):
            await socket.close(code=1011)

    async with serve(handle, "127.0.0.1", port, process_request=route, max_size=2047):
        await asyncio.get_running_loop().create_future()


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=8766)
    parser.add_argument("--lake-port", type=int, default=8765)
    args = parser.parse_args()
    asyncio.run(run(args.port, args.lake_port))
