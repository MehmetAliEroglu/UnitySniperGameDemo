"""Araç modelleme geometri çekirdeği (Blender 4.3.2 / bpy).

Koordinatlar "araç uzayı": X = sağ, Y = ileri, Z = yukarı, metre. Orijin: aksların ortası, zeminde.
Her üretici bir Part listesi döndürür; Part = köşeler + yüzler + kaynak materyal adı + LOD bilgisi.
"""
import math
import numpy as np
from mathutils import Vector, Matrix
from mathutils.geometry import delaunay_2d_cdt


class Part:
    """lod: parçanın görüneceği en yüksek LOD indeksi (0 = sadece yakın plan). dens: atlas yoğunluk çarpanı."""
    __slots__ = ("v", "f", "mat", "lod", "dens", "smooth", "uv")

    def __init__(self, v, f, mat="plastic", lod=1, dens=1.0, smooth=True):
        self.v = np.asarray(v, dtype=float).reshape(-1, 3)
        self.f = [tuple(int(i) for i in q) for q in f]
        self.mat, self.lod, self.dens, self.smooth = mat, lod, dens, smooth
        self.uv = None  # köşe başına UV (gösterge ekranları için); None = atlas

    def copy(self):
        p = Part(self.v.copy(), list(self.f), self.mat, self.lod, self.dens, self.smooth)
        p.uv = None if self.uv is None else self.uv.copy()
        return p

    def move(self, x=0, y=0, z=0):
        self.v = self.v + np.array([x, y, z], float)
        return self

    def rot(self, axis, deg, about=(0, 0, 0)):
        m = np.array(Matrix.Rotation(math.radians(deg), 3, axis if isinstance(axis, str) else Vector(axis)))
        c = np.array(about, float)
        self.v = (self.v - c) @ m.T + c
        return self

    def scale(self, sx, sy=None, sz=None, about=(0, 0, 0)):
        sy = sx if sy is None else sy
        sz = sx if sz is None else sz
        c = np.array(about, float)
        self.v = (self.v - c) * np.array([sx, sy, sz]) + c
        if sx * sy * sz < 0:
            self.f = [tuple(reversed(q)) for q in self.f]
        return self

    def warp(self, fn):
        self.v = np.array([fn(*p) for p in self.v], float)
        return self


def flat(*items):
    out = []
    for i in items:
        if i is None:
            continue
        if isinstance(i, Part):
            out.append(i)
        else:
            out.extend(flat(*i))
    return out


def mirror(parts):
    return [p.copy().scale(-1, 1, 1) for p in flat(parts)]


def both(parts):
    parts = flat(parts)
    return parts + mirror(parts)


def move(parts, x=0, y=0, z=0):
    return [p.copy().move(x, y, z) for p in flat(parts)]


def rot(parts, axis, deg, about=(0, 0, 0)):
    return [p.copy().rot(axis, deg, about) for p in flat(parts)]


def tag(parts, **kw):
    for p in flat(parts):
        for k, v in kw.items():
            setattr(p, k, v)
    return flat(parts)


# ------------------------------------------------------------------ 2B yardımcılar
def area2(p):
    x, y = p[:, 0], p[:, 1]
    return 0.5 * float(np.sum(x * np.roll(y, -1) - np.roll(x, -1) * y))


def ccw(p):
    p = np.asarray(p, float)
    return p if area2(p) > 0 else p[::-1]


def fillet(pts, r=0.03, seg=5):
    """Köşeleri yuvarlatılmış çokgen. pts: (x, y) ya da (x, y, yarıçap)."""
    P = [np.array(p[:2], float) for p in pts]
    R = [p[2] if len(p) > 2 else r for p in pts]
    out, n = [], len(P)
    for i in range(n):
        a, b, c = P[i - 1], P[i], P[(i + 1) % n]
        u, w = a - b, c - b
        lu, lw = np.linalg.norm(u), np.linalg.norm(w)
        if lu < 1e-6 or lw < 1e-6:
            continue
        u, w = u / lu, w / lw
        cosang = float(np.clip(np.dot(u, w), -1, 1))
        ang = math.acos(cosang)
        if R[i] <= 1e-5 or ang > math.radians(176):
            out.append(b)
            continue
        t = min(R[i] / math.tan(ang / 2), lu * 0.48, lw * 0.48)
        rr = t * math.tan(ang / 2)
        bis = (u + w) / np.linalg.norm(u + w)
        cen = b + bis * (rr / math.sin(ang / 2))
        p0, p1 = b + u * t - cen, b + w * t - cen
        a0 = math.atan2(p0[1], p0[0])
        d = math.atan2(p1[1], p1[0]) - a0
        d = (d + math.pi) % (2 * math.pi) - math.pi
        for k in range(seg + 1):
            th = a0 + d * k / seg
            out.append(cen + rr * np.array([math.cos(th), math.sin(th)]))
    return np.array(out)


