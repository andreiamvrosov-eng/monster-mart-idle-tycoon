"""Рекламный ролик: 30 секунд, 1080×1920, 60 кадров в секунду. Всё на экране снято в самой игре на стенде Tools/Preview.
Сцены — сценарии стенда в папке trailer, музыку сочиняет trailer_music.py, здесь съёмка и монтаж: склейки на удар музыки,
подписи, палец на месте касаний, звуки игры. Запуск: python3 trailer.py папка [en ru cs] [--only film|cut]
Готовые ролики появляются в папке: MonsterMart-trailer-en.mp4 и так далее. В репозиторий их не класть."""
import argparse
import glob
import os
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor, ThreadPoolExecutor
import numpy as np
import soundfile as sf
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
import pictures
from pictures import CAPTIONS, FONT, GOLD, HERE, INK, RES, STAND

BEAT, SECONDS = 60 / 128, 30.0
FPS, SIZE = 60, (1080, 1920)
SR = 44100
SCRIPTS = os.path.join(HERE, 'trailer')
SPOKEN = ('03_sales', '07_turbo', '10_secrets')     # в кадре надписи игры: снимаются на каждом языке
# С удара, до удара, кусок, с какого удара внутри куска.
SCENES = [(0, 4, '01_hook', 0), (4, 6, '02_a', 0), (6, 8, '02_b', 0), (8, 12, '03_a', 0), (12, 16, '03_b', 0),
          *((16 + i, 17 + i, f'04_grow{i + 1}', 0) for i in range(8)),
          (24, 25, '05_a', 0), (25, 26, '05_b', 0), (26, 27, '05_c', 0), (27, 28, '05_d', 0), (28, 32, '05_e', 0),
          (32, 34, '06_a', 0), (34, 36, '06_b', 0), (36, 44, '07_turbo', 0), (44, 50, '08_a', 0), (50, 52, '08_b', 0),
          (52, 53, '09_a', 0), (53, 54, '09_b', 0), (54, 55, '09_c', 0), (55, 56, '09_d', 0),
          (56, 58, '10_a', 0), (58, 60, '10_b', 0), (60, 64, '11_final', 0)]
STRONG = {0, 8, 16, 24, 28, 36, 48, 60}     # здесь вспышка ярче
SHAKE = {0: .5, 36: .35, 48: .7}            # удар и сколько секунд дрожит кадр
OWN = {'en': {'hook': 'YOUR NEXT CUSTOMER\n*IS HUNGRY!*', 'tap': 'TAP AND *SELL!*', 'oh': 'UH-OH…', 'level': 'LEVEL {}', 'name': 'IDLE TYCOON'},
       'ru': {'hook': 'ТВОЙ НОВЫЙ ПОКУПАТЕЛЬ\n*ГОЛОДЕН!*', 'tap': 'НАЖИМАЙ И *ПРОДАВАЙ!*', 'oh': 'ОЙ-ОЙ…', 'level': 'УРОВЕНЬ {}', 'name': 'IDLE TYCOON'},
       'cs': {'hook': 'TVŮJ NOVÝ ZÁKAZNÍK\n*MÁ HLAD!*', 'tap': 'ŤUKEJ A *PRODÁVEJ!*', 'oh': 'JEJDA…', 'level': 'ÚROVEŇ {}', 'name': 'IDLE TYCOON'}}
# С удара, до удара, подпись, середина по высоте, ширина, на каких ударах появляются строки.
LINES = [(0, 4, 'hook', .80, .92, (.35, 2)), (4, 8, 'build', .135, .92, (1, 1.5)), (8, 12, 'tap', .245, .66, (0,)), (16, 24, 'empire', .115, .92, (0, .5)),
         (24, 32, 'customers', .125, .92, (0, .5)), (32, 36, 'robots', .125, .92, (0, .5)), (40, 44, 'billions', .645, .80, (0, .5)), (44, 47.8, 'oh', .84, .8, (1,)),
         (48, 52, 'giant', .84, .92, (0, .5)), (52, 56, 'worlds', .84, .92, (0, .5)), (56, 60, 'secrets', .86, .92, (0, .5))]
