// Браузерная часть стенда: загрузка, WebGL2, звук, касания и сохранение.
// Правила игры, интерфейс и сцена работают в WebAssembly — это тот же код, что лежит в проекте Unity.
const $ = id => document.getElementById(id);
const canvas = $('game'), box = $('screen');
let runtime = null, game = null, low = false, detail = 1;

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
  let ctx = null; const clips = new Map(), voices = new Map(), waiting = new Map(); let next = 1;
  try { ctx = new (window.AudioContext || window.webkitAudioContext)(); } catch { ctx = null; }
  function start(id, clip, volume, pitch, loop) {
    const source = ctx.createBufferSource(), gain = ctx.createGain();
    source.buffer = clip.buffer; source.playbackRate.value = pitch; gain.gain.value = volume; source.loop = loop;
    if (clip.loop) { source.loopStart = clip.loop[0]; source.loopEnd = clip.loop[0] + clip.loop[1]; }
    source.connect(gain); gain.connect(ctx.destination); source.onended = () => voices.delete(id);
    source.start(0, clip.loop ? clip.loop[0] : 0); voices.set(id, { source, gain });
  }
  return {
    async add(path, bytes, loop) {
      if (!ctx) return;
      const buffer = await ctx.decodeAudioData(bytes); clips.set(path, { buffer, loop });
      for (const [id, w] of waiting) if (w.path === path) { waiting.delete(id); start(id, clips.get(path), w.volume, w.pitch, true); }
    },
    wake(on) { if (ctx && !document.hidden === on) (on ? ctx.resume() : ctx.suspend()).catch(() => { }); },
    play(path, volume, pitch, loop) {
      if (!ctx) return 0;
      const clip = clips.get(path), id = next++;
      if (!clip) { if (loop) waiting.set(id, { path, volume, pitch }); return id; }
      // Пока браузер не разрешил звук, короткие эффекты пропускаем, чтобы они не прозвучали все разом.
      if (ctx.state === 'running' || loop) start(id, clip, volume, pitch, loop);
      return id;
    },
    stop(id) { waiting.delete(id); const v = voices.get(id); if (v) { voices.delete(id); v.source.onended = null; v.source.stop(); } },
    volume(id, x) { const v = voices.get(id), w = waiting.get(id); if (v) v.gain.gain.value = x; else if (w) w.volume = x; },
    pitch(id, x) { const v = voices.get(id), w = waiting.get(id); if (v) v.source.playbackRate.value = x; else if (w) w.pitch = x; },
    playing: id => voices.has(id) || waiting.has(id),
    length(path) { const c = clips.get(path); return c ? c.loop ? c.loop[1] : c.buffer.duration : 1; },
    state: () => ({ state: ctx ? ctx.state : 'none', clips: clips.size, voices: voices.size })
  };
})();

// ---------- сохранение: память страницы и копия в браузере ----------
const store = (() => {
  const prefix = 'monster-mart/', memory = new Map();
  try { for (let i = 0; i < localStorage.length; i++) { const k = localStorage.key(i); if (k.startsWith(prefix)) memory.set(k.slice(prefix.length), localStorage.getItem(k)); } } catch { }
  const quiet = f => { try { f(); } catch { } };
  return {
    get: k => memory.has(k) ? memory.get(k) : null,
    set(k, v) { memory.set(k, v); quiet(() => localStorage.setItem(prefix + k, v)); },
    remove(k) { memory.delete(k); quiet(() => localStorage.removeItem(prefix + k)); },
    names: () => [...memory.keys()].join('\n'),
    all: () => Object.fromEntries(memory),
    restore(saved) { if (!memory.size && saved) for (const [k, v] of Object.entries(saved)) this.set(k, String(v)); }
  };
})();

const sys = {
  log(type, text) { (type === 0 || type === 4 ? console.error : type === 2 ? console.warn : console.log)(text); },
  vibrate(ms) { try { navigator.vibrate && navigator.vibrate(ms); } catch { } },
  quality(isLow) { low = isLow; layout(); }
};

// ---------- экран ----------
function layout() {
  const w = box.clientWidth, h = box.clientHeight; if (!w || !h) return;
  // Рисуем немного крупнее, чем показываем: края ровнее. Верхняя граница бережёт слабые видеочипы.
  const wide = Math.round(detail * (low ? 540 : Math.min(1080, Math.max(720, w * Math.min(window.devicePixelRatio || 1, 2.5)))));
  const pw = wide, ph = Math.round(wide * h / w);
  if (canvas.width === pw && canvas.height === ph) return;
  canvas.width = pw; canvas.height = ph; if (game) game.Resize(pw, ph);
}

