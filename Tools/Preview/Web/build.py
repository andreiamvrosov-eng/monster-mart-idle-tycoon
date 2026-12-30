#!/usr/bin/env python3
"""Собирает браузерную версию стенда в папку dist.

  python3 Tools/Preview/Web/build.py          быстрая сборка для проверки (игра идёт медленнее)
  python3 Tools/Preview/Web/build.py --aot    сборка для показа: полторы-две минуты, зато полная скорость
  python3 Tools/Preview/Web/build.py --page   заменить страницу и ресурсы, код взять из прошлой сборки

Нужны .NET SDK 10 с набором wasm-tools, ffmpeg и Pillow. Готовую папку можно открыть через любой веб-сервер:
  python3 -m http.server 8080 --directory Tools/Preview/Web/dist

В папке только обычные для веба типы файлов: неизвестные расширения многие хостинги не отдают.
"""
import base64
import json
import pathlib
import shutil
import subprocess
import sys
import zlib

HERE = pathlib.Path(__file__).resolve().parent
PROJECT = HERE.parents[2] / 'UnityProject/Assets/MonsterMart'
RESOURCES, DIST = PROJECT / 'Resources', HERE / 'dist'
PAD = 0.25  # секунд запаса по краям музыки, чтобы петля была бесшовной в любом браузере


def save(name, content):
    (DIST / name).write_text(json.dumps(content, ensure_ascii=False, separators=(',', ':')), encoding='utf-8')
    return (DIST / name).stat().st_size


def text64(data):
    return base64.b64encode(data).decode('ascii')


def pack(files):
    """Складывает модели в один сжатый блок со списком [имя, начало, длина]."""
    blob, table = bytearray(), []
    for key, data in files:
        table.append([key, len(blob), len(data)])
        blob += data
    deflate = zlib.compressobj(9, zlib.DEFLATED, -15)
    return {'files': table, 'data': text64(deflate.compress(bytes(blob)) + deflate.flush())}


def music(source):
    """MP3 с запасом по краям: кодек сдвигает начало, поэтому страница крутит середину файла."""
    length = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=duration', '-of', 'csv=p=0', source],
                                  check=True, capture_output=True, text=True).stdout.split()[0])
    target = source.with_suffix('.mp3').name
    chain = (f'[0:a]asplit=3[a][b][c];[a]atrim=start={length - PAD},asetpts=PTS-STARTPTS[head];'
             f'[c]atrim=end={PAD},asetpts=PTS-STARTPTS[tail];[head][b][tail]concat=n=3:v=0:a=1[out]')
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', source, '-filter_complex', chain, '-map', '[out]',
                    '-c:a', 'libmp3lame', '-b:a', '112k', DIST / target], check=True)
    path = source.relative_to(RESOURCES).with_suffix('.mp3').as_posix()
    return {'path': path, 'url': target, 'loop': [PAD / 2, length]}


def main():
    aot = '--aot' in sys.argv
    publish = HERE / 'bin/publish'
    if '--page' not in sys.argv:
        shutil.rmtree(publish, ignore_errors=True)
        subprocess.run(['dotnet', 'publish', HERE / 'Web.csproj', '-c', 'Release', '-o', publish, '--nologo', '-v', 'q',
                        f'-p:Aot={"true" if aot else "false"}'], check=True)
    engine = publish / 'wwwroot/_framework'
    shutil.rmtree(DIST, ignore_errors=True)
    (DIST / 'engine').mkdir(parents=True)
    for name in ('index.html', 'main.js'):
        shutil.copy(HERE / 'wwwroot' / name, DIST / name)
    modules = sorted(engine.glob('*.wasm'))
    for file in [*sorted(engine.glob('*.js')), *modules]:
        shutil.copy(file, DIST / 'engine' / file.name)

    from PIL import Image
    Image.open(PROJECT / 'Branding/icon_round.png').convert('RGBA').resize((440, 440), Image.LANCZOS).save(DIST / 'icon.png', optimize=True)

    files = {f.relative_to(RESOURCES).as_posix(): f for f in sorted(RESOURCES.rglob('*'))
             if f.is_file() and f.suffix not in ('.meta', '.ogg', '.asset')}
    media_types = {'.png': 'image/png', '.wav': 'audio/wav'}
    media = {k: f'data:{media_types[f.suffix]};base64,{text64(f.read_bytes())}' for k, f in files.items() if f.suffix in media_types}
    models = [(k, f.read_bytes()) for k, f in files.items() if f.suffix == '.bytes']
    texts = {k: f.read_text(encoding='utf-8') for k, f in files.items() if f.suffix not in (*media_types, '.bytes')}
    total = save('media.json', media) + save('models.json', pack(models)) + sum(f.stat().st_size for f in modules)
    save('files.json', {'total': total, 'code': [f.name for f in modules], 'texts': texts,
                        'music': [music(f) for f in sorted(RESOURCES.rglob('*.ogg'))]})
    size = sum(f.stat().st_size for f in DIST.rglob('*') if f.is_file())
    print(f'Готово: {DIST}, моделей {len(models)}, картинок и звуков {len(media)}, текстов {len(texts)}, {size / 1048576:.1f} МБ')


if __name__ == '__main__':
    main()