LEVELS = (1, 4, 9, 18, 32, 50, 75, 100)
# Звуки поверх записанных: удар, звук, громкость.
CUES = [(0, 'voice_ancient_dragon', .9), (16, 'build', .5), (20, 'build', .4), (23, 'levelup', .5), (24, 'voice_zombie', .9), (25, 'voice_vampire', .9), (26, 'voice_night_cat', .9), (27, 'voice_little_ghost', .9),
        (28, 'reward', .6), (34, 'voice_robot', .7), (48, 'voice_slime_king', 1), (52, 'travel', .5), (54, 'travel', .35), (58, 'secret', .8), (60, 'reward', .6), (61, 'byte_happy', .6)]


def frame(beat):
    return round(beat * BEAT * FPS)


def texts(code):
    return {**dict(CAPTIONS[code]), **OWN[code]}


# ---------------------------------------------------------------- съёмка

def film(folder, codes):
    """Снять все сцены. Уже снятые и не изменившиеся пропускаются."""
    subprocess.run(['dotnet', 'build', '--nologo', '-v', 'q'], cwd=STAND, check=True, stdout=subprocess.DEVNULL)
    jobs = []
    for path in sorted(glob.glob(os.path.join(SCRIPTS, '*.txt'))):
        name = os.path.basename(path)[:-4]
        for code in codes if name in SPOKEN else ('any',):
            out = os.path.join(folder, code)
            clips = [s.split()[1] for s in open(path, encoding='utf-8') if s.startswith('rec ')]
            done = [os.path.join(out, c + '.txt') for c in clips]
            if not all(os.path.exists(f) and os.path.getmtime(f) > os.path.getmtime(path) for f in done):
                jobs.append((out, path, code))

    def shoot(job):
        out, path, code = job
        os.makedirs(out, exist_ok=True)
        r = subprocess.run(['dotnet', 'run', '--no-build', '--', '--out', out, '--script', path, '--size', '%dx%d' % SIZE, '--safe', '40,24' if code != 'any' else '0,0',
                            '--fps', str(FPS), '--lang', 'en' if code == 'any' else code], cwd=STAND, capture_output=True, text=True)
        bad = [s for s in r.stdout.splitlines() if 'ОШИБ' in s]
        print(os.path.basename(path), code, 'снято' if r.returncode == 0 and not bad else 'ОШИБКА ' + '; '.join(bad)[:300], flush=True)
        return r.returncode == 0 and not bad
    with ThreadPoolExecutor(2) as pool:
        if not all(list(pool.map(shoot, jobs))):
            sys.exit('Съёмка не удалась')


def clip(folder, code, name):
    for sub in (code, 'any'):
        path = os.path.join(folder, sub, name)
        if os.path.exists(path + '.mkv'):
            return path
    sys.exit('Нет куска ' + name)


def log(path):
    """Звуки и касания куска: [(секунда, слово, [остальное])]."""
    rows = [s.split() for s in open(path + '.txt', encoding='utf-8')][1:-1]
    return [(float(r[0]), r[1], r[2:]) for r in rows]


# ---------------------------------------------------------------- картинка

def gradient(size, top, bottom):
    k = np.linspace(0, 1, size[1], dtype=np.float32)[:, None, None]
    a = np.array(top, np.float32) * (1 - k) + np.array(bottom, np.float32) * k
    return Image.fromarray(np.broadcast_to(a, (size[1], size[0], 3)).astype(np.uint8), 'RGB')


def letters(text, width, size=118):
    """Строка подписи: обводка, тень, градиент; слова в звёздочках — золотые. Возвращает картинку с полями."""
    parts = [(s, i % 2 == 1) for i, s in enumerate(text.split('*')) if s]
    while True:
        font = ImageFont.truetype(FONT, size)
        long = sum(font.getlength(s) for s, _ in parts)
        if long <= width or size < 30:
            break
        size -= 2
    pad = round(size * .42)
    full = (round(long) + pad * 2, round(size * 1.25) + pad * 2)
    edge, white, gold = (Image.new('L', full, 0) for _ in range(3))
    x = pad
    for s, is_gold in parts:
        at = (x, full[1] / 2)
        ImageDraw.Draw(edge).text(at, s, font=font, anchor='lm', fill=255, stroke_width=round(size * .115), stroke_fill=255)
        ImageDraw.Draw(gold if is_gold else white).text(at, s, font=font, anchor='lm', fill=255)
        x += font.getlength(s)
    soft = ImageChops.offset(edge, 0, round(size * .09)).filter(ImageFilter.GaussianBlur(size * .07))
    im = Image.new('RGBA', full, (*INK, 0))
    im.putalpha(ImageChops.lighter(edge, soft.point(lambda v: int(v * .7))))
    im.paste(gradient(full, (255, 255, 255), (222, 208, 255)), (0, 0), white)
    im.paste(gradient(full, (255, 240, 140), (255, 168, 28)), (0, 0), gold)
    return im