def arc(cx, cy, r, a0, a1, n=16):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
             cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n)), 0) for i in range(n + 1)]


def circle(r, n=32, cx=0, cy=0, ry=None):
    ry = r if ry is None else ry
    return np.array([(cx + r * math.cos(2 * math.pi * i / n), cy + ry * math.sin(2 * math.pi * i / n)) for i in range(n)])


def rrect(w, h, r=0.02, seg=4, cx=0, cy=0):
    return fillet([(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2), (cx + w / 2, cy + h / 2), (cx - w / 2, cy + h / 2)], r, seg)


def resample(p, step):
    out, n = [], len(p)
    for i in range(n):
        a, b = p[i], p[(i + 1) % n]
        k = max(1, int(math.ceil(np.linalg.norm(b - a) / step)))
        out += [a + (b - a) * j / k for j in range(k)]
    return np.array(out)


def offset2(p, d):
    """CCW çokgeni içeri (d>0) kaydırır; köşe sayısı korunur."""
    a, c = np.roll(p, 1, 0), np.roll(p, -1, 0)
    e1, e2 = p - a, c - p
    n1 = np.stack([-e1[:, 1], e1[:, 0]], 1) / np.maximum(np.linalg.norm(e1, axis=1), 1e-9)[:, None]
    n2 = np.stack([-e2[:, 1], e2[:, 0]], 1) / np.maximum(np.linalg.norm(e2, axis=1), 1e-9)[:, None]
    m = n1 + n2
    m /= np.maximum(np.linalg.norm(m, axis=1), 1e-9)[:, None]
    cosv = np.clip(np.sum(m * n1, 1), 0.45, 1)
    return p + m * (d / cosv)[:, None]


def inside(pts, poly):
    x, y = pts[:, 0], pts[:, 1]
    r = np.zeros(len(pts), bool)
    q = np.roll(poly, -1, 0)
    for (x0, y0), (x1, y1) in zip(poly, q):
        c = (y0 > y) != (y1 > y)
        with np.errstate(divide="ignore", invalid="ignore"):
            r ^= c & (x < (x1 - x0) * (y - y0) / (y1 - y0 + 1e-300) + x0)
    return r


def seg_dist(pts, poly):
    d = np.full(len(pts), 1e9)
    q = np.roll(poly, -1, 0)
    for a, b in zip(poly, q):
        ab = b - a
        t = np.clip(((pts - a) @ ab) / max(ab @ ab, 1e-12), 0, 1)
        d = np.minimum(d, np.linalg.norm(pts - a - t[:, None] * ab, axis=1))
    return d


