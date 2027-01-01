"""Атлас эффектов мира: Textures/World/fx.png, 8x8 ячеек по 128 px. Порядок повторён в Scripts/Game/Fx/FxSprite.cs."""
import os
import subprocess
import sys
import numpy as np
from PIL import Image
import icons
from icons import Glyph, fit, bleed, RES, TMP, VIEWER

C = 128


def white(alpha):
    im = np.zeros((C, C, 4), np.uint8)
    im[..., :3] = 255
    im[..., 3] = np.round(np.clip(alpha, 0, 1) * 255)
    return Image.fromarray(im, 'RGBA')


def main():
    if '--fast' not in sys.argv:
        icons.models()
    y, x = np.mgrid[0:C, 0:C].astype(np.float32)
    u, v = (x + .5) / C * 2 - 1, 1 - (y + .5) / C * 2
    r, a = np.hypot(u, v), np.arctan2(v, u)
    s = lambda e0, e1, t: (lambda k: k * k * (3 - 2 * k))(np.clip((t - e0) / (e1 - e0), 0, 1))
    glow = np.clip(1 - r, 0, 1) ** 2.2
    spark = np.clip(np.exp(-np.abs(u) * 22) * np.clip(1 - np.abs(v), 0, 1) ** 1.6 + np.exp(-np.abs(v) * 22) * np.clip(1 - np.abs(u), 0, 1) ** 1.6 + np.exp(-r * r * 26) * 1.1, 0, 1) * s(1, .75, r)
    ring = np.exp(-((r - .78) / .075) ** 2) * s(1, .9, r) + np.exp(-((r - .70) / .16) ** 2) * .28 * s(1, .9, r)
    puff = np.zeros_like(r)
    for cx, cy, rr in ((0, 0, .52), (-.36, .10, .36), (.34, .16, .38), (.05, .38, .36), (-.12, -.34, .36), (.30, -.28, .32), (-.40, -.18, .28)):
        puff = np.maximum(puff, s(rr, rr * .62, np.hypot(u - cx, v - cy)))
    blob = s(1, .12, r) ** 1.35
    beam = s(1.0, .0, np.abs(u) / np.maximum(.18 + (1 - v) * .40, .02)) * s(1, .55, v) * s(-1, .2, v) * .9
    dash = np.exp(-((r - .80) / .06) ** 2) * s(.10, .22, np.abs(((a / (2 * np.pi) * 12) % 1) - .5))
    conf = (np.abs(u) < .34) & (np.abs(v) < .52)
    # Облачко-подсказка с хвостиком.
    q = np.abs(np.stack([u, v - .12], -1)) - np.array([.88 - .42, .80 - .42])
    box = np.hypot(np.maximum(q[..., 0], 0), np.maximum(q[..., 1], 0)) + np.minimum(q.max(-1), 0) - .42
    tail = np.maximum(np.abs(u) * 1.9 + (v + .95) * -.62 + .0, np.maximum(v + .45, -.95 - v))
    bubble = s(.016, -.016, np.minimum(box, tail * .5))
    # Снежинка: один луч с веточками, повторённый шесть раз.
    f = np.abs((a + np.pi / 6) % (np.pi / 3) - np.pi / 6)
    fx, fy = r * np.cos(f), r * np.sin(f)

    def seg(x0, y0, x1, y1, w):
        t = np.clip(((fx - x0) * (x1 - x0) + (fy - y0) * (y1 - y0)) / ((x1 - x0) ** 2 + (y1 - y0) ** 2), 0, 1)
        return np.hypot(fx - x0 - t * (x1 - x0), fy - y0 - t * (y1 - y0)) - w
    flake = s(.018, -.018, np.minimum(np.minimum(seg(0, 0, .86, 0, .062), seg(.40, 0, .58, .22, .050)), seg(.62, 0, .76, .18, .045)))
    streak = np.exp(-(v / .10) ** 2) * s(-1, .6, u) * s(1, .85, u)
    cells = {}
    for k in range(8):
        cells[k] = ('coin', 270 + k * 22.5)
    for k in range(4):
        cells[16 + k] = ('crystal', k * 15)
    spec = ','.join(f'{m}_{k}={m}:{yaw}:8:1:0' for k, (m, yaw) in cells.items())
    out = os.path.join(TMP, 'fx')
    subprocess.run(['dotnet', 'run', '--no-build', '--', spec, '--out', out, '--cell', '256', '--res', RES + ';' + os.path.join(TMP, 'res')], cwd=VIEWER, check=True, stdout=subprocess.DEVNULL)
    img = {}
    for k, (m, yaw) in cells.items():
        im = Image.open(os.path.join(out, f'{m}_{k}.png')).convert('RGBA')
        if m == 'coin':   # монета сплющивается при повороте: масштаб единый по высоте
            im = im
        img[k] = fit(im, C - 8)
    for k, al in {8: glow, 9: spark, 10: None, 11: ring, 12: puff, 13: None, 14: conf.astype(np.float32), 15: None, 24: bubble, 25: beam, 26: blob, 27: dash, 28: streak, 42: flake}.items():
        if al is not None:
            img[k] = white(al)
    g = icons.glyphs()
    big = lambda n: fit(g[n].resize((256, 256), Image.LANCZOS), C - 8)
    img[10], img[15] = big('star_flat'), big('bolt_flat')
    atlas_icons = {}
    with open(os.path.join(RES, 'Textures/UI/icons.txt')) as f:
        for ln in f:
            n, *p = ln.split()
            atlas_icons[n] = tuple(map(int, p))
    ui = Image.open(os.path.join(RES, 'Textures/UI/icons.png')).convert('RGBA')

    def icon(n):
        x0, y0, w, h = atlas_icons[n]
        return fit(ui.crop((x0, ui.size[1] - y0 - h, x0 + w, ui.size[1] - y0)), C - 8)
    img[13] = icon('heart')

    def tint(n, c):
        im = np.asarray(big(n)).copy()
        im[..., :3] = c
        return Image.fromarray(im, 'RGBA')
    img[20], img[21] = tint('smile', (92, 214, 64)), tint('sad', (255, 66, 103))
    # Вопрос, восклицание, Z, нота — шрифтом Nunito.
    from PIL import ImageDraw, ImageFont
    font = ImageFont.truetype(os.path.join(os.path.dirname(__file__), 'fonts/Nunito-Black.ttf'), 420)

    def letter(ch, c):
        im = Image.new('L', (512, 512), 0)
        x0, y0, x1, y1 = font.getbbox(ch)
        ImageDraw.Draw(im).text((256 - (x0 + x1) / 2, 256 - (y0 + y1) / 2), ch, font=font, fill=255)
        out = Image.new('RGBA', (512, 512), c + (0,))
        out.putalpha(im)
        return fit(out, C - 8)
    img[22], img[23] = letter('?', (139, 92, 246)), letter('!', (255, 66, 103))
    img[29], img[30] = letter('Z', (255, 255, 255)), big('music')
    img[31] = big('up')
    for k, n in enumerate(('product_jelly_brains', 'product_space_soda', 'product_ghost_ice_cream', 'product_moon_cookies', 'product_batteries', 'box', 'star', 'gift')):
        img[32 + k] = icon(n)
    img[40], img[41] = big('check'), big('clock')
    atlas = Image.new('RGBA', (C * 8, C * 8), (0, 0, 0, 0))
    for k, im in img.items():
        o = (C - im.size[0]) // 2
        atlas.paste(im, ((k % 8) * C + o, (k // 8) * C + o))
    p = os.path.join(RES, 'Textures/World/fx.png')
    bleed(atlas, 6).save(p, optimize=True)
    print(f'fx.png: {len(img)} картинок, {os.path.getsize(p) // 1024} КБ')


if __name__ == '__main__':
    main()
