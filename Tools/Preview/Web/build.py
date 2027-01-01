#!/usr/bin/env python3
"""Собирает игру без Unity: одним файлом HTML, для сайта и для приложения Android.

  python3 Tools/Preview/Web/build.py          быстрая сборка для проверки (игра идёт медленнее)
  python3 Tools/Preview/Web/build.py --aot    сборка для игроков: полторы-две минуты, зато полная скорость
  python3 Tools/Preview/Web/build.py --page   заменить страницу и ресурсы, код взять из прошлой сборки

Ключ --developer собирает версию для разработчика в отдельную папку dist-developer. Результат в папке dist:
  MonsterMart.html   вся игра в одном файле: открывается двойным щелчком и работает без интернета
  site/              то же для сайта: страница, движок и файлы игры лежат рядом
  app/               начинка приложения Android, её забирает Tools/Android/build.py

Нужны .NET SDK 10 с набором wasm-tools, ffmpeg, Pillow и fontTools с brotli.
"""
import base64
import io
import json
import pathlib
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import zlib
from concurrent.futures import ThreadPoolExecutor

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[2]
PROJECT = ROOT / 'UnityProject/Assets/MonsterMart'
RESOURCES, FONTS, PAGE = PROJECT / 'Resources', ROOT / 'Tools/Art/fonts', HERE / 'wwwroot'
PART = 24 << 20  # на сайте большой файл игры делится на части такого размера: слишком крупные файлы хранят не везде
PAD = 0.25  # секунд запаса по краям музыки, чтобы петля была бесшовной в любом браузере


def text64(data):
    return base64.b64encode(data).decode('ascii')


def deflate(data):
    packer = zlib.compressobj(9, zlib.DEFLATED, -15)
    return packer.compress(data) + packer.flush()


def version():
    """Номер версии один на всех: он задан в настройках проекта Unity."""
    return re.search(r'^  bundleVersion: (\S+)$', (ROOT / 'UnityProject/ProjectSettings/ProjectSettings.asset').read_text(encoding='utf-8'), re.M).group(1)


def music(source):
    """MP3 с запасом по краям: кодек сдвигает начало, поэтому страница крутит середину файла."""
    length = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=duration', '-of', 'csv=p=0', source],
                                  check=True, capture_output=True, text=True).stdout.split()[0])
    chain = (f'[0:a]asplit=3[a][b][c];[a]atrim=start={length - PAD},asetpts=PTS-STARTPTS[head];'
             f'[c]atrim=end={PAD},asetpts=PTS-STARTPTS[tail];[head][b][tail]concat=n=3:v=0:a=1[out]')
    rate = '56k' if source.stem.startswith(('air_', 'street')) else '80k'
    with tempfile.TemporaryDirectory() as folder:
        target = pathlib.Path(folder) / 'music.mp3'
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', source, '-filter_complex', chain, '-map', '[out]',
                        '-c:a', 'libmp3lame', '-b:a', rate, target], check=True)
        data = target.read_bytes()
    return source.relative_to(RESOURCES).with_suffix('.mp3').as_posix(), data, [PAD / 2, length]


def sound(source):
    """Короткие звуки: IMA ADPCM, вчетверо меньше исходных и без сдвига начала. Браузеры его не читают, распаковывает сама страница."""
    with tempfile.TemporaryDirectory() as folder:
        target = pathlib.Path(folder) / 'sound.wav'
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', source, '-c:a', 'adpcm_ima_wav', '-trellis', '5', target], check=True)
        return source.relative_to(RESOURCES).as_posix(), target.read_bytes(), None


def fonts(text):
    """Шрифт заставки: только нужные буквы, прямо внутри страницы."""
    from fontTools import subset
    css = ['/* Nunito © The Nunito Project Authors, SIL Open Font License 1.1 */']
    for weight, name in ((700, 'Nunito-Bold.ttf'), (900, 'Nunito-Black.ttf')):
        options = subset.Options(flavor='woff2', layout_features=['kern'], hinting=False)
        font = subset.load_font(FONTS / name, options)
        chosen = subset.Subsetter(options)
        chosen.populate(text=text)
        chosen.subset(font)
        out = io.BytesIO()
        subset.save_font(font, out, options)
        css.append(f'@font-face{{font-family:Nunito;font-weight:{weight};src:url(data:font/woff2;base64,{text64(out.getvalue())}) format("woff2")}}')
    return '\n'.join(css)


def licenses():
    """Лицензии открытых компонентов: их условия требуют передавать текст вместе с игрой."""
    runtime = sorted((pathlib.Path.home() / '.nuget/packages/microsoft.netcore.app.runtime.mono.browser-wasm').iterdir())[-1]
    parts = [('Nunito (шрифт)', (FONTS / 'OFL.txt')), ('.NET Runtime', runtime / 'LICENSE.TXT'), ('.NET Runtime: third-party notices', runtime / 'THIRD-PARTY-NOTICES.TXT')]
    body = [f'===== {name} =====\n\n{file.read_text(encoding="utf-8-sig").strip()}\n' for name, file in parts]
    body.insert(1, '===== StbImageSharp, stb_image =====\n\nPublic domain. C# port of stb_image.h by Sean Barrett.\n')
    return 'Monster Mart: Idle Tycoon © NOVA Games\nВ игре использованы открытые компоненты. Ниже их лицензии.\n\n' + '\n'.join(body)


