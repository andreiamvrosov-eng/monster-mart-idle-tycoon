"""Страница «Политика конфиденциальности» для Google Play. Тексты берутся из переводов игры, поэтому совпадают
с окном «Настройки → Конфиденциальность». Запуск: python3 privacy.py [--email адрес_для_игроков]"""
import base64
import html
import io
import os
import re
import sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '../..'))
OUT = os.path.join(ROOT, 'Docs/Store/privacy/index.html')
LANGUAGES = [('ru', 'Русский'), ('en', 'English'), ('cs', 'Čeština')]
STYLE = '''
:root{color-scheme:light dark;--bg:#f6f3fd;--card:#fff;--ink:#231640;--soft:#66597f;--line:#ddd3f2;--accent:#5b2cc8}
@media (prefers-color-scheme:dark){:root{--bg:#160d2b;--card:#21153f;--ink:#f1ebff;--soft:#b9add3;--line:#3b2a66;--accent:#c3a8ff}}
*{box-sizing:border-box}
body{margin:0;background:var(--bg);color:var(--ink);font:17px/1.6 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
main{max-width:720px;margin:0 auto;padding:32px 20px 64px}
header{display:flex;gap:16px;align-items:center;margin-bottom:20px}
header img{width:72px;height:72px;border-radius:16px}
header p{margin:0;color:var(--soft)}
header strong{display:block;color:var(--ink);font-size:20px}
nav{display:flex;flex-wrap:wrap;gap:8px 20px;margin-bottom:24px}
a{color:var(--accent)}
section{background:var(--card);border:1px solid var(--line);border-radius:16px;padding:24px;margin-bottom:24px}
h1{font-size:26px;line-height:1.25;margin:0 0 4px}
h2{font-size:18px;margin:22px 0 4px}
p{margin:0}
.date{color:var(--soft)}
'''


def table(code):
    path = os.path.join(ROOT, 'UnityProject/Assets/MonsterMart/Resources/Localization', code + '.txt')
    with open(path, encoding='utf-8') as f:
        return dict(re.split(r'\s*=\s*', line.rstrip('\n'), maxsplit=1) for line in f if line.startswith('privacy.'))


def icon():
    im = Image.open(os.path.join(ROOT, 'Docs/Store/google_play_icon_512.png')).convert('RGB').resize((144, 144), Image.LANCZOS)
    data = io.BytesIO()
    im.save(data, 'JPEG', quality=88)
    return 'data:image/jpeg;base64,' + base64.b64encode(data.getvalue()).decode()


def section(code, email):
    t, e = table(code), html.escape
    out = ['<section id="%s" lang="%s">' % (code, code), '<h1>%s</h1>' % e(t['privacy.title']), '<p class="date">%s</p>' % e(t['privacy.date'])]
    last = max(int(k.split('.')[1]) for k in t if k.endswith('.text'))
    for i in range(1, last + 1):
        out += ['<h2>%s</h2>' % e(t['privacy.%d.head' % i]), '<p>%s</p>' % e(t['privacy.%d.text' % i])]
    if email:
        out.append('<p><a href="mailto:%s">%s</a></p>' % (e(email), e(email)))
    return '\n'.join(out + ['</section>'])


def main():
    email = sys.argv[sys.argv.index('--email') + 1] if '--email' in sys.argv else ''
    page = ['<!DOCTYPE html>', '<html lang="ru">', '<head>', '<meta charset="utf-8">', '<meta name="viewport" content="width=device-width, initial-scale=1">',
            '<title>Monster Mart: Idle Tycoon — Privacy policy</title>', '<style>%s</style>' % STYLE, '</head>', '<body>', '<main>',
            '<header><img src="%s" alt=""><p><strong>Monster Mart: Idle Tycoon</strong>NOVA Games</p></header>' % icon(),
            '<nav>%s</nav>' % ' '.join('<a href="#%s">%s</a>' % row for row in LANGUAGES)]
    page += [section(code, email) for code, _ in LANGUAGES] + ['</main>', '</body>', '</html>', '']
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, 'w', encoding='utf-8') as f:
        f.write('\n'.join(page))
    print('Готово:', OUT, '| почта:', 'указана' if email else 'не указана, в тексте ссылка на контакты в Google Play')


if __name__ == '__main__':
    main()
