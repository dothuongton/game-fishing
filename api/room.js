const { createWebRoomApp } = require('../server/dist/web-room.js');

let app;
module.exports = async function room(request, response) {
  app ??= createWebRoomApp().catch(error => {
    app = undefined;
    throw error;
  });
  const handler = await app;
  handler(request, response);
};
