"""python3 leaves.py <klasör>: 4x4 yaprak atlası. Leaf_C.png (nötr renk + alfa), Leaf_N.jpg (normal XY, B = ışık geçirgenliği)
Renk köşe tonundan gelir; burada yalnız açıklık, damar ve hafif ton oynaması vardır."""
import sys, math, random
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
C, K = 512, 2
Z = C * K
CELLS = ["Oak", "Birch", "Maple", "Beech", "Pine", "Spruce", "Bush", "Fern", "Blades", "Seeds", "Ivy", "Twigs", "Heather", "Single", "Broad", "Willow"]


class Cell:
    def __init__(s, seed):
        s.r = random.Random(seed); s.c = Image.new("RGB", (Z, Z), (120, 118, 100)); s.a = Image.new("L", (Z, Z), 0); s.n = Image.new("RGB", (Z, Z), (128, 128, 60)); s.dc, s.da, s.dn = map(ImageDraw.Draw, (s.c, s.a, s.n))

    def poly(s, P, col, nx=0, ny=0, thin=200):
        P = [(x * Z, (1 - y) * Z) for x, y in P]; s.dc.polygon(P, fill=tuple(int(max(0, min(255, v))) for v in col)); s.da.polygon(P, fill=255); s.dn.polygon(P, fill=(int(128 + 127 * max(-1, min(1, nx))), int(128 + 127 * max(-1, min(1, ny))), thin))

    def line(s, a, b, w0, w1, col, thin=30):
        dx, dy = b[0] - a[0], b[1] - a[1]; L = math.hypot(dx, dy) or 1; nx, ny = -dy / L, dx / L
        s.poly([(a[0] + nx * w0, a[1] + ny * w0), (b[0] + nx * w1, b[1] + ny * w1), b, a], [v * 1.12 for v in col], nx * .5, ny * .5, thin); s.poly([a, b, (b[0] - nx * w1, b[1] - ny * w1), (a[0] - nx * w0, a[1] - ny * w0)], [v * .8 for v in col], -nx * .5, -ny * .5, thin)

    def leaf(s, p, ang, L, shape, lum=1.0, squash=1.0):
        """shape: (t, yarı genişlik) listesi; iki yarı ayrı eğimde"""
        r = s.r; ca, sa = math.cos(ang), math.sin(ang); lum *= r.uniform(.80, 1.12); hue = r.uniform(-5, 7); tx, ty = r.uniform(-.35, .35), r.uniform(-.35, .35)
        base = (206 * lum + hue, 204 * lum, 188 * lum - hue); bend = r.uniform(-.12, .12)
        def at(t, w): w += bend * t * t; return p[0] + (t * ca - w * sa) * L, p[1] + (t * sa + w * ca) * L
        for q, k in ((1, 1.05), (-1, .84)):
            P = [at(0, 0)] + [at(t, q * w * squash) for t, w in shape] + [at(1, 0)]; nx, ny = -sa * q * .42 + tx, ca * q * .42 + ty
            s.poly(P + [at(.66, 0), at(.33, 0)], [v * k for v in base], nx, ny, 235)
            for i in range(1, 5): t = .14 + .17 * i; w = np.interp(t + .16, [a for a, _ in shape], [b for _, b in shape]) * .82 * squash; s.dc.line([tuple(v * Z if j == 0 else (1 - v) * Z for j, v in enumerate(at(t, 0))), tuple(v * Z if j == 0 else (1 - v) * Z for j, v in enumerate(at(t + .16, q * w)))], fill=tuple(int(v * k * 1.13) if v * k * 1.13 < 255 else 255 for v in base), width=max(1, int(L * 5)))
        a, b = at(-.12, 0), at(.95, 0); s.line(a, b, L * .014, L * .004, (168 * lum, 158 * lum, 118 * lum), 90)

    def curve(s, a, b, sag, w0, w1, n=12, col=(104, 84, 66)):
        """dal; ara noktaları döndürür"""
        dx, dy = b[0] - a[0], b[1] - a[1]; Q = [(a[0] + dx * t - dy * sag * math.sin(math.pi * t), a[1] + dy * t + dx * sag * math.sin(math.pi * t)) for t in (i / n for i in range(n + 1))]
        for i in range(n): u = i / n; s.line(Q[i], Q[i + 1], w0 + (w1 - w0) * u, w0 + (w1 - w0) * (u + 1 / n), col)
        return Q


