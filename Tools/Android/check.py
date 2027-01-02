#!/usr/bin/env python3
"""Проверяет оболочку приложения на настоящих библиотеках Android разных версий, от 8.0 до 16, без телефона.

  python3 Tools/Android/check.py [файл.apk]

Без имени берётся самый новый APK для игроков из Tools/Android/dist: из него проверка читает манифест, ресурсы и файлы игры.
Сами проверки лежат в Tools/Android/tests. Нужны JDK 21 и Maven. Библиотеки Android (около 1 ГБ) скачиваются один раз
с официальной копии Maven Central и сверяются с контрольными суммами.
"""
import hashlib
import os
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile
import urllib.request
import build

TESTS = build.HERE / 'tests'
LIBRARIES = build.TOOLS / 'robolectric'
MIRROR = 'https://maven-central.storage-download.googleapis.com/maven2/org/robolectric/android-all-instrumented'
# Версии, на которых проверяем: от самой старой поддерживаемой до самой новой, и все, с которых оболочка ведёт себя иначе.
ANDROID = {
    '8.0': ('8.0.0_r4-robolectric-r1-i7', '712196356bf61fbcb186f41135c33e6d3416be31543d7be120a33bc898cc1208'),
    '9': ('9-robolectric-4913185-2-i7', 'dbb1c88987b54cef3132695a1b4d2f4851ba06286a6fa7d15772f98fd1f0cdf7'),
    '11': ('11-robolectric-6757853-i7', '7f4accae465a47e75e7591877b98e71fb982a908cffc4ba4b3ca0319cb6a0a10'),
    '12': ('12-robolectric-7732740-i7', 'ee2dbe28bfe63ddce34a2d631c6168c131f78a4cb58caeb4d832988e936760cb'),
    '13': ('13-robolectric-9030017-i7', '1c3fd182c03d47626686ca3b39c4ec5bdb0898b1056f4eb8f96f32c6209a5c04'),
    '15': ('15-robolectric-13954326-i7', '06c4c8602d6db7486266a982bc55834ed6dfebd62a0b88daca204139ecf142cb'),
    '16': ('16-robolectric-13921718-i7', '16f1f751643d1d3d5592008846bbdfc1e57cff15e6ec303d26584de3b6ac25ec'),
}


def systems():
    """Скачивает недостающие библиотеки Android и сверяет их с контрольными суммами."""
    LIBRARIES.mkdir(parents=True, exist_ok=True)
    for name, (version, good) in ANDROID.items():
        file = LIBRARIES / f'android-all-instrumented-{version}.jar'
        if not file.exists():
            print(f'Скачиваю библиотеки Android {name}…')
            part = file.with_suffix('.part')
            with urllib.request.urlopen(f'{MIRROR}/{version}/{file.name}', timeout=900) as source, open(part, 'wb') as target:
                shutil.copyfileobj(source, target)
            part.rename(file)
        with open(file, 'rb') as f:
            if hashlib.file_digest(f, 'sha256').hexdigest() != good:
                sys.exit(f'{file}: контрольная сумма не сошлась. Удалите файл и запустите проверку ещё раз.')


def classpath():
    """Список библиотек для проверки; Maven скачивает недостающие."""
    saved = LIBRARIES / 'classpath.txt'
    if not saved.exists() or saved.stat().st_mtime < (TESTS / 'pom.xml').stat().st_mtime or any(not pathlib.Path(p).exists() for p in saved.read_text().split(os.pathsep)):
        print('Скачиваю библиотеки для проверки…')
        LIBRARIES.mkdir(parents=True, exist_ok=True)
        build.run('mvn', '-q', '-B', '-U', '-f', TESTS / 'pom.xml', 'org.apache.maven.plugins:maven-dependency-plugin:3.8.1:build-classpath', f'-Dmdep.outputFile={saved}')
    return saved.read_text().strip()


def main():
    given = [pathlib.Path(a) for a in sys.argv[1:]]
    found = given or sorted((f for f in build.DIST.glob('MonsterMart-*.apk') if 'DEVELOPER' not in f.name), key=lambda f: int(re.search(r'-(\d+)\.apk$', f.name).group(1)))
    if not found:
        sys.exit('Нет готового APK. Сначала: python3 Tools/Android/build.py --key <файл>')
    apk = found[-1].resolve()
    build.tools()
    systems()
    libraries = classpath()
    with tempfile.TemporaryDirectory() as folder:
        work = pathlib.Path(folder)
        classes = work / 'classes'
        (classes / 'com/android/tools').mkdir(parents=True)
        (work / 'java').mkdir()
        # Номера ресурсов зависят только от их списка, поэтому совпадают с теми, что в APK.
        build.run(build.TOOLS / 'aapt2', 'compile', '--dir', build.resources(work, False), '-o', work / 'res.zip')
        build.run(build.TOOLS / 'aapt2', 'link', '-I', build.TOOLS / 'android-36.jar', '--manifest', build.SHELL / 'AndroidManifest.xml', '--min-sdk-version', build.OLDEST, '--target-sdk-version', build.TARGET,
                  '--no-version-vectors', work / 'res.zip', '--java', work / 'java', '-o', work / 'same.apk')
        manifest = (build.SHELL / 'AndroidManifest.xml').read_text(encoding='utf-8')
        uses = f'<uses-sdk android:minSdkVersion="{build.OLDEST}" android:targetSdkVersion="{build.TARGET}" />\n    <uses-permission android:name="android.permission.INTERNET" />'
        (work / 'AndroidManifest.xml').write_text(manifest.replace('<uses-permission android:name="android.permission.INTERNET" />', uses, 1), encoding='utf-8')
        (classes / 'com/android/tools/test_config.properties').write_text(
            f'android_merged_manifest={work / "AndroidManifest.xml"}\nandroid_resource_apk={apk}\nandroid_custom_package={build.PACKAGE}\n', encoding='utf-8')
        sources = [*(work / 'java').rglob('*.java'), *(build.SHELL / 'src').rglob('*.java'), *TESTS.rglob('*.java')]
        build.run('javac', '-encoding', 'UTF-8', '-nowarn', '-Xlint:none', '-cp', f'{libraries}{os.pathsep}{build.TOOLS / "android-36.jar"}', '-d', classes, *sources)
        print('Проверяю', apk.name)
        opens = [x for name in ('java.lang', 'java.util', 'java.io', 'java.net', 'java.nio', 'java.text') for x in ('--add-opens', f'java.base/{name}=ALL-UNNAMED')]
        command = ['java', '-Xmx3g', *opens, '-Dfile.encoding=UTF-8', '-Drobolectric.offline=true', f'-Drobolectric.dependency.dir={LIBRARIES}',
                   '-cp', f'{classes}{os.pathsep}{libraries}{os.pathsep}{build.TOOLS / "android-36.jar"}', 'org.junit.runner.JUnitCore', 'com.novagames.monstermart.ShellTest']
        done = subprocess.run(command, capture_output=True, text=True, cwd=work)
    out = done.stdout
    total = re.search(r'OK \((\d+) tests?\)', out)
    if total:
        print(f'Пройдено проверок: {total.group(1)}. Каждая — на Android {", ".join(ANDROID)}')
        return
    print(out[:12000], done.stderr[-6000:])
    sys.exit('Оболочка проверку не прошла')


if __name__ == '__main__':
    main()
