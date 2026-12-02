import { Game, maps, fish, rods, skills, supportKits, levelThreshold as levelXp, levelForXp as levelAtXp, isPerfectCast } from './game';

type WorldContext = { kind: 'lobby' | 'lake'; map: number };
type Peer = { slot: number; state: number; bank?: number; depth?: number; name?: string; avatar?: number; cast?: number };
type Scene = {
  setView(view: 'lobby' | 'lake', map: number): void;
  update(delta: number, state: { distance: number | null; phase: string; hold: boolean; reducedMotion: boolean; bank?: number; depth?: number; peers?: Peer[] }): void;
};
type Online = {
  join(map: number): Promise<void>;
  leave(): void;
  chat(text: string): Promise<void>;
  position(state: number, bank: number, depth: number, cast?: number): void;
  identity?(name: string, avatar: number): void;
  snapshot(): { connected: boolean; error: string; peers: Peer[]; messages: { slot: number; text: string; name?: string; avatar?: number }[]; mode?: 'realtime' | 'http'; spawn?: { bank: number; depth: number } };
};
type View = 'lobby' | 'maps' | 'prepare' | 'fishing' | 'result' | 'character' | 'rods' | 'shop' | 'inventory' | 'fish' | 'wallet' | 'settings' | 'checkin' | 'abilities';
type ShopSection = 'rods' | 'character' | 'skills' | 'support';
type Preferences = { music: boolean; sound: boolean; vibration: boolean; reducedMotion: boolean };
type Sale = { index: number; quantity: number };
type Identity = { name: string; avatar: number };
type IconName = 'back' | 'right' | 'wave' | 'fish' | 'gear' | 'lock' | 'coin' | 'calendar' | 'room' | 'bolt' | 'bag' | 'menu'
  | 'rod' | 'reel' | 'hook' | 'knot';

const iconPaths: Record<IconName, string> = {
  back: '<path d="M15 18l-6-6 6-6"/>',
  right: '<path d="m9 18 6-6-6-6"/>',
  wave: '<path d="M3 8c3 0 3-3 6-3s3 3 6 3 3-3 6-3M3 13c3 0 3-3 6-3s3 3 6 3 3-3 6-3M3 18c3 0 3-3 6-3s3 3 6 3 3-3 6-3"/>',
  fish: '<path d="M5 12c4-5 9-6 14 0-5 6-10 5-14 0Zm0 0L2 8v8l3-4Zm9 0h.01"/>',
  gear: '<path d="M9 3h6l.7 2.5 2 .9L20 6l3 5-1.8 1.7v2.1L23 16l-3 5-2.3-.5-2 .9L15 24H9l-.7-2.6-2-.9L4 21l-3-5 1.8-1.2v-2.1L1 11l3-5 2.3.4 2-.9L9 3Z" transform="translate(1 0) scale(.9)"/><circle cx="12" cy="12" r="3"/>',
  lock: '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V8a4 4 0 0 1 8 0v3m-4 4v2"/>',
  coin: '<circle cx="12" cy="12" r="8"/><path d="M14.6 8.5c-1.4-.9-4.9-.7-4.9 1.3 0 2.1 4.8 1.3 4.8 3.7 0 2.1-3.5 2.4-5.3 1.3M12 7v10"/>',
  calendar: '<rect x="4" y="6" width="16" height="15" rx="2"/><path d="M8 3v5m8-5v5M4 11h16m-11 5 2 2 4-4"/>',
  room: '<path d="M20 10.5a7.5 7.5 0 0 1-7.7 7.5L5 21l1.3-4.2A7.5 7.5 0 1 1 20 10.5Z"/><path d="M8 11h.01M12 11h.01M16 11h.01"/>',
  bolt: '<path d="M13 2 4 14h7l-1 8 10-12h-7l1-8Z"/>',
  bag: '<path d="M5 9h14l2 11H3L5 9Zm4 0V7a3 3 0 0 1 6 0v2"/>',
  menu: '<path d="M5 6h14M5 12h14M5 18h14"/>',
  rod: '<path d="m3 21 5-5C11 9 15 5 20 3M20 3v10m-1.6 2.6a1.6 1.6 0 1 0 3.2 0c0-.9-.6-1.6-1.6-2.6-1 1-1.6 1.7-1.6 2.6ZM5 17l2 2"/>',
  reel: '<circle cx="10" cy="12" r="6"/><path d="M14.8 8h3.7l2-2m-3 2v8l3 2M7 15l6-6M10 9h3v3"/><path d="M3 12H2m8 6v3"/>',
  hook: '<path d="M12 2v12a5 5 0 1 1-10 0v-1l3-3v3M16 5l3-2m-2 6 5-.7M15 3l1-1"/>',
  knot: '<path d="M4 19 20 5M7 8c-4 0-4 6 0 6 4 0 6-6 10-6 4 0 4 6 0 6-4 0-6-6-10-6Z"/>',
};

function icon(name: IconName): string {
  return `<svg class="icon" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round">${iconPaths[name]}</svg>`;
}

const format = new Intl.NumberFormat('vi-VN');
const number = (value: number) => format.format(Math.round(value || 0));
const escapeHtml = (value: unknown) => String(value ?? '').replace(/[&<>"']/g, match =>
  ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[match] ?? match));
const clamp = (value: number, min: number, max: number) => Math.max(min, Math.min(max, value));
const energyPerCast = 6;
const maxEnergy = 102;
const weightLabels = ['Tất cả', 'Dưới 50 kg', '50–499 kg', '500–4.999 kg', '5.000–49.999 kg', 'Từ 50.000 kg'];

function weightBand(kg: number): number {
  if (kg < 50) return 1;
  if (kg < 500) return 2;
  if (kg < 5000) return 3;
  if (kg < 50000) return 4;
  return 5;
}

const terrain = ['pond', 'river', 'coast', 'dam', 'autumn', 'sunrise'];
const skillIcons: IconName[] = ['bolt', 'fish', 'wave', 'knot', 'reel'];
const shopSections: { id: ShopSection; name: string; glyph: IconName }[] = [
  { id: 'rods', name: 'Cần câu', glyph: 'rod' },
  { id: 'character', name: 'Nhân vật', glyph: 'gear' },
  { id: 'skills', name: 'Kỹ năng', glyph: 'bolt' },
  { id: 'support', name: 'Bổ trợ', glyph: 'bag' },
];
const avatarNames = ['Nón lá', 'Khăn rằn', 'Mũ lưỡi trai', 'Nón rộng vành', 'Tóc búi', 'Tóc ngắn'];
const identityKey = 'van-can.identity.v1';
const movementKeys = new Set(['a', 'd', 'w', 's', 'arrowleft', 'arrowright', 'arrowup', 'arrowdown']);

function normalizeName(value: string): string {
  return value.normalize('NFC').trim().replace(/\s+/g, ' ');
}