# ------------------------------------------------------------------ Panel
def panel(outline, fn, thick=0.02, r=0.006, holes=(), step=0.07, seg=3, mat="paint", back="inner", lod=3,
          hole_r=None, hole_thick=None, dens=1.0, flip=False, dish=0.0):
    """2B kontürü fn(u, v) -> 3B yüzeyine oturtur; dış kenarı r yarıçapıyla yuvarlatır, thick kadar içeri iner.
    Panel aralıkları (kapı/kaput çizgileri) bu yuvarlatılmış kenarlardan doğar. holes: pencere vb. boşluklar."""
    O = resample(ccw(outline), step)
    H = [resample(ccw(h), step) for h in holes]
    hr = r if hole_r is None else hole_r

    def P(uv):
        return np.array([fn(float(a), float(b)) for a, b in uv], float)

    def N(uv):
        e = 1e-3
        du = P(uv + [e, 0]) - P(uv - [e, 0])
        dv = P(uv + [0, e]) - P(uv - [0, e])
        n = np.cross(du, dv)
        n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
        return -n if flip else n

    verts, faces = [], []

    def addv(a):
        s = sum(len(x) for x in verts)
        verts.append(a)
        return s

    inner_loops = [offset2(O, r)] + [offset2(h, -hr) for h in H]
    lo, hi = O.min(0), O.max(0)
    gx = np.linspace(lo[0], hi[0], max(2, int((hi[0] - lo[0]) / step) + 2))
    gy = np.linspace(lo[1], hi[1], max(2, int((hi[1] - lo[1]) / step) + 2))
    G = np.stack(np.meshgrid(gx, gy), -1).reshape(-1, 2)
    ok = inside(G, inner_loops[0]) & (seg_dist(G, inner_loops[0]) > step * 0.35)
    for h in inner_loops[1:]:
        ok &= ~inside(G, h) & (seg_dist(G, h) > step * 0.35)
    G = G[ok]
    base = np.concatenate(inner_loops + [G]) if len(G) else np.concatenate(inner_loops)
    edges, s = [], 0
    for L in inner_loops:
        k = len(L)
        edges += [(s + i, s + (i + 1) % k) for i in range(k)]
        s += k
    res = delaunay_2d_cdt([Vector(p) for p in base], edges, [], 0, 1e-7, True)
    cv = np.array([tuple(p) for p in res[0]])
    orig = res[3]
    remap = {}
    for new, olds in enumerate(orig):
        for o in olds:
            remap[o] = new
    tri = np.array([t for t in res[2] if len(t) == 3])
    cen = cv[tri].mean(1)
    keep = inside(cen, inner_loops[0])
    for h in inner_loops[1:]:
        keep &= ~inside(cen, h)
    tri = tri[keep]
    pn = N(cv)
    p3 = P(cv)
    if dish:
        dd = np.minimum(seg_dist(cv, inner_loops[0]) / 0.12, 1)
        p3 = p3 + pn * (dish * np.sin(dd * math.pi / 2))[:, None]
    b0 = addv(p3)

    def orient(t):
        a, b, c = t
        n = np.cross(p3[b] - p3[a], p3[c] - p3[a])
        return (a, b, c) if n @ pn[a] >= 0 else (a, c, b)

    tri = [orient(t) for t in tri]
    faces += [tuple(b0 + i for i in t) for t in tri]
    front_count = len(faces)

    s = 0
    back_rings = []
    for li, L in enumerate([O] + H):
        k = len(L)
        rr = r if li == 0 else hr
        th = thick if li == 0 or hole_thick is None else hole_thick
        sgn = 1 if li == 0 else -1
        prev = [b0 + remap[s + i] for i in range(k)]
        s += k
        rings = []
        for q in range(1, seg + 1):
            a = q / seg * math.pi / 2
            rings.append((sgn * rr * (1 - math.sin(a)), rr * (1 - math.cos(a))))
        rings.append((0, max(th, rr * 1.01)))
        for ins, dep in rings:
            uv = offset2(L, ins) if abs(ins) > 1e-9 else L
            a = addv(P(uv) - N(uv) * dep)
            cur = [a + i for i in range(k)]
            for i in range(k):
                j = (i + 1) % k
                q = (prev[i], cur[i], cur[j], prev[j])
                faces.append(q if (li == 0) != flip else q[::-1])
            prev = cur
        back_rings.append(prev)
    allv = np.concatenate(verts)
    # kenar şeritlerinin yönünü doğrula (dışa baksın)
    out = [Part(allv, faces, mat, lod, dens)]
    if back:
        # arka yüz: aynı üçgenleme, thick kadar içeride, ters yönlü
        bp = P(cv) - pn * (thick * 0.98)
        idx = {}
        s = 0
        for li, L in enumerate([O] + H):
            for i in range(len(L)):
                idx[remap[s + i]] = allv[back_rings[li][i]]
            s += len(L)
        for i, p in idx.items():
            bp[i] = p
        out.append(Part(bp, [(a, c, b) for a, b, c in tri], back, min(lod, 1), 0.25))
    return out