OAK = [(.10, .05), (.22, .12), (.30, .08), (.42, .20), (.50, .12), (.62, .25), (.70, .15), (.82, .22), (.92, .13), (.98, .06)]
BIRCH = [(.05, .16), (.14, .27), (.22, .29), (.30, .27), (.38, .27), (.46, .22), (.54, .21), (.62, .16), (.72, .12), (.84, .06), (.95, .015)]
MAPLE = [(-.02, .16), (.06, .40), (.17, .28), (.24, .50), (.36, .54), (.44, .38), (.40, .22), (.58, .30), (.70, .26), (.74, .11), (.88, .07)]
BEECH = [(.05, .10), (.16, .20), (.30, .26), (.46, .27), (.62, .22), (.78, .13), (.92, .05)]
NARROW = [(.06, .05), (.25, .10), (.5, .11), (.75, .07), (.92, .02)]
ROUND = [(.03, .14), (.14, .30), (.32, .40), (.52, .40), (.72, .30), (.88, .16), (.97, .05)]
IVY = [(-.06, .20), (.05, .38), (.20, .44), (.32, .27), (.48, .30), (.60, .18), (.80, .07)]


def spray(c, shape, size, twigs=9, per=7, squash=1, spread=1.05, lum=1):
    r = c.r; M = c.curve((.5, .0), (.5 + r.uniform(-.04, .04), .80), r.uniform(-.06, .06), .011, .004); todo = []
    for i in range(twigs):
        t = .12 + .86 * i / (twigs - 1); j = min(len(M) - 1, int(t * (len(M) - 1))); q = 1 if i % 2 else -1; a = math.pi / 2 + q * spread * r.uniform(.75, 1.1) * (1 - t * .35); L = (.40 - .19 * t) * r.uniform(.85, 1.08); e = (M[j][0] + math.cos(a) * L, M[j][1] + math.sin(a) * L)
        T = c.curve(M[j], e, q * -.12, .005, .002, 8); todo.append((T, a, L))
    todo.append((M[7:], math.pi / 2, .2)); leaves = []
    for T, a, L in todo:
        for k in range(per):
            p = T[min(len(T) - 1, 1 + int((len(T) - 1) * k / (per - 1)))]; q = 1 if k % 2 else -1; d = a + (0 if k == per - 1 else q * r.uniform(.45, 1.15)) + r.uniform(-.2, .2); leaves.append((p, d, size * r.uniform(.72, 1.1)))
    r.shuffle(leaves); n = len(leaves)
    for i, (p, d, L) in enumerate(leaves):
        e = (p[0] + math.cos(d) * L, p[1] + math.sin(d) * L)
        if .012 < e[0] < .988 and .012 < e[1] < .985: c.leaf(p, d, L, shape, lum * (.62 + .42 * i / n), squash)


