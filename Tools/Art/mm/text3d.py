"""Объёмные буквы из шрифта Nunito (OFL): растр → поле расстояний → выдавливание со скруглением."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt, map_coordinates
from .geo import sdf, extr, F

FONT = os.path.join(os.path.dirname(__file__), '../fonts/Nunito-Black.ttf')
PX = 160


def letter(ch, height, depth, bevel, tris=420):
    """Буква с нижним левым углом в начале координат. Лицевая сторона смотрит на -Z. Возвращает (сетка, ширина)."""
    font = ImageFont.truetype(FONT, PX)
    x0, y0, x1, y1 = font.getbbox(ch)
    cap = font.getbbox('M')
    pad = 24
    im = Image.new('L', (x1 - x0 + pad * 2, cap[3] - cap[1] + pad * 2), 0)
    ImageDraw.Draw(im).text((pad - x0, pad - cap[1]), ch, font=font, fill=255)
    a = np.asarray(im, F) / 255
    s = height / (cap[3] - cap[1])
    d = (distance_transform_edt(a < .5) - distance_transform_edt(a >= .5)).astype(F) * s
    h, w = a.shape

    def f(p):
        u, v = p[:, 0] / s + pad, h - pad - p[:, 1] / s
        k = map_coordinates(d, [np.clip(v, 0, h - 1), np.clip(u, 0, w - 1)], order=1, mode='nearest')
        return extr(k, p[:, 2], depth, bevel)
    m = sdf(f, (-pad * s * .6, -pad * s * .6, -depth * .75), ((x1 - x0) * s + pad * s * .6, height + pad * s * .6, depth * .75), height / 26, tris, eps=height / 60)
    return m, (font.getlength(ch)) * s


def text(string, height, depth=.06, bevel=.018, tris=420, gap=0.):
    """Список (сетка, центр x) для строки, отцентрированной по x."""
    out, x = [], 0.
    for ch in string:
        if ch == ' ':
            x += height * .42
            continue
        m, w = letter(ch, height, depth, bevel, tris)
        out.append((m.move(x, 0, 0), x + w / 2))
        x += w + gap
    return [(m.move(-(x - gap) / 2), c - (x - gap) / 2) for m, c in out], x - gap