// ---------- ввод ----------
function bindInput() {
  const fingers = new Map();
  const send = (e, slot, phase) => { const r = canvas.getBoundingClientRect(); game.Touch(slot, phase, (e.clientX - r.left) * canvas.width / r.width, canvas.height - (e.clientY - r.top) * canvas.height / r.height); };
  canvas.addEventListener('pointerdown', e => {
    if (e.button > 0) return; let slot = 0; while ([...fingers.values()].includes(slot)) slot++;
    fingers.set(e.pointerId, slot); try { canvas.setPointerCapture(e.pointerId); } catch { } send(e, slot, 0); e.preventDefault();
  });
  canvas.addEventListener('pointermove', e => { if (fingers.has(e.pointerId)) send(e, fingers.get(e.pointerId), 1); });
  const up = e => { if (!fingers.has(e.pointerId)) return; send(e, fingers.get(e.pointerId), 2); fingers.delete(e.pointerId); };
  canvas.addEventListener('pointerup', up); canvas.addEventListener('pointercancel', up);
  canvas.addEventListener('wheel', e => { game.Wheel(Math.max(-3, Math.min(3, -e.deltaY / 100))); e.preventDefault(); }, { passive: false });
  canvas.addEventListener('contextmenu', e => e.preventDefault());
  addEventListener('keydown', e => { if (e.key === 'Escape' && !e.repeat) game.Back(true); }); addEventListener('keyup', e => { if (e.key === 'Escape') game.Back(false); });
  for (const type of ['pointerdown', 'pointerup', 'keydown']) addEventListener(type, () => audio.wake(true), true);
}

// ---------- загрузка ----------
const progress = { total: 1, got: 0, add(n) { this.got += n; const k = Math.min(1, this.got / this.total); $('bar').style.width = (k * 100).toFixed(1) + '%'; $('percent').textContent = Math.round(k * 100) + '%'; } };
async function download(url, count = true) {
  const response = await fetch(url); if (!response.ok) throw new Error(url + ': ' + response.status);
  if (!response.body) { const b = new Uint8Array(await response.arrayBuffer()); if (count) progress.add(b.length); return b; }
  const reader = response.body.getReader(), parts = []; let size = 0;
  for (; ;) { const { done, value } = await reader.read(); if (done) break; parts.push(value); size += value.length; if (count) progress.add(value.length); }
  const all = new Uint8Array(size); let at = 0; for (const p of parts) { all.set(p, at); at += p.length; } return all;
}
const readJson = async url => JSON.parse(new TextDecoder().decode(await download(url)));
function fromBase64(text) { const raw = atob(text), bytes = new Uint8Array(raw.length); for (let i = 0; i < raw.length; i++) bytes[i] = raw.charCodeAt(i); return bytes; }
/** Модели лежат одним сжатым блоком со списком [имя, начало, длина]. */
async function unpack(pack) {
  const stream = new Blob([fromBase64(pack.data)]).stream().pipeThrough(new DecompressionStream('deflate-raw'));
  const all = new Uint8Array(await new Response(stream).arrayBuffer());
  return pack.files.map(([name, from, size]) => [name, all.subarray(from, from + size)]);
}
const nextPaint = () => new Promise(r => requestAnimationFrame(() => setTimeout(r, 0)));

function fail(title, text) { $('loading').hidden = true; $('error').hidden = false; $('errorTitle').textContent = title; $('errorText').textContent = text; }

