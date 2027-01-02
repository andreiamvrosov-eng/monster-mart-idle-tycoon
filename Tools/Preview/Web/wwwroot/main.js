// Страница игры: загрузка, WebGL2, звук, касания и сохранение. Одна и та же в браузере, в файле MonsterMart.html и в приложении Android.
// Правила игры, интерфейс и сцена работают в WebAssembly — это тот же код, что лежит в проекте Unity.
const $ = id => document.getElementById(id);
const canvas = $('game'), box = $('screen');
/** Приложение Android: файлы на диске телефона, отклик на касания, размеры выреза экрана. В браузере его нет. */
const app = window.MonsterMartApp || null, phone = app ? JSON.parse(app.info()) : null;
let runtime = null, game = null, low = false, detail = 1, running = false, insets = phone ? phone.insets : null;
if (app) document.documentElement.classList.add('app');

// ---------- тексты страницы (у самой игры свои переводы) ----------
const TEXTS = {
  ru: {
    loading: 'Загружаем магазин…', opening: 'Открываем магазин…', again: 'Обновить', play: 'Играть дальше',
    noGl: 'Здесь нет WebGL 2', noGlText: 'Откройте игру в свежем Chrome, Safari, Firefox или Edge.', noGlApp: 'Видеочип этого телефона не подходит для игры.',
    old: 'Браузер устарел', oldText: 'Обновите его до свежей версии и откройте игру снова.',
    broken: 'Не удалось загрузить игру', brokenText: 'Обновите страницу. Если не поможет, проверьте интернет.', brokenFile: 'Откройте файл ещё раз в Chrome, Edge, Firefox или Safari.', brokenApp: 'Закройте игру и откройте снова. Прогресс сохранён.',
    stopped: 'Игра остановилась', stoppedText: 'Прогресс сохранён. Нажмите «Обновить».',
    bye: 'Магазин закрыт', byeText: 'Прогресс сохранён, вкладку можно закрыть.',
    noSaves: 'Здесь прогресс не сохранится: браузер запретил этой странице хранить данные.',
    controls: 'Управление', click: 'Клик', clickText: 'монеты, полки, касса, кнопки', drag: 'Перетаскивание', dragText: 'осмотреть магазин', wheel: 'Колесо', wheelText: 'приблизить, отдалить, листать списки', escText: 'назад',
    saves: 'Это ранняя версия игры. Прогресс сохраняется сам и только в этом браузере.',
    photoSave: 'Сохранить', photoClose: 'Вернуться в игру', photoText: 'Чтобы сохранить снимок, нажмите «Сохранить» или задержите на нём палец.'
  },
  cs: {
    loading: 'Načítáme obchod…', opening: 'Otevíráme obchod…', again: 'Načíst znovu', play: 'Hrát dál',
    noGl: 'Chybí WebGL 2', noGlText: 'Otevřete hru v novém Chromu, Safari, Firefoxu nebo Edgi.', noGlApp: 'Grafický čip tohoto telefonu hru nezvládne.',
    old: 'Prohlížeč je zastaralý', oldText: 'Aktualizujte ho a otevřete hru znovu.',
    broken: 'Hru se nepodařilo načíst', brokenText: 'Načtěte stránku znovu. Pokud to nepomůže, zkontrolujte internet.', brokenFile: 'Otevřete soubor znovu v Chromu, Edgi, Firefoxu nebo Safari.', brokenApp: 'Zavřete hru a otevřete ji znovu. Postup je uložený.',
    stopped: 'Hra se zastavila', stoppedText: 'Postup je uložený. Klepněte na „Načíst znovu“.',
    bye: 'Obchod je zavřený', byeText: 'Postup je uložený, kartu můžete zavřít.',
    noSaves: 'Tady se postup neuloží: prohlížeč této stránce nedovolil ukládat data.',
    controls: 'Ovládání', click: 'Klik', clickText: 'mince, regály, pokladna, tlačítka', drag: 'Tažení', dragText: 'prohlédnout obchod', wheel: 'Kolečko', wheelText: 'přiblížit, oddálit, posouvat seznamy', escText: 'zpět',
    saves: 'Toto je raná verze hry. Postup se ukládá sám a jen v tomto prohlížeči.',
    photoSave: 'Uložit', photoClose: 'Zpět do hry', photoText: 'Fotku uložíte tlačítkem „Uložit“ nebo podržením prstu na obrázku.'
  },
  en: {
    loading: 'Loading the shop…', opening: 'Opening the shop…', again: 'Reload', play: 'Keep playing',
    noGl: 'WebGL 2 is missing', noGlText: 'Open the game in a recent Chrome, Safari, Firefox or Edge.', noGlApp: 'This phone’s graphics chip cannot run the game.',
    old: 'Your browser is out of date', oldText: 'Update it and open the game again.',
    broken: 'The game did not load', brokenText: 'Reload the page. If that does not help, check your internet connection.', brokenFile: 'Open the file again in Chrome, Edge, Firefox or Safari.', brokenApp: 'Close the game and open it again. Your progress is saved.',
    stopped: 'The game stopped', stoppedText: 'Your progress is saved. Press “Reload”.',
    bye: 'The shop is closed', byeText: 'Your progress is saved. You can close this tab.',
    noSaves: 'Progress will not be saved here: the browser does not let this page store data.',
    controls: 'Controls', click: 'Click', clickText: 'coins, shelves, checkout, buttons', drag: 'Drag', dragText: 'look around the shop', wheel: 'Wheel', wheelText: 'zoom in and out, scroll lists', escText: 'back',
    saves: 'This is an early version of the game. Progress is saved automatically, in this browser only.',
    photoSave: 'Save', photoClose: 'Back to the game', photoText: 'To keep the photo, press “Save” or press and hold the picture.'
  }
};
function savedPrefs() { try { return (app ? app.read('prefs') : localStorage.getItem('monster-mart/prefs')) || ''; } catch { return ''; } }
/** Язык телефона или браузера: игра предложит его во время обучения. Сама она начинается на английском. */
const language = (phone ? phone.language : navigator.language || 'en').toLowerCase().slice(0, 2);
/** Страница говорит на том языке, который игрок выбрал в настройках. */
const chosen = (/^set\.language=(\w+)/m.exec(savedPrefs()) || [])[1], T = TEXTS[chosen] || TEXTS.en;
document.documentElement.lang = TEXTS[chosen] ? chosen : 'en';
for (const e of document.querySelectorAll('[data-text]')) e.textContent = T[e.dataset.text];
$('status').textContent = T.loading;