def needles(c, long_, dens, flat):
    r = c.r; W = (92, 74, 58); M = c.curve((.5, .0), (.5, .93), .02, .010, .004, 20, W); B = [(M, 1.0)]
    for i in range(16 if flat else 12):
        t = .06 + .84 * i / (16 if flat else 12); q = 1 if i % 2 else -1; j = int(t * 20); a = math.pi / 2 + q * r.uniform(.80, 1.02); L = (.46 * (1 - t) + .07) * r.uniform(.86, 1.06); T = c.curve(M[j], (M[j][0] + math.cos(a) * L, M[j][1] + math.sin(a) * L), -q * .08, .006, .003, 12, W); B.append((T, .9))
        if flat and L > .2:
            for k in (4, 7, 10):
                for u in (-1, 1): b = a + u * .75; l2 = L * .34 * (1.2 - k / 14); B.append((c.curve(T[k], (T[k][0] + math.cos(b) * l2, T[k][1] + math.sin(b) * l2), 0, .004, .002, 5, W), .85))
    N = []
    for T, s in B:
        for a, b in zip(T, T[1:]):
            d = math.atan2(b[1] - a[1], b[0] - a[0])
            for k in range(dens): u = r.random(); q = r.choice((-1, 1)); N.append((a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, d + q * r.uniform(.45, 1.15), long_ * s * r.uniform(.7, 1.1)))
    r.shuffle(N)
    for i, (x, y, d, L) in enumerate(N): l = (.55 + .5 * i / len(N)) * r.uniform(.85, 1.1); c.line((x, y), (x + math.cos(d) * L, y + math.sin(d) * L), .0026, .0012, (186 * l, 200 * l, 176 * l), 130)


def blades(c, n, h, seeds):
    r = c.r
    for i in range(n):
        l = .50 + .55 * i / n; x = .5 + r.gauss(0, .17); x = min(.86, max(.14, x)); H = h * r.uniform(.45, 1); lean = r.gauss(0, .17) + (x - .5) * .55; w = r.uniform(.006, .012); Q = [(x + lean * t * t * H, H * t * (1 - .16 * abs(lean) * t)) for t in (k / 9 for k in range(10))]; hue = r.uniform(-16, 22); colr = (196 * l + hue, 204 * l, 160 * l - hue)
        if Q[-1][0] < .02 or Q[-1][0] > .98: continue
        for k in range(9): c.line(Q[k], Q[k + 1], w * (1 - k / 9), w * (1 - (k + 1) / 9) + .0006, colr, 210)
        if seeds and i % 3 == 0:
            for k in range(26): t = k / 26; p = (Q[-1][0] + lean * .12 * t, Q[-1][1] - .16 + .16 * t); a = math.pi / 2 + (1 if k % 2 else -1) * .45 - lean; c.leaf(p, a, .036, NARROW, 1.05)


def fern(c):
    r = c.r; M = c.curve((.5, .0), (.55, .97), -.05, .007, .002, 26, (120, 112, 70))
    for i in range(2, 26):
        t = i / 26; L = .44 * math.sin(math.pi * min(1, .20 + t * .82)) ** .8 * (1.05 - t * .45)
        for q in (1, -1):
            a = math.pi / 2 + q * (1.32 - .5 * t); e = (M[i][0] + math.cos(a) * L, M[i][1] + math.sin(a) * L); T = c.curve(M[i], e, -q * .07, .003, .001, 16, (128, 120, 74))
            for k in range(1, 17):
                for u in (1, -1): c.leaf(T[k], a + u * 1.02, .082 * (1.12 - k / 17) * (.5 + L), NARROW, 1.0, 2.6)


