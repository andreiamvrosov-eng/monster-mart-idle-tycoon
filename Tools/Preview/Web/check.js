// Проверяет готовые файлы игры в настоящем браузере: node Tools/Preview/Web/check.js [file] [site] [app] [sound]
// Без слов проверяет всё сразу, это занимает около минуты. Снимки экрана остаются в dist/check.
//   file   MonsterMart.html, открытый с диска без интернета
//   site   папка для сайта: части файла игры, запрос точного времени
//   app    начинка приложения внутри подменённой оболочки Android: сохранения, «Назад», выход
//   sound  сжатые короткие звуки: сравнение с исходными записями
'use strict';
const fs = require('fs'), http = require('http'), path = require('path');
const ROOT = path.resolve(__dirname, '../../..'), DIST = path.join(__dirname, 'dist'), OUT = path.join(DIST, 'check');
const TYPES = { html: 'text/html', js: 'text/javascript', txt: 'text/plain', png: 'image/png', wasm: 'application/wasm' };
const GPU = ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--autoplay-policy=no-user-gesture-required'];
const PHONE = { viewport: { width: 412, height: 892 }, deviceScaleFactor: 1, hasTouch: true, isMobile: true, locale: 'ru-RU', args: GPU };
const problems = [];

const typeOf = name => TYPES[name.split('.').pop()] || 'application/octet-stream';
const sleep = ms => new Promise(done => setTimeout(done, ms));
function expect(mode, ok, text) { console.log(`${ok ? '  ок     ' : '  ОШИБКА '} ${mode}: ${text}`); if (!ok) problems.push(text); }

/** Открывает игру и ждёт, пока она запустится. Всё, о чём она пожаловалась, собирается в log. */
async function start(context, url) {
  const page = context.pages()[0] || await context.newPage(), log = [], began = Date.now();
  page.on('console', m => { if (m.type() !== 'log' && !m.text().includes('GPU stall')) log.push(m.type() + ': ' + m.text().slice(0, 300)); });
  page.on('pageerror', e => log.push('СБОЙ: ' + String(e.stack || e).slice(0, 500)));
  await page.goto(url, { waitUntil: 'commit' });
  await page.waitForFunction(() => window.monsterMart || !document.getElementById('message')?.hidden, null, { timeout: 60000 }).catch(() => log.push('игра не запустилась за минуту'));
  return { page, log, ms: Date.now() - began, stats: () => page.evaluate(() => window.monsterMart && monsterMart.stats()) };
}

/** Ждёт, пока после заставки покажется магазин: его снимок гораздо подробнее, поэтому файл заметно больше. */
async function shop(game) {
  for (let i = 0; i < 50; i++) { if ((await game.page.screenshot()).length > 400000) return; await sleep(400); }
  game.log.push('магазин не появился за полминуты');
}

/** Пропускает вступление и немного нажимает, как игрок. */
async function play(game, name, top) {
  await shop(game);
  // Вступление длится по-разному, поэтому «Пропустить» нажимаем несколько раз: лишние касания попадают в пустое место.
  for (let i = 0; i < 4; i++) { await sleep(1700); await game.page.touchscreen.tap(359, 85 + top); }
  await sleep(2600);
  await game.page.screenshot({ path: path.join(OUT, name + '_0.png') });
  for (const [x, y] of [[206, 597], [206, 300], [330, 750], [330, 750], [330, 750], [330, 750]]) { await game.page.touchscreen.tap(x, y); await sleep(700); }
  await game.page.screenshot({ path: path.join(OUT, name + '_1.png') });
}

/** Фоторежим: камера, затвор, «Поделиться». Координаты — кнопки первого уровня магазина на экране 412×892. */
async function photo(game, name, top) {
  const tap = async (x, y, ms) => { await game.page.touchscreen.tap(x, y); await sleep(ms); };
  await tap(383, top + 165, 900); await game.page.screenshot({ path: path.join(OUT, name + '_aim.png') });
  await tap(206, PHONE.viewport.height - 46 - (top ? 40 : 0), 2200); await game.page.screenshot({ path: path.join(OUT, name + '_photo.png') });
  await tap(206, PHONE.viewport.height - 46 - (top ? 40 : 0), 2500); await game.page.screenshot({ path: path.join(OUT, name + '_shared.png') });
}