# ------------------------------------------------------------------ Süpürme / torna / loft
def _frames(path, up=(0, 0, 1), closed=False):
    path = np.asarray(path, float)
    n = len(path)
    if closed:
        t = np.roll(path, -1, 0) - np.roll(path, 1, 0)
    else:
        t = np.gradient(path, axis=0) if n > 2 else np.repeat((path[-1] - path[0])[None], n, 0)
    t /= np.maximum(np.linalg.norm(t, axis=1), 1e-12)[:, None]
    up = np.asarray(up, float)
    fr = []
    last = None
    for i in range(n):
        u = up if last is None else last
        s = np.cross(t[i], u)
        if np.linalg.norm(s) < 1e-4:
            s = np.cross(t[i], [1, 0, 0.01])
        s /= np.linalg.norm(s)
        w = np.cross(s, t[i])
        last = w
        fr.append((s, w))
    return path, t, fr


def sweep(path, prof, mat="plastic", up=(0, 0, 1), closed=False, caps=True, lod=2, dens=1.0, scale=None, keep_up=False, smooth=True):
    """prof (CCW, [yan, yukarı]) kesitini 3B yol boyunca süpürür."""
    path, t, fr = _frames(path, up, closed)
    prof = ccw(np.asarray(prof, float))
    n, k = len(path), len(prof)
    V = []
    for i in range(n):
        s, w = fr[i]
        if keep_up:
            u = np.asarray(up, float)
            s = np.cross(t[i], u); s /= max(np.linalg.norm(s), 1e-9)
            w = np.cross(s, t[i])
        sc = 1 if scale is None else (scale(i / max(1, n - 1)) if callable(scale) else scale)
        sc = np.array(sc if np.ndim(sc) else (sc, sc))
        V += [path[i] + s * p[0] * sc[0] + w * p[1] * sc[1] for p in prof]
    F = []
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        for a in range(k):
            b = (a + 1) % k
            F.append((i * k + a, i * k + b, j * k + b, j * k + a))
    F = [tuple(reversed(q)) for q in F]
    if caps and not closed:
        F.append(tuple(range(k)))
        F.append(tuple(reversed(range((n - 1) * k, n * k))))
    return Part(V, F, mat, lod, dens, smooth)


def tube(path, r=0.02, mat="metal", n=12, bend=0.0, seg=5, **kw):
    """Yuvarlak boru. bend > 0: köşeler bu yarıçapla yuvarlatılır."""
    if bend > 0:
        path = bend_path(path, bend, seg)
    return sweep(path, circle(r, n), mat, **kw)


def bend_path(path, r, seg=5):
    P = [np.array(p, float) for p in path]
    out = [P[0]]
    for i in range(1, len(P) - 1):
        a, b, c = P[i - 1], P[i], P[i + 1]
        u, w = a - b, c - b
        lu, lw = np.linalg.norm(u), np.linalg.norm(w)
        u, w = u / lu, w / lw
        ang = math.acos(float(np.clip(u @ w, -1, 1)))
        if ang > 3.1:
            out.append(b)
            continue
        t = min(r / math.tan(ang / 2), lu * 0.45, lw * 0.45)
        p0, p1 = b + u * t, b + w * t
        for k in range(seg + 1):
            s = k / seg
            out.append((1 - s) ** 2 * p0 + 2 * s * (1 - s) * b + s * s * p1)
    out.append(P[-1])
    return np.array(out)