function message(title, text, button, action) {
  $('loading').hidden = true; $('message').hidden = false; $('messageTitle').textContent = title; $('messageText').textContent = text;
  $('messageButton').textContent = button || ''; $('messageButton').hidden = !button; $('messageButton').onclick = action;
}
const fail = (title, text) => message(title, text, T.again, () => location.reload());

// ---------- WebGL2 ----------
const gl = canvas.getContext('webgl2', { alpha: false, antialias: true, depth: true, stencil: false, powerPreference: 'high-performance' });
const T2D = 0x0DE1, FB = 0x8D40, RB = 0x8D41, VERTEX_FLOATS = 23;
const BLEND = [0, 1, 0x0306, 0x0300, 0x0307, 0x0302, 0x0301, 0x0304, 0x0305, 0x0308, 0x0303];
const DEPTH = [0x0207, 0x0200, 0x0201, 0x0202, 0x0203, 0x0204, 0x0205, 0x0206, 0x0207];
const programs = [], textures = new Map(), meshes = new Map(), targets = new Map();
let nextId = 1, current = null;

function shader(type, source, name) {
  const s = gl.createShader(type); gl.shaderSource(s, source); gl.compileShader(s);
  if (!gl.getShaderParameter(s, gl.COMPILE_STATUS) && !gl.isContextLost()) throw new Error('Шейдер ' + name + ': ' + gl.getShaderInfoLog(s));
  return s;
}
function textureParams(flags) {
  const linear = flags & 1, mips = flags & 4, wrap = flags & 2 ? gl.REPEAT : gl.CLAMP_TO_EDGE;
  gl.texParameteri(T2D, gl.TEXTURE_MIN_FILTER, mips ? gl.LINEAR_MIPMAP_LINEAR : linear ? gl.LINEAR : gl.NEAREST);
  gl.texParameteri(T2D, gl.TEXTURE_MAG_FILTER, linear ? gl.LINEAR : gl.NEAREST);
  gl.texParameteri(T2D, gl.TEXTURE_WRAP_S, wrap); gl.texParameteri(T2D, gl.TEXTURE_WRAP_T, wrap);
}
const gfx = {
  program(name, vertex, fragment, uniforms) {
    const id = gl.createProgram();
    gl.attachShader(id, shader(gl.VERTEX_SHADER, vertex, name)); gl.attachShader(id, shader(gl.FRAGMENT_SHADER, fragment, name)); gl.linkProgram(id);
    if (!gl.getProgramParameter(id, gl.LINK_STATUS) && !gl.isContextLost()) throw new Error('Сборка шейдера ' + name + ': ' + gl.getProgramInfoLog(id));
    programs.push({ id, loc: uniforms.map(u => gl.getUniformLocation(id, u)) });
    return programs.length - 1;
  },
  createTexture() { textures.set(nextId, gl.createTexture()); return nextId++; },
  uploadTexture(id, w, h, channels, data, flags) {
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(T2D, textures.get(id));
    const heap = runtime.localHeapViewU8();
    if (channels === 1) {
      // Одноканальная текстура ведёт себя как Alpha8: белый цвет и прозрачность из файла.
      const wide = new Uint8Array(w * h * 4).fill(255);
      for (let i = 0; i < w * h; i++) wide[i * 4 + 3] = heap[data + i];
      gl.texImage2D(T2D, 0, gl.RGBA8, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, wide);
    } else gl.texImage2D(T2D, 0, gl.RGBA8, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, heap, data);
    textureParams(flags); if (flags & 4) gl.generateMipmap(T2D);
  },
  deleteTexture(id) { gl.deleteTexture(textures.get(id)); textures.delete(id); },
  createMesh() {
    const m = { vao: gl.createVertexArray(), vbo: gl.createBuffer(), ibo: gl.createBuffer() };
    gl.bindVertexArray(m.vao); gl.bindBuffer(gl.ARRAY_BUFFER, m.vbo); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, m.ibo);
    let offset = 0;
    [3, 3, 4, 4, 4, 4, 1].forEach((size, i) => { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, size, gl.FLOAT, false, VERTEX_FLOATS * 4, offset); offset += size * 4; });
    meshes.set(nextId, m); return nextId++;
  },
  uploadMesh(id, vertices, floats, indices, count, dynamic) {
    const m = meshes.get(id), usage = dynamic ? gl.DYNAMIC_DRAW : gl.STATIC_DRAW;
    gl.bindVertexArray(m.vao); gl.bindBuffer(gl.ARRAY_BUFFER, m.vbo);
    if (floats) gl.bufferData(gl.ARRAY_BUFFER, runtime.localHeapViewF32(), usage, vertices >> 2, floats);
    if (count) gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, runtime.localHeapViewI32(), usage, indices >> 2, count);
  },
  deleteMesh(id) { const m = meshes.get(id); if (!m) return; gl.deleteBuffer(m.vbo); gl.deleteBuffer(m.ibo); gl.deleteVertexArray(m.vao); meshes.delete(id); },
  createTarget(w, h, texture) {
    const tex = textures.get(texture); gl.bindTexture(T2D, tex);
    gl.texImage2D(T2D, 0, gl.RGBA8, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, null); textureParams(1 | 4); gl.generateMipmap(T2D);
    const t = { w, h, texture, fbo: gl.createFramebuffer(), resolve: gl.createFramebuffer(), color: gl.createRenderbuffer(), depth: gl.createRenderbuffer() };
    gl.bindFramebuffer(FB, t.fbo);
    gl.bindRenderbuffer(RB, t.color); gl.renderbufferStorageMultisample(RB, 4, gl.RGBA8, w, h); gl.framebufferRenderbuffer(FB, gl.COLOR_ATTACHMENT0, RB, t.color);
    gl.bindRenderbuffer(RB, t.depth); gl.renderbufferStorageMultisample(RB, 4, gl.DEPTH_COMPONENT24, w, h); gl.framebufferRenderbuffer(FB, gl.DEPTH_ATTACHMENT, RB, t.depth);
    gl.bindFramebuffer(FB, t.resolve); gl.framebufferTexture2D(FB, gl.COLOR_ATTACHMENT0, T2D, tex, 0); gl.bindFramebuffer(FB, null);
    targets.set(nextId, t); return nextId++;
  },
  deleteTarget(id) { const t = targets.get(id); if (!t) return; gl.deleteFramebuffer(t.fbo); gl.deleteFramebuffer(t.resolve); gl.deleteRenderbuffer(t.color); gl.deleteRenderbuffer(t.depth); targets.delete(id); },
  submit(commands, count, data) {
    const C = runtime.localHeapViewI32(), F = runtime.localHeapViewF32(), end = (commands >> 2) + count;
    let i = commands >> 2, k = data >> 2;
    while (i < end) switch (C[i++]) {
      case 1: gl.bindFramebuffer(FB, targets.get(C[i++]).fbo); break;
      case 2: gl.viewport(C[i], C[i + 1], C[i + 2], C[i + 3]); i += 4; break;
      case 3: {
        const m = C[i++]; gl.colorMask(true, true, true, true); gl.depthMask(true); gl.clearColor(F[k], F[k + 1], F[k + 2], F[k + 3]); k += 4;
        gl.clear((m & 1 ? gl.COLOR_BUFFER_BIT : 0) | (m & 2 ? gl.DEPTH_BUFFER_BIT : 0)); break;
      }
      case 4: {
        if (C[i]) { gl.enable(gl.BLEND); gl.blendFuncSeparate(BLEND[C[i + 1]], BLEND[C[i + 2]], BLEND[C[i + 3]], BLEND[C[i + 4]]); } else gl.disable(gl.BLEND);
        const write = C[i + 5], test = C[i + 6], cull = C[i + 7], mask = C[i + 8];
        if (!write && (test === 8 || test === 0)) gl.disable(gl.DEPTH_TEST); else { gl.enable(gl.DEPTH_TEST); gl.depthFunc(DEPTH[test]); }
        gl.depthMask(!!write);
        if (cull) { gl.enable(gl.CULL_FACE); gl.cullFace(cull === 1 ? gl.FRONT : gl.BACK); } else gl.disable(gl.CULL_FACE);
        gl.colorMask(!!(mask & 8), !!(mask & 4), !!(mask & 2), !!(mask & 1)); i += 9; break;
      }
      case 5: current = programs[C[i++]]; gl.useProgram(current.id); break;
      case 6: gl.uniform4fv(current.loc[C[i]], F, k, 4 * C[i + 1]); k += 4 * C[i + 1]; i += 2; break;
      case 7: gl.uniformMatrix4fv(current.loc[C[i]], false, F, k, 16 * C[i + 1]); k += 16 * C[i + 1]; i += 2; break;
      case 8: gl.activeTexture(gl.TEXTURE0 + C[i]); gl.bindTexture(T2D, textures.get(C[i + 2])); gl.uniform1i(current.loc[C[i + 1]], C[i]); i += 3; break;
      case 9: gl.bindVertexArray(meshes.get(C[i]).vao); gl.drawElements(gl.TRIANGLES, C[i + 2], gl.UNSIGNED_INT, C[i + 1] * 4); i += 3; break;
      case 10: {
        const t = targets.get(C[i++]);
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER, t.fbo); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, t.resolve); gl.blitFramebuffer(0, 0, t.w, t.h, 0, 0, t.w, t.h, gl.COLOR_BUFFER_BIT, gl.NEAREST);
        gl.bindTexture(T2D, textures.get(t.texture)); gl.generateMipmap(T2D); gl.bindFramebuffer(FB, null); break;
      }
      case 11: gl.uniform1f(current.loc[C[i++]], F[k]); k++; break;
      case 12: gl.uniform2f(current.loc[C[i++]], F[k], F[k + 1]); k += 2; break;
      case 13: gl.uniform3f(current.loc[C[i++]], F[k], F[k + 1], F[k + 2]); k += 3; break;
      default: throw new Error('Неизвестная команда графики');
    }
  }
};

