"""Шрифт интерфейса: поле расстояний (SDF) Nunito Black и ExtraBold в одном атласе.
Результат: Resources/Fonts/nunito.png и nunito.bytes. Запуск: python3 font.py"""
import os
import struct
import numpy as np
import uharfbuzz as hb
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt
from fontTools.ttLib import TTFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.abspath(os.path.join(HERE, '../../UnityProject/Assets/MonsterMart/Resources/Fonts'))
EM, SPREAD, SS = 48, 6, 6      # размер буквы и поля в пикселях атласа, запас растра
FONTS = [('fonts/Nunito-Black.ttf', 0), ('fonts/Nunito-ExtraBold.ttf', 1)]
CHARS = [chr(c) for c in list(range(32, 127)) + list(range(0xA0, 0x180)) + list(range(0x400, 0x460)) + [0x490, 0x491]]
CHARS += list('–—‘’‚“”„†•…‹›€₽№™−≈≠≤≥∞×÷°')
KERN = [chr(c) for c in list(range(33, 127)) + list(range(0x410, 0x450)) + [0x401, 0x451]] + list('«»„“”’–—…áčďéěíňóřšťúůýžÁČĎÉĚÍŇÓŘŠŤÚŮÝŽ')


def glyphs(path):
    font = ImageFont.truetype(os.path.join(HERE, path), EM * SS)
    cmap = TTFont(os.path.join(HERE, path)).getBestCmap()
    out = {}
    pad = SPREAD * SS
    for ch in dict.fromkeys(CHARS):
        if ord(ch) not in cmap:
            continue
        adv = font.getlength(ch) / (EM * SS)
        x0, y0, x1, y1 = font.getbbox(ch, anchor='ls')
        if x1 <= x0 or y1 <= y0:
            out[ch] = (None, 0, 0, adv)
            continue
        # Границы выравниваются по пикселям атласа, чтобы буквы стояли ровно.
        X0, Y0 = int(np.floor(x0 / SS)) - SPREAD, int(np.floor(y0 / SS)) - SPREAD
        w, h = int(np.ceil(x1 / SS)) + SPREAD - X0, int(np.ceil(y1 / SS)) + SPREAD - Y0
        im = Image.new('L', (w * SS, h * SS), 0)
        ImageDraw.Draw(im).text((-X0 * SS, -Y0 * SS), ch, font=font, fill=255, anchor='ls')
        a = np.asarray(im, np.float32) / 255
        d = distance_transform_edt(a >= .5) - distance_transform_edt(a < .5) + (a - .5)
        d = d.reshape(h, SS, w, SS).mean((1, 3)) / SS
        out[ch] = (np.clip(.5 + d / (2 * SPREAD), 0, 1), X0 / EM, -Y0 / EM, adv)
    return out


def kerning(path, have):
    blob = hb.Blob.from_file_path(os.path.join(HERE, path))
    font = hb.Font(hb.Face(blob))
    up = font.face.upem

    def width(s):
        b = hb.Buffer()
        b.add_str(s)
        b.guess_segment_properties()
        hb.shape(font, b, {'kern': True, 'liga': False})
        return sum(p.x_advance for p in b.glyph_positions)
    one = {c: width(c) for c in KERN if c in have}
    res = []
    for a in one:
        for b in one:
            if (ord(a) < 0x250) != (ord(b) < 0x250) and a.isalpha() and b.isalpha():
                continue
            k = width(a + b) - one[a] - one[b]
            if abs(k) >= up * .018:
                res.append((ord(a), ord(b), int(round(k / up * 1000))))
    return res


def main():
    os.makedirs(OUT, exist_ok=True)
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(4) as pool:
        g = [pool.submit(glyphs, p) for p, _ in FONTS]
        have = set(CHARS)
        k = [pool.submit(kerning, p, have) for p, _ in FONTS]
        sets, kerns = [r.result() for r in g], [r.result() for r in k]
    cells = [(f, ch, g[0]) for f, s in enumerate(sets) for ch, g in s.items() if g[0] is not None]
    cells.sort(key=lambda c: -c[2].shape[0])
    W, x, y, row, pos = 2048, 1, 1, 0, {}
    for f, ch, im in cells:
        h, w = im.shape
        if x + w + 1 > W:
            x, y, row = 1, y + row + 1, 0
        pos[f, ch] = (x, y)
        x += w + 1
        row = max(row, h)
    used = y + row + 1
    H = 1 << int(np.ceil(np.log2(used)))
    atlas = np.zeros((H, W), np.float32)
    for f, ch, im in cells:
        px, py = pos[f, ch]
        atlas[py:py + im.shape[0], px:px + im.shape[1]] = im
    Image.fromarray(np.round(atlas * 255).astype(np.uint8), 'L').save(os.path.join(OUT, 'nunito.png'), optimize=True)
    o = [b'SDF1', struct.pack('<HHffB', W, H, EM, SPREAD, len(FONTS))]
    nk = 0
    for f, (path, _) in enumerate(FONTS):
        tt = TTFont(os.path.join(HERE, path))
        up = tt['head'].unitsPerEm
        o.append(struct.pack('<4f', tt['hhea'].ascent / up, -tt['hhea'].descent / up, tt['OS/2'].sCapHeight / up, tt['OS/2'].sxHeight / up))
        o.append(struct.pack('<H', len(sets[f])))
        for ch, (im, ox, oy, adv) in sets[f].items():
            px, py = pos.get((f, ch), (0, 0))
            h, w = im.shape if im is not None else (0, 0)
            # y в атласе Unity отсчитывается снизу
            o.append(struct.pack('<IHHHHfff', ord(ch), px, H - py - h if h else 0, w, h, ox, oy, adv))
        ks = kerns[f]
        nk += len(ks)
        o.append(struct.pack('<I', len(ks)))
        for a, b, k in ks:
            o.append(struct.pack('<HHh', a, b, k))
    data = b''.join(o)
    with open(os.path.join(OUT, 'nunito.bytes'), 'wb') as fh:
        fh.write(data)
    print(f'Атлас {W}x{H} (занято {used}), знаков {[len(s) for s in sets]}, кернинг {nk} пар, {os.path.getsize(os.path.join(OUT, "nunito.png")) // 1024} + {len(data) // 1024} КБ')


if __name__ == '__main__':
    main()