function allowedName(value: string): boolean {
  const length = Array.from(value).length;
  return length >= 3 && length <= 24 && /^[\p{L}\p{N}][\p{L}\p{M}\p{N} ._'-]*$/u.test(value);
}

function avatarIndex(value: unknown): number {
  return typeof value === 'number' && Number.isInteger(value) && value >= 0 && value < avatarNames.length ? value : 0;
}

function avatarArt(value: unknown): string {
  return `<span class="avatar avatar-${avatarIndex(value)}" aria-hidden="true"><i class="avatar-shirt"></i><i class="avatar-neck"></i><i class="avatar-face"></i><i class="avatar-hair"></i><i class="avatar-hat"></i></span>`;
}

function storedIdentity(): Identity | null {
  try {
    const saved: unknown = JSON.parse(localStorage.getItem(identityKey) || 'null');
    if (typeof saved !== 'object' || saved === null || !('name' in saved) || typeof saved.name !== 'string') return null;
    const name = normalizeName(saved.name);
    return allowedName(name) ? { name, avatar: avatarIndex('avatar' in saved ? saved.avatar : undefined) } : null;
  } catch { return null; }
}
const defaultPreferences: Preferences = { music: true, sound: true, vibration: true, reducedMotion: false };

function button(action: string, text: string, className = 'button', disabled = false): string {
  return `<button type="button" class="${className}" data-action="${action}"${disabled ? ' disabled' : ''}>${text}</button>`;
}

function graphicFish(index: number, known = true): string {
  return `<span class="fish-graphic ${known ? `fish-color-${index % 6} fish-shape-${index % 4}` : 'unknown-fish'}" aria-hidden="true"><i class="fish-fin"></i><i class="fish-tail"></i><i class="fish-body"><i class="fish-gill"></i><i class="fish-eye"></i></i><i class="fish-side-fin"></i></span>`;
}

function progress(value: number, max: number, label: string, kind = ''): string {
  return `<span class="progress ${kind}" role="progressbar" aria-label="${label}" aria-valuemin="0" aria-valuemax="${max}" aria-valuenow="${clamp(value, 0, max)}"><i style="width:${clamp(value / max * 100, 0, 100)}%"></i></span>`;
}

export function mountGame(root: HTMLElement, game: Game, scene: Scene, online: Online): void {
  let view: View = 'lobby';
  let walletBack: View = 'lobby';
  let settingsBack: View = 'lobby';
  let rodsBack: View = 'lobby';
  let abilitiesBack: View = 'character';
  let abilityTab: 'skills' | 'support' = 'skills';
  let shopSection: ShopSection = 'rods';
  let identity = storedIdentity();
  let identityEditing = false;
  let identityDraft = identity?.name ?? '';
  let avatarDraft = identity?.avatar ?? 0;
  let identityError = '';
  let stickPointer: number | null = null;
  let stickX = 0;
  let stickY = 0;
  let stickTurned = false;
  const pressedMovement = new Set<string>();
  let map = game.round?.map ?? 0;
  let far = false;
  let bank = 95;
  let depth = 100;
  let hold = false;
  let pointerId: number | null = null;
  let aimingAt: number | null = null;
  let paused = false;
  let sale: Sale | null = null;
  let confirmType: 'leave' | 'upgrade' | 'rod' | null = null;
  let unityImport: { raw: string; preview: ReturnType<Game['previewUnityProfile']> } | null = null;
  let importError = '';
  let importReading = false;
  let importReadId = 0;
  let selectedRod = game.profile.rodIndex;
  let rodTab = Boolean(rods[selectedRod]?.collectible);
  let weight = 0;
  let collection = false;
  let selectedFish = 0;
  let inventoryScroll = 0;
  let toastTimer = 0;
  let toastMessage = '';
  let roomOpen = false;
  let roomBusy = false;
  let roomMap: number | null = null;
  let roomState = '';
  let roomRequest = 0;
  let roomFailure = '';
  let world: WorldContext = { kind: 'lobby', map: 0 };
  let haveWorld = false;
  let seenPhase = game.round?.phase;
  let lastEnergyCheck = 0;
  let lastHudUpdate = 0;
  let lastRoomRefresh = 0;
  let lastPositionSync = 0;
  let preferences = { ...defaultPreferences };

  try {
    preferences = { ...defaultPreferences, ...JSON.parse(localStorage.getItem('van-can.preferences') || '{}') };
  } catch { /* Preferences may be unavailable in a private session. */ }

  if (identity) online.identity?.(identity.name, identity.avatar);

  const music = new Audio();
  music.preload = 'none';
  music.src = '/assets/lobby-music.mp3';
  music.loop = true;
  music.volume = 0.27;
  let interacted = false;
  let soundContext: AudioContext | null = null;
  let lastFrame = performance.now();

  const amount = () => game.profile.inventory.reduce((sum, count) => sum + count, 0);
  const energyLeft = () => game.profile.energy;
  const knownFish = (index: number) => Boolean(game.profile.seenFish[index] || game.profile.inventory[index]);
  const active = () => Boolean(game.round && !['won', 'lost'].includes(game.round.phase));
  const saleValue = () => !sale ? 0 : sale.index === -1
    ? fish.reduce((sum, item, index) => sum + item.price * game.profile.inventory[index], 0)
    : fish[sale.index].price * sale.quantity;

  const updateMusic = () => {
    if (interacted && preferences.music && !document.hidden) void music.play().catch(() => undefined);
    else music.pause();
  };

  const playSound = (high = false) => {
    if (!interacted || !preferences.sound || typeof AudioContext === 'undefined') return;
    try {
      soundContext ??= new AudioContext();
      if (soundContext.state === 'suspended') void soundContext.resume().catch(() => undefined);
      const oscillator = soundContext.createOscillator();
      const gain = soundContext.createGain();
      const start = soundContext.currentTime;
      oscillator.type = 'sine';
      oscillator.frequency.setValueAtTime(high ? 660 : 420, start);
      oscillator.frequency.exponentialRampToValueAtTime(high ? 940 : 560, start + .095);
      gain.gain.setValueAtTime(.045, start);
      gain.gain.exponentialRampToValueAtTime(.0001, start + .14);
      oscillator.connect(gain).connect(soundContext.destination);
      oscillator.start(start);
      oscillator.stop(start + .15);
    } catch { /* The UI remains usable when audio initialization is unavailable. */ }
  };

  const vibrate = (pattern: number | number[]) => {
    if (!preferences.vibration || preferences.reducedMotion || document.hidden || typeof navigator.vibrate !== 'function') return;
    navigator.vibrate(pattern);
  };

  const notice = (text: string) => {
    toastMessage = text;
    toastTimer = performance.now() + 3200;
    const output = root.querySelector<HTMLElement>('.toast');
    if (output) {
      output.hidden = false;
      output.textContent = text;
    }
  };

  const go = (next: View) => {
    rememberInventoryScroll();
    view = next;
    hold = false;
    pointerId = null;
    resetJoystick();
    pressedMovement.clear();
    const target: WorldContext = ['prepare', 'fishing', 'result'].includes(next)
      ? { kind: 'lake', map }
      : next === 'lobby' || next === 'maps' ? { kind: 'lobby', map: 0 } : world;
    if (!haveWorld || world.kind !== target.kind || world.map !== target.map) {
      const expected = target.kind === 'lake' ? target.map : -1;
      if (roomMap !== null && roomMap !== expected) exitRoom();
      roomOpen = false;
      scene.setView(target.kind, target.map);
      world = target;
      haveWorld = true;
    }
    if (next === 'maps') roomOpen = false;
    render();
  };

  function rememberInventoryScroll(): void {
    const grid = root.querySelector<HTMLElement>('.inventory-grid');
    if (grid) inventoryScroll = grid.scrollTop;
  }

  function titleFor(): string {
    switch (view) {
      case 'maps': return 'Chọn điểm câu';
      case 'prepare':
      case 'fishing': return maps[map].name;
      case 'result': return 'Kết quả lượt câu';
      case 'character': return 'Nhân vật';
      case 'rods': return 'Cần câu';
      case 'shop': return 'Cửa hàng';
      case 'inventory': return 'Kho cá';
      case 'fish': return 'Chi tiết cá';
      case 'wallet': return 'Ví xu';
      case 'settings': return 'Cài đặt';
      case 'abilities': return 'Kỹ năng và bổ trợ';
      case 'checkin': return 'Điểm danh';
      default: return 'Câu Cá Vạn Cân';
    }
  }

  function header(): string {
    const back = view !== 'lobby';
    const roundBusy = view === 'fishing' && active();
    return `<header class="topbar">
      <div class="topbar-title">
        ${back ? button('back', `${icon('back')}<span>Quay lại</span>`, 'button back-button') : '<span class="brand-mark" aria-hidden="true"><span></span></span>'}
        <h1 tabindex="-1">${escapeHtml(titleFor())}</h1>
      </div>
      <div class="topbar-tools">
        <span class="pill energy" title="Thể lực hồi theo thời gian">${icon('bolt')}<span data-ui="energy">${energyLeft()}/${maxEnergy}</span></span>
        ${button('wallet', `${icon('coin')}<span data-ui="coins">${number(game.profile.coins)} xu</span>`, 'button pill wallet-button', roundBusy)}
        ${button('room', `${icon('room')}<span class="sr-only">Hồ trực tuyến</span><i class="room-indicator" data-ui="room-dot"></i>`, 'button pill icon-button room-trigger')}
        ${button('settings', `${icon('gear')}<span class="sr-only">Cài đặt</span>`, 'button pill icon-button settings-trigger', roundBusy)}
      </div>
    </header>`;
  }

  function lobby(): string {
    const route = (name: View, title: string, subtitle: string, art: number) =>
      button(name, `<span class="atlas atlas-${art}" aria-hidden="true"></span><span><strong>${title}</strong><small>${subtitle}</small></span>${icon('right')}`, 'lobby-route');

    const resume = game.round ? button('resume', active() ? 'Tiếp tục lượt' : 'Xem kết quả', 'button primary') : '';
    const needed = levelXp(game.level + 1) - levelXp(game.level);
    const levelProgress = Math.max(0, game.profile.xp - levelXp(game.level));
    return `<section class="lobby-content" aria-label="Sảnh">
      <div class="lobby-sidebar">
        <div class="profile-card art-panel">
          ${identity ? `<div class="profile-identity">${avatarArt(identity.avatar)}<strong>${escapeHtml(identity.name)}</strong></div>` : ''}
          <div class="profile-level"><strong>Cấp ${game.level}</strong><span>${game.level >= 30 ? 'Tối đa' : `${number(levelProgress)} / ${number(needed)} XP`}</span></div>
          ${progress(levelProgress, Math.max(needed, 1), 'Tiến độ cấp')}
          <div class="profile-stat"><span>Tổng khối lượng cá</span><strong>${number(game.profile.totalKg)} kg</strong></div>
        </div>
        <nav class="lobby-menu" aria-label="Điều hướng trong sảnh">
          ${route('character', 'Nhân vật', `Cấp nhân vật ${game.profile.characterLevel}`, 0)}
          ${route('shop', 'Cửa hàng', 'Cần câu, kỹ năng và bổ trợ', 1)}
          ${route('inventory', 'Kho cá', `${number(amount())} con trong kho`, 2)}
        </nav>
      </div>
      <div class="lobby-dock">
        ${button('checkin', `${icon('calendar')}<span>Điểm danh</span>`, 'button secondary')}
        <div class="lobby-journey">${resume}${button('maps', `<span class="atlas atlas-3" aria-hidden="true"></span><span>Đi câu cá</span>${icon('right')}`, 'button primary go-fishing')}</div>
      </div>
    </section>`;
  }

  function mapCard(index: number): string {
    const point = maps[index];
    const locked = game.level < point.level;
    return `<button type="button" class="map-card ${locked ? 'locked' : ''}" data-action="map:${index}" aria-label="${escapeHtml(point.name)}, ${locked ? `mở ở cấp ${point.level}` : 'đã mở'}">
      <span class="terrain-art terrain-${terrain[index]}">
        <i class="terrain-sun"></i><i class="terrain-hill"></i><i class="terrain-bank"></i><i class="terrain-water"></i>
        ${locked ? `<span class="terrain-lock">${icon('lock')} Cấp ${point.level}</span>` : '<span class="terrain-open">Đã mở</span>'}
      </span>
      <span class="map-card-content"><span><strong>${escapeHtml(point.name)}</strong><small>${escapeHtml(point.description)}</small></span>${icon('right')}</span>
    </button>`;
  }

  function mapScreen(): string {
    const unlocked = maps.filter(point => game.level >= point.level).length;
    return `<section class="screen-panel wide">
      <div class="section-head"><h2>Điểm câu</h2><p>Cấp ${game.level} · Đã mở ${unlocked}/${maps.length} điểm</p></div>
      <div class="map-grid">${maps.map((_point, index) => mapCard(index)).join('')}</div>
    </section>`;
  }

  function prepareScreen(): string {
    const point = maps[map];
    const rod = rods[game.profile.rodIndex];
    const locked = game.level < point.level;
    const canFar = rod.range >= point.farRange;
    const enough = energyLeft() >= energyPerCast;
    const previousRound = game.round;
    const differentRound = previousRound && previousRound.map !== map;
    const sharedHere = roomMap === map && online.snapshot().connected;
    return `<section class="world-panel prepare-panel art-panel">
      <div class="section-head"><h2>${locked ? `Mở ở cấp ${point.level}` : 'Chuẩn bị câu'} </h2>${locked ? `<p>${icon('lock')} Bạn đang cấp ${game.level}</p>` : ''}</div>
      <p class="world-description">${escapeHtml(point.description)}</p>
      ${locked ? button('maps', 'Xem điểm khác', 'button secondary') : `
        <div class="key-values"><div><span>Cần đang dùng</span><strong>${escapeHtml(rod.name)}</strong></div><div><span>Mỗi lượt thả</span><strong>${energyPerCast} thể lực</strong></div></div>
        <div class="prepare-range" aria-label="Vị trí thả">
          ${button('near', 'Tầm gần', `button ${far ? 'secondary' : 'selected'}`)}
          ${button('far', 'Tầm xa', `button ${far ? 'selected' : 'secondary'}`, !canFar)}
        </div>
        ${canFar ? '' : `<p class="quiet">Tầm xa yêu cầu cần có tầm ném ${point.farRange}.</p>`}
        <div class="prepare-actions">
          ${button('rods', 'Đổi cần', 'button secondary')}
          ${button('enter', previousRound ? (active() ? 'Tiếp tục lượt' : 'Xem kết quả') : enough ? 'Vào câu một mình' : 'Thiếu thể lực', 'button secondary', !enough && !previousRound)}
          ${button('enter-shared', `${icon('room')}<span data-ui="prepare-shared-label">${sharedHere ? 'Tiếp tục ở hồ chung' : 'Vào hồ cùng nhau'}</span>`, 'button primary shared-entry', Boolean(differentRound) || roomBusy)}
        </div>
        ${differentRound ? `<p class="quiet">Bạn có lượt ở ${escapeHtml(maps[previousRound.map].name)}. Hoàn tất hoặc xem lại lượt đó trước khi vào hồ mới.</p>` : ''}`}
    </section>`;
  }

  function lakeIdentity(): string {
    if (!identity || !['prepare', 'fishing', 'result'].includes(view)) return '';
    return `<div class="lake-identity"><div class="lake-player">${avatarArt(identity.avatar)}<strong>${escapeHtml(identity.name)}</strong></div>
      <button type="button" class="lake-room-badge" data-action="room" data-ui="lake-room-badge" hidden>${icon('room')}<span data-ui="lake-room-label"></span></button></div>`;
  }

  function joystick(): string {
    const round = game.round;
    const fighting = round?.phase === 'fight';
    const inactive = Boolean(round && !fighting);
    return `<div class="joystick-area"><div class="joystick${fighting ? ' joystick-fight' : ''}" data-joystick tabindex="${inactive ? -1 : 0}" aria-disabled="${inactive}" aria-label="Cần điều hướng. Dùng phím WASD hoặc phím mũi tên." aria-describedby="joystick-help">
      <i class="joy-chevron joy-up">↑</i><i class="joy-chevron joy-left">←</i><i class="joy-chevron joy-right">→</i><i class="joy-chevron joy-down">↓</i><span class="joystick-knob" data-ui="joystick-knob"></span>
    </div><span id="joystick-help">${fighting ? 'Đổi hướng' : inactive ? 'Đang neo' : 'Di chuyển'}</span></div>`;
  }

  function skillControls(): string {
    const round = game.round;
    const fighting = round?.phase === 'fight';
    const support = game.supportInfo(round?.supportIndex ?? game.profile.supportIndex);
    return `${skills.map(({name}, index) => {
        const info = game.skillInfo(index);
        const unlocked = round ? (round.skillLevels[index] ?? 0) > 0 : info.unlocked;
        const used = Boolean(round?.skillUses[index]);
        const ready = Boolean(fighting && unlocked && !used);
        const state = !unlocked ? `Mở cấp nhân vật ${info.unlockLevel}` : used ? 'Đã dùng' : ready ? 'Sẵn sàng' : `Cấp ${round?.skillLevels[index] ?? info.level}`;
        return `<button type="button" class="fishing-control skill-orb skill-orb-${index}" data-action="skill:${index}" data-state="${!unlocked ? 'locked' : used ? 'used' : ready ? 'ready' : 'idle'}" title="${escapeHtml(info.description)}"${ready ? '' : ' disabled'}>
          ${icon(unlocked ? skillIcons[index] ?? 'bolt' : 'lock')}
          <span class="control-mark" aria-hidden="true">${!unlocked ? info.unlockLevel : index + 1}</span>
          <span class="control-caption">${name}</span><small class="sr-only" data-ui="skill-state-${index}">${state}</small>
        </button>`;
      }).join('')}
      <button type="button" class="fishing-control support-orb" data-action="abilities" title="${escapeHtml(support.effect)}"${active() ? ' disabled' : ''}>
        ${icon('bag')}<span class="control-caption">Bổ trợ</span><span class="sr-only">${escapeHtml(support.name)} · Cấp ${round?.supportLevel ?? support.level}</span>
      </button>`;
  }

  function fishingControl(action: string, label: string, glyph: IconName, className: string, help: string, disabled = false): string {
    return `<button type="button" class="fishing-control ${className}" data-action="${action}" title="${help}"${disabled ? ' disabled' : ''}>
      ${icon(glyph)}<span class="control-caption">${label}</span><span class="sr-only">${help}</span>
    </button>`;
  }

  function fishingScreen(): string {
    const round = game.round;
    const phase = round?.phase ?? 'ready';
    const ready = phase === 'ready';
    const aiming = ready && aimingAt !== null;
    const striking = phase === 'strike';
    const fighting = phase === 'fight';
    const canRetrieve = phase === 'waiting' || striking;
    const text = ready ? (aiming ? 'Canh lực ném' : 'Chuẩn bị quăng cần') : striking ? 'Cá cắn câu!' : fighting ? 'Giữ để kéo, nhả khi dây căng' : 'Đợi cá cắn';
    const help = ready ? (aiming ? 'Nhấn Quăng cần khi vạch đi qua vùng sáng.' : `${far ? 'Tầm xa' : 'Tầm gần'} · ${energyPerCast} thể lực mỗi lần quăng`)
      : striking ? 'Giật cần ngay khi phao chìm.' : fighting ? '' : 'Thu cần sớm sẽ kết thúc lượt.';
    const meter = (key: string, label: string) => `<div class="fight-stat"><span>${label}</span><strong data-ui="${key}">0</strong><span class="progress" data-progress="${key}" aria-hidden="true"><i></i></span></div>`;

    return `<section class="fish-dock" aria-label="Điều khiển câu cá" data-phase="${aiming ? 'aiming' : phase}">
      ${joystick()}
      <div class="fishing-status ${striking ? 'fishing-status-strike' : ''}">
        <div class="fishing-status-heading"><div><h2${fighting ? ' data-ui="guide"' : ''}>${text}</h2>${help ? `<p>${help}</p>` : ''}</div>
          ${fighting ? '<strong class="fight-timer" data-ui="timer">40 giây</strong>' : ''}
        </div>
        ${aiming ? '<div class="timing-meter" aria-label="Lực ném"><i data-ui="timing"></i></div>' : ''}
        ${fighting ? `<div class="fight-stats">${meter('tension', 'Độ căng')}${meter('health', 'Sức cá')}${meter('distance', 'Khoảng cách')}</div>` : ''}
      </div>
      <div class="casting-actions" role="group" aria-label="Nút câu cá và kỹ năng">
        ${ready
          ? fishingControl(aiming ? 'cast' : 'aim', 'Quăng cần', 'rod', 'rod-control cast-control',
            aiming ? 'Chốt lực ném' : 'Canh lực ném', !aiming && !game.canCast(map, far))
          : fishingControl(fighting ? 'hold' : 'retrieve', 'Thu cần', 'reel', 'rod-control reel-control',
            fighting ? 'Giữ để kéo, nhả để giảm căng' : 'Kết thúc lượt', !fighting && !canRetrieve)}
        ${striking ? fishingControl('strike', 'Giật cần', 'hook', 'strike-control', 'Móc cá khi phao chìm') : ''}
        ${skillControls()}
      </div>
    </section>`;
  }

  function resultScreen(): string {
    const round = game.round;
    if (!round) return '<section class="world-panel art-panel"><h2>Chưa có kết quả</h2></section>';
    const caught = fish[round.fishIndex];
    const won = round.phase === 'won';
    const newlyUnlocked = won ? maps.filter(item => item.level > levelAtXp(game.profile.xp - round.xpGained) && item.level <= game.level) : [];
    return `<section class="world-panel result-panel art-panel">
      ${won ? graphicFish(round.fishIndex) : `<span class="result-symbol">${icon('wave')}</span>`}
      <div class="result-copy">
        <p class="result-kicker">${won ? 'Bắt thành công' : 'Lượt câu kết thúc'}</p>
        <h2>${won ? escapeHtml(caught.name) : 'Chưa bắt được cá'}</h2>
        <p>${won ? `${number(caught.kg)} kg · +${number(round.xpGained)} XP · Đã vào kho` : escapeHtml(round.reason || 'Hãy thử một lượt mới.')}</p>
        ${newlyUnlocked.length ? `<p class="unlocked">Đã mở ${newlyUnlocked.map(item => escapeHtml(item.name)).join(', ')}</p>` : ''}
      </div>
      <div class="result-actions">${button('lobby', 'Về sảnh', 'button secondary')}${button('maps', 'Đổi điểm', 'button secondary')}${button('again', 'Câu tiếp', 'button primary', energyLeft() < energyPerCast)}</div>
    </section>`;
  }

  function characterScreen(showAbilityLink = true): string {
    const level = game.profile.characterLevel;
    const cost = game.upgradePrice;
    return `<section class="screen-panel detail-grid">
      <div class="character-art"><span class="atlas atlas-0" aria-hidden="true"></span><h2>Nhân vật Tập Sự</h2><p>Đang trang bị</p></div>
      <div class="detail-info">
        <div class="section-head"><h2>Cấp nhân vật ${level}</h2><p>Tối đa 15</p></div>
        <div class="key-values"><div><span>Lực kéo</span><strong>${51 + 3 * (level - 1) + (level >= 15 ? 8 : 0)}</strong></div><div><span>Tỉ lệ chí mạng</span><strong>${new Intl.NumberFormat('vi-VN').format((level - 1) / 2)}%</strong></div></div>
        <p class="quiet">${level < 15 ? `Cấp ${level + 1} · Lực kéo ${51 + 3 * level + (level === 14 ? 8 : 0)} · Chí mạng ${new Intl.NumberFormat('vi-VN').format(level / 2)}%` : 'Nhân vật đã đạt cấp tối đa.'}</p>
        <div class="character-actions">${button('upgrade', level >= 15 ? 'Đã đạt cấp tối đa' : `Nâng cấp · ${number(cost)} xu`, 'button primary', level >= 15 || game.profile.coins < cost)}
        ${showAbilityLink ? button('abilities', 'Kỹ năng và bổ trợ', 'button secondary') : ''}</div>
      </div>
    </section>`;
  }

  function abilitiesScreen(tab = abilityTab, showTabs = true): string {
    const isSkills = tab === 'skills';
    const entries = (isSkills ? skills : supportKits).map((_, index) => {
      const info = isSkills ? game.skillInfo(index) : game.supportInfo(index);
      const equipped = Boolean('equipped' in info && info.equipped);
      const status = !info.unlocked ? `Mở ở cấp nhân vật ${info.unlockLevel}` : equipped ? 'Đang trang bị' : `Cấp ${info.level}/${info.maxLevel}`;
      const upgrade = info.level >= info.maxLevel ? 'Đã đạt cấp tối đa' : !info.unlocked ? 'Chưa mở'
        : info.upgradeLevel !== null && game.profile.characterLevel < info.upgradeLevel ? `Cần cấp NV ${info.upgradeLevel}` : `Nâng cấp · ${number(info.upgradePrice)} xu`;
      return `<article class="ability-card">
        <div class="ability-card-top"><span class="ability-symbol">${icon(info.unlocked ? isSkills ? skillIcons[index] ?? 'bolt' : 'bag' : 'lock')}</span><div><h3>${escapeHtml(info.name)}</h3><p class="item-status ${equipped ? 'status-equipped' : !info.unlocked ? 'status-locked' : 'status-owned'}">${status}</p></div></div>
        <p>${escapeHtml(info.description)}</p><strong>${escapeHtml(info.effect)}</strong>
        ${info.nextEffect && info.level < info.maxLevel ? `<p class="quiet">Cấp tiếp theo · ${escapeHtml(info.nextEffect)}</p>` : ''}
        <div class="ability-card-actions">${!isSkills ? button(`equip-support:${index}`, equipped ? 'Đang trang bị' : 'Trang bị', 'button secondary', !info.unlocked || equipped) : ''}
        ${button(`${isSkills ? 'upgrade-skill' : 'upgrade-support'}:${index}`, upgrade, 'button primary', !info.canUpgrade)}</div>
      </article>`;
    }).join('');

    return `<section class="screen-panel"><div class="section-head"><h2>${isSkills ? 'Kỹ năng câu' : 'Bộ bổ trợ'}</h2><p>Cấp nhân vật ${game.profile.characterLevel}</p></div>
      ${showTabs ? `<div class="tabs" aria-label="Trang bị hỗ trợ" role="group">${button('ability-skills', 'Kỹ năng', `button ${isSkills ? 'selected' : 'secondary'}`)}${button('ability-support', 'Bổ trợ', `button ${isSkills ? 'secondary' : 'selected'}`)}</div>` : ''}
      <div class="ability-grid">${entries}</div>
    </section>`;
  }

  function shopScreen(): string {
    const sections = shopSections.map(({id, name, glyph}) => `<button type="button" class="shop-section" data-action="shop-section:${id}" aria-pressed="${id === shopSection}">${icon(glyph)}<span>${name}</span></button>`).join('');
    const content = shopSection === 'rods' ? rodsScreen()
      : shopSection === 'character' ? characterScreen(false) : abilitiesScreen(shopSection, false);
    return `<div class="shop-screen"><nav class="shop-nav" aria-label="Danh mục cửa hàng">${sections}</nav>${content}</div>`;
  }

  function rodsScreen(): string {
    const current = rods[selectedRod] ?? rods[game.profile.rodIndex];
    const owned = Boolean(game.profile.ownedRods[selectedRod]);
    const equipped = selectedRod === game.profile.rodIndex;
    const locked = game.level < current.level;
    const rod = (index: number) => {
      const item = rods[index];
      const equipped = index === game.profile.rodIndex;
      const owned = game.profile.ownedRods[index];
      const isLocked = game.level < item.level;
      const stateClass = equipped ? 'status-equipped' : owned ? 'status-owned' : isLocked ? 'status-locked' : 'status-available';
      const state = equipped ? 'Đang trang bị' : owned ? 'Đã mua' : isLocked
        ? `Đã khóa · Cấp ${item.level}` : `Đã mở khóa · ${number(item.price)} xu`;
      return `<button class="rod-card ${index === selectedRod ? 'current' : ''}" type="button" data-action="rod:${index}" aria-pressed="${index === selectedRod}">
        <span class="rod-card-art rod-art-${index}" aria-hidden="true"><i class="rod-graphic"></i><i class="rod-string"></i></span>
        <span class="rod-card-data"><strong>${escapeHtml(item.name)}</strong><small class="item-status ${stateClass}">${state}</small></span></button>`;
    };
    return `<section class="screen-panel">
      <div class="tabs" role="group" aria-label="Loại cần">
        ${button('normal-rods', 'Thường', `button ${rodTab ? 'secondary' : 'selected'}`)}
        ${button('collect-rods', 'Giới hạn', `button ${rodTab ? 'selected' : 'secondary'}`)}
      </div>
      <div class="rods-grid">
        <div class="rod-list">${rods.map((item, index) => Boolean(item.collectible) === rodTab ? rod(index) : '').join('') || '<p class="quiet">Chưa có cần trong nhóm này.</p>'}</div>
        <div class="detail-info">
          <h2>${escapeHtml(current.name)}</h2>
          <div class="rod-detail-art rod-card-art rod-art-${selectedRod}" aria-hidden="true"><i class="rod-graphic"></i><i class="rod-string"></i></div>
          <div class="key-values"><div><span>Lực kéo</span><strong>${current.pull}</strong></div><div><span>Làm cá mệt</span><strong>${current.damage}</strong></div><div><span>Tầm ném</span><strong>${current.range}</strong></div></div>
          <p class="quiet">${equipped ? 'Đang trang bị' : locked ? `Mở ở cấp ${current.level}` : owned ? 'Đã sở hữu' : `${number(current.price)} xu${game.profile.coins < current.price ? ` · Thiếu ${number(current.price - game.profile.coins)} xu` : ''}`}</p>
          ${button(owned ? 'equip' : 'buy', equipped ? 'Đang trang bị' : owned ? 'Trang bị' : 'Mua cần', 'button primary', equipped || locked || (!owned && game.profile.coins < current.price))}
        </div>
      </div>
    </section>`;
  }

  function inventoryScreen(): string {
    const seen = fish.reduce((count, _item, index) => count + Number(knownFish(index)), 0);
    const gridItems = fish.map((item, index) => {
      const owned = game.profile.inventory[index];
      const known = knownFish(index);
      if ((!collection && !owned) || (weight && weightBand(item.kg) !== weight)) return '';
      return `<article class="fish-card">
        <div class="fish-card-image ${known ? 'fish-card-known' : ''}">${graphicFish(index, known)}</div>
        <div class="fish-card-info"><h3>${known ? escapeHtml(item.name) : 'Chưa khám phá'}</h3>
        <span class="item-status ${owned ? 'status-equipped' : known ? 'status-owned' : 'status-locked'}">${owned ? 'Đang có' : known ? 'Đã khám phá' : 'Khóa'}</span>
        ${known ? `<p>${number(item.kg)} kg · Kho ${number(owned)}</p><strong class="coin-value">${number(item.price)} xu/con</strong><div class="fish-actions">${button(`fish:${index}`, 'Chi tiết', 'button secondary')}${button(`sell:${index}`, 'Bán', 'button secondary', !owned)}</div>` : '<p>Bắt được cá để mở hồ sơ.</p>'}</div>
      </article>`;
    }).join('');
    return `<section class="screen-panel wide inventory-screen">
      <div class="inventory-head">
        <div class="tabs" role="group" aria-label="Chế độ kho">${button('owned-fish', 'Đang có', `button ${collection ? 'secondary' : 'selected'}`)}${button('collection-fish', 'Bộ sưu tập', `button ${collection ? 'selected' : 'secondary'}`)}</div>
        <p>${collection ? `Đã khám phá ${seen}/${fish.length} loài` : `${number(amount())} con trong kho`}</p>
        ${button('sell-all', 'Bán toàn bộ kho', 'button primary', !amount())}
      </div>
      <div class="weight-tabs" role="group" aria-label="Lọc cân nặng">${weightLabels.map((title, index) => button(`weight:${index}`, title, `button ${index === weight ? 'selected' : 'secondary'}`)).join('')}</div>
      ${gridItems ? `<div class="inventory-grid">${gridItems}</div>` : `<div class="empty-state">${icon('bag')}<h2>${amount() ? 'Chưa có cá trong nhóm này' : 'Kho cá đang trống'}</h2><p>${amount() ? 'Chọn một nhóm cân nặng khác.' : 'Cá bắt được sẽ hiện ở đây để bán lấy xu.'}</p>${button(amount() ? 'weight:0' : 'maps', amount() ? 'Xem tất cả' : 'Chọn điểm câu', 'button primary')}</div>`}
    </section>`;
  }

  function fishScreen(): string {
    const item = fish[selectedFish];
    const owned = game.profile.inventory[selectedFish];
    const habitat = maps[item.map];
    return `<section class="screen-panel detail-grid">
      <div class="fish-detail-image">${graphicFish(selectedFish)}<p>${weightLabels[weightBand(item.kg)]}</p><h2>${escapeHtml(item.name)}</h2></div>
      <div class="detail-info">
        <div class="key-values"><div><span>Khối lượng</span><strong>${number(item.kg)} kg</strong></div><div><span>Đơn giá</span><strong>${number(item.price)} xu</strong></div><div><span>Trong kho</span><strong>${number(owned)} con</strong></div></div>
        <div class="habitat"><span class="habitat-art terrain-art terrain-${terrain[item.map]}" aria-hidden="true"><i class="terrain-sun"></i><i class="terrain-hill"></i><i class="terrain-bank"></i><i class="terrain-water"></i></span><span>${icon('wave')} Nơi sinh sống</span><strong>${escapeHtml(habitat?.name ?? 'Điểm câu')}</strong><small>${habitat ? `Điểm câu cấp ${habitat.level}` : ''}</small></div>
        ${button(`sell:${selectedFish}`, owned ? 'Bán cá' : 'Đã hết cá trong kho', 'button primary', !owned)}
      </div>
    </section>`;
  }

  function wallet(): string {
    return `<section class="screen-panel wallet-panel">
      <div class="wallet-stats"><div>${icon('coin')}<span>Số dư hiện tại</span><strong>${number(game.profile.coins)} <small>xu</small></strong></div><div>${icon('bag')}<span>Tổng xu bán cá</span><strong>${number(game.profile.totalEarned)} <small>xu</small></strong></div></div>
      ${button('inventory', 'Mở kho cá', 'button primary')}
    </section>`;
  }

  function settings(): string {
    const row = (key: keyof Preferences, name: string, subtitle: string) => `<div class="setting-row"><span><strong>${name}</strong><small>${subtitle}</small></span><button type="button" class="switch" role="switch" aria-label="${name}" aria-checked="${preferences[key]}" data-action="setting:${key}"><span>${preferences[key] ? 'Bật' : 'Tắt'}</span><i></i></button></div>`;
    return `<section class="screen-panel settings-panel">
      ${row('music', 'Nhạc', 'Nhạc nền trong khi chơi')}
      ${row('sound', 'Hiệu ứng âm thanh', 'Âm báo thao tác và cá cắn câu')}
      ${row('vibration', 'Rung', 'Phản hồi khi cá cắn, đứt dây hoặc bắt cá trên thiết bị hỗ trợ')}
      ${row('reducedMotion', 'Giảm chuyển động', 'Giảm chuyển động nền và hiệu ứng')}
      ${button('reset-settings', 'Đặt lại cài đặt', 'button secondary')}
      <div class="profile-import identity-settings">
        <div><h2>Hồ sơ người chơi</h2>${identity ? `<p class="identity-preview">${avatarArt(identity.avatar)} <strong>${escapeHtml(identity.name)}</strong></p>` : ''}</div>
        ${button('edit-identity', 'Đổi tên và ảnh đại diện', 'button secondary')}
      </div>
      <div class="profile-import">
        <h2>Nhập hồ sơ Unity</h2>
        <p>${active() ? 'Kết thúc lượt đang câu trước khi nhập hồ sơ.' : 'Chọn tệp profile.json. Bạn có thể xem thông tin trước khi thay tiến trình trên trình duyệt này.'}</p>
        <label><span class="sr-only">Chọn tệp hồ sơ Unity</span><input type="file" accept=".json,application/json" data-unity-profile${active() || importReading ? ' disabled' : ''}></label>
        ${importReading ? '<p role="status">Đang đọc hồ sơ…</p>' : ''}
        ${importError ? `<p class="import-error" role="alert">${escapeHtml(importError)}</p>` : ''}
      </div>
    </section>`;
  }

  function checkInScreen(): string {
    const ready = game.canCheckIn;
    return `<section class="screen-panel checkin-panel">
      <span class="result-symbol">${icon('calendar')}</span><h2>Điểm danh hằng ngày</h2>
      <p>${ready ? 'Nhận xu vào lần điểm danh đầu tiên trong ngày.' : 'Bạn đã nhận xu điểm danh hôm nay.'}</p>
      ${button('claim', ready ? 'Nhận xu' : 'Đã điểm danh', 'button primary', !ready)}
    </section>`;
  }

  function modalScreen(): string {
    if (!identity || identityEditing) return `<div class="modal-layer identity-layer"><section role="dialog" aria-modal="true" aria-labelledby="dialog-title" class="modal identity-modal" data-modal>
      <h2 id="dialog-title">${identity ? 'Hồ sơ người chơi' : 'Tạo hồ sơ người chơi'}</h2>
      <form data-identity-form>
        <label for="player-name">Tên hiển thị</label><input type="text" id="player-name" autocomplete="nickname" name="displayName" maxlength="48" value="${escapeHtml(identityDraft)}" placeholder="Nhập tên của bạn" aria-describedby="player-name-help" required>
        <p id="player-name-help">Dùng 3–24 ký tự. Có thể nhập tên tiếng Việt có dấu.</p>
        <fieldset><legend>Ảnh đại diện</legend><div class="avatar-options">${avatarNames.map((name, index) =>
          `<button type="button" class="avatar-option" data-action="avatar:${index}" aria-pressed="${avatarDraft === index}">${avatarArt(index)}<span>${name}</span></button>`
        ).join('')}</div></fieldset>
        <p class="identity-error" data-ui="identity-error" role="alert">${escapeHtml(identityError)}</p>
        <div class="dialog-actions">${identity ? button('cancel-identity', 'Hủy', 'button secondary') : ''}<button type="submit" class="button primary">${identity ? 'Lưu hồ sơ' : 'Vào game'}</button></div>
      </form>
    </section></div>`;
    if (paused && active() && view === 'fishing') return `<div class="modal-layer"><section role="dialog" aria-modal="true" aria-labelledby="dialog-title" class="modal" data-modal>
      <h2 id="dialog-title">Lượt câu đang tạm dừng</h2><p>Chọn tiếp tục khi bạn sẵn sàng.</p><div class="dialog-actions">${button('pause-lobby', 'Về sảnh', 'button secondary')}${button('continue', 'Tiếp tục', 'button primary')}</div>
    </section></div>`;

    if (sale) {
      const all = sale.index === -1;
      const item = fish[sale.index];
      const owned = all ? amount() : game.profile.inventory[sale.index];
      const outside = fish.filter((entry, index) => game.profile.inventory[index] && weight && weightBand(entry.kg) !== weight).length;
      return `<div class="modal-layer"><section role="dialog" aria-modal="true" aria-labelledby="dialog-title" class="modal" data-modal>
        <h2 id="dialog-title">${all ? 'Bán toàn bộ kho?' : 'Bán cá'}</h2>
        <p>${all ? `${number(owned)} con trong mọi nhóm${outside ? ` · ${outside} loài ngoài bộ lọc` : ''}` : escapeHtml(item.name)}</p>
        ${all ? '' : `<div class="quantity-control">
          ${button('less', '−<span class="sr-only">Giảm số lượng</span>', 'button secondary', sale.quantity <= 1)}
          <label><span class="sr-only">Số cá bán</span><input type="number" min="1" max="${owned}" value="${sale.quantity}" data-sale-quantity></label>
          ${button('more', '+<span class="sr-only">Tăng số lượng</span>', 'button secondary', sale.quantity >= owned)}
          ${button('all-quantity', 'Tất cả', 'button secondary')}
        </div>`}
        <div class="sale-totals"><div><span>Nhận</span><strong data-ui="sale-total">${number(saleValue())} xu</strong></div><div><span>Số dư sau bán</span><strong data-ui="sale-balance">${number(game.profile.coins + saleValue())} xu</strong></div></div>
        <div class="dialog-actions">${button('cancel', 'Hủy', 'button secondary')}${button('confirm-sale', 'Xác nhận bán', 'button primary', !saleValue())}</div>
      </section></div>`;
    }

    if (unityImport) {
      const { profile, omittedRound } = unityImport.preview;
      const fishCount = profile.inventory.reduce((sum, count) => sum + count, 0);
      return `<div class="modal-layer"><section role="dialog" aria-modal="true" aria-labelledby="dialog-title" class="modal" data-modal>
        <h2 id="dialog-title">Thay thế hồ sơ trên web?</h2>
        <p>Thao tác sẽ thay toàn bộ tiến trình trên trình duyệt này.</p>
        <div class="sale-totals import-totals"><div><span>Cấp tài khoản</span><strong>${levelAtXp(profile.xp)}</strong></div><div><span>Số dư</span><strong>${number(profile.coins)} xu</strong></div><div><span>Cá trong kho</span><strong>${number(fishCount)} con</strong></div></div>
        ${omittedRound ? '<p>Lượt câu trong bản lưu Unity sẽ không được chuyển sang web.</p>' : ''}
        <div class="dialog-actions">${button('cancel-import', 'Hủy', 'button secondary')}${button('confirm-import', 'Thay thế hồ sơ', 'button danger')}</div>
      </section></div>`;
    }
    if (confirmType) {
      const leave = confirmType === 'leave';
      const title = leave ? 'Dừng lượt câu?' : confirmType === 'upgrade' ? 'Nâng cấp nhân vật?' : 'Mua cần câu?';
      const copy = leave ? `Lượt này đã dùng ${energyPerCast} thể lực.` : confirmType === 'upgrade'
        ? `Lên cấp ${game.profile.characterLevel + 1} với ${number(game.upgradePrice)} xu.`
        : `${rods[selectedRod].name} · ${number(rods[selectedRod].price)} xu.`;
      return `<div class="modal-layer"><section role="dialog" aria-modal="true" aria-labelledby="dialog-title" class="modal" data-modal>
        <h2 id="dialog-title">${title}</h2><p>${escapeHtml(copy)}</p><div class="dialog-actions">${button('cancel', leave ? 'Tiếp tục câu' : 'Hủy', 'button secondary')}${button('confirm', leave ? 'Dừng lượt' : 'Xác nhận', `button ${leave ? 'danger' : 'primary'}`)}</div>
      </section></div>`;
    }
    return '';
  }

  function roomPanel(): string {
    if (!roomOpen) return '';
    const inLake = world.kind === 'lake';
    const selected = inLake ? maps[world.map] : null;
    return `<section class="room-panel art-panel" aria-label="Hồ trực tuyến">
       <div class="room-heading"><div><h2>${selected ? escapeHtml(selected.name) : 'Hồ trực tuyến'}</h2><p data-ui="room-status" role="status">Chưa kết nối</p></div>${button('close-room', '×<span class="sr-only">Đóng hồ trực tuyến</span>', 'button secondary icon-button')}</div>
       <div class="room-buttons">
        ${inLake
          ? button('enter-shared', 'Vào hồ cùng nhau', 'button primary room-join')
          : button('join-lobby', 'Vào phòng sảnh', 'button secondary room-join') + button('choose-shared', 'Chọn hồ để vào cùng nhau', 'button primary')}
        ${button('leave-room', 'Rời phòng', 'button secondary')}
       </div>
       <p class="room-error" data-ui="room-error" role="status"></p>
       <div class="room-peers" data-ui="room-peers"></div>
       <div class="room-messages" data-ui="room-messages" aria-live="polite"></div>
       <form data-chat><label class="sr-only" for="chat-text">Tin nhắn</label><input id="chat-text" name="text" maxlength="160" placeholder="Nhắn trong phòng" autocomplete="off" required><button type="submit" class="button primary">Gửi</button></form>
    </section>`;
  }

  function render(): void {
    const focused = document.activeElement as HTMLElement | null;
    const oldAction = focused?.dataset.action;
    const focusedRod = focused?.classList.contains('rod-control');
    const chatInput = root.querySelector<HTMLInputElement>('[data-chat] input');
    const draft = chatInput?.value ?? '';
    let content: string;
    switch (view) {
      case 'maps': content = mapScreen(); break;
      case 'prepare': content = prepareScreen(); break;
      case 'fishing': content = fishingScreen(); break;
      case 'result': content = resultScreen(); break;
      case 'character': content = characterScreen(); break;
      case 'rods': content = rodsScreen(); break;
      case 'shop': content = shopScreen(); break;
      case 'inventory': content = inventoryScreen(); break;
      case 'fish': content = fishScreen(); break;
      case 'wallet': content = wallet(); break;
      case 'settings': content = settings(); break;
      case 'checkin': content = checkInScreen(); break;
      case 'abilities': content = abilitiesScreen(); break;
      default: content = lobby();
    }
    root.dataset.view = view;
    hold = false;
    pointerId = null;
    resetJoystick();
    root.dataset.motion = preferences.reducedMotion ? 'reduced' : 'normal';
    const modal = modalScreen();
    root.innerHTML = `<div class="game-shell">
      <div class="game-base"${modal ? ' inert' : ''}>${header()}${lakeIdentity()}<div class="content-frame">${content}</div>${roomPanel()}</div>
      <p class="toast" role="status"${performance.now() >= toastTimer ? ' hidden' : ''}>${escapeHtml(toastMessage)}</p>
      <div class="save-banner" data-ui="save-banner" hidden><span data-ui="save-error"></span>${button('retry-save', 'Thử lưu lại', 'button secondary')}</div>
      ${modal}
    </div>`;

    if (view === 'inventory') {
      const grid = root.querySelector<HTMLElement>('.inventory-grid');
      if (grid) grid.scrollTop = inventoryScroll;
    }
    if (roomOpen) {
      const input = root.querySelector<HTMLInputElement>('[data-chat] input');
      if (input) input.value = draft;
    }
    roomState = '';
    refreshRoom();
    updateLive(performance.now());
    const firstIdentityInput = root.querySelector<HTMLInputElement>('[data-identity-form] input');
    if (firstIdentityInput) (oldAction?.startsWith('avatar:') ? root.querySelector<HTMLButtonElement>(`[data-action="${CSS.escape(oldAction)}"]`) : firstIdentityInput)?.focus({ preventScroll: true });
    else if (modal) root.querySelector<HTMLButtonElement>('[data-modal] button')?.focus({ preventScroll: true });
    else if (focusedRod) root.querySelector<HTMLButtonElement>('.rod-control')?.focus({ preventScroll: true });
    else if (oldAction) root.querySelector<HTMLButtonElement>(`[data-action="${CSS.escape(oldAction)}"]`)?.focus({ preventScroll: true });
  }

  function setText(key: string, text: string): void {
    const field = root.querySelector<HTMLElement>(`[data-ui="${key}"]`);
    if (field && field.textContent !== text) field.textContent = text;
  }

  function setMeter(key: string, fraction: number, alert = false): void {
    const meter = root.querySelector<HTMLElement>(`[data-progress="${key}"]`);
    if (!meter) return;
    const fill = meter.firstElementChild as HTMLElement | null;
    if (fill) fill.style.width = `${clamp(fraction * 100, 0, 100).toFixed(1)}%`;
    meter.classList.toggle('is-alert', alert);
  }

  function updateLive(now: number): void {
    setText('energy', `${energyLeft()}/${maxEnergy}`);
    setText('coins', `${number(game.profile.coins)} xu`);
    const rounded = view === 'fishing' ? game.round : null;
    if (rounded?.phase === 'fight') {
      setText('tension', `${Math.round(rounded.tension)}%`);
      setText('health', number(rounded.health));
      setText('distance', number(rounded.distance));
      setText('timer', `${Math.ceil(rounded.timeLeft)} giây`);
      setText('guide', rounded.requiredDirection < 0 ? 'Kéo sang trái ←' :
        rounded.requiredDirection > 0 ? 'Kéo sang phải →' :
        rounded.tension >= 84 ? 'Nhả dây ngay' : rounded.fishSurging ? 'Cá đang vùng vẫy' : 'Giữ để kéo, nhả khi dây căng');
      setMeter('tension', rounded.tension / 100, rounded.tension >= 84);
      setMeter('health', rounded.health / fish[rounded.fishIndex].hp);
      setMeter('distance', rounded.distance / 100);
      root.querySelector<HTMLButtonElement>('[data-action="hold"]')?.classList.toggle('is-held', hold);
      const joystick = root.querySelector<HTMLElement>('[data-joystick]');
      joystick?.classList.toggle('joystick-left-ready', rounded.requiredDirection === -1);
      joystick?.classList.toggle('joystick-right-ready', rounded.requiredDirection === 1);
      for (let index = 0; index < skills.length; index++) {
        const control = root.querySelector<HTMLButtonElement>(`[data-action="skill:${index}"]`);
        const unlocked = (rounded.skillLevels[index] ?? 0) > 0;
        const used = Boolean(rounded.skillUses[index]);
        if (control) {
          control.disabled = !unlocked || used;
          control.dataset.state = !unlocked ? 'locked' : used ? 'used' : 'ready';
        }
        if (unlocked) setText(`skill-state-${index}`, used ? 'Đã dùng' : 'Sẵn sàng');
      }
    }

    if (aimingAt !== null && view === 'fishing') {
      const needle = root.querySelector<HTMLElement>('[data-ui="timing"]');
      if (needle) needle.style.left = `${castTiming(now) * 100}%`;
    }

    const toast = root.querySelector<HTMLElement>('.toast');
    if (toast && now >= toastTimer) toast.hidden = true;
    const saveBanner = root.querySelector<HTMLElement>('[data-ui="save-banner"]');
    if (saveBanner) saveBanner.hidden = !game.saveError;
    setText('save-error', game.saveError);
  }

  function expectedRoom(): number {
    return world.kind === 'lake' ? world.map : -1;
  }

  function refreshRoom(): void {
    const snapshot = online.snapshot();
    const expected = expectedRoom();
    const matching = roomMap === expected;
    const connected = matching && snapshot.connected;
    const joining = matching && roomBusy;
    const failure = matching && !connected && (snapshot.error || roomFailure);
    root.querySelector('[data-ui="room-dot"]')?.classList.toggle('is-connected', connected);
    const badge = root.querySelector<HTMLButtonElement>('[data-ui="lake-room-badge"]');
    if (badge) {
      badge.hidden = world.kind !== 'lake' || !matching;
      badge.classList.toggle('lake-room-connected', connected);
      setText('lake-room-label', connected
        ? `Hồ chung · ${number(snapshot.peers.length + 1)} người`
        : joining ? 'Đang vào hồ chung…' : 'Kết nối lại hồ chung');
    }
    const prepareEntry = root.querySelector<HTMLButtonElement>('.prepare-actions [data-action="enter-shared"]');
    if (prepareEntry) {
      prepareEntry.disabled = joining || Boolean(game.round && game.round.map !== expected);
      setText('prepare-shared-label', connected ? 'Tiếp tục ở hồ chung' : joining ? 'Đang vào hồ…' : failure ? 'Thử vào hồ chung lại' : 'Vào hồ cùng nhau');
    }

    if (!roomOpen) return;
    const next = JSON.stringify([snapshot, roomBusy, roomMap, roomFailure, expected, view, game.round?.map]);
    if (next === roomState) return;
    roomState = next;
    const targetName = expected === -1 ? 'Phòng sảnh' : maps[expected].name;
    const status = joining ? `Đang vào ${targetName}…` : connected
      ? `${targetName} · ${snapshot.mode === 'realtime' ? 'Thời gian thực' : 'Trực tuyến'}`
      : failure ? `Chưa vào được ${targetName}` : 'Chưa kết nối';
    setText('room-status', status);
    setText('room-error', failure || '');
    const peers = root.querySelector<HTMLElement>('[data-ui="room-peers"]');
    if (peers) peers.innerHTML = !connected ? '' : snapshot.peers.length
      ? snapshot.peers.map(peer => `<span class="room-peer">${avatarArt(peer.avatar)}${escapeHtml(peer.name || `Người chơi ${number(peer.slot + 1)}`)}</span>`).join('')
      : 'Chưa có người chơi khác trong phòng.';
    const log = root.querySelector<HTMLElement>('[data-ui="room-messages"]');
    if (log) {
      log.hidden = !connected;
      const messageRows = connected && snapshot.messages.length
        ? snapshot.messages.slice(-35).map(entry => `<p>${avatarArt(entry.avatar)} <strong>${escapeHtml(entry.name || `Người chơi ${number(entry.slot + 1)}`)}</strong> ${escapeHtml(entry.text)}</p>`).join('')
        : '<p class="quiet">Chưa có tin nhắn.</p>';
      if (log.dataset.content !== messageRows) {
        log.innerHTML = messageRows;
        log.dataset.content = messageRows;
        log.scrollTop = log.scrollHeight;
      }
    }
    const join = root.querySelector<HTMLButtonElement>('.room-buttons .room-join');
    if (join) {
      const differentRound = expected >= 0 && Boolean(game.round && game.round.map !== expected);
      join.disabled = joining || connected || differentRound;
      join.textContent = connected ? (expected === -1 ? 'Đang ở phòng sảnh' : 'Đang ở hồ chung')
        : joining ? 'Đang kết nối…' : failure ? 'Thử kết nối lại' : expected === -1 ? 'Vào phòng sảnh' : 'Vào hồ cùng nhau';
      if (differentRound && !failure) setText('room-error', `Hãy hoàn tất hoặc xem lượt đang có ở ${maps[game.round!.map].name}.`);
    }
    const leave = root.querySelector<HTMLButtonElement>('.room-buttons [data-action="leave-room"]');
    if (leave) {
      leave.disabled = !matching;
      leave.textContent = joining ? 'Hủy kết nối' : 'Rời phòng';
    }
    const submit = root.querySelector<HTMLButtonElement>('[data-chat] button');
    const input = root.querySelector<HTMLInputElement>('[data-chat] input');
    if (submit) submit.disabled = !connected;
    if (input) input.disabled = !connected;
  }

  function castTiming(now: number): number {
    const wave = aimingAt === null ? 0 : ((now - aimingAt) % 2000) / 1000;
    return wave <= 1 ? wave : 2 - wave;
  }

  function openExistingRound(): void {
    const round = game.round;
    if (!round) return;
    map = round.map;
    far = round.far;
    paused = false;
    game.resume();
    if (active()) go('fishing');
    else go('result');
  }

  function leaveResult(next: View): void {
    if (game.clearRound()) go(next);
    else if (game.saveError) notice(game.saveError);
  }

  function back(): void {
    if (!identity) return;
    if (identityEditing) { identityEditing = false; identityError = ''; render(); return; }
    if (sale || confirmType || unityImport) { sale = null; confirmType = null; unityImport = null; render(); return; }
    if (roomOpen) { roomOpen = false; render(); return; }
    switch (view) {
      case 'lobby': return;
      case 'fishing':
        aimingAt = null;
        hold = false;
        if (game.round && active()) { confirmType = 'leave'; render(); }
        else go('prepare');
        return;
      case 'result': leaveResult('maps'); return;
      case 'fish': go('inventory'); return;
      case 'prepare': go('maps'); return;
      case 'wallet': go(walletBack); return;
      case 'settings': go(settingsBack); return;
      case 'rods': go(rodsBack); return;
      case 'abilities': go(abilitiesBack); return;
      default: go('lobby');
    }
  }

  function attemptCast(): void {
    if (aimingAt === null) return;
    const timing = castTiming(performance.now());
    aimingAt = null;
    if (!game.cast(map, far, timing)) {
      notice(game.saveError || 'Chưa thể thả câu. Kiểm tra thể lực và tầm cần.');
    } else if (isPerfectCast(timing)) {
      notice('Canh lực chuẩn!');
    }
    seenPhase = game.round?.phase;
    render();
  }

  function updateSaleQuantity(raw: number, rerender = true): void {
    if (!sale || sale.index < 0 || !Number.isFinite(raw)) return;
    sale.quantity = clamp(Math.trunc(raw), 1, game.profile.inventory[sale.index]);
    if (rerender) render();
    else {
      setText('sale-total', `${number(saleValue())} xu`);
      setText('sale-balance', `${number(game.profile.coins + saleValue())} xu`);
    }
  }

  function applySettings(): void {
    try { localStorage.setItem('van-can.preferences', JSON.stringify(preferences)); } catch { /* Current-session settings still apply. */ }
    updateMusic();
    render();
  }

  function exitRoom(): void {
    roomRequest++;
    roomMap = null;
    roomBusy = false;
    roomFailure = '';
    roomState = '';
    online.leave();
  }

  async function joinRoom(target: number, closeOnSuccess = false): Promise<void> {
    if (roomBusy || !identity || target !== expectedRoom()) return;
    if (roomMap === target && online.snapshot().connected) return;
    const request = ++roomRequest;
    online.identity?.(identity.name, identity.avatar);
    roomBusy = true;
    roomFailure = '';
    roomMap = target;
    refreshRoom();
    try {
      await online.join(target);
      if (request !== roomRequest) return;
      const incoming = online.snapshot();
      if (!incoming.connected) roomFailure = incoming.error || 'Chưa kết nối được hồ trực tuyến.';
      if (incoming.connected && target >= 0 && expectedRoom() === target) {
        const round = game.round;
        const state = round?.map === target
          ? round.phase === 'fight' ? 3 : round.phase === 'strike' ? 2 : round.phase === 'waiting' ? 1 : 0
          : 0;
        if (!state && incoming.spawn) {
          bank = clamp(incoming.spawn.bank, 66, 195);
          depth = clamp(incoming.spawn.depth, -450, 1000);
        }
        online.position(state, bank, depth, state && round ? Math.round(round.distance) : undefined);
      }
    } catch (error) {
      if (request !== roomRequest) return;
      roomFailure = error instanceof Error ? error.message : 'Chưa kết nối được hồ trực tuyến.';
    } finally {
      if (request === roomRequest) {
        roomBusy = false;
        if (online.snapshot().connected && closeOnSuccess) {
          roomOpen = false;
          render();
          notice(`Đã vào hồ chung ${maps[target].name}.`);
        } else refreshRoom();
      }
    }
  }

  function enterSharedLake(target: number): void {
    if (!maps[target] || game.level < maps[target].level || roomBusy) return;
    const round = game.round;
    if (round && round.map !== target) {
      notice(`Hãy hoàn tất hoặc xem lượt đang có ở ${maps[round.map].name}.`);
      return;
    }

    const alreadyOnLake = view === 'fishing' || view === 'result';
    map = target;
    if (!alreadyOnLake) {
      aimingAt = null;
      if (round) openExistingRound();
      else go('fishing');
    }
    if (roomMap === target && online.snapshot().connected) return;
    roomOpen = true;
    render();
    void joinRoom(target, !alreadyOnLake);
  }

  function activate(action: string): void {
    const [name, data] = action.split(':');
    const index = Number(data);
    if ((!identity || identityEditing) && !['avatar', 'cancel-identity'].includes(name)) return;
    switch (name) {
      case 'avatar': avatarDraft = avatarIndex(index); render(); return;
      case 'cancel-identity': if (identity) { identityEditing = false; identityError = ''; render(); } return;
      case 'edit-identity':
        identityDraft = identity?.name ?? '';
        avatarDraft = identity?.avatar ?? 0;
        identityError = '';
        identityEditing = true;
        render();
        return;
      case 'back': back(); return;
      case 'lobby': view === 'result' ? leaveResult('lobby') : go('lobby'); return;
      case 'maps': view === 'result' ? leaveResult('maps') : go('maps'); return;
      case 'resume': openExistingRound(); return;
      case 'map':
        if (!maps[index]) return;
        map = index; far = false; bank = 95; depth = 100; go('prepare'); return;
      case 'near': far = false; render(); return;
      case 'far': if (rods[game.profile.rodIndex].range >= maps[map].farRange) far = true; render(); return;
      case 'enter':
        if (roomMap !== null) exitRoom();
        roomOpen = false;
        if (game.round) openExistingRound();
        else { aimingAt = null; go('fishing'); }
        return;
      case 'aim':
        if (game.canCast(map, far)) { aimingAt = performance.now(); render(); }
        return;
      case 'cast': attemptCast(); return;
      case 'retrieve':
        if (game.retrieve()) { seenPhase = game.round?.phase; go('result'); }
        else if (game.saveError) notice(game.saveError);
        return;
      case 'strike':
        if (game.strike()) { seenPhase = game.round?.phase; render(); }
        return;
      case 'left': if (game.direction(-1)) playSound(true); return;
      case 'right': if (game.direction(1)) playSound(true); return;
      case 'skill': if (game.skill(index)) { playSound(true); updateLive(performance.now()); } return;
      case 'again': aimingAt = null; leaveResult('fishing'); return;
      case 'character': go('character'); return;
      case 'shop':
        shopSection = 'rods';
        selectedRod = game.profile.rodIndex;
        rodTab = Boolean(rods[selectedRod].collectible);
        go('shop');
        return;
      case 'shop-section': {
        const section = shopSections.find(item => item.id === data);
        if (view !== 'shop' || !section) return;
        shopSection = section.id;
        render();
        return;
      }
      case 'abilities':
        if (active()) return;
        abilitiesBack = view;
        abilityTab = 'skills';
        go('abilities');
        return;
      case 'ability-skills': case 'ability-support':
        abilityTab = name === 'ability-skills' ? 'skills' : 'support';
        render();
        return;
      case 'upgrade-skill': case 'upgrade-support': case 'equip-support': {
        const upgraded = name === 'upgrade-skill' ? game.upgradeSkill(index)
          : name === 'upgrade-support' ? game.upgradeSupport(index) : game.equipSupport(index);
        if (upgraded) {
          notice(name === 'equip-support' ? 'Đã trang bị bộ bổ trợ.' : 'Đã nâng cấp.');
          render();
        } else notice(game.saveError || 'Chưa thực hiện được thao tác.');
        return;
      }
      case 'upgrade': confirmType = 'upgrade'; render(); return;
      case 'rods':
        rodsBack = view;
        selectedRod = game.profile.rodIndex;
        rodTab = Boolean(rods[selectedRod].collectible);
        go('rods');
        return;
      case 'normal-rods':
      case 'collect-rods':
        rodTab = name === 'collect-rods';
        selectedRod = rods.findIndex(rod => Boolean(rod.collectible) === rodTab);
        if (selectedRod < 0) selectedRod = game.profile.rodIndex;
        render();
        return;
      case 'rod': if (rods[index]) { selectedRod = index; render(); } return;
      case 'buy': confirmType = 'rod'; render(); return;
      case 'equip':
        if (game.equipRod(selectedRod)) { notice('Đã trang bị cần câu.'); render(); }
        return;
      case 'inventory':
        collection = false; weight = 0; inventoryScroll = 0; go('inventory'); return;
      case 'collection-fish':
      case 'owned-fish':
        collection = name === 'collection-fish'; inventoryScroll = 0; render(); return;
      case 'weight': weight = index; inventoryScroll = 0; render(); return;
      case 'fish':
        if (knownFish(index)) { selectedFish = index; go('fish'); }
        return;
      case 'sell':
        if (game.profile.inventory[index] > 0) { sale = { index, quantity: 1 }; render(); }
        return;
      case 'sell-all':
        if (amount()) { sale = { index: -1, quantity: amount() }; render(); }
        return;
      case 'less': case 'more': case 'all-quantity':
        if (sale && sale.index >= 0) updateSaleQuantity(name === 'all-quantity' ? game.profile.inventory[sale.index] : sale.quantity + (name === 'more' ? 1 : -1));
        return;
      case 'confirm-sale': {
        if (!sale) return;
        const revenue = sale.index === -1 ? game.sellAll() : game.sell(sale.index, sale.quantity);
        if (revenue > 0) { sale = null; notice(`Đã bán cá · +${number(revenue)} xu`); render(); }
        else notice(game.saveError || 'Giao dịch bán cá chưa thực hiện được.');
        return;
      }
      case 'cancel': sale = null; confirmType = null; render(); return;
      case 'confirm': {
        const operation = confirmType;
        if (!operation) return;
        const done = operation === 'leave' ? game.abandon() : operation === 'rod' ? game.buyRod(selectedRod) : game.upgrade();
        if (!done) { notice(game.saveError || 'Chưa thực hiện được thao tác.'); return; }
        confirmType = null;
        if (operation === 'leave') { seenPhase = game.round?.phase; go('result'); }
        else { notice(operation === 'rod' ? 'Đã mua cần câu.' : `Đã lên cấp nhân vật ${game.profile.characterLevel}.`); render(); }
        return;
      }
      case 'wallet':
        if (view !== 'wallet') { walletBack = view; go('wallet'); }
        return;
      case 'settings':
        if (view !== 'settings') { settingsBack = view; importError = ''; go('settings'); }
        return;
      case 'setting': {
        const key = data as keyof Preferences;
        if (!(key in defaultPreferences)) return;
        preferences[key] = !preferences[key];
        applySettings();
        return;
      }
      case 'reset-settings': preferences = { ...defaultPreferences }; applySettings(); return;
      case 'cancel-import': unityImport = null; render(); return;
      case 'confirm-import': {
        if (!unityImport || active()) return;
        try {
          if (!game.importUnityProfile(unityImport.raw, true)) {
            notice(game.saveError || 'Chưa lưu được hồ sơ nhập.');
            return;
          }
          unityImport = null;
          importError = '';
          seenPhase = undefined;
          selectedRod = game.profile.rodIndex;
          map = 0;
          far = false;
          notice('Đã nhập hồ sơ Unity.');
          go('lobby');
        } catch (error) {
          unityImport = null;
          importError = error instanceof Error ? error.message : 'Không đọc được hồ sơ Unity.';
          render();
        }
        return;
      }
      case 'checkin': go('checkin'); return;
      case 'claim': {
        const oldCoins = game.profile.coins;
        if (game.checkIn()) { notice(`Điểm danh thành công · +${number(game.profile.coins - oldCoins)} xu`); render(); }
        else notice(game.saveError || 'Bạn đã điểm danh hôm nay.');
        return;
      }
      case 'room': roomOpen = !roomOpen; render(); return;
      case 'close-room': roomOpen = false; render(); return;
      case 'join-lobby': void joinRoom(-1); return;
      case 'choose-shared': go('maps'); return;
      case 'enter-shared': if (world.kind === 'lake') enterSharedLake(world.map); return;
      case 'leave-room': exitRoom(); refreshRoom(); return;
      case 'continue': paused = false; game.resume(); render(); return;
      case 'pause-lobby': paused = false; game.resume(); go('lobby'); return;
      case 'retry-save':
        if (game.save()) { notice('Đã lưu tiến trình.'); render(); }
        return;
    }
  }

  root.addEventListener('click', event => {
    const control = (event.target as HTMLElement).closest<HTMLButtonElement>('button[data-action]');
    if (!control || control.disabled) return;
    interacted = true;
    updateMusic();
    if (control.dataset.action === 'hold') return;
    playSound();
    activate(control.dataset.action || '');
  });

  root.addEventListener('input', event => {
    const control = event.target;
    if (!(control instanceof HTMLInputElement)) return;
    if (control.name === 'displayName') {
      identityDraft = control.value;
      return;
    }
    if (control.matches('[data-sale-quantity]')) {
      updateSaleQuantity(control.valueAsNumber, false);
      return;
    }
  });

  async function readUnitySave(file: File): Promise<void> {
    if (active()) return;
    const request = ++importReadId;
    importReading = true;
    importError = '';
    render();
    try {
      if (file.size > 1024 * 1024) throw new Error('Tệp hồ sơ vượt quá 1 MB.');
      const raw = await file.text();
      const preview = game.previewUnityProfile(raw);
      if (request === importReadId && view === 'settings' && !active()) unityImport = { raw, preview };
    } catch (error) {
      if (request === importReadId) importError = error instanceof Error ? error.message : 'Không đọc được tệp hồ sơ.';
    } finally {
      if (request === importReadId) {
        importReading = false;
        if (view === 'settings') render();
      }
    }
  }

  root.addEventListener('change', event => {
    const control = event.target;
    if (control instanceof HTMLInputElement && control.matches('[data-unity-profile]')) {
      const file = control.files?.[0];
      if (file) void readUnitySave(file);
      return;
    }
    if (control instanceof HTMLInputElement && control.matches('[data-sale-quantity]') && sale) {
      updateSaleQuantity(control.valueAsNumber, false);
      control.value = String(sale.quantity);
    }
  });

  root.addEventListener('submit', event => {
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) return;
    if (form.matches('[data-identity-form]')) {
      event.preventDefault();
      const name = normalizeName(new FormData(form).get('displayName')?.toString() ?? '');
      if (!allowedName(name)) {
        identityError = 'Tên cần 3–24 ký tự, bắt đầu bằng chữ hoặc số. Có thể dùng khoảng trắng, dấu chấm, gạch nối, gạch dưới và dấu nháy đơn.';
        setText('identity-error', identityError);
        return;
      }
      identity = { name, avatar: avatarDraft };
      identityEditing = false;
      identityError = '';
      online.identity?.(name, avatarDraft);
      interacted = true;
      updateMusic();
      try { localStorage.setItem(identityKey, JSON.stringify(identity)); }
      catch { notice('Không thể lưu tên và ảnh trên thiết bị. Hồ sơ vẫn dùng được trong lần mở này.'); }
      render();
      return;
    }
    if (!form.matches('[data-chat]')) return;
    event.preventDefault();
    const input = form.querySelector<HTMLInputElement>('input');
    if (!input || !input.value.trim() || roomMap !== expectedRoom() || !online.snapshot().connected) return;
    const message = input.value.trim();
    void online.chat(message).then(() => {
      if (input.value.trim() === message) input.value = '';
    }).catch(() => notice('Chưa gửi được tin nhắn.'));
  });

  function resetJoystick(): void {
    stickPointer = null;
    stickX = 0;
    stickY = 0;
    stickTurned = false;
  }

  function drawJoystick(x: number, y: number): void {
    const knob = root.querySelector<HTMLElement>('[data-ui="joystick-knob"]');
    if (knob) {
      const horizontal = x.toFixed(2);
      const vertical = y.toFixed(2);
      if (knob.style.getPropertyValue('--joy-x') !== horizontal) knob.style.setProperty('--joy-x', horizontal);
      if (knob.style.getPropertyValue('--joy-y') !== vertical) knob.style.setProperty('--joy-y', vertical);
    }
  }

  function pointJoystick(control: HTMLElement, event: PointerEvent): void {
    const area = control.getBoundingClientRect();
    const radius = Math.max(1, area.width * .39);
    const x = (event.clientX - area.left - area.width / 2) / radius;
    const y = (event.clientY - area.top - area.height / 2) / radius;
    const scale = Math.max(1, Math.hypot(x, y));
    stickX = x / scale;
    stickY = y / scale;
    drawJoystick(stickX, stickY);
    if (game.round?.phase === 'fight') {
      if (Math.abs(stickX) < .29) stickTurned = false;
      if (!stickTurned && Math.abs(stickX) > .61 && Math.abs(stickX) >= Math.abs(stickY)) {
        stickTurned = true;
        activate(stickX < 0 ? 'left' : 'right');
      }
    }
  }

  function moveAlongShore(delta: number): void {
    if (view !== 'fishing' || game.round || paused || !identity || identityEditing) return;
    const down = pressedMovement.has('s') || pressedMovement.has('arrowdown');
    const up = pressedMovement.has('w') || pressedMovement.has('arrowup');
    const left = pressedMovement.has('a') || pressedMovement.has('arrowleft');
    const right = pressedMovement.has('d') || pressedMovement.has('arrowright');
    const x = stickPointer === null ? Number(right) - Number(left) : stickX;
    const y = stickPointer === null ? Number(down) - Number(up) : stickY;
    depth = clamp(depth + (Math.abs(x) > .13 ? x * 400 * delta : 0), -450, 1000);
    bank = clamp(bank + (Math.abs(y) > .13 ? y * 87 * delta : 0), 66, 195);
    if (stickPointer === null) drawJoystick(x, y);
  }

  root.addEventListener('pointerdown', event => {
    if (!identity || identityEditing || paused || sale || confirmType) return;
    const target = event.target as HTMLElement;
    const stick = target.closest<HTMLElement>('[data-joystick]:not([aria-disabled="true"])');
    if (stick && event.button === 0 && stickPointer === null) {
      event.preventDefault();
      stickPointer = event.pointerId;
      try { stick.setPointerCapture(event.pointerId); } catch { /* Window listeners still release the stick. */ }
      pointJoystick(stick, event);
      return;
    }
    const control = target.closest<HTMLButtonElement>('[data-action="hold"]');
    if (!control || event.button !== 0 || pointerId !== null) return;
    pointerId = event.pointerId;
    hold = true;
    try { control.setPointerCapture(event.pointerId); } catch { /* Window listeners still release the hold. */ }
  });

  root.addEventListener('pointermove', event => {
    if (event.pointerId !== stickPointer) return;
    const control = (event.target as HTMLElement).closest<HTMLElement>('[data-joystick]');
    if (control) pointJoystick(control, event);
  });

  const releaseControls = (event: PointerEvent) => {
    if (event.pointerId === pointerId) { hold = false; pointerId = null; }
    if (event.pointerId === stickPointer) { resetJoystick(); drawJoystick(0, 0); }
  };
  window.addEventListener('pointerup', releaseControls);
  window.addEventListener('pointercancel', releaseControls);
  root.addEventListener('lostpointercapture', releaseControls);

  window.addEventListener('keydown', event => {
    if (event.key === 'Tab' && root.querySelector('[data-modal]')) {
      const controls = Array.from(root.querySelectorAll<HTMLElement>('[data-modal] button:not(:disabled), [data-modal] input:not(:disabled)'));
      const first = controls[0];
      const last = controls[controls.length - 1];
      if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
      else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
      return;
    }
    if (event.key === 'Escape') {
      event.preventDefault();
      if (!paused) back();
      return;
    }
    if (view !== 'fishing' || paused || sale || confirmType || !identity || identityEditing || event.ctrlKey || event.metaKey || event.altKey) return;
    const target = event.target;
    if (target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement) return;
    const key = event.key.toLowerCase();
    if (!game.round && movementKeys.has(key)) {
      event.preventDefault();
      pressedMovement.add(key);
      return;
    }
    if (event.code === 'Space') {
      if (target instanceof HTMLButtonElement && target.dataset.action !== 'hold') return;
      event.preventDefault();
      if (event.repeat) return;
      interacted = true;
      updateMusic();
      const phase = game.round?.phase;
      if (!phase) activate(aimingAt === null ? 'aim' : 'cast');
      else if (phase === 'strike') activate('strike');
      else if (phase === 'fight') hold = true;
    } else if (!event.repeat && game.round?.phase === 'fight') {
      if (['arrowleft', 'arrowright', 'a', 'd'].includes(key)) {
        event.preventDefault();
        activate(key === 'arrowleft' || key === 'a' ? 'left' : 'right');
      } else if (/^[1-9]$/.test(key) && Number(key) <= skills.length) {
        event.preventDefault();
        activate(`skill:${Number(key) - 1}`);
      }
    }
  });
  window.addEventListener('keyup', event => {
    pressedMovement.delete(event.key.toLowerCase());
    if (event.code === 'Space' && pointerId === null) hold = false;
  });

  function onInactive(): void {
    hold = false;
    pointerId = null;
    resetJoystick();
    pressedMovement.clear();
    if (view === 'fishing' && active() && !paused) {
      paused = true;
      game.pause();
      render();
    }
    updateMusic();
  }
  window.addEventListener('blur', onInactive);
  document.addEventListener('visibilitychange', () => { if (document.hidden) onInactive(); else updateMusic(); });
  window.addEventListener('pagehide', () => game.save());

  function frame(now: number): void {
    const delta = clamp((now - lastFrame) / 1000, 0, .12);
    lastFrame = now;
    if (view === 'fishing' && !paused && !document.hidden && identity) {
      moveAlongShore(delta);
      game.tick(delta, hold && !confirmType);
      const phase = game.round?.phase;
      if (phase !== seenPhase && !game.saveError) {
        seenPhase = phase;
        if (phase === 'strike') {
          playSound(true);
          vibrate(65);
        }
        if (phase === 'won' || phase === 'lost') {
          if (phase === 'won') {
            playSound(true);
            vibrate([40, 45, 70]);
          } else if (game.round?.reason === 'Dây câu bị đứt.') {
            vibrate([55, 35, 35]);
          }
          confirmType = null;
          go('result');
        } else render();
      }
    } else if (now - lastEnergyCheck > 1000 && !paused && !document.hidden) {
      lastEnergyCheck = now;
      const previousEnergy = energyLeft();
      // A zero-length tick refreshes energy without advancing an archived round.
      game.tick(0, false);
      if (energyLeft() !== previousEnergy) game.save();
    }

    const inWorld = world.kind === 'lake';
    const currentRound = game.round;
    const round = inWorld && currentRound?.map === world.map ? currentRound : null;
    const position = round && active() ? (round.phase === 'fight' ? 3 : round.phase === 'strike' ? 2 : 1) : 0;
    const snapshot = online.snapshot();
    const sharesWorld = roomMap === expectedRoom() && snapshot.connected;
    scene.update(delta, {
      distance: round?.distance ?? null, phase: round?.phase ?? 'ready', hold: hold && !paused,
      reducedMotion: preferences.reducedMotion, bank, depth,
      peers: sharesWorld ? snapshot.peers : [],
    });

    if (sharesWorld && now - lastPositionSync > 125) {
      lastPositionSync = now;
      online.position(position, bank, depth, position && round ? Math.round(round.distance) : undefined);
    }
    if (now - lastRoomRefresh > 245) {
      lastRoomRefresh = now;
      refreshRoom();
    }
    if (now - lastHudUpdate >= 29) {
      lastHudUpdate = now;
      updateLive(now);
    }
    requestAnimationFrame(frame);
  }

  go('lobby');
  if (game.recoveredBackup) notice('Đã khôi phục hồ sơ từ bản sao trên thiết bị.');
  requestAnimationFrame(frame);
}