// ---------- звук ----------
const audio = (() => {
  let ctx = null; const clips = new Map(), voices = new Map(), waiting = new Map(), songs = new Map(); let next = 1;
  try { ctx = new (window.AudioContext || window.webkitAudioContext)(); } catch { ctx = null; }
  function start(id, path, clip, volume, pitch, loop) {
    const source = ctx.createBufferSource(), gain = ctx.createGain();
    source.buffer = clip.buffer; source.playbackRate.value = pitch; gain.gain.value = volume; source.loop = loop;
    if (clip.loop) { source.loopStart = clip.loop[0]; source.loopEnd = clip.loop[0] + clip.loop[1]; }
    source.connect(gain); gain.connect(ctx.destination); source.onended = () => voices.delete(id);
    source.start(0, clip.loop ? clip.loop[0] : 0); voices.set(id, { source, gain, path: loop ? path : null });
  }
  /** Короткие звуки сжаты вчетверо (IMA ADPCM). Браузеры такой формат не читают, поэтому распаковываем сами. */
  function unpackSound(bytes) {
    const v = new DataView(bytes); let rate = 0, block = 0, total = 0;
    for (let at = 12; at + 8 <= bytes.byteLength;) {
      const id = v.getUint32(at), size = v.getUint32(at + 4, true), body = at + 8;
      if (id === 0x666d7420) { rate = v.getUint32(body + 4, true); block = v.getUint16(body + 12, true); }
      else if (id === 0x66616374) total = v.getUint32(body, true);
      else if (id === 0x64617461) {
        const buffer = ctx.createBuffer(1, total, rate), out = buffer.getChannelData(0), end = Math.min(body + size, bytes.byteLength);
        for (let from = body, n = 0; from + 4 <= end && n < total; from += block) {
          let value = v.getInt16(from, true), index = v.getUint8(from + 2); out[n++] = value / 32768;
          for (let i = from + 4, last = Math.min(end, from + block); i < last; i++) {
            const pair = v.getUint8(i);
            for (let shift = 0; shift < 8 && n < total; shift += 4) {
              const code = pair >> shift & 15, step = STEPS[index];
              const change = (step >> 3) + (code & 1 ? step >> 2 : 0) + (code & 2 ? step >> 1 : 0) + (code & 4 ? step : 0);
              value = Math.max(-32768, Math.min(32767, code & 8 ? value - change : value + change));
              index = Math.max(0, Math.min(88, index + (code & 4 ? ((code & 3) + 1) * 2 : -1))); out[n++] = value / 32768;
            }
          }
        }
        return buffer;
      }
      at = body + size + (size & 1);
    }
    throw new Error('Звук повреждён');
  }
  const STEPS = '7 8 9 10 11 12 13 14 16 17 19 21 23 25 28 31 34 37 41 45 50 55 60 66 73 80 88 97 107 118 130 143 157 173 190 209 230 253 279 307 337 371 408 449 494 544 598 658 724 796 876 963 1060 1166 1282 1411 1552 1707 1878 2066 2272 2499 2749 3024 3327 3660 4026 4428 4871 5358 5894 6484 7132 7845 8630 9493 10442 11487 12635 13899 15289 16818 18500 20350 22385 24623 27086 29794 32767'.split(' ').map(Number);
  /** Мелодии раскодируются, только когда зазвучат: все десять миров сразу заняли бы больше ста мегабайт. */
  async function prepare(path) {
    const song = songs.get(path); if (!song || song.busy || clips.has(path)) return;
    song.busy = true;
    try {
      const buffer = await ctx.decodeAudioData(song.bytes.slice(0));
      if (![...waiting.values()].some(w => w.path === path)) return;
      const clip = { buffer, loop: song.loop }; clips.set(path, clip);
      for (const [id, w] of waiting) if (w.path === path) { waiting.delete(id); start(id, path, clip, w.volume, w.pitch, true); }
    } catch { } finally { song.busy = false; }
  }
  return {
    async add(path, bytes) { if (ctx) clips.set(path, { buffer: unpackSound(bytes) }); },
    song(path, bytes, loop) { songs.set(path, { bytes, loop, busy: false }); },
    wake(on) { if (ctx && !(on && (document.hidden || paused))) (on ? ctx.resume() : ctx.suspend()).catch(() => { }); },
    play(path, volume, pitch, loop) {
      if (!ctx) return 0;
      const clip = clips.get(path), id = next++;
      if (!clip) { if (songs.has(path)) { waiting.set(id, { path, volume, pitch }); prepare(path); } return id; }
      // Пока браузер не разрешил звук, короткие эффекты пропускаем, чтобы они не прозвучали все разом.
      if (ctx.state === 'running' || loop) start(id, path, clip, volume, pitch, loop);
      return id;
    },
    stop(id) {
      waiting.delete(id); const v = voices.get(id); if (!v) return;
      voices.delete(id); v.source.onended = null; v.source.stop();
      if (v.path && songs.has(v.path) && ![...voices.values()].some(x => x.path === v.path)) clips.delete(v.path);
    },
    volume(id, x) { const v = voices.get(id), w = waiting.get(id); if (v) v.gain.gain.value = x; else if (w) w.volume = x; },
    pitch(id, x) { const v = voices.get(id), w = waiting.get(id); if (v) v.source.playbackRate.value = x; else if (w) w.pitch = x; },
    playing: id => voices.has(id) || waiting.has(id),
    length(path) { const c = clips.get(path), s = songs.get(path); return s ? s.loop[1] : c ? c.buffer.duration : 1; },
    state: () => ({ state: ctx ? ctx.state : 'none', clips: clips.size, voices: voices.size })
  };
})();