/** Размер картинки JPEG, если это она. */
function jpeg(data) {
  if (!data || data.length < 1000 || data[0] !== 0xff || data[1] !== 0xd8) return null;
  for (let at = 2; at < data.length - 9;) { const size = data.readUInt16BE(at + 2); if (data[at + 1] >= 0xc0 && data[at + 1] <= 0xc2) return { h: data.readUInt16BE(at + 5), w: data.readUInt16BE(at + 7) }; at += 2 + size; }
  return null;
}

/** Читает сохранение и возвращает время игры и число запусков: по ним видно, что прогресс продолжился. */
function progress(texts) {
  const key = Object.keys(texts).find(k => k.endsWith('/save.json') || k.endsWith(':save.json'));
  return key ? JSON.parse(texts[key]).data : null;
}

const stored = page => page.evaluate(() => Object.fromEntries(Object.keys(localStorage).map(k => [k, localStorage.getItem(k)])));

async function twice(mode, open, read, top) {
  const first = await open(); await play(first, mode, top);
  await first.page.evaluate(() => monsterMart.pause(true)); await sleep(600);
  const a = progress(await read(first.page)), sa = await first.stats(); await first.context.close();
  const second = await open(); await shop(second); await sleep(1500); await second.page.screenshot({ path: path.join(OUT, mode + '_2.png') });
  const sb = await second.stats(); if (second.extra) await second.extra();
  await second.page.evaluate(() => monsterMart.pause(true)); await sleep(600);
  const b = progress(await read(second.page)); await second.context.close();
  expect(mode, !first.log.length && !second.log.length, 'жалоб в журнале браузера нет' + [...first.log, ...second.log].slice(0, 3).map(x => '\n            ' + x).join(''));
  expect(mode, sa && sb && !sa.errors && !sb.errors, `ошибок игры: ${sa && sa.errors} и ${sb && sb.errors}`);
  expect(mode, a && b && b.stats.playSeconds > a.stats.playSeconds && b.stats.openedAt === a.stats.openedAt, `прогресс продолжился: сыграно ${a && a.stats.playSeconds.toFixed(1)} с, после второго запуска ${b && b.stats.playSeconds.toFixed(1)} с`);
  console.log(`          ${mode}: запуск за ${(first.ms / 1000).toFixed(1)} с, второй — за ${(second.ms / 1000).toFixed(1)} с, память ${sb && sb.memory} МБ`);
}

async function file(chromium) {
  const profile = fs.mkdtempSync(path.join(OUT, 'file-')), outside = [];
  await twice('file', async () => {
    const context = await chromium.launchPersistentContext(profile, { ...PHONE, offline: true });
    context.on('request', r => { if (/^(https?|wss?):/.test(r.url())) outside.push(r.url()); });
    const game = { context, ...await start(context, 'file://' + path.join(DIST, 'MonsterMart.html')) };
    // Системного окна «Поделиться» нет: игра показывает снимок и кнопку «Сохранить».
    game.extra = async () => {
      await game.page.evaluate(() => { delete Navigator.prototype.canShare; delete Navigator.prototype.share; }); await photo(game, 'file', 0);
      const [save] = await Promise.all([game.page.waitForEvent('download', { timeout: 8000 }).catch(() => null), game.page.click('#photoSave', { timeout: 4000 }).catch(() => null)]);
      const size = save && jpeg(fs.readFileSync(await save.path()));
      expect('file', size && size.w === 1080 && size.h > 1800 && save.suggestedFilename() === 'monster-mart.jpg', `снимок сохраняется на устройство: ${size ? size.w + '×' + size.h : 'нет'}`);
      await game.page.click('#photoClose', { timeout: 4000 }).catch(() => null);
      expect('file', await game.page.evaluate(() => document.getElementById('photo').hidden), 'после снимка игра продолжается');
    };
    return game;
  }, stored, 0);
  const unknown = outside.filter(u => !u.startsWith('https://1.1.1.1/cdn-cgi/trace'));
  expect('file', !unknown.length, 'никаких адресов, кроме точного времени: ' + (unknown[0] || 'верно'));
}