def pack(files, songs):
    """Блок со всеми файлами: длина оглавления, оглавление, затем содержимое подряд."""
    table, blob = [], bytearray()
    for name, data in files:
        table.append([name, len(blob), len(data)])
        blob += data
    head = json.dumps({'version': version(), 'music': songs, 'files': table}, ensure_ascii=False, separators=(',', ':')).encode()
    return struct.pack('<I', len(head)) + head + bytes(blob)


def main():
    developer = '--developer' in sys.argv
    kind = 'developer' if developer else 'release'
    publish, dist = HERE / 'bin/publish' / kind, HERE / ('dist-developer' if developer else 'dist')
    if '--page' not in sys.argv:
        shutil.rmtree(publish, ignore_errors=True)
        subprocess.run(['dotnet', 'publish', HERE / 'Web.csproj', '-c', 'Release', '-o', publish, '--nologo', '-v', 'q',
                        f'-p:Aot={"true" if "--aot" in sys.argv else "false"}', f'-p:ExtraDefines={"MM_DEVELOPER" if developer else ""}'], check=True)
    framework = publish / 'wwwroot/_framework'
    engine = [(f'engine/{f.name}', f.read_bytes()) for f in sorted(framework.glob('*.wasm'))]
    scripts = [(f'engine/{f.name}', f.read_bytes()) for f in sorted(framework.glob('*.js'))]
    game, songs = [], []
    convert = {'.ogg': music, '.wav': sound}
    with ThreadPoolExecutor() as pool:
        ready = pool.map(lambda f: convert[f.suffix](f) if f.suffix in convert else (f.relative_to(RESOURCES).as_posix(), f.read_bytes(), None),
                         [f for f in sorted(RESOURCES.rglob('*')) if f.is_file() and f.suffix not in ('.meta', '.asset')])
        for name, data, loop in ready:
            game.append((f'game/{name}', data))
            if loop:
                songs.append([name, loop])
    from PIL import Image
    icon = io.BytesIO()
    layers = [Image.open(PROJECT / f'Branding/icon_{"dev_" if developer else ""}{part}.png').convert('RGBA') for part in ('background', 'foreground')]
    whole = Image.alpha_composite(*layers).crop((72, 72, 360, 360))
    from PIL import ImageDraw
    mask = Image.new('L', (1152, 1152))
    ImageDraw.Draw(mask).ellipse((0, 0, 1151, 1151), fill=255)
    whole.putalpha(mask.resize(whole.size, Image.LANCZOS))
    whole.save(icon, 'PNG', optimize=True)

    script, page = (PAGE / 'main.js').read_text(encoding='utf-8'), (PAGE / 'index.html').read_text(encoding='utf-8')
    letters = ''.join(sorted(set(script + page + ''.join(map(chr, range(32, 127))))))
    page = page.replace('/*FONT*/', fonts(letters))
    notices = licenses()

    shutil.rmtree(dist, ignore_errors=True)
    raw = pack(engine + game, songs)
    text = text64(deflate(raw)).encode()
    parts = [(f'game{i // PART + 1 if i else ""}.txt', text[i:i + PART]) for i in range(0, len(text), PART)]
    for folder, files in (('site', parts), ('app', [('game.pack', raw)])):
        (dist / folder / 'engine').mkdir(parents=True)
        for name, data in files:
            (dist / folder / name).write_bytes(data)
        mark = f'<meta name="pack" data-url="{" ".join(name for name, _ in files)}" data-size="{sum(len(data) for _, data in files)}">'
        (dist / folder / 'index.html').write_text(page.replace('<!--PACK-->', mark), encoding='utf-8')
        (dist / folder / 'main.js').write_text(script, encoding='utf-8')
        (dist / folder / 'icon.png').write_bytes(icon.getvalue())
        (dist / folder / 'licenses.txt').write_text(notices, encoding='utf-8')
        for target, content in scripts:
            (dist / folder / target).write_bytes(content)

    assert '</script' not in script and '--' not in re.sub(r'-{2,}', '', notices)
    single = page.replace('<html', '<!--\n' + re.sub(r'-{2,}', '—', notices) + '\n-->\n<html', 1)
    single = single.replace('src="icon.png"', f'src="data:image/png;base64,{text64(icon.getvalue())}"')
    # Движок ищет свои файлы рядом с собой. В одном файле соседей нет: он получает их от страницы, а адрес нужен только для вида.
    inner = [(name, data.replace(b'import.meta.url', b'"https://game.invalid/engine/dotnet.js"')) for name, data in scripts]
    single = single.replace('<!--PACK-->', f'<script id="pack" type="text/plain">{text64(deflate(pack(engine + inner + game, songs)))}</script>')
    single = single.replace('<script type="module" src="main.js"></script>', '<script type="module">\n' + script + '</script>')
    single = re.sub(r'<meta name="claude:search"[^>]*>\n', '', single)
    (dist / 'MonsterMart.html').write_text(single, encoding='utf-8')
    for item in ('MonsterMart.html', 'site', 'app'):
        size = sum(f.stat().st_size for f in ([dist / item] if (dist / item).is_file() else (dist / item).rglob('*')) if f.is_file())
        print(f'{dist.name}/{item}: {size / 1048576:.1f} МБ')


if __name__ == '__main__':
    main()