def make(name):
    c = Cell(name); r = c.r
    if name == "Oak": spray(c, OAK, .185, 10, 8, 1.05)
    elif name == "Birch": spray(c, BIRCH, .115, 12, 9)
    elif name == "Maple": spray(c, MAPLE, .20, 9, 6, .95)
    elif name == "Beech": spray(c, BEECH, .15, 11, 8, 1.05)
    elif name == "Broad": spray(c, ROUND, .155, 10, 7)
    elif name == "Willow": spray(c, NARROW, .20, 12, 9, 1.05, .8)
    elif name == "Bush": spray(c, BEECH, .095, 14, 10, 1.15, 1.15)
    elif name == "Pine": needles(c, .115, 34, False)
    elif name == "Spruce": needles(c, .042, 30, True)
    elif name == "Fern": fern(c)
    elif name == "Blades": blades(c, 120, .95, False)
    elif name == "Seeds": blades(c, 80, .97, True)
    elif name == "Ivy":
        for k in range(8): a = k * math.pi / 4 + r.uniform(-.2, .2); T = c.curve((.5, .5), (.5 + .42 * math.cos(a), .5 + .42 * math.sin(a)), r.uniform(-.2, .2), .004, .002, 12); [c.leaf(T[j], a + (1 if j % 2 else -1) * r.uniform(.5, 1.3), r.uniform(.09, .14), IVY, .7 + .03 * j) for j in range(1, 13)]
    elif name == "Twigs":
        def tw(p, a, L, d):
            T = c.curve(p, (p[0] + math.cos(a) * L, p[1] + math.sin(a) * L), r.uniform(-.1, .1), .009 / (d + 1), .005 / (d + 1), 8, (150, 128, 108))
            if d < 3: [tw(T[k], a + (1 if k % 2 else -1) * r.uniform(.4, .9), L * r.uniform(.42, .60), d + 1) for k in (3, 5, 6, 8)]
        tw((.5, 0), math.pi / 2, .5, 0)
    elif name == "Heather":
        for i in range(34):
            x = .5 + r.gauss(0, .06); a = math.pi / 2 + r.gauss(0, .42); L = r.uniform(.45, .92); T = c.curve((x, 0), (x + math.cos(a) * L, math.sin(a) * L), r.uniform(-.1, .1), .003, .0015, 14, (110, 92, 70)); [c.leaf(T[k], a + (1 if (k + j) % 2 else -1) * r.uniform(.4, 1.1), .034, BEECH, .75 + .02 * k, 1.6) for k in range(4, 15) for j in range(3) if .02 < T[k][0] < .98]
    elif name == "Single":       # 2x2 tek yaprak
        for i, sh in enumerate((OAK, MAPLE, BIRCH, BEECH)): x, y = .25 + .5 * (i % 2), .25 + .5 * (i // 2); c.leaf((x - .19 if sh is not MAPLE else x - .15, y), 0, .40 if sh is not MAPLE else .36, sh, 1.0, .95 if sh is not MAPLE else .8)
    A = np.asarray(c.a, np.float32) / 255; rgb = np.asarray(c.c, np.float32); n = np.asarray(c.n, np.float32) / 255
    # yaprak kenarlarına derinlik: alttaki yapraklar gölgeli, küçük ölçekli kenar karartması
    lum = rgb.mean(2); edge = nd.gaussian_filter(lum, 5) - lum; rgb = rgb * np.clip(1 - np.clip(edge, 0, 60)[..., None] / 260, .7, 1); grain = nd.gaussian_filter(np.random.default_rng(abs(hash(name)) % 9999 if 0 else len(name)).standard_normal((Z, Z)), 1.5); rgb = rgb * (1 + .05 * grain[..., None] / grain.std())
    idx = nd.distance_transform_edt(A < .5, return_distances=False, return_indices=True); rgb = rgb[idx[0], idx[1]]; n = n[idx[0], idx[1]]   # kenar taşması mip için
    f = lambda q: q.reshape(C, K, C, K, -1).mean((1, 3))
    return f(np.clip(rgb, 0, 255)), f(A[..., None] * 255), f(n * 255)


if __name__ == "__main__":
    out = Path(sys.argv[1]); from multiprocessing import Pool
    with Pool(3) as p: R = p.map(make, CELLS)
    col, nor = np.zeros((C * 4, C * 4, 4), np.uint8), np.zeros((C * 4, C * 4, 3), np.uint8)
    for i, (c, a, n) in enumerate(R): y, x = C * (i // 4), C * (i % 4); col[y:y + C, x:x + C, :3] = c; col[y:y + C, x:x + C, 3:] = a; nor[y:y + C, x:x + C] = n; print(CELLS[i], "doluluk", round(float((a > 128).mean()), 2))
    Image.fromarray(col).save(out / "Leaf_C.png", optimize=True); Image.fromarray(nor).save(out / "Leaf_N.jpg", quality=93)
    bg = Image.new("RGB", (C * 4, C * 4), (60, 80, 110)); bg.paste(Image.fromarray(col[..., :3]), mask=Image.fromarray(col[..., 3])); bg.resize((1200, 1200)).save("/tmp/leafsheet.jpg") if len(sys.argv) > 2 else None