async function start(state) {
  if (!gl) return fail('Здесь нет WebGL 2', 'Откройте страницу в свежем Chrome, Safari, Firefox или Edge.');
  if (!window.DecompressionStream || !window.WebAssembly) return fail('Браузер устарел', 'Обновите его до свежей версии и откройте страницу снова.');
  store.restore(state && state.saves);
  const index = await (await fetch('files.json')).json(); progress.total = index.total;
  const [modules, models, media, { dotnet }] = await Promise.all([
    Promise.all(index.code.map(async name => [name, await download('engine/' + name)])), readJson('models.json').then(unpack), readJson('media.json'), import('./engine/dotnet.js')]);
  const code = new Map(modules);
  $('status').textContent = 'Открываем магазин…'; await nextPaint();
  runtime = await dotnet
    .withResourceLoader((type, name) => { const file = code.get(name); return file ? Promise.resolve(new Response(file, { headers: { 'content-type': 'application/wasm' } })) : null; })
    .withApplicationArguments()
    .create();
  runtime.setModuleImports('mm', { gfx, audio, store, sys });
  const exports = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName); game = exports.MonsterMart.Preview.Program;
  await runtime.runMain();
  code.clear();
  const sounds = [];
  for (const [path, bytes] of models) game.AddFile(path, bytes);
  for (const [path, text] of Object.entries(index.texts)) game.AddFile(path, new TextEncoder().encode(text));
  for (const [path, uri] of Object.entries(media)) {
    const bytes = fromBase64(uri.slice(uri.indexOf(',') + 1)), isSound = uri.startsWith('data:audio');
    game.AddFile(path, isSound ? new Uint8Array(0) : bytes);
    if (isSound) sounds.push(audio.add(path, bytes.buffer).catch(() => { }));
  }
  for (const m of index.music) { game.AddFile(m.path, new Uint8Array(0)); download(m.url, false).then(b => audio.add(m.path, b.buffer, m.loop)).catch(() => { }); }
  await Promise.all(sounds); await nextPaint();
  gl.frontFace(gl.CW); gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
  // Компьютер с четырьмя потоками справляется лучше телефона с четырьмя ядрами.
  const cores = Math.max(navigator.hardwareConcurrency || 6, matchMedia('(pointer: coarse)').matches ? 1 : 6);
  layout(); game.Start(canvas.width, canvas.height, (navigator.language || 'en').toLowerCase(), Math.round((navigator.deviceMemory || 6) * 1000), cores);
  bindInput(); new ResizeObserver(layout).observe(box); addEventListener('resize', layout);
  let last = performance.now(), running = true, shown = false, spent = 0, worst = 0, frames = 0, since = last;
  const frame = now => {
    if (!running) return;
    requestAnimationFrame(frame);
    const begin = performance.now();
    try { game.Frame(Math.max(0, now - last) / 1000); } catch (e) { running = false; console.error(e); return fail('Игра остановилась', 'Обновите страницу: сохранение осталось в этом браузере.'); }
    last = now; const ms = performance.now() - begin; spent += ms; worst = Math.max(worst, ms); frames++;
    if (!shown) { shown = true; $('loading').classList.add('gone'); setTimeout(() => { $('loading').hidden = true; }, 400); }
  };
  requestAnimationFrame(t => { last = t; frame(t); });
  // Если видеочип не успевает, уменьшаем разрешение картинки: управление важнее резкости.
  let beats = 0; const beat = () => { beats++; requestAnimationFrame(beat); }; requestAnimationFrame(beat);
  setInterval(() => { const rate = beats / 4; beats = 0; if (!document.hidden && rate < 24 && detail > 0.6) { detail *= 0.85; layout(); } }, 4000);
  document.addEventListener('visibilitychange', () => { game.Pause(document.hidden); audio.wake(!document.hidden); last = performance.now(); });
  addEventListener('pagehide', () => game.Pause(true));
  canvas.addEventListener('webglcontextlost', e => { e.preventDefault(); running = false; game.Pause(true); fail('Видеокарта перезапустилась', 'Обновите страницу: сохранение осталось в этом браузере.'); });
  window.claude?.hot?.snapshot?.(() => { game.Pause(true); game.Pause(false); return { saves: store.all() }; });
  // Диагностика для разработчика: monsterMart.stats() в консоли браузера. Изменить игру отсюда нельзя.
  window.monsterMart = {
    stats() {
      const [calls, triangles, errors, objects, memory] = game.Stats().split(';').map(Number), now = performance.now();
      const r = { calls, triangles, errors, objects, memory, fps: +(frames * 1000 / (now - since)).toFixed(1), frameMs: +(spent / Math.max(1, frames)).toFixed(2), worstMs: +worst.toFixed(1), size: canvas.width + 'x' + canvas.height, sound: audio.state() };
      spent = worst = frames = 0; since = now; return r;
    }
  };
}

const boot = state => start(state).catch(e => { console.error(e); fail('Не удалось загрузить игру', 'Проверьте интернет и обновите страницу.'); });
if (window.claude?.hot?.ready) window.claude.hot.ready(boot); else boot(window.claude?.hot?.data ?? {});