def pop(t):
    """Размер подписи при появлении: выскочила, чуть перелетела, встала на место."""
    if t < 0:
        return 0.
    for until, a, b in ((.09, .5, 1.16), (.17, 1.16, .96), (.24, .96, 1.)):
        if t < until:
            since = {.09: 0., .17: .09, .24: .17}[until]
            return a + (b - a) * (t - since) / (until - since)
    return 1.


def stamp(im, sprite, x, y, scale=1., alpha=1., anchor=(.5, .5)):
    """Положить картинку с прозрачностью: x, y — точка кадра, куда попадает anchor."""
    if scale <= 0 or alpha <= 0:
        return
    if abs(scale - 1) > .004:
        sprite = sprite.resize((max(1, round(sprite.width * scale)), max(1, round(sprite.height * scale))), Image.BILINEAR)
    mask = sprite.getchannel('A')
    if alpha < 1:
        mask = mask.point(lambda v: int(v * alpha))
    im.paste(sprite, (round(x - sprite.width * anchor[0]), round(y - sprite.height * anchor[1])), mask)


def hand():
    """Палец из набора значков игры."""
    atlas = os.path.join(RES, 'Textures/UI/icons')
    x, y, w, h = next(map(int, s.split()[1:5]) for s in open(atlas + '.txt') if s.startswith('hand '))
    im = Image.open(atlas + '.png')
    return im.crop((x, im.height - y - h, x + w, im.height - y)).resize((300, 300), Image.LANCZOS)