def spline(pts, n=8, closed=False):
    P = np.asarray(pts, float)
    m = len(P)
    out = []
    for i in range(m if closed else m - 1):
        if closed:
            p0, p1, p2, p3 = P[(i - 1) % m], P[i], P[(i + 1) % m], P[(i + 2) % m]
        else:
            p0, p1, p2, p3 = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, m - 1)]
        for k in range(n):
            t = k / n
            out.append(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    if not closed:
        out.append(P[-1])
    return np.array(out)


def lathe(prof, axis="X", n=48, mat="metal", lod=2, a0=0, a1=360, dens=1.0, close=False, smooth=True):
    """prof: (yarıçap, eksen boyunca) noktaları. axis: dönme ekseni."""
    full = abs(a1 - a0) >= 359.9
    m = n if full else n + 1
    V, F = [], []
    k = len(prof)
    for i in range(m):
        a = math.radians(a0 + (a1 - a0) * i / n)
        c, s = math.cos(a), math.sin(a)
        for r, h in prof:
            V.append({"X": (h, r * c, r * s), "Y": (r * s, h, r * c), "Z": (r * c, r * s, h)}[axis])
    for i in range(n):
        j = (i + 1) % m
        for a in range(k if close else k - 1):
            b = (a + 1) % k
            F.append((i * k + a, i * k + b, j * k + b, j * k + a))
    # dış normal: yarıçapı büyük olan yüzeyde dışarı bakmalı
    return orient_out(Part(V, F, mat, lod, dens, smooth))


def orient_out(p):
    """Kapalıya yakın tek parça mesh'in hacim işaretine göre yüz yönünü düzeltir."""
    vol = 0.0
    for q in p.f:
        a = p.v[q[0]]
        for i in range(1, len(q) - 1):
            vol += a @ np.cross(p.v[q[i]], p.v[q[i + 1]])
    if vol < 0:
        p.f = [tuple(reversed(q)) for q in p.f]
    return p


def loft(rings, mat="plastic", caps=True, lod=2, dens=1.0, closed=False, smooth=True):
    """Eşit sayıda noktalı halka listesini birleştirir."""
    k = len(rings[0])
    V = np.concatenate([np.asarray(r, float) for r in rings])
    F = []
    n = len(rings)
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        for a in range(k):
            b = (a + 1) % k
            F.append((i * k + a, i * k + b, j * k + b, j * k + a))
    if caps and not closed:
        F.append(tuple(reversed(range(k))))
        F.append(tuple(range((n - 1) * k, n * k)))
    return orient_out(Part(V, F, mat, lod, dens, smooth))


def rbox(w, d, h, r=0.01, seg=3, mat="plastic", lod=2, at=(0, 0, 0), dens=1.0, taper=None):
    """Kenarları yuvarlatılmış kutu; at = merkez. taper=(tx, ty): üst yüzün ölçek çarpanı."""
    r = min(r, w * 0.49, d * 0.49, h * 0.49)
    rings = []
    q = max(1, seg)
    levels = [(-h / 2 + r * (1 - math.cos(a)), r * (1 - math.sin(a))) for a in [i / q * math.pi / 2 for i in range(q + 1)]]
    levels = levels + [(-z, i) for z, i in reversed(levels)]
    for z, ins in levels:
        t = (z + h / 2) / h
        tx, ty = (1, 1) if taper is None else (1 + (taper[0] - 1) * t, 1 + (taper[1] - 1) * t)
        ring = []
        for cx, cy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
            for i in range(q + 1):
                a = math.radians(a0 + 90 * i / q)
                rr = max(r - ins, 1e-4)
                ring.append(((cx * (w / 2 - r) + rr * math.cos(a)) * tx, (cy * (d / 2 - r) + rr * math.sin(a)) * ty, z))
        rings.append(ring)
    return loft(rings, mat, True, lod, dens).move(*at)


def cushion(w, d, h, r=0.05, puff=0.02, mat="leather", grooves=(), groove_d=0.008, n=(14, 14), at=(0, 0, 0), lod=1, side=0.0,
            groove_w=0.012, axis_grooves=(), dens=1.0):
    """Döşemeli minder: süperelips kenarlı, ortası kabarık, dikiş oluklu üst yüzey. side: yan destek kabarması."""
    NX, NY = n
    top, V, F = {}, [], []

    def f(u, w_):
        return 1 - abs(u) ** w_

    rows = []
    # u,v in [-1,1]; kenarlara yoğunlaştırılmış
    us = np.sin(np.linspace(-1, 1, NX * 2 + 1) * math.pi / 2)
    vs = np.sin(np.linspace(-1, 1, NY * 2 + 1) * math.pi / 2)
    extra = sorted(set([round(g + s * groove_w / d * 2, 5) for g in grooves for s in (-1, 0, 1)]))
    extrax = sorted(set([round(g + s * groove_w / w * 2, 5) for g in axis_grooves for s in (-1, 0, 1)]))
    vs = np.unique(np.concatenate([vs, extra])) if len(extra) else vs
    us = np.unique(np.concatenate([us, extrax])) if len(extrax) else us
    for sgn in (1, -1):
        grid = []
        for vv in vs:
            row = []
            for uu in us:
                ex = max(0, abs(uu) * w / 2 - (w / 2 - r)) / r
                ey = max(0, abs(vv) * d / 2 - (d / 2 - r)) / r
                e = min(1, math.hypot(ex, ey))
                z = (h / 2 - r) + r * math.sqrt(max(0, 1 - e * e))
                x, y = uu * w / 2, vv * d / 2
                if math.hypot(ex, ey) > 1:
                    k = 1 / math.hypot(ex, ey)
                    x = math.copysign((w / 2 - r) + ex * k * r, uu) if ex > 0 else x
                    y = math.copysign((d / 2 - r) + ey * k * r, vv) if ey > 0 else y
                if sgn > 0:
                    z += puff * f(uu, 2.5) * f(vv, 2.5)
                    z += side * max(0, abs(uu) - 0.55) / 0.45 * (1 if ex < 1 else 0) * (1 - ex ** 2 if ex < 1 else 0) * f(vv, 6)
                    for g in grooves:
                        z -= groove_d * math.exp(-((vv - g) * d / 2 / (groove_w * 0.5)) ** 2) * f(uu, 8)
                    for g in axis_grooves:
                        z -= groove_d * math.exp(-((uu - g) * w / 2 / (groove_w * 0.5)) ** 2) * f(vv, 8)
                row.append(len(V))
                V.append((x, y, z * sgn if sgn > 0 else -(h / 2 - r) - (z - (h / 2 - r))))
            grid.append(row)
        for i in range(len(vs) - 1):
            for j in range(len(us) - 1):
                q = (grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j])
                F.append(q if sgn > 0 else q[::-1])
        rows.append(grid)
    # iki yarıyı kenardan birleştir
    a, b = rows
    H, W = len(vs), len(us)
    loop = [(0, j) for j in range(W)] + [(i, W - 1) for i in range(1, H)] + [(H - 1, j) for j in range(W - 2, -1, -1)] + [(i, 0) for i in range(H - 2, 0, -1)]
    for k in range(len(loop)):
        p, q = loop[k], loop[(k + 1) % len(loop)]
        F.append((a[p[0]][p[1]], b[p[0]][p[1]], b[q[0]][q[1]], a[q[0]][q[1]]))
    return Part(V, F, mat, lod, dens).move(*at)


