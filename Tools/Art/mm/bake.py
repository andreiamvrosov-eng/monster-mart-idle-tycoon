"""Сборка модели из кусков: кости, запекание мягкого затенения, запись в .bytes для игры."""
import os
import struct
import numpy as np
from embreex import rtcore_scene as rtcs
from embreex.mesh_construction import TriangleMesh

F = np.float32
OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../../UnityProject/Assets/MonsterMart/Resources/Models'))


def _steps(a):
    """Разности соседних чисел: младшие байты подряд, затем старшие."""
    d = (np.diff(a.astype(np.int64), prepend=0) & 0xffff).astype('<u2')
    return (d & 255).astype(np.uint8).tobytes() + (d >> 8).astype(np.uint8).tobytes()


def streams(rec, index):
    """Вершины и треугольники, разложенные по столбцам: так файл сжимается вдвое лучше. Читает это ModelAsset.ReadPart."""
    o = [_steps(rec['p'][:, i]) for i in range(3)]
    o += [rec['n'][:, i].tobytes() for i in range(3)] + [rec['b'].tobytes()]
    o += [np.diff(rec['c'][:, i].astype(np.int16), prepend=0).astype(np.uint8).tobytes() for i in range(3)]
    o += [rec['c'][:, 3].tobytes(), rec['g'].tobytes(), rec['e'].tobytes()]
    o += [_steps(rec['t'][:, i]) for i in range(2)] + [_steps(index)]
    return b''.join(o)


def _hemisphere(n):
    i = np.arange(n) + .5
    r, a = np.sqrt(i / n), i * np.pi * (1 + 5 ** .5)
    return np.stack([r * np.cos(a), r * np.sin(a), np.sqrt(1 - i / n)], 1).astype(F)


def occlusion(tri, v, n, dist, rays=96, bias=.004):
    """Доля открытого неба для каждой вершины (1 — открыто, 0 — закрыто)."""
    if len(tri) == 0:
        return np.ones(len(v), F)
    scene = rtcs.EmbreeScene()
    TriangleMesh(scene, tri.astype(F))
    d = _hemisphere(rays)
    up = np.where(np.abs(n[:, 1:2]) < .9, np.array([[0, 1, 0]], F), np.array([[1, 0, 0]], F))
    t = np.cross(up, n)
    t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
    b = np.cross(n, t)
    out = np.empty(len(v), F)
    for k in range(0, len(v), 20000):
        s = slice(k, k + 20000)
        w = d[None, :, 0, None] * t[s, None] + d[None, :, 1, None] * b[s, None] + d[None, :, 2, None] * n[s, None]
        o = np.repeat(v[s, None] + n[s, None] * bias, rays, 1)
        r = scene.run(o.reshape(-1, 3).astype(F), w.reshape(-1, 3).astype(F), query='DISTANCE').reshape(-1, rays)
        hit = np.where((r >= dist) | (r < 0), 1, np.sqrt(np.clip(r / dist, 0, 1)))
        out[s] = hit.mean(1)
    return out


TEX = os.path.abspath(os.path.join(OUT, '../Textures/World'))
KEY = np.array([-.60, .85, -.08], F)   # направление на основной свет; то же значение — в WorldLighting.keyDirection
KEY = KEY / np.linalg.norm(KEY)