// ---------- сохранение: память страницы и копия в браузере или на диске телефона ----------
const store = (() => {
  const prefix = 'monster-mart/', memory = new Map();
  const quiet = f => { try { f(); return true; } catch { return false; } };
  const disk = app || {
    list: () => Object.keys(localStorage).filter(k => k.startsWith(prefix)).map(k => k.slice(prefix.length)).join('\n'),
    read: k => localStorage.getItem(prefix + k), write: (k, v) => localStorage.setItem(prefix + k, v), remove: k => localStorage.removeItem(prefix + k)
  };
  quiet(() => { for (const k of disk.list().split('\n')) { const v = k && disk.read(k); if (v !== '' && v != null) memory.set(k, v); } });
  return {
    works: !!app || quiet(() => { disk.write('check', '1'); disk.remove('check'); }),
    get: k => memory.has(k) ? memory.get(k) : null,
    set(k, v) { memory.set(k, v); quiet(() => disk.write(k, v)); },
    remove(k) { memory.delete(k); quiet(() => disk.remove(k)); },
    names: () => [...memory.keys()].join('\n'),
    all: () => Object.fromEntries(memory),
    restore(saved) { if (!memory.size && saved) for (const [k, v] of Object.entries(saved)) this.set(k, String(v)); }
  };
})();