class Final:
    """Последний кадр: вывеска, герой значка, гости и слоган студии."""
    def __init__(self, folder, code):
        cards = os.path.join(folder, 'cards')
        if not os.path.exists(os.path.join(cards, 'sign_3.png')):
            os.makedirs(cards, exist_ok=True)
            pictures.cast(cards)
        get = lambda name, height, flip=False: pictures.cut(cards, name, height, flip)
        # Картинка, x, нижний край, удар появления (от начала сцены).
        self.crowd = [(get('dragon', 560), 880, 1330, .75), (get('cat', 430), 205, 1290, 1.), (get('zombie', 500), 175, 1690, 1.25), (get('robot', 470), 925, 1690, 1.5), (get('hero', 1020), 540, 1700, .25)]
        self.sign = get('sign_3', 610)
        self.name = letters('*' + texts(code)['name'] + '*', 700, 104)
        self.studio = letters('NOVA GAMES', 700, 74)
        self.slogan = letters('Small Studio. Big Worlds.', 800, 58)
        y, x = np.mgrid[0:SIZE[1], 0:SIZE[0]].astype(np.float32)
        k = np.clip(np.hypot((x - 540) / 900, (y - 900) / 1250), 0, 1)
        self.shade = Image.new('RGBA', SIZE, (30, 10, 84, 255))
        self.shade.putalpha(Image.fromarray((90 + 130 * k).astype(np.uint8)))

    def draw(self, im, t):
        im = im.resize((SIZE[0] // 4, SIZE[1] // 4), Image.BILINEAR).filter(ImageFilter.GaussianBlur(1.6)).resize(SIZE, Image.BICUBIC)
        im.paste(self.shade, (0, 0), self.shade)
        for sprite, x, base, at in self.crowd:
            k = t / BEAT - at
            if k > 0:
                rise = 1 - np.exp(-7.5 * k) * np.cos(7.5 * k)       # выпрыгивает снизу и чуть качается
                stamp(im, sprite, x, base + 900 * (1 - rise), anchor=(.5, 1))
        k = t / BEAT
        stamp(im, self.sign, 540, 395 - 900 * np.exp(-5.5 * k) * np.cos(5 * k), anchor=(.5, .5))
        stamp(im, self.name, 540, 742, pop(t - .75 * BEAT))
        stamp(im, self.studio, 540, 1778, pop(t - 1.5 * BEAT))
        stamp(im, self.slogan, 540, 1852, pop(t - 1.75 * BEAT))
        return im


def scene(job):
    """Смонтировать одну сцену: кадры куска, сдвиг и вспышка на склейке, подписи, палец."""
    folder, code, number, out = job
    a, b, name, skip = SCENES[number]
    path, words = clip(folder, code, name), texts(code)
    first, count = frame(a), frame(b) - frame(a)
    W, H = SIZE
    lines = []      # картинка, высота, появление и конец в секундах от начала сцены
    for since, until, key, y, width, beats in LINES:
        if since < b and until > a:
            rows = [letters(s, W * width) for s in words[key].split('\n')]
            step = rows[0].height * .60
            for i, row in enumerate(rows):
                lines.append((row, H * y + step * (i - (len(rows) - 1) / 2), (since + beats[i] - a) * BEAT, (until - a) * BEAT))
    if name.startswith('04_grow'):
        lines.append((letters('*' + words['level'].format(LEVELS[a - 16]) + '*', W * .8, 132), H * .855, 0, 9))
    taps = [(t - skip * BEAT, float(r[2]) * W, float(r[3]) * H) for t, w, r in log(path) if w == 'touch' and r[1] == '0']
    finger = hand() if taps else None
    final = Final(folder, code) if name == '11_final' else None
    white = Image.new('RGB', SIZE, (255, 255, 255))
    source = subprocess.Popen(['ffmpeg', '-v', 'error', '-i', path + '.mkv', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE, bufsize=W * H * 3)
    target = subprocess.Popen(['ffmpeg', '-y', '-v', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-', '-c:v', 'libx264rgb', '-preset', 'ultrafast', '-crf', '6',
                               '-threads', '1', out], stdin=subprocess.PIPE)
    for _ in range(frame(skip)):
        source.stdout.read(W * H * 3)
    for i in range(count):
        raw = source.stdout.read(W * H * 3)
        if len(raw) < W * H * 3:
            sys.exit(f'{name}: не хватает кадров, есть {i} из {count}')
        im, t = Image.frombuffer('RGB', SIZE, raw, 'raw', 'RGB', 0, 1).copy(), i / FPS
        shake = 15 * np.exp(-5 * t) if t < SHAKE.get(a, 0) else 0
        zoom = 1 + (.055 * np.exp(-13 * t) if a else 0) + 2 * shake / W
        if zoom > 1.002 and not final:
            w, h = W / zoom, H / zoom
            x, y = (W - w) / 2 + shake * np.sin(t * 97) * .9, (H - h) / 2 + shake * np.cos(t * 83) * .9
            x, y = min(max(x, 0), W - w), min(max(y, 0), H - h)
            im = im.resize(SIZE, Image.BILINEAR, (x, y, x + w, y + h))
        if final:
            im = final.draw(im, t)
        if finger:
            last = max((k for k in range(len(taps)) if taps[k][0] <= t + 1e-4), default=0)
            since, x, y = t - taps[last][0], taps[last][1], taps[last][2]
            if 0 <= since < .3:
                r, ring = 46 + 260 * since, Image.new('L', (W // 2, H // 2), 0)
                ImageDraw.Draw(ring).ellipse([(x - r) / 2, (y - r) / 2, (x + r) / 2, (y + r) / 2], outline=int(230 * (1 - since / .3)), width=5)
                im.paste((255, 255, 255), (0, 0), ring.resize(SIZE, Image.BILINEAR))
            press = np.exp(-16 * since) if since >= 0 else 0
            stamp(im, finger, x + 26 * (1 - press), y + 30 * (1 - press), 1 - .10 * press, anchor=(.19, .09))
        for sprite, y, since, until in lines:
            if since <= t < until:
                left = (until - t) / .09
                size = pop(t - since + 1 / FPS) * (1 if left >= 1 else 1.12 - .12 * left)
                stamp(im, sprite, W / 2, y, min(size, (W - 24) / sprite.width), min(1, left))      # и в прыжке не вылезает за край
        flash = (.8 if a in STRONG else .38) * np.exp(-15 * t) if a else 0
        if flash > .02:
            im = Image.blend(im, white, flash)
        target.stdin.write(im.tobytes())
    source.kill()
    source.wait()
    source.stdout.close()
    target.stdin.close()
    if target.wait():
        sys.exit(name + ': ffmpeg не записал сцену')
    return out


# ---------------------------------------------------------------- звук

def sound(folder, code):
    """Музыка и звуки игры с тех же мест, что и кадры. Громкость — как принято у роликов: −14 LUFS."""
    music = os.path.join(folder, 'music.wav')
    if not os.path.exists(music):
        subprocess.run([sys.executable, os.path.join(HERE, 'trailer_music.py'), music], check=True)
    n = round(SECONDS * SR)
    mix, known = np.zeros((n, 2), np.float32), {}

    def put(name, at, volume, pitch=1., until=1e9):
        if name not in known:
            x, rate = sf.read(os.path.join(RES, 'Audio', name + '.wav'), dtype='float32', always_2d=True)
            known[name] = (x if x.shape[1] == 2 else np.repeat(x[:, :1], 2, 1), rate)
        x, rate = known[name]
        where = np.arange(int(len(x) / rate / pitch * SR)) * (rate * pitch / SR)
        y = np.stack([np.interp(where, np.arange(len(x)), x[:, c]) for c in (0, 1)], 1).astype(np.float32) * volume
        long = int((until - at) * SR)
        if long < len(y):       # после склейки звук быстро стихает
            y = y[:max(0, long)]
            tail = min(len(y), int(.12 * SR))
            y[len(y) - tail:] *= np.linspace(1, 0, tail, dtype=np.float32)[:, None]
        i = round(at * SR)
        y = y[max(0, -i):max(0, n - i)]
        mix[max(0, i):max(0, i) + len(y)] += y
    for a, b, name, skip in SCENES:
        rows = log(clip(folder, code, name))
        for t, word, r in rows:
            at = t - skip * BEAT
            if word != 'play' or r[1] == '1' or not 0 <= at < (b - a) * BEAT:
                continue
            until = min([s for s, w, q in rows if w == 'stop' and q[0] == r[0] and s > t] + [1e9]) - skip * BEAT
            put(os.path.basename(r[4])[:-4], a * BEAT + at, float(r[2]), float(r[3]), min(a * BEAT + until, b * BEAT + .3))
    for beat, name, volume in CUES:
        put(name, beat * BEAT, volume)
    tune, rate = sf.read(music, dtype='float32', always_2d=True)
    assert rate == SR and abs(len(tune) - n) <= 1
    mix = mix * .80 + tune[:n] * .78
    out = os.path.join(folder, f'mix-{code}.wav')
    gain = 0.
    for _ in range(3):
        level = f'volume={gain:.2f}dB,alimiter=limit=0.84:level=0:attack=2:release=60'
        sf.write(out + '.raw.wav', mix, SR, subtype='FLOAT')
        subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', out + '.raw.wav', '-af', level, out], check=True)
        said = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', out, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True).stderr
        loud = float(said.rsplit('I:', 1)[1].split()[0])
        if abs(loud + 14) < .2:
            break
        gain += -14 - loud
    print(f'звук {code}: {loud} LUFS, пик {said.rsplit("Peak:", 1)[1].split()[0]} дБ')
    os.remove(out + '.raw.wav')
    return out


def cut(folder, code):
    """Смонтировать ролик на одном языке."""
    parts = os.path.join(folder, 'parts-' + code)
    os.makedirs(parts, exist_ok=True)
    with ProcessPoolExecutor(4) as pool:
        made = list(pool.map(scene, [(folder, code, i, os.path.join(parts, f'{i:02}.mkv')) for i in range(len(SCENES))]))
    with open(os.path.join(parts, 'list.txt'), 'w') as f:
        f.writelines(f"file '{p}'\n" for p in made)
    out = os.path.join(folder, f'MonsterMart-trailer-{code}.mp4')
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-f', 'concat', '-safe', '0', '-i', os.path.join(parts, 'list.txt'), '-i', sound(folder, code),
                    '-vf', 'scale=out_color_matrix=bt709:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-preset', 'medium', '-crf', '21', '-profile:v', 'high', '-g', str(FPS), '-colorspace', 'bt709', '-color_primaries', 'bt709',
                    '-color_trc', 'bt709', '-color_range', 'tv', '-c:a', 'aac', '-b:a', '192k', '-t', str(SECONDS), '-movflags', '+faststart', out], check=True)
    print(f'{out}: {os.path.getsize(out) / 1e6:.1f} МБ')


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('folder')
    p.add_argument('codes', nargs='*', default=['en'])
    p.add_argument('--only', choices=['film', 'cut'])
    o = p.parse_args()
    folder = os.path.abspath(o.folder)
    os.makedirs(folder, exist_ok=True)
    if o.only != 'cut':
        film(folder, o.codes)
    if o.only != 'film':
        for code in o.codes:
            cut(folder, code)


if __name__ == '__main__':
    main()
