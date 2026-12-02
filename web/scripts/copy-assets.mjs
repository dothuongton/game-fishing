import { copyFileSync, mkdirSync } from 'node:fs';

const source = new URL('../../Assets/Fishing/Resources/', import.meta.url);
const output = new URL('../public/assets/', import.meta.url);
mkdirSync(output, { recursive: true });
copyFileSync(new URL('LobbyHud.png', source), new URL('lobby-hud.png', output));
copyFileSync(new URL('LobbyMusic.mp3', source), new URL('lobby-music.mp3', output));
