"""Значок приложения: адаптивные слои Android, круглый и квадратный варианты, картинка 512×512 для Google Play,
заставка запуска. Для DEVELOPER-сборки — отдельная расцветка с меткой DEV. Запуск: python3 appicon.py"""
import os
import subprocess
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import icons

OUT = os.path.abspath(os.path.join(icons.HERE, '../../UnityProject/Assets/MonsterMart/Branding'))
STORE = os.path.abspath(os.path.join(icons.HERE, '../../Docs/Store'))
FONT = os.path.join(icons.HERE, 'fonts/Nunito-Black.ttf')
# Холст адаптивного значка — 108 dp, видимая часть — 72 dp в середине.
N, VISIBLE = 1536, 1024


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255


def render():
    """Герой и магазин для фона: модели из hero.py, снятые просмотрщиком."""
    res, out = os.path.join(icons.TMP, 'hero/Models'), os.path.join(icons.TMP, 'hero/out')
    subprocess.run([sys.executable, os.path.join(icons.HERE, 'hero.py'), res], check=True, stdout=subprocess.DEVNULL)
    subprocess.run(['dotnet', 'run', '--no-build', '--', 'hero=i_hero+i_load:184:12:1:0,market=i_market:180:2:1:0', '--out', out, '--cell', '1024',
                    '--res', icons.RES + ';' + os.path.dirname(res)], cwd=icons.VIEWER, check=True, stdout=subprocess.DEVNULL)
    return [Image.open(os.path.join(out, n + '.png')).convert('RGBA') for n in ('hero', 'market')]


def turn(im, shift):
    """Сдвиг цветового тона: фон DEVELOPER-сборки рыжий."""
    a = np.asarray(im.convert('RGB').convert('HSV')).copy()
    a[..., 0] = (a[..., 0].astype(int) + int(shift * 255)) % 256
    return Image.fromarray(a, 'HSV').convert('RGB')