const sys = {
  log(type, text) { (type === 0 || type === 4 ? console.error : type === 2 ? console.warn : console.log)(text); },
  haptic(kind) { try { if (app) app.haptic(kind); else if (navigator.vibrate) navigator.vibrate(kind === 3 ? 8 : kind === 1 ? 14 : 28); } catch { } },
  quality(isLow) { low = isLow; layout(); },
  online: () => navigator.onLine !== false,
  // Напоминания о подарке умеет показывать только приложение.
  noticeState: () => app ? app.noticeState() : 0,
  noticeAsk() { if (app) app.noticeAsk(); },
  notice(seconds, title, text) { if (app) app.notice(Math.round(seconds), title, text); },
  canShare: () => true,
  share(bar, text) { wish = { bar, text }; },
  /** Точное время для ежедневного подарка. Приложение спрашивает сервер само, сайт — свой же сервер, файл — открытый сервер времени. Данные игрока не передаются. */
  async time(id) {
    if (app) return app.time(id);
    const own = location.protocol.startsWith('http');
    try {
      const reply = await fetch(own ? 'icon.png' : 'https://1.1.1.1/cdn-cgi/trace', { method: own ? 'HEAD' : 'GET', cache: 'no-store', credentials: 'omit', signal: AbortSignal.timeout ? AbortSignal.timeout(8000) : undefined });
      const seconds = own ? Date.parse(reply.headers.get('date')) / 1000 : +(/^ts=([\d.]+)/m.exec(await reply.text()) || [])[1];
      game.Time(id, reply.status, seconds || 0);
    } catch { game.Time(id, 0, 0); }
  },
  quit() {
    if (app) return app.quit();
    message(T.bye, T.byeText, T.play, () => { $('message').hidden = true; pause(false); });
    pause(true);
  }
};