def floor_shadow(tri, lo, hi, res=48, rays=40, spread=.13, ao=1.1, blur=.9, key_dir=KEY):
    """Мягкая тень предмета на полу: направленный свет с полутенью и затенение у основания. Возвращает плотность 0..1."""
    from scipy.ndimage import gaussian_filter
    scene = rtcs.EmbreeScene()
    TriangleMesh(scene, tri.astype(F))
    nx, nz = [max(8, int(np.ceil((hi[i] - lo[i]) * res / 4)) * 4) for i in (0, 1)]
    X, Z = np.meshgrid(lo[0] + (np.arange(nx) + .5) / nx * (hi[0] - lo[0]), lo[1] + (np.arange(nz) + .5) / nz * (hi[1] - lo[1]))
    p = np.stack([X, X * 0 + .003, Z], 2).reshape(-1, 3).astype(F)
    i = np.arange(rays) + .5
    r, a = np.sqrt(i / rays) * spread, i * np.pi * (1 + 5 ** .5)
    u = np.cross(key_dir, [0, 1, 0]); u /= np.linalg.norm(u)
    w = np.cross(key_dir, u)
    d = key_dir + (np.cos(a) * r)[:, None] * u + (np.sin(a) * r)[:, None] * w
    d = (d / np.linalg.norm(d, axis=1, keepdims=True)).astype(F)
    hit = scene.run(np.repeat(p, rays, 0), np.tile(d, (len(p), 1)), query='OCCLUDED').reshape(-1, rays)
    key = (hit != -1).mean(1)
    occ = 1 - occlusion(tri, p, np.tile(np.array([[0, 1, 0]], F), (len(p), 1)), ao, rays=72)
    k = 1 - (1 - .62 * key) * (1 - np.clip(occ * 1.05, 0, .85))
    k = gaussian_filter(k.reshape(nz, nx), blur)
    # К краям тень гаснет, чтобы не было видно границы картинки.
    ex = np.minimum(np.arange(nx) + .5, nx - np.arange(nx) - .5) / (res * .22)
    ez = np.minimum(np.arange(nz) + .5, nz - np.arange(nz) - .5) / (res * .22)
    return k * np.clip(ex, 0, 1)[None] * np.clip(ez, 0, 1)[:, None]