def bolt(r=0.008, h=0.005, mat="metal", axis="X", n=6, lod=0, at=(0, 0, 0)):
    p = lathe([(0.0001, h), (r * 0.8, h), (r, h * 0.75), (r, 0)], axis, n, mat, lod, smooth=False, dens=0.6)
    return p.move(*at)


def spring(r, wire, z0, z1, turns=6, n=14, mat="spring", at=(0, 0), k=6, lod=1):
    pts = []
    m = int(turns * n)
    for i in range(m + 1):
        t = i / m
        a = t * turns * 2 * math.pi
        # uçlar düzleşir
        zz = z0 + (z1 - z0) * (t if 0.06 < t < 0.94 else (0.06 * (t / 0.06) ** 1.6 if t <= 0.06 else 1 - 0.06 * ((1 - t) / 0.06) ** 1.6))
        pts.append((at[0] + r * math.cos(a), at[1] + r * math.sin(a), zz))
    return sweep(pts, circle(wire, k), mat, lod=lod, dens=0.5)


def text(s, size=0.05, depth=0.004, mat="chrome", lod=1, font=None, bevel=0.0, spacing=1.0, dens=1.5):
    """Yazı geometrisi: XY düzleminde, +Z'ye bakar, ortalı."""
    import bpy
    cu = bpy.data.curves.new("txt", "FONT")
    cu.body = s
    cu.font = _font(font)
    cu.size = size
    cu.extrude = depth / 2
    cu.bevel_depth = bevel
    cu.space_character = spacing
    cu.align_x, cu.align_y = "CENTER", "CENTER"
    cu.resolution_u = 3
    o = bpy.data.objects.new("txt", cu)
    bpy.context.scene.collection.objects.link(o)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    v = np.array([tuple(p.co) for p in me.vertices])
    f = [tuple(p.vertices) for p in me.polygons]
    bpy.data.objects.remove(o)
    bpy.data.meshes.remove(me)
    if len(v) == 0:
        return Part([(0, 0, 0)], [], mat, lod)
    c = (v.min(0) + v.max(0)) / 2
    v = v - [c[0], c[1], 0]
    return Part(v, f, mat, lod, dens, smooth=False)


_fonts = {}


def _font(name):
    import bpy
    path = name or "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
    if path not in _fonts:
        _fonts[path] = bpy.data.fonts.load(path)
    return _fonts[path]


