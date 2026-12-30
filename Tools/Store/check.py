"""Проверяет материалы для Google Play: длину текстов, размеры и формат картинок. Запуск: python3 check.py"""
import glob
import os
import re
import sys
from PIL import Image

STORE = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Docs/Store'))
LIMITS = {'НАЗВАНИЕ': 30, 'КРАТКОЕ ОПИСАНИЕ': 80, 'ПОЛНОЕ ОПИСАНИЕ': 4000, 'ЧТО НОВОГО': 500}
problems = []


def expect(ok, text):
    print(('  ок      ' if ok else '  ОШИБКА  ') + text)
    if not ok:
        problems.append(text)


def picture(path, size, alpha, megabytes):
    im = Image.open(path)
    name = os.path.relpath(path, STORE)
    ok = im.size == size and (im.mode == 'RGB' or alpha and im.mode == 'RGBA') and os.path.getsize(path) <= megabytes * 1024 * 1024
    expect(ok, '%s: %d×%d, %s, %.1f МБ' % (name, *im.size, im.mode, os.path.getsize(path) / 1048576))


for code in ('ru', 'en', 'cs'):
    with open(os.path.join(STORE, 'texts', code + '.txt'), encoding='utf-8') as f:
        parts = re.split(r'^### (.+)\n', f.read(), flags=re.M)
    fields = {parts[i]: parts[i + 1].strip() for i in range(1, len(parts), 2)}
    for name, limit in LIMITS.items():
        n = len(fields.get(name, ''))
        expect(0 < n <= limit, '%s, %s: %d из %d знаков' % (code, name.lower(), n, limit))
    shots = sorted(glob.glob(os.path.join(STORE, 'screens', code, '*.jpg')))
    expect(2 <= len(shots) <= 8, '%s: снимков экрана %d' % (code, len(shots)))
    for path in shots:
        picture(path, (1080, 1920), False, 8)
picture(os.path.join(STORE, 'feature_1024x500.png'), (1024, 500), False, 15)
picture(os.path.join(STORE, 'google_play_icon_512.png'), (512, 512), True, 1)
sys.exit('Ошибок: %d' % len(problems) if problems else None)