async function site(chromium) {
  const asked = [], dir = path.join(DIST, 'site');
  const server = http.createServer((q, r) => {
    const name = decodeURIComponent(q.url.split('?')[0].slice(1)) || 'index.html', f = path.join(dir, name); asked.push(q.method + ' ' + name);
    if (!f.startsWith(dir) || !fs.existsSync(f)) { r.writeHead(404); return r.end(); }
    r.writeHead(200, { 'content-type': typeOf(name), date: new Date().toUTCString() }); r.end(q.method === 'HEAD' ? undefined : fs.readFileSync(f));
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  const profile = fs.mkdtempSync(path.join(OUT, 'site-'));
  await twice('site', async () => {
    const context = await chromium.launchPersistentContext(profile, PHONE);
    // Подменённое системное окно «Поделиться»: запоминает, что ему передали.
    await context.addInitScript(() => { navigator.canShare = d => !!d.files; navigator.share = async d => { window.shared = { type: d.files[0].type, size: d.files[0].size, text: d.text }; }; });
    // Личная страница Claude сохраняет файлы по-своему.
    await context.addInitScript(() => { window.claude = { use: async () => ({ save: async f => { window.kept = f.filename + ' ' + f.data.type; } }) }; });
    const game = { context, ...await start(context, `http://127.0.0.1:${server.address().port}/`) };
    game.extra = async () => {
      await photo(game, 'site', 0); const got = await game.page.evaluate(() => window.shared);
      expect('site', got && got.type === 'image/jpeg' && got.size > 20000 && /MONSTER MART/.test(got.text), `снимок уходит в окно «Поделиться»: ${got ? Math.round(got.size / 1024) + ' КБ, «' + got.text + '»' : 'нет'}`);
      await game.page.evaluate(() => { navigator.canShare = () => false; }); await game.page.touchscreen.tap(206, PHONE.viewport.height - 46); await sleep(2000);
      await game.page.click('#photoSave', { timeout: 4000 }).catch(() => null); await sleep(300);
      expect('site', await game.page.evaluate(() => window.kept) === 'monster-mart.jpg image/jpeg', 'на личной странице Claude снимок сохраняет сама страница');
      await game.page.click('#photoClose', { timeout: 4000 }).catch(() => null);
    };
    return game;
  }, stored, 0);
  server.close();
  const parts = fs.readdirSync(dir).filter(n => /^game\d*\.txt$/.test(n));
  expect('site', parts.every(n => asked.includes('GET ' + n)), `части файла игры загружены: ${parts.join(', ')}`);
  expect('site', asked.includes('HEAD icon.png'), 'точное время спрашивается у своего же сайта');
}

async function app(chromium) {
  const profile = fs.mkdtempSync(path.join(OUT, 'app-')), dir = path.join(DIST, 'app'), disk = {}, told = [], outside = [];
  await twice('app', async () => {
    const context = await chromium.launchPersistentContext(profile, PHONE), page = context.pages()[0] || await context.newPage();
    // Как в приложении: файлы только из его папки, на любой другой адрес ответ «не найдено».
    await page.route('**/*', r => {
      const u = new URL(r.request().url()), f = path.join(dir, u.pathname), own = u.host === 'appassets.androidplatform.net';
      if (!own) outside.push(u.href);
      if (own && fs.existsSync(f) && fs.statSync(f).isFile()) return r.fulfill({ status: 200, contentType: typeOf(f), body: fs.readFileSync(f), headers: { 'cache-control': 'no-store' } });
      return r.fulfill({ status: 404, contentType: 'text/plain', body: '' });
    });
    await page.exposeFunction('nodeWrite', (k, v) => { if (v === null) delete disk[k]; else disk[k] = v; });
    await page.exposeFunction('nodeTell', (what, value) => { told.push([what, value]); });
    await page.addInitScript(d => {
      let allowed = 1;
      window.MonsterMartApp = {
        info: () => JSON.stringify({ memory: 5600, cores: 8, language: 'ru', insets: [0, 90, 0, 40] }),
        list: () => Object.keys(d).join('\n') + '\n', read: k => k in d ? d[k] : null,
        write: (k, v) => { d[k] = v; nodeWrite(k, v); }, remove: k => { delete d[k]; nodeWrite(k, null); },
        haptic: k => nodeTell('haptic', k), quit: () => nodeTell('quit', 0),
        time: id => { nodeTell('time', id); setTimeout(() => window.monsterMart && monsterMart.time(id, 204, Math.floor(Date.now() / 1000)), 300); },
        noticeState: () => allowed, share: (picture, text) => { nodeTell('share', { picture, text }); return true; }, noticeAsk: () => { allowed = 2; nodeTell('ask', 0); }, notice: (s, title, text) => nodeTell('notice', s + ' ' + title + ' ' + text)
      };
    }, { ...disk });
    const game = { context, ...await start(context, 'https://appassets.androidplatform.net/index.html') };
    game.extra = async () => {
      await photo(game, 'app', 90); const sent = told.find(t => t[0] === 'share'), data = sent && Buffer.from(sent[1].picture, 'base64'), size = jpeg(data);
      if (data) fs.writeFileSync(path.join(OUT, 'app_shared.jpg'), data);
      expect('app', size && size.w === 1080 && size.h > 1700 && /MONSTER MART/.test(sent[1].text), `снимок уходит телефону: ${size ? `${size.w}×${size.h}, ${Math.round(data.length / 1024)} КБ` : 'нет'}`);
      for (let i = 0; i < 2; i++) { await game.page.evaluate(() => monsterMart.back()); await sleep(900); }
      expect('app', await game.page.evaluate(() => monsterMart.back()), 'кнопка «Назад» доходит до игры');
      await sleep(1200); await game.page.screenshot({ path: path.join(OUT, 'app_back.png') });
      for (const y of [520, 540, 560, 580, 600]) { if (told.some(t => t[0] === 'quit')) break; await game.page.touchscreen.tap(290, y); await sleep(700); }
      expect('app', told.some(t => t[0] === 'quit'), 'подтверждённый выход закрывает приложение');
    };
    return game;
  }, async () => disk, 90);
  expect('app', !outside.length, 'чужих адресов не запрашивает' + (outside[0] ? ': ' + outside[0] : ''));
  expect('app', told.some(t => t[0] === 'time'), 'точное время спрашивает через оболочку');
  expect('app', !told.some(t => t[0] === 'ask'), 'разрешение на уведомления само не просит');
  console.log('          app: откликов телефона ' + told.filter(t => t[0] === 'haptic').length);
}

function sound() {
  const source = fs.readFileSync(path.join(__dirname, 'wwwroot/main.js'), 'utf8');
  const ctx = { createBuffer: (c, n, r) => ({ duration: n / r, data: new Float32Array(n), getChannelData() { return this.data; } }) };
  const unpack = new Function('ctx', source.slice(source.indexOf('  function unpackSound'), source.indexOf('  /** Мелодии раскодируются,')) + 'return unpackSound;')(ctx);
  const pack = fs.readFileSync(path.join(DIST, 'app/game.pack')), n = pack.readUInt32LE(0), info = JSON.parse(pack.subarray(4, 4 + n)), quality = [];
  for (const [name, from, size] of info.files) {
    if (!name.endsWith('.wav')) continue;
    const out = unpack(new Uint8Array(pack.subarray(4 + n + from, 4 + n + from + size)).buffer);
    const w = fs.readFileSync(path.join(ROOT, 'UnityProject/Assets/MonsterMart/Resources', name.slice(5)));
    let at = 12; while (w.toString('latin1', at, at + 4) !== 'data') at += 8 + w.readUInt32LE(at + 4);
    const length = w.readUInt32LE(at + 4) / 2; let signal = 0, noise = 0;
    if (length !== out.data.length) { expect('sound', false, `${name}: длина ${out.data.length} вместо ${length}`); continue; }
    for (let i = 0; i < length; i++) { const a = w.readInt16LE(at + 8 + i * 2) / 32768, d = a - out.data[i]; signal += a * a; noise += d * d; }
    quality.push([10 * Math.log10(signal / (noise || 1e-20)), name]);
  }
  quality.sort((a, b) => a[0] - b[0]);
  expect('sound', quality.length > 0 && quality[0][0] > 15, `звуков ${quality.length}, самый неточный на ${quality[0][0].toFixed(0)} дБ тише своей ошибки (${quality[0][1].split('/').pop()})`);
}

(async () => {
  const all = { file, site, app, sound }, wanted = process.argv.slice(2).filter(x => all[x]), { chromium } = require('playwright');
  fs.mkdirSync(OUT, { recursive: true });
  await Promise.all((wanted.length ? wanted : Object.keys(all)).map(async name => { try { await all[name](chromium); } catch (e) { expect(name, false, 'проверка прервалась: ' + String(e.stack || e).slice(0, 600)); } }));
  for (const name of fs.readdirSync(OUT)) if (/^(file|site|app)-/.test(name)) fs.rmSync(path.join(OUT, name), { recursive: true, force: true });
  console.log(problems.length ? `Ошибок: ${problems.length}` : 'Всё в порядке');
  process.exit(problems.length ? 1 : 0);
})();
