#!/usr/bin/env python3
"""Собирает приложение Android без Unity: APK для телефона и AAB для Google Play.

  python3 Tools/Android/build.py --key /путь/monster-mart-key.pem              версия для игроков (RELEASE)
  python3 Tools/Android/build.py --key /путь/monster-mart-key.pem --developer  версия для разработчика: отдельный значок и отдельное сохранение
  python3 Tools/Android/build.py --new-key /путь/monster-mart-key.pem          создать ключ подписи

Перед этим соберите начинку: python3 Tools/Preview/Web/build.py --aot (для разработчика — с ключом --developer).

Ключ подписи держите вне проекта и в надёжном месте: в репозиторий он попасть не должен, скрипт за этим следит.
Все версии игры подписывайте одним и тем же ключом, иначе телефон не поставит новую поверх старой.

Нужны JDK 17 или новее, Pillow и openssl. Инструменты Android скачиваются один раз с официальных NuGet и Maven Central
в ~/.cache/monster-mart-android и сверяются с контрольными суммами.
"""
import argparse
import hashlib
import io
import json
import os
import pathlib
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import urllib.request
import zipfile

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SHELL, BRANDING, DIST = HERE / 'shell', ROOT / 'UnityProject/Assets/MonsterMart/Branding', HERE / 'dist'
TOOLS = pathlib.Path(os.environ.get('XDG_CACHE_HOME', pathlib.Path.home() / '.cache')) / 'monster-mart-android'
PACKAGE, OLDEST, TARGET = 'com.novagames.monstermart', 26, 36
NUGET = 'https://api.nuget.org/v3-flatcontainer/microsoft.android.sdk.linux/36.1.135/microsoft.android.sdk.linux.36.1.135.nupkg'
PLATFORM = 'https://repo1.maven.org/maven2/org/robolectric/android-all/16-robolectric-13921718-2/android-all-16-robolectric-13921718-2.jar'
CHECKSUMS = {
    'aapt2': '1a6a396b9cd071f7040071fdd108718cb98c3c9f4960044f373b288993d19eb7',
    'r8.jar': '97069b1e0d8387454f08a8019e77dc31817b922bcd04ed37a66dfebf6124cee7',
    'bundletool.jar': '711d8805e58265deb38213cd2834dab9e680d51d193c3ca3effe01471ba33089',
    'android-36.jar': 'ead18e465e8a4c2b93a59d7d7a68c1830f3cd8f1b6bcdfd96f45d658ba979ce3',
}
# Единственные разрешения, которые может просить игра, и зачем они ей.
ALLOWED = {'android.permission.INTERNET': 'интернет (точное время для подарка)', 'android.permission.POST_NOTIFICATIONS': 'уведомления (если игрок сам включит)'}
# Следы инструментов разработчика: в версии для игроков их быть не может. Список общий с проверкой в Unity.
FORBIDDEN = re.findall(r'"([^"]+)"', re.search(r'Forbidden = \{([^}]*)\}', (ROOT / 'UnityProject/Assets/MonsterMart/Editor/ReleaseInspector.cs').read_text(encoding='utf-8')).group(1))


def run(*command, **more):
    done = subprocess.run([str(c) for c in command], capture_output=True, text=True, **more)
    if done.returncode:
        sys.exit(f'Не выполнено: {pathlib.Path(str(command[0])).name}\n{done.stdout[-3000:]}{done.stderr[-3000:]}')
    return done.stdout


def tools():
    """Скачивает недостающие инструменты и сверяет их с контрольными суммами."""
    TOOLS.mkdir(parents=True, exist_ok=True)
    missing = [n for n in CHECKSUMS if not (TOOLS / n).exists()]
    if set(missing) - {'android-36.jar'}:
        print('Скачиваю инструменты сборки Android…')
        with zipfile.ZipFile(io.BytesIO(urllib.request.urlopen(NUGET, timeout=600).read())) as z:
            for name, inner in (('aapt2', 'tools/Linux/aapt2'), ('r8.jar', 'tools/r8.jar'), ('bundletool.jar', 'tools/bundletool.jar')):
                (TOOLS / name).write_bytes(z.read(inner))
    if 'android-36.jar' in missing:
        print('Скачиваю описание Android 16…')
        with urllib.request.urlopen(PLATFORM, timeout=900) as source, open(TOOLS / 'android-36.jar', 'wb') as target:
            shutil.copyfileobj(source, target)
    for name, good in CHECKSUMS.items():
        with open(TOOLS / name, 'rb') as f:
            if hashlib.file_digest(f, 'sha256').hexdigest() != good:
                sys.exit(f'{TOOLS / name}: контрольная сумма не сошлась. Удалите файл и запустите сборку ещё раз.')
    (TOOLS / 'aapt2').chmod(0o755)