class Model:
    def __init__(self, name):
        self.name = name
        self.bones = [('root', -1, (0, 0, 0))]
        self.parts = []
        self.sockets = []

    def bone(self, name, parent, pos):
        self.bones.append((name, [b[0] for b in self.bones].index(parent), tuple(float(x) for x in pos)))
        return self

    def add(self, *parts):
        for p in parts:
            assert any(b[0] == p.b for b in self.bones), f'{self.name}: нет кости {p.b}'
            self.parts.append(p)
        return self

    def socket(self, name, bone, pos):
        self.sockets.append((name, [b[0] for b in self.bones].index(bone), tuple(float(x) for x in pos)))
        return self

    def bounds(self):
        v = np.vstack([p.v for p in self.parts])
        return v.min(0), v.max(0)

    def shadow(self, margin=.55, res=48, skip=(), yaws=(0,)):
        """Печёт тень на полу в Textures/World/shadow_<имя>[_<поворот>].png; границы картинки — сокеты sh0 и sh1.
        yaws — повороты, с которыми предмет стоит в игре: свет в мире один, поэтому у каждого поворота своя тень."""
        from PIL import Image
        solid = [p for p in self.parts if p.kind == 0 and p.b not in skip]
        tri = np.concatenate([p.v[p.f] for p in solid])
        v = tri.reshape(-1, 3)
        keys = []
        for yaw in yaws:
            c, s = np.cos(np.radians(yaw)), np.sin(np.radians(yaw))
            keys.append(np.array([c * KEY[0] - s * KEY[2], KEY[1], s * KEY[0] + c * KEY[2]], F))
        ext = np.stack([v[:, 1].max() * np.array([-k[0], -k[2]]) / k[1] for k in keys])
        lo = v[:, [0, 2]].min(0) + np.minimum(ext.min(0), 0) - margin
        hi = v[:, [0, 2]].max(0) + np.maximum(ext.max(0), 0) + margin
        os.makedirs(TEX, exist_ok=True)
        for yaw, key in zip(yaws, keys):
            k = floor_shadow(tri, lo, hi, res, key_dir=key)
            im = np.zeros(k.shape + (4,), np.uint8)
            im[..., :3] = 255
            im[..., 3] = np.round(np.clip(k, 0, 1) * 255)
            Image.fromarray(im[::-1], 'RGBA').save(os.path.join(TEX, f'shadow_{self.name}{f"_{yaw}" if yaw else ""}.png'), optimize=True)
        self.socket('sh0', 'root', (lo[0], 0, lo[1])).socket('sh1', 'root', (hi[0], 0, hi[1]))
        return self

    def save(self, ao=.5, ground=False, strength=1.0, floor=.25, out=OUT):
        """ao — радиус затенения в метрах; ground — учитывать пол y=0."""
        solid = [p for p in self.parts if p.ao and p.cast and p.kind == 0]
        tris = np.concatenate([p.v[p.f] for p in solid]) if solid else np.zeros((0, 3, 3), F)
        if ground and len(tris):
            q = 4.0
            tris = np.concatenate([tris, np.array([[[-q, 0, -q], [q, 0, -q], [q, 0, q]], [[-q, 0, -q], [q, 0, q], [-q, 0, q]]], F)])
        groups = {}
        for p in self.parts:
            groups.setdefault(p.kind, []).append(p)
        names = [b[0] for b in self.bones]
        o = [b'MMD2', struct.pack('<H', len(self.bones))]
        for b in self.bones:
            nb = b[0].encode()
            o.append(struct.pack('<B', len(nb)) + nb + struct.pack('<h3f', b[1], *b[2]))
        o.append(struct.pack('<H', len(self.sockets)))
        for s in self.sockets:
            nb = s[0].encode()
            o.append(struct.pack('<B', len(nb)) + nb + struct.pack('<h3f', s[1], *s[2]))
        o.append(struct.pack('<B', len(groups)))
        info = []
        for kind, ps in sorted(groups.items()):
            v = np.vstack([p.v for p in ps])
            n = np.vstack([p.n for p in ps])
            c = np.vstack([p.c for p in ps])
            g = np.concatenate([p.g for p in ps])
            e = np.concatenate([p.e for p in ps])
            uv = np.vstack([p.uv for p in ps])
            b = np.concatenate([np.full(len(p.v), names.index(p.b)) for p in ps])
            f, off = [], 0
            for p in ps:
                f.append(p.f + off)
                off += len(p.v)
            f = np.vstack(f)
            a = np.ones(len(v), F)
            if kind == 0 and len(tris):
                own = np.concatenate([np.full(len(p.v), p.ao_scale if p.ao else 0, F) for p in ps])
                a = occlusion(tris, v, n, ao)
                a = np.clip(1 - (1 - a) * strength * own, floor, 1)
            if kind == 1:
                a, e = np.clip(e, 0, 1), np.zeros(len(v), F)   # сила ореола хранится в альфе
            used = np.unique(f)
            remap = np.full(len(v), -1)
            remap[used] = np.arange(len(used))
            v, n, c, g, e, uv, b, a, f = v[used], n[used], c[used], g[used], e[used], uv[used], b[used], a[used], remap[f]
            assert len(v) < 65536, f'{self.name}: слишком много вершин {len(v)}'
            lo, hi = v.min(0), v.max(0)
            sz = np.maximum(hi - lo, 1e-6)
            rec = np.zeros(len(v), np.dtype([('p', '<u2', 3), ('n', 'i1', 3), ('b', 'u1'), ('c', 'u1', 4), ('g', 'u1'), ('e', 'u1'), ('t', '<u2', 2)]))
            rec['p'] = np.round((v - lo) / sz * 65535)
            rec['n'] = np.round(np.clip(n, -1, 1) * 127)
            rec['b'] = b
            rec['c'][:, :3] = np.round(np.clip(c, 0, 1) * 255)
            rec['c'][:, 3] = np.round(a * 255)
            rec['g'] = np.round(np.clip(g, 0, 1) * 255)
            rec['e'] = np.round(np.clip(e / 4, 0, 1) * 255)
            rec['t'] = np.round(np.clip(uv, 0, 1) * 65535)
            o.append(struct.pack('<BII6f', kind, len(v), len(f) * 3, *lo, *hi))
            o.append(streams(rec, f.ravel()))
            info.append(f'{["lit", "glow", "screen"][kind]} {len(v)}в/{len(f)}т')
        os.makedirs(out, exist_ok=True)
        data = b''.join(o)
        with open(os.path.join(out, self.name + '.bytes'), 'wb') as fh:
            fh.write(data)
        print(f'{self.name}: {", ".join(info)}, костей {len(self.bones)}, {len(data) // 1024} КБ')
        return self


def run_all(table, build, args):
    """Собирает модели параллельно. Имена можно задавать по маске: shelf_*"""
    import time
    from concurrent.futures import ProcessPoolExecutor
    names = [n for a in (args or list(table)) for n in table if n == a or (a.endswith('*') and n.startswith(a[:-1]))]
    if not names:
        raise SystemExit('Нет моделей с такими именами: ' + ' '.join(args))
    t = time.time()
    if len(names) == 1:
        build(names[0])
    else:
        with ProcessPoolExecutor(4) as pool:
            for r in [pool.submit(build, n) for n in names]:
                r.result()
    print(f'{len(names)} моделей, {time.time() - t:.1f} с')