// ---------- снимок магазина ----------
/** Просьба игры поделиться снимком. Картинку берём сразу после отрисовки кадра: позже браузер её уже сотрёт. */
let wish = null;
/** На личной странице Claude обычная ссылка файл не сохраняет, там это делает сама страница. В остальных местах её нет. */
let saver = null;
if (window.claude && claude.use) claude.use('downloads').then(x => { saver = x; }, () => { });
function takePhoto() {
  const { bar, text } = wish, w = canvas.width, h = canvas.height, k = Math.max(1, 1080 / w), shot = document.createElement('canvas'); wish = null;
  // Слабый телефон рисует игру мельче, но снимок всегда чёткий: для него один кадр рисуется в полном размере.
  if (k > 1) redraw(1080, Math.round(h * k));
  shot.width = canvas.width; shot.height = Math.max(16, canvas.height - Math.round(bar * k)); shot.getContext('2d').drawImage(canvas, 0, 0);
  if (k > 1) redraw(w, h);
  shot.toBlob(async picture => { const code = picture ? await sendPhoto(picture, text) : 3; if (running) game.Shared(code); }, 'image/jpeg', 0.92);
}
/** Отдаёт снимок системному окну «Поделиться». Где его нет, показывает картинку, чтобы её можно было сохранить. Никуда сама не отправляет. */
async function sendPhoto(picture, text) {
  try {
    if (app) {
      const reader = new FileReader(); await new Promise((done, failed) => { reader.onload = done; reader.onerror = failed; reader.readAsDataURL(picture); });
      return app.share(reader.result.slice(reader.result.indexOf(',') + 1), text) ? 0 : 3;
    }
    const file = new File([picture], 'monster-mart.jpg', { type: 'image/jpeg' });
    if (navigator.canShare && navigator.canShare({ files: [file] })) { await navigator.share({ files: [file], text }); return 0; }
  } catch (e) { if (e.name === 'AbortError') return 2; if (app) return 3; }
  const url = URL.createObjectURL(picture); $('photoImage').src = $('photoSave').href = url; $('photo').hidden = false;
  $('photoSave').onclick = e => { if (saver) { e.preventDefault(); saver.save({ filename: 'monster-mart.jpg', data: picture }).catch(() => { }); } };
  $('photoClose').onclick = () => { $('photo').hidden = true; $('photoImage').removeAttribute('src'); URL.revokeObjectURL(url); };
  return 0;
}

// ---------- экран ----------
function layout() {
  const w = box.clientWidth, h = box.clientHeight; if (!w || !h) return;
  // Рисуем немного крупнее, чем показываем: края ровнее. Верхняя граница бережёт слабые видеочипы.
  const wide = Math.round(detail * (low ? 540 : Math.min(1080, Math.max(720, w * Math.min(window.devicePixelRatio || 1, 2.5)))));
  const pw = wide, ph = Math.round(wide * h / w), edges = safe(pw / w), key = [pw, ph, ...edges].join();
  if (layout.last === key) return;
  layout.last = key;
  if (canvas.width !== pw || canvas.height !== ph) { canvas.width = pw; canvas.height = ph; }
  if (game && layout.started) game.Resize(pw, ph, ...edges);
}
/** Один кадр в другом размере. */
function redraw(w, h) { canvas.width = w; canvas.height = h; game.Resize(w, h, ...safe(w / box.clientWidth)); game.Frame(0.05); }
/** Отступы слева, сверху, справа и снизу в точках картинки: туда игра не ставит кнопки. */
function safe(scale) {
  if (insets) return insets.map(x => Math.round(x / (window.devicePixelRatio || 1) * scale));
  const s = getComputedStyle($('safe'));
  return [s.paddingLeft, s.paddingTop, s.paddingRight, s.paddingBottom].map(x => Math.round((parseFloat(x) || 0) * scale));
}

// ---------- пауза ----------
let paused = false;
function pause(on) {
  if (!layout.started || paused === on) return;
  paused = on; if (running) game.Pause(on); audio.wake(!on);
}

