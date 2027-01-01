"""Наклейка NOVA на пол магазина: Textures/World/sticker_nova.png. Запуск: python3 sticker.py"""
import os
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '../../UnityProject/Assets/MonsterMart/Resources/Textures/World/sticker_nova.png')
N, K = 320, 4   # размер картинки и запас для сглаживания


def star(cx, cy, r, inner=.46):
    a = [np.pi / 2 + k * np.pi / 5 for k in range(10)]
    return [(cx + np.cos(t) * r * (1 if k % 2 == 0 else inner), cy - np.sin(t) * r * (1 if k % 2 == 0 else inner)) for k, t in enumerate(a)]


def main():
    S = N * K
    c = S / 2
    y, x = np.mgrid[0:S, 0:S].astype(np.float32)
    r = np.hypot(x - c, y - c) / c
    t = np.clip((y / S), 0, 1)[..., None]
    violet = (1 - t) * np.array([168, 85, 247], np.float32) + t * np.array([76, 29, 149], np.float32)
    gold = (1 - t) * np.array([255, 236, 150], np.float32) + t * np.array([255, 170, 30], np.float32)
    im = np.zeros((S, S, 4), np.float32)
    im[..., :3] = violet
    im[..., 3] = (r < .985) * 255.
    ring = ((r > .895) & (r < .985)) | ((r > .835) & (r < .858))
    im[ring, :3] = gold[ring]
    im[(r >= .858) & (r <= .895), :3] = (43, 15, 92)
    base = Image.fromarray(im.astype(np.uint8), 'RGBA')
    gold_image = Image.fromarray(np.dstack([gold, np.full((S, S), 255.)]).astype(np.uint8), 'RGBA')
    font = lambda size: ImageFont.truetype(os.path.join(HERE, 'fonts/Nunito-Black.ttf'), int(size * S))

    def mask(draw):
        m = Image.new('L', (S, S), 0)
        draw(ImageDraw.Draw(m))
        return m

    def put(m, fill, edge=.012, dark=(43, 15, 92, 255)):
        """Фигура с тёмной обводкой."""
        wide = m.filter(ImageFilter.GaussianBlur(edge * S)).point(lambda v: 255 if v > 40 else 0).filter(ImageFilter.GaussianBlur(K / 2))
        base.paste(Image.new('RGBA', (S, S), dark), (0, 0), ImageChops.lighter(wide, m))
        base.paste(fill if isinstance(fill, Image.Image) else Image.new('RGBA', (S, S), fill), (0, 0), m)

    for a in range(0, 360, 30):   # искры по кругу
        q = np.radians(a + 15)
        put(mask(lambda d: d.polygon(star(c + np.cos(q) * c * .755, c - np.sin(q) * c * .755, c * .035, .3), fill=255)), (240, 171, 252, 255), .001)
    put(mask(lambda d: d.polygon(star(c, c * .56, c * .33), fill=255)), gold_image)

    def write(text, size, cy, fill):
        f = font(size)
        x0, y0, x1, y1 = f.getbbox(text)
        put(mask(lambda d: d.text((c - (x0 + x1) / 2, cy * S - (y0 + y1) / 2), text, font=f, fill=255)), fill)
    write('NOVA', .245, .555, (255, 255, 255, 255))
    write('GAMES', .098, .735, gold_image)
    out = base.resize((N, N), Image.LANCZOS)
    # Цвет под прозрачным краем: без тёмной каймы при сглаживании.
    a = np.asarray(out).copy()
    a[a[..., 3] == 0, :3] = (255, 200, 80)
    Image.fromarray(a, 'RGBA').save(OUT, optimize=True)
    print('sticker_nova.png', os.path.getsize(OUT) // 1024, 'КБ')


if __name__ == '__main__':
    main()
