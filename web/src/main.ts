import { Game } from './game';
import { RoomClient } from './online';
import { Scene } from './scene';
import { mountGame } from './ui';
import './style.css';

const root = document.querySelector<HTMLElement>('#game');
const canvas = document.querySelector<HTMLCanvasElement>('#lake-scene');
if (!root || !canvas) throw new Error('Thiếu khung hiển thị game.');

const game = new Game();
const scene = new Scene(canvas);
const online = new RoomClient();
mountGame(root, game, scene, online);
window.addEventListener('pagehide', () => online.leave());

if (import.meta.env.PROD && 'serviceWorker' in navigator) {
  window.addEventListener('load', () => {
    void navigator.serviceWorker.register('/sw.js').catch(error => {
      console.warn('Không cài được bộ nhớ chơi ngoại tuyến.', error);
    });
  });
}