// ---------- ввод ----------
function bindInput() {
  const fingers = new Map();
  const place = e => { const r = canvas.getBoundingClientRect(); return [(e.clientX - r.left) * canvas.width / r.width, canvas.height - (e.clientY - r.top) * canvas.height / r.height]; };
  const send = (e, slot, phase) => game.Touch(slot, phase, ...place(e));
  canvas.addEventListener('pointerdown', e => {
    if (e.button > 0) return; let slot = 0; while ([...fingers.values()].includes(slot)) slot++;
    fingers.set(e.pointerId, slot); try { canvas.setPointerCapture(e.pointerId); } catch { } send(e, slot, 0); e.preventDefault();
  });
  canvas.addEventListener('pointermove', e => { if (fingers.has(e.pointerId)) send(e, fingers.get(e.pointerId), 1); });
  const up = e => { if (!fingers.has(e.pointerId)) return; send(e, fingers.get(e.pointerId), 2); fingers.delete(e.pointerId); };
  canvas.addEventListener('pointerup', up); canvas.addEventListener('pointercancel', up);
  canvas.addEventListener('wheel', e => { game.Wheel(Math.max(-3, Math.min(3, -e.deltaY / 100)), ...place(e)); e.preventDefault(); }, { passive: false });
  canvas.addEventListener('contextmenu', e => e.preventDefault());
  addEventListener('keydown', e => { if (e.key === 'Escape' && !e.repeat) game.Back(true); }); addEventListener('keyup', e => { if (e.key === 'Escape') game.Back(false); });
  for (const type of ['pointerdown', 'pointerup', 'keydown']) addEventListener(type, () => audio.wake(true), true);
}

// ---------- загрузка ----------
// Все файлы игры лежат одним блоком: внутри этой страницы, рядом с ней в виде текста или как есть в приложении.
const progress = { total: 1, got: 0, add(n) { this.got += n; const k = Math.min(1, this.got / this.total); $('bar').style.width = (k * 100).toFixed(1) + '%'; $('percent').textContent = Math.round(k * 100) + '%'; } };
async function download(url) {
  const response = await fetch(url); if (!response.ok) throw new Error(url + ': ' + response.status);
  const reader = response.body.getReader(), parts = []; let size = 0;
  for (; ;) { const { done, value } = await reader.read(); if (done) break; parts.push(value); size += value.length; progress.add(value.length); }
  const all = new Uint8Array(size); let at = 0; for (const p of parts) { all.set(p, at); at += p.length; } return all;
}
const STEP = 1 << 20;
/** Разбирает текст по частям, чтобы полоса загрузки двигалась. */
async function fromBase64(size, piece) {
  const tail = piece(size - 2, size), bytes = new Uint8Array(size / 4 * 3 - (tail === '==' ? 2 : tail[1] === '=' ? 1 : 0));
  for (let from = 0, to = 0; from < size; from += STEP) {
    const raw = atob(piece(from, Math.min(size, from + STEP))); for (let i = 0; i < raw.length; i++) bytes[to++] = raw.charCodeAt(i);
    if (inside) { progress.add(STEP); await nextPaint(); }
  }
  return bytes;
}
const inflate = async (...parts) => new Uint8Array(await new Response(new Blob(parts).stream().pipeThrough(new DecompressionStream('deflate-raw'))).arrayBuffer());
const nextPaint = () => new Promise(r => { const t = setTimeout(r, 100); requestAnimationFrame(() => { clearTimeout(t); setTimeout(r, 0); }); });
const inside = $('pack');
async function unpack() {
  let bytes;
  if (inside) { const text = inside.textContent; progress.total = text.length; bytes = await inflate(await fromBase64(text.length, (a, b) => text.slice(a, b))); inside.remove(); }
  else {
    const { url, size } = document.querySelector('meta[name=pack]').dataset; progress.total = +size;
    if (!url.endsWith('.txt')) bytes = await download(url);
    else {
      const parts = [], ascii = new TextDecoder('ascii');
      for (const name of url.split(' ')) { const text = await download(name); parts.push(await fromBase64(text.length, (a, b) => ascii.decode(text.subarray(a, b)))); }
      bytes = await inflate(...parts);
    }
  }
  const head = 4 + new DataView(bytes.buffer, bytes.byteOffset).getUint32(0, true), info = JSON.parse(new TextDecoder().decode(bytes.subarray(4, head)));
  return { ...info, files: new Map(info.files.map(([name, from, size]) => [name, bytes.subarray(head + from, head + from + size)])) };
}