def backdrop(market, hue=0.):
    """Вечер и светящийся супермаркет, чуть не в фокусе, чтобы не спорил с героем."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    t = np.clip((y - .1) / .8, 0, 1)[..., None]
    sky = rgb('#3A1687') + (rgb('#7A35E8') - rgb('#3A1687')) * t
    im = Image.fromarray((np.clip(sky, 0, 1) * 255).astype(np.uint8), 'RGB').convert('RGBA')
    m = market.crop(market.getbbox())
    k = N * 1.16 / m.width
    m = m.resize((round(m.width * k), round(m.height * k)), Image.LANCZOS)
    im.alpha_composite(m.crop(((m.width - N) // 2, 0, (m.width - N) // 2 + N, min(m.height, N))), (0, round(N * .245)))
    im = im.convert('RGB').filter(ImageFilter.GaussianBlur(N / 210))
    a = np.asarray(im, np.float32) / 255
    # Сияние витрин и мягкий свет за героем, углы темнее.
    warm = np.clip(a - .62, 0, 1) * (a[..., :1] > a[..., 2:])
    lit = np.asarray(Image.fromarray((np.clip(warm * 2, 0, 1) * 255).astype(np.uint8), 'RGB').filter(ImageFilter.GaussianBlur(N / 18)), np.float32) / 255
    r = np.hypot(x - .5, y - .46)
    halo = np.exp(-(r / .30) ** 2)[..., None]
    a = 1 - (1 - a) * (1 - lit * .75)
    a = a + (rgb('#F3C4FF') - a) * halo * .62
    a = a * (1 - .55 * np.clip((r - .30) / .34, 0, 1) ** 1.6)[..., None]
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), 'RGB')
    return (turn(im, hue) if hue else im).convert('RGBA')


# Середина кадра и его ширина в долях снимка героя.
CENTRE, SPAN = (.500, .424), .905


def place(hero, zoom=1.):
    """Герой на прозрачном холсте с мягкой тенью и тёмной каймой. Низ тележки уходит за край значка."""
    k = VISIBLE / (hero.width * SPAN) * zoom
    m = Image.fromarray((np.clip(resize(hero, k), 0, 1) * 255 + .5).astype(np.uint8), 'RGBA')
    full = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    full.paste(m, (round(N / 2 - m.width * CENTRE[0]), round(N / 2 - m.height * CENTRE[1])))
    a = full.getchannel('A')
    edge = a.filter(ImageFilter.MaxFilter(15)).filter(ImageFilter.GaussianBlur(2.2))
    drop = Image.fromarray(np.roll(np.asarray(a.filter(ImageFilter.GaussianBlur(22))), 22, 0))
    flat = lambda c, al: Image.merge('RGBA', [Image.new('L', (N, N), v) for v in c] + [al])
    out = Image.alpha_composite(flat((18, 6, 48), drop.point(lambda v: int(v * .60))), flat((36, 10, 84), edge))
    return Image.alpha_composite(out, full)


def resize(im, k):
    a = icons.premul(im)
    size = (max(1, round(im.width * k)), max(1, round(im.height * k)))
    b = np.stack([np.asarray(Image.fromarray(a[..., c]).resize(size, Image.LANCZOS)) for c in range(4)], 2)
    b[..., :3] = np.where(b[..., 3:] > .004, b[..., :3] / np.maximum(b[..., 3:], .004), 0)
    return b


def silhouette():
    """Одноцветный слой для «тематических значков» Android 13+: голова монстра с рожками и улыбкой."""
    q = 3
    im = Image.new('L', (N * q, N * q), 0)
    d = ImageDraw.Draw(im)
    s, ox, oy = N * q * .30, N * q * .5, N * q * .545
    at = lambda x, y: (ox + x * s, oy - y * s)
    disc = lambda x, y, r, f, ry=None: d.ellipse([*at(x - r, y + (ry or r)), *at(x + r, y - (ry or r))], fill=f)
    d.polygon([at(-.80 + .80 * 0, 0)] + [at(.80 * np.sign(np.cos(t)) * abs(np.cos(t)) ** .72, .72 * np.sign(np.sin(t)) * abs(np.sin(t)) ** .72) for t in np.linspace(np.pi, 3 * np.pi, 160)], fill=255)
    for k in (-1, 1):
        u = np.linspace(0, 1, 30)[:, None]
        arc = lambda a, b, c: (1 - u) ** 2 * np.array(a) + 2 * u * (1 - u) * np.array(b) + u * u * np.array(c)
        horn = np.vstack([arc((.24, .56), (.44, .86), (.32, 1.18)), arc((.32, 1.18), (.78, 1.04), (.66, .44))])
        d.polygon([at(k * x, y) for x, y in horn], fill=255)
        disc(k * .88, .14, .17, 255)
        disc(k * .29, .20, .255, 0)
        disc(k * .29 + .02, .18, .165, 255)
        disc(k * .29 - .035, .245, .055, 0)
    t = np.linspace(0, 1, 60)
    x = -.50 + t
    c = np.clip(1 - (x / .50) ** 2, 0, 1)
    d.polygon([at(a, -.15 - .09 * b) for a, b in zip(x, c)] + [at(a, -.15 - .44 * np.sqrt(b)) for a, b in zip(x[::-1], c[::-1])], fill=0)
    for x0, w, y0 in ((-.105, .185, -.262), (.105, .185, -.262)):
        d.rounded_rectangle([*at(x0 - w / 2, y0 + .06), *at(x0 + w / 2, y0 - .115)], int(s * .03), fill=255)
    im = im.resize((N, N), Image.LANCZOS)
    return Image.merge('RGBA', [Image.new('L', (N, N), 255)] * 3 + [im])


def visible(im):
    o = (N - VISIBLE) // 2
    return im.crop((o, o, o + VISIBLE, o + VISIBLE))


def mask(kind):
    m = Image.new('L', (VISIBLE * 2, VISIBLE * 2), 0)
    d = ImageDraw.Draw(m)
    if kind == 'round':
        d.ellipse([8, 8, VISIBLE * 2 - 8, VISIBLE * 2 - 8], fill=255)
    else:
        d.rounded_rectangle([40, 40, VISIBLE * 2 - 40, VISIBLE * 2 - 40], 380, fill=255)
    return m.resize((VISIBLE, VISIBLE), Image.LANCZOS)


def ribbon(im):
    """Метка DEV внизу видимой части."""
    d = ImageDraw.Draw(im)
    f = ImageFont.truetype(FONT, 150)
    y0, y1 = N * .5 + VISIBLE * .235, N * .5 + VISIBLE * .235 + 176
    d.rounded_rectangle([N * .5 - 250, y0, N * .5 + 250, y1], 60, fill=(23, 16, 39, 255), outline=(255, 212, 71, 255), width=12)
    d.text((N * .5, (y0 + y1) / 2 - 4), 'DEV', font=f, fill=(255, 212, 71, 255), anchor='mm')
    return im


def save(im, name, size, folder=OUT):
    b = resize(im, size / im.width)
    a = Image.fromarray((np.clip(b, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA')
    a.save(os.path.join(folder, name), optimize=True)


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(STORE, exist_ok=True)
    hero, market = render()
    front = place(hero)
    for prefix, back, top in (('icon', backdrop(market), front), ('icon_dev', backdrop(market, .33), ribbon(front.copy()))):
        save(back, prefix + '_background.png', 432)
        save(top, prefix + '_foreground.png', 432)
        # Круглый значок вписан в круг целиком, квадратный и картинка магазина — чуть крупнее.
        near = Image.alpha_composite(back, place(hero, 1.10) if prefix == 'icon' else ribbon(place(hero, 1.10)))
        for kind, name, whole in (('round', '_round.png', visible(Image.alpha_composite(back, top))), ('square', '_square.png', visible(near))):
            cut = Image.new('RGBA', whole.size, (0, 0, 0, 0))
            cut.paste(whole, (0, 0), mask(kind))
            save(cut, prefix + name, 192)
        if prefix == 'icon':
            save(visible(near), 'google_play_icon_512.png', 512, STORE)
    save(silhouette(), 'icon_monochrome.png', 432)
    Image.new('RGB', (64, 64), (0x17, 0x10, 0x27)).save(os.path.join(OUT, 'splash.png'))


if __name__ == '__main__':
    main()