def facing(part, d="+Y"):
    """XY düzleminde +Z'ye bakan parçayı verilen yöne çevirir (yazı okunur kalır)."""
    p = part.copy()
    if d == "+Y":   # önden bakan okur: sağ = -X
        p.v = np.stack([-p.v[:, 0], p.v[:, 2], p.v[:, 1]], 1)
    elif d == "-Y":  # arkadan bakan okur: sağ = +X
        p.v = np.stack([p.v[:, 0], -p.v[:, 2], p.v[:, 1]], 1)
    elif d == "+X":  # sağ yandan bakan: sağ = +Y
        p.v = np.stack([p.v[:, 2], p.v[:, 0], p.v[:, 1]], 1)
    elif d == "-X":
        p.v = np.stack([-p.v[:, 2], -p.v[:, 0], p.v[:, 1]], 1)
    return p


def text_ring(s, r, size, depth, a_center, spread, mat="rubber_text", x=0.0, lod=0):
    """Lastik yanağı yazısı: +X'ten okunur, YZ düzleminde r yarıçapında harf harf dizilir."""
    out = []
    n = len(s)
    for i, ch in enumerate(s):
        if ch == " ":
            continue
        a = a_center - spread * ((i + 0.5) / n - 0.5) if False else a_center + spread * (0.5 - (i + 0.5) / n)
        t = facing(text(ch, size, depth, mat, lod, dens=0.8), "+X").move(x, 0, r)
        out.append(t.rot("X", a - 90))
    return out


def tri_count(parts):
    return sum(sum(len(q) - 2 for q in p.f) for p in flat(parts))


def bead(path, fn, prof, mat="plastic", closed=False, lod=2, dens=1.0, flip=False, caps=True):
    """Yüzey üzerindeki (u, v) yolu boyunca (yanal, dışa) kesit süpürür: davlumbaz, fitil, çıta."""
    p = np.asarray(path, float)
    a, c = (np.roll(p, 1, 0), np.roll(p, -1, 0)) if closed else (np.vstack([p[:1], p[:-1]]), np.vstack([p[1:], p[-1:]]))
    t = c - a
    t /= np.maximum(np.linalg.norm(t, axis=1), 1e-9)[:, None]
    lat = np.stack([-t[:, 1], t[:, 0]], 1)
    if closed and area2(p) < 0:
        lat = -lat
    rings = []
    e = 1e-3
    for q, l in zip(p, lat):
        P = lambda u: np.array(fn(float(u[0]), float(u[1])), float)
        n = np.cross(P(q + [e, 0]) - P(q - [e, 0]), P(q + [0, e]) - P(q - [0, e]))
        n /= max(np.linalg.norm(n), 1e-12)
        if flip:
            n = -n
        rings.append([P(q + l * x) + n * o for x, o in prof])
    return loft(rings, mat, caps and not closed, lod, dens, closed)


def grid_surface(fn, us, vs, mat, lod=2, dens=1.0, flip=False):
    V = [fn(u, v) for v in vs for u in us]
    w = len(us)
    F = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(len(vs) - 1) for i in range(w - 1)]
    if flip:
        F = [q[::-1] for q in F]
    return Part(V, F, mat, lod, dens)


def lerp(a, b, t):
    return a + (b - a) * t


def sstep(x, a, b):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def quad_uv(c, w, h, rect, mat="display", d="-Y", tilt=0.0, lod=1):
    """Ekran/kadran düzlemi: rect = display atlasında (u0, v0, u1, v1)."""
    p = Part([(-w / 2, -h / 2, 0), (w / 2, -h / 2, 0), (w / 2, h / 2, 0), (-w / 2, h / 2, 0)], [(0, 1, 2, 3)], mat, lod)
    p = facing(p, d)
    u0, v0, u1, v1 = rect
    p.uv = np.array([(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
    if tilt:
        p.rot("X", tilt)
    return p.move(*c)


def disc_uv(c, r, rect, mat="display", tilt=0.0, n=40, lod=1):
    V = [(0, 0, 0)] + [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), 0) for i in range(n)]
    p = Part(V, [(0, i + 1, (i + 1) % n + 1) for i in range(n)], mat, lod)
    u0, v0, u1, v1 = rect
    p.uv = np.array([((x / r + 1) / 2 * (u1 - u0) + u0, (y / r + 1) / 2 * (v1 - v0) + v0) for x, y, _ in V])
    p = facing(p, "-Y")
    if tilt:
        p.rot("X", tilt)
    return p.move(*c)