async function start(state) {
  if (!window.DecompressionStream || !window.WebAssembly) return fail(T.old, T.oldText);
  if (!gl) return message(T.noGl, app ? T.noGlApp : T.noGlText);
  store.restore(state && state.saves);
  await nextPaint();
  let pack = await unpack(); const { files, version, music } = pack, engine = name => files.get('engine/' + name);
  $('status').textContent = T.opening; await nextPaint();
  const script = name => URL.createObjectURL(new Blob([engine(name)], { type: 'text/javascript' }));
  const { dotnet } = await import(inside ? script('dotnet.js') : './engine/dotnet.js');
  runtime = await dotnet.withResourceLoader((type, name) => {
    if (type === 'dotnetjs') return inside ? script(name) : null;
    const file = engine(name); return file ? Promise.resolve(new Response(file, { headers: { 'content-type': 'application/wasm' } })) : null;
  }).withApplicationArguments().create();
  runtime.setModuleImports('mm', { gfx, audio, store, sys });
  const exports = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName); game = exports.MonsterMart.Preview.Program;
  await runtime.runMain();
  const sounds = [], nothing = new Uint8Array(0);
  for (const [name, bytes] of files) {
    if (!name.startsWith('game/')) continue;
    const path = name.slice(5), isSound = /\.(wav|mp3)$/.test(path);
    game.AddFile(path, isSound ? nothing : bytes);
    if (path.endsWith('.wav')) sounds.push(audio.add(path, bytes.slice().buffer).catch(() => { }));
  }
  for (const [path, loop] of music) audio.song(path, files.get('game/' + path).slice().buffer, loop);
  files.clear(); pack = null;
  await Promise.all(sounds); await nextPaint();
  gl.frontFace(gl.CW); gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
  // Компьютер с четырьмя потоками справляется лучше телефона с четырьмя ядрами.
  const cores = phone ? phone.cores : Math.max(navigator.hardwareConcurrency || 6, matchMedia('(pointer: coarse)').matches ? 1 : 6);
  const memory = phone ? phone.memory : Math.round((navigator.deviceMemory || 6) * 1000);
  layout(); game.Start(version, language, memory, cores, canvas.width, canvas.height, ...safe(canvas.width / box.clientWidth)); layout.started = true;
  bindInput(); new ResizeObserver(layout).observe(box); addEventListener('resize', layout);
  let last = performance.now(), shown = false, spent = 0, worst = 0, frames = 0, since = last;
  running = true;
  const frame = now => {
    if (!running) return;
    requestAnimationFrame(frame);
    if (paused) { last = now; return; }
    const begin = performance.now();
    try { game.Frame(Math.max(0, now - last) / 1000); if (wish) takePhoto(); } catch (e) { running = false; console.error(e); return fail(T.stopped, T.stoppedText); }
    last = now; const ms = performance.now() - begin; spent += ms; worst = Math.max(worst, ms); frames++;
    if (!shown) { shown = true; $('loading').classList.add('gone'); setTimeout(() => { $('loading').hidden = true; }, 400); if (!store.works) warn(T.noSaves); }
  };
  requestAnimationFrame(t => { last = t; frame(t); });
  // Если видеочип не успевает, уменьшаем разрешение картинки: управление важнее резкости.
  let beats = 0; const beat = () => { beats++; requestAnimationFrame(beat); }; requestAnimationFrame(beat);
  setInterval(() => { const rate = beats / 4; beats = 0; if (!document.hidden && !paused && rate < 24 && detail > 0.6) { detail *= 0.85; layout(); } }, 4000);
  document.addEventListener('visibilitychange', () => pause(document.hidden));
  addEventListener('pagehide', () => pause(true)); addEventListener('pageshow', () => pause(document.hidden));
  if (document.hidden) pause(true);
  // Телефон может отобрать видеопамять, пока игра свёрнута. Прогресс уже сохранён, поэтому открываем её заново.
  canvas.addEventListener('webglcontextlost', e => {
    e.preventDefault(); if (!running) return; pause(true); running = false;
    const recent = Date.now() - ((history.state && history.state.lost) || 0) < 60000;
    if (recent) return fail(T.stopped, T.stoppedText);
    history.replaceState({ lost: Date.now() }, '');
    if (document.hidden) document.addEventListener('visibilitychange', () => location.reload(), { once: true }); else location.reload();
  });
  window.claude?.hot?.snapshot?.(() => { game.Pause(true); game.Pause(false); return { saves: store.all() }; });
  window.monsterMart = {
    // Для оболочки Android.
    pause, insets(...edges) { insets = edges; layout(); },
    time(id, code, seconds) { if (running) game.Time(id, code, seconds); },
    back() { if (!running) return false; game.Back(true); setTimeout(() => game.Back(false), 50); return true; },
    // Диагностика для разработчика: monsterMart.stats() в консоли браузера. Изменить игру отсюда нельзя.
    stats() {
      const [calls, triangles, errors, objects, memory] = game.Stats().split(';').map(Number), now = performance.now();
      const r = { calls, triangles, errors, objects, memory, fps: +(frames * 1000 / (now - since)).toFixed(1), frameMs: +(spent / Math.max(1, frames)).toFixed(2), worstMs: +worst.toFixed(1), size: canvas.width + 'x' + canvas.height, sound: audio.state(), saves: store.works };
      spent = worst = frames = 0; since = now; return r;
    }
  };
}
function warn(text) { const n = $('note'); n.textContent = text; n.hidden = false; setTimeout(() => { n.hidden = true; }, 9000); }

const boot = state => start(state).catch(e => { console.error(e); fail(T.broken, app ? T.brokenApp : inside ? T.brokenFile : T.brokenText); });
if (window.claude?.hot?.ready) window.claude.hot.ready(boot); else boot(window.claude?.hot?.data ?? {});
