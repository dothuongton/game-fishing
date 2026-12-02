const serverless = require('serverless-http');
const { createWebRoomApp } = require('../../server/dist/web-room.js');

let app;
async function createHandler() {
  const handler = await createWebRoomApp();
  return serverless((request, response) => {
    request.url = '/api/room';
    handler(request, response);
  });
}

exports.handler = async function room(event, context) {
  app ??= createHandler().catch(error => {
    app = undefined;
    throw error;
  });
  const handler = await app;
  return handler(event, context);
};