def outside(path):
    path = pathlib.Path(path).resolve()
    if ROOT in path.parents:
        sys.exit('Ключ подписи не должен лежать внутри проекта: выберите другую папку.')
    return path


def new_key(path):
    path = outside(path)
    if path.exists():
        sys.exit(f'{path} уже существует. Второй ключ сделает невозможным обновление игры, поэтому прежний не заменяю.')
    with tempfile.TemporaryDirectory() as folder:
        key, cert = pathlib.Path(folder) / 'key.pem', pathlib.Path(folder) / 'cert.pem'
        run('openssl', 'req', '-x509', '-newkey', 'rsa:4096', '-nodes', '-sha256', '-days', '14600', '-subj', '/CN=NOVA Games', '-keyout', key, '-out', cert)
        path.touch(mode=0o600)
        path.write_text(key.read_text() + cert.read_text())
    print('Ключ создан:', path)


def setting(name):
    return re.search(rf'^  {name}: (\S+)$', (ROOT / 'UnityProject/ProjectSettings/ProjectSettings.asset').read_text(encoding='utf-8'), re.M).group(1)


def resources(work, developer):
    """Значок, заставка и подписи: рисунки те же, что в проекте Unity."""
    from PIL import Image
    res = work / 'res'
    shutil.copytree(SHELL / 'res', res)
    prefix = 'icon_dev_' if developer else 'icon_'
    (res / 'drawable-xxxhdpi').mkdir()
    layers = {part: Image.open(BRANDING / f'{prefix}{part}.png').convert('RGBA') for part in ('background', 'foreground')}
    layers['monochrome'] = Image.open(BRANDING / 'icon_monochrome.png').convert('RGBA')
    for part, image in layers.items():
        image.save(res / f'drawable-xxxhdpi/icon_{part}.png', optimize=True)
    # На заставке герой виден целиком, вместе с тележкой: обрезаем пустые поля и вписываем в квадрат.
    hero = layers['foreground'].crop(layers['foreground'].getbbox())
    side = max(hero.size)
    start = Image.new('RGBA', (side, side))
    start.paste(hero, ((side - hero.width) // 2, (side - hero.height) // 2))
    start.resize((288, 288), Image.LANCZOS).save(res / 'drawable-xxxhdpi/start_icon.png', optimize=True)
    if developer:
        names = res / 'values/strings.xml'
        names.write_text(names.read_text(encoding='utf-8').replace('>Monster Mart<', '>Monster Mart DEV<'), encoding='utf-8')
    return res


def code(work):
    classes, dex = work / 'classes', work / 'dex'
    classes.mkdir()
    dex.mkdir()
    sources = sorted((work / 'java').rglob('*.java')) + sorted((SHELL / 'src').rglob('*.java'))
    run('javac', '-encoding', 'UTF-8', '-source', '8', '-target', '8', '-Xlint:-options', '-Xlint:deprecation', '-nowarn', '-cp', TOOLS / 'android-36.jar', '-d', classes, *sources)
    run('java', '-cp', TOOLS / 'r8.jar', 'com.android.tools.r8.R8', '--release', '--min-api', OLDEST, '--lib', TOOLS / 'android-36.jar', '--pg-conf', SHELL / 'keep.txt', '--pg-conf', work / 'manifest_keep.txt',
        '--output', dex, *sorted(classes.rglob('*.class')))
    return dex / 'classes.dex'


def add(archive, name, data, stored=False):
    entry = zipfile.ZipInfo(name, (2026, 1, 1, 0, 0, 0))  # одинаковое время — одинаковые файлы при каждой сборке
    entry.compress_type, entry.external_attr = zipfile.ZIP_STORED if stored else zipfile.ZIP_DEFLATED, 0o644 << 16
    if stored:
        # Несжатые файлы Android читает прямо из архива, поэтому они начинаются с адреса, кратного четырём.
        entry.extra = b'\0' * (-(archive.fp.tell() + 30 + len(name.encode())) % 4)
    archive.writestr(entry, data, compresslevel=9)


def aligned(file):
    """Проверяет выравнивание несжатых файлов в готовом APK."""
    with zipfile.ZipFile(file) as z, open(file, 'rb') as raw:
        for i in z.infolist():
            raw.seek(i.header_offset + 26)
            name, extra = struct.unpack('<HH', raw.read(4))
            if i.compress_type == zipfile.ZIP_STORED and (i.header_offset + 30 + name + extra) % 4:
                sys.exit(f'{i.filename}: файл в APK не выровнен')


def inspect(file, developer):
    """В версии для игроков не должно быть инструментов разработчика."""
    found = []
    with zipfile.ZipFile(file) as z:
        names = z.namelist()
        for name in names:
            data = z.read(name)
            found += [f'{mark} — {name}' for mark in FORBIDDEN if mark.encode() in data or mark.encode('utf-16-le') in data]
        assert not [n for n in names if n.endswith('.so')], 'неожиданный машинный код'
    if found and not developer:
        sys.exit('В версии для игроков нашлись следы инструментов разработчика:\n  ' + '\n  '.join(found))
    return len(names)


def components(apk, dex):
    """Телефон ищет части приложения по именам из манифеста. Если при сжатии кода имя потерялось, часть просто не сработает."""
    tree = run(TOOLS / 'aapt2', 'dump', 'xmltree', '--file', 'AndroidManifest.xml', apk)
    names = re.findall(r'E: (activity|receiver|provider|service) [^\n]*\n(?:\s+A: [^\n]*\n)*?\s+A: [^\n]*:name\([^)]*\)="([^"]+)"', tree)
    if len(names) != len(re.findall(r'E: (?:activity|receiver|provider|service) ', tree)) or not names:
        sys.exit('Не удалось разобрать части приложения в манифесте')
    lost = [name for _, name in names if b'L' + name.replace('.', '/').encode() + b';' not in dex]
    if lost:
        sys.exit('В коде нет частей приложения из манифеста: ' + ', '.join(lost))
    shell = (SHELL / 'src/com/novagames/monstermart/MainActivity.java').read_text(encoding='utf-8')
    calls = re.findall(r'@JavascriptInterface\s+public \w+ (\w+)\(', shell)
    lost = [name for name in calls if bytes([len(name)]) + name.encode() + b'\0' not in dex]
    if lost or len(calls) != shell.count('@JavascriptInterface\n'):
        sys.exit('Страница не сможет вызвать у приложения: ' + (', '.join(lost) or 'список вызовов не разобран'))
    return [name.rsplit('.', 1)[1] for _, name in names]


def main():
    options = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    options.add_argument('--key')
    options.add_argument('--new-key')
    options.add_argument('--developer', action='store_true')
    options.add_argument('--code', type=int, help='номер сборки; по умолчанию из настроек проекта Unity')
    o = options.parse_args()
    if o.new_key:
        return new_key(o.new_key)
    if not o.key:
        options.error('нужен ключ подписи: --key')
    key, content = outside(o.key), ROOT / f'Tools/Preview/Web/{"dist-developer" if o.developer else "dist"}/app'
    if not (content / 'game.pack').exists():
        sys.exit('Нет начинки приложения. Сначала: python3 Tools/Preview/Web/build.py --aot' + (' --developer' if o.developer else ''))
    tools()
    version, number, package = setting('bundleVersion'), o.code or int(setting('AndroidBundleVersionCode')), PACKAGE + ('.dev' if o.developer else '')
    DIST.mkdir(exist_ok=True)
    label = f'MonsterMart-{version}-{number}' + ('-DEVELOPER' if o.developer else '')
    with tempfile.TemporaryDirectory() as folder:
        work = pathlib.Path(folder)
        run(TOOLS / 'aapt2', 'compile', '--dir', resources(work, o.developer), '-o', work / 'res.zip')
        # У версии для разработчика свой адрес снимков: иначе телефон не даст поставить обе версии сразу.
        manifest = (SHELL / 'AndroidManifest.xml').read_text(encoding='utf-8')
        assert manifest.count(f'"{PACKAGE}.photos"') == 1
        (work / 'AndroidManifest.xml').write_text(manifest.replace(f'"{PACKAGE}.photos"', f'"{package}.photos"'), encoding='utf-8')
        link = [TOOLS / 'aapt2', 'link', '-I', TOOLS / 'android-36.jar', '--manifest', work / 'AndroidManifest.xml', '--min-sdk-version', OLDEST, '--target-sdk-version', TARGET,
                '--version-code', number, '--version-name', version, '--rename-manifest-package', package, '--no-version-vectors', work / 'res.zip']
        (work / 'java').mkdir()
        run(*link, '--java', work / 'java', '--proguard', work / 'manifest_keep.txt', '-o', work / 'base.apk')
        run(*link, '--proto-format', '-o', work / 'proto.apk')
        dex = code(work).read_bytes()
        assets = [(f'assets/game/{f.relative_to(content).as_posix()}', f.read_bytes()) for f in sorted(content.rglob('*')) if f.is_file()]

        with zipfile.ZipFile(work / 'base.apk') as base, zipfile.ZipFile(work / 'plain.apk', 'w') as plain:
            for i in base.infolist():
                add(plain, i.filename, base.read(i), i.compress_type == zipfile.ZIP_STORED)
            for name, data in [('classes.dex', dex), *assets]:
                add(plain, name, data)
        apk, aab = DIST / f'{label}.apk', DIST / f'{label}.aab'
        sign = ('java', '-cp', TOOLS / 'bundletool.jar', HERE / 'Sign.java')
        print('Подпись:', run(*sign, 'sign', key, work / 'plain.apk', apk, OLDEST).strip())

        with zipfile.ZipFile(work / 'proto.apk') as proto, zipfile.ZipFile(work / 'base.zip', 'w') as module:
            for name in proto.namelist():
                add(module, 'manifest/AndroidManifest.xml' if name == 'AndroidManifest.xml' else name, proto.read(name))
            for name, data in [('dex/classes.dex', dex), *assets]:
                add(module, name, data)
        (work / 'config.json').write_text(json.dumps({'optimizations': {'splitsConfig': {'splitDimension': [{'value': 'LANGUAGE', 'negate': True}]}}}))
        run('java', '-jar', TOOLS / 'bundletool.jar', 'build-bundle', f'--modules={work / "base.zip"}', f'--output={work / "plain.aab"}', f'--config={work / "config.json"}')
        run(*sign, 'sign', key, work / 'plain.aab', aab, OLDEST)
        run('java', '-jar', TOOLS / 'bundletool.jar', 'validate', f'--bundle={aab}')

        aligned(apk)
        print('Части приложения на месте:', ', '.join(components(apk, dex)))
        print(run(*sign, 'verify', apk, OLDEST).strip())
        about = run(TOOLS / 'aapt2', 'dump', 'badging', apk)
        asked = re.findall(r"uses-permission: name='([^']+)'", about)
        extra = [name for name in asked if name not in ALLOWED]
        if extra:
            sys.exit('Приложение просит лишние разрешения: ' + ', '.join(extra))
        print(re.search(r'^package:.*$', about, re.M).group(0))
        print(f'APK: {apk.relative_to(ROOT)}, {apk.stat().st_size / 1048576:.1f} МБ, файлов {inspect(apk, o.developer)}')
        print(f'AAB: {aab.relative_to(ROOT)}, {aab.stat().st_size / 1048576:.1f} МБ, файлов {inspect(aab, o.developer)}')
        print('Разрешения:', ', '.join(ALLOWED[name] for name in asked) + '. Инструменты разработчика:', 'версия для разработчика' if o.developer else 'не найдены')


if __name__ == '__main__':
    main()
