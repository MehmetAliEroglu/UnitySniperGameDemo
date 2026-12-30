"""Ağaç, çalı, ot, çiçek, kaya, kütük. Oyunun beklediği adlar: Tree0-14, Shrub0-11, Rock0-19, Grass0-14, Flower0-9, Log0-7, Stump0-7, Cap, Ivy, Litter, Moss, Pebble, Twig.
Köşe rengi A = kendi gölgesi, UV1.y = rüzgâr oynaklığı (0 gövde, 1 yaprak ucu)."""
from kit import *
from mathutils import noise
CELL = {k: (i % 4, 3 - i // 4) for i, k in enumerate(["Oak", "Birch", "Maple", "Beech", "Pine", "Spruce", "Bush", "Fern", "Blades", "Seeds", "Ivy", "Twigs", "Heather", "Single", "Broad", "Willow"])}


def auv(cell, u, v):
    x, y = CELL[cell]; e = .006; return (x + e + u * (1 - 2 * e)) / 4, (y + e + v * (1 - 2 * e)) / 4


class Plant(Mesh):
    def __init__(s, seed): super().__init__(); s.r = random.Random(seed); s.crown = None; s.sway = 0

    def put(s, P, uv, mat, tint, lod, ao, flutter, normals=None):
        s.q.append(([V(p) for p in P], uv, INDEX[mat], tint, 1, True, *lod, [(a, f) for a, f in zip(ao, flutter)], normals))

    def shade(s, p, d=0):
        """Taç içi gölge ve küresel normal"""
        c, rx, rz = s.crown; q = V(((p.x - c.x) / rx, (p.y - c.y) / rx, (p.z - c.z) / rz)); k = min(1, q.length); n = V((q.x, q.y, q.z + .25)); n = n.normalized() if n.length > .01 else V((0, 0, 1)); return max(.50, min(1, .46 + .56 * k ** 1.4 + .12 * q.z)), n

    def card(s, base, d, up, L, W, cell, tint, lod, mat="Leaf", fold=.18, droop=.12, segs=2, mix=.65, flip=False):
        """Dalın ucundan d yönünde uzanan, ortadan hafif kırık yaprak kümesi"""
        d = d.normalized(); side = d.cross(up); side = side.normalized() if side.length > .05 else V((1, 0, 0)); nrm = side.cross(d).normalized()
        cols = (-1, 1) if not fold else (-1, 0, 1); rows = []
        for j in range(segs + 1):
            t = j / segs; c = base + d * (L * t) - V((0, 0, 1)) * (droop * L * t * t); rows.append([(c + side * (W * .5 * k) - nrm * (abs(k) * fold * W * .5), ((k if not flip else -k) * .5 + .5, t)) for k in cols])
        for a, b in zip(rows, rows[1:]):
            for i in range(len(cols) - 1):
                q = [a[i], a[i + 1], b[i + 1], b[i]]; P = [p for p, _ in q]; A = []; Nn = []
                for p in P: ao, n = s.shade(p); A.append(ao); Nn.append((n * mix + nrm * (1 - mix) * (1 if n.dot(nrm) >= 0 else -1)).normalized())
                s.put(P, [auv(cell, *u) for _, u in q], mat, tint, lod, A, [.35 + .65 * u[1] for _, u in q], Nn)

    def limb(s, P, R, bark, tint, n, lod, ao=1, ring=False):
        """Dal borusu; UV gövde boyunca kesintisiz"""
        P = [V(p) for p in P]; k = LAYERS[bark][0]; f = V((1, 0, .01)).normalized(); prev = None; v = 0; circ = max(1, round(tau * R[0] / k)); 
        for i, p in enumerate(P):
            t = ((P[min(i + 1, len(P) - 1)]) - P[max(0, i - 1)]).normalized(); a = (f - t * f.dot(t)); a = a.normalized() if a.length > .05 else t.orthogonal().normalized(); f = a; b = t.cross(a); v += (p - P[i - 1]).length if i else 0
            row = [(p + (a * cos(tau * j / n) + b * sin(tau * j / n)) * R[i], (circ * j / n, v / k), a * cos(tau * j / n) + b * sin(tau * j / n)) for j in range(n + 1)]
            if prev:
                for j in range(n):
                    q = [prev[j], prev[j + 1], row[j + 1], row[j]]; s.put([x[0] for x in q], [x[1] for x in q], bark, tint, lod, [ao] * 4, [0] * 4, [x[2] for x in q])
            prev = row


def bend(r, a, d, L, n, wob, lift):
    """dal eksen noktaları"""
    P = [V(a)]; d = V(d).normalized()
    for i in range(n): d = (d + V((r.uniform(-wob, wob), r.uniform(-wob, wob), r.uniform(-wob, wob) + lift))).normalized(); P.append(P[-1] + d * L / n)
    return P


# ad, yaprak hücresi, kabuk, sonbahar tonları, taç (genişlik oranı, başlangıç), dal açısı, sıklık
BROAD = [("Oak", "Bark", (.62, .34, .11), .40, .26, 62, 1.0), ("Maple", "Bark", (.80, .19, .05), .36, .28, 55, 1.0), ("Birch", "BarkBirch", (.88, .62, .12), .24, .30, 42, .8), ("Beech", "Bark", (.74, .39, .10), .34, .24, 52, 1.0), ("Broad", "BarkBirch", (.90, .70, .16), .20, .32, 34, .9),
         ("Willow", "Bark", (.66, .58, .18), .42, .26, 66, .9), ("Oak", "Bark", (.52, .27, .10), .37, .30, 58, .8), ("Birch", "BarkBirch", (.82, .54, .10), .27, .26, 46, .9), ("Maple", "Bark", (.86, .40, .07), .33, .26, 50, 1.1), ("Beech", "Bark", (.60, .28, .08), .30, .22, 46, 1.0)]


def height(i): return 6.8 + i % 5 * 1.42 + (1.2 if i >= 10 else 0)


def broad(i):
    cell, bark, hue, wide, start, ang, dens = BROAD[i]; H = height(i); r = random.Random(40 + i); m = Plant(i); W = H * wide; m.crown = (V((0, 0, H * .62)), W * 1.12, H * .42); btint = (1, 1, 1) if bark == "BarkBirch" else (.92, .86, .80)
    trunk = [V((0, 0, -.4))] + bend(r, (0, 0, 0), (0, 0, 1), H * .90, 9, .07, .05); base = .028 * H + .02; R = [base * 1.5, base * 1.32] + [base * (1 - k / 10.2) for k in range(1, 10)]
    for l, (n, st) in enumerate(((12, 1), (8, 1), (5, 3))): Q, S = trunk[::st], R[::st]; m.limb(Q, S, bark, btint, n, (l, l))
    for k in range(5): a = tau * k / 5 + r.uniform(-.3, .3); m.limb([(cos(a) * base * .6, sin(a) * base * .6, .34), (cos(a) * base * 1.7, sin(a) * base * 1.7, .05), (cos(a) * base * 3.1, sin(a) * base * 3.1, -.12)], [base * .55, base * .42, base * .1], bark, btint, 6, (0, 1), .85)
    jit = lambda: tuple(max(0, min(1, c * r.uniform(.80, 1.16) + d)) for c, d in zip(hue, (r.uniform(-.03, .05), r.uniform(-.03, .05), 0)))
    cards = []; nb = int(19 * dens + 4); gold = pi * (3 - math.sqrt(5)); ph = r.uniform(0, 6)
    for b in range(nb):
        t = start + (1 - start) * (b / (nb - 1)) ** .85; z = t * (len(trunk) - 2) * .995 + 1; j = min(len(trunk) - 2, int(z)); p = trunk[j].lerp(trunk[j + 1], z - j); a = ph + b * gold; e = radians(ang * (1.18 - .85 * (t - start) / (1 - start))); d = V((cos(a) * sin(e), sin(a) * sin(e), cos(e))); prof = math.sin(pi * min(1, .22 + .80 * (t - start) / (1 - start))) ** .7; L = max(.6, W * 1.05 * prof * r.uniform(.85, 1.12)); B = bend(r, p, d, L, 5, .16, .05); rb = base * (.50 - .30 * t) * (.5 + .5 * prof)
        m.limb(B, [rb * (1 - .16 * k) for k in range(6)], bark, btint, 6, (0, 0), .8); m.limb(B[::5], [rb, rb * .2], bark, btint, 3, (1, 1), .8)
        if b % 3 == 0: m.limb(B[::5], [rb, rb * .2], bark, btint, 3, (2, 2), .8)
        ns = 7 if L > 1.2 else 5
        for k in range(ns):
            u = .30 + .70 * k / (ns - 1); q = min(4, int(u * 5)); c = B[q].lerp(B[q + 1], u * 5 - q); dd = (B[q + 1] - B[q]).normalized(); sd = dd.cross(V((0, 0, 1))).normalized() * (1 if k % 2 else -1); td = (dd * .75 + sd * r.uniform(.5, 1.1) + V((0, 0, r.uniform(-.25, .55)))).normalized() if k < ns - 1 else dd; l = r.uniform(.35, .62) * (.7 + .3 * prof) * min(1, H / 9 + .1); T = bend(r, c, td, l, 2, .15, .03); m.limb(T, [rb * .3, rb * .2, .004], bark, btint, 3, (0, 0), .7)
            cards.append((c, td, l)); cards.append((T[-1], (T[-1] - T[-2]).normalized(), l)); cards.append((T[1], (td + V((r.uniform(-.8, .8), r.uniform(-.8, .8), r.uniform(-.2, .7)))).normalized(), l))
    dro = .5 if cell == "Willow" else .10
    for k, (c, d, l) in enumerate(cards):
        up = V((r.uniform(-.7, .7), r.uniform(-.7, .7), 1)); s0 = r.uniform(1.02, 1.42) * (H / 10) ** .35; t = jit(); f = r.random() < .5
        m.card(c, d, up, s0, s0 * .96, cell, t, (0, 0), droop=dro, segs=2, flip=f)
        if k % 5 < 3: m.card(c, d, up, s0 * 1.42, s0 * 1.38, cell, t, (1, 1), fold=0, droop=dro * .6, segs=1, flip=f)
        if k % 5 == 0: m.card(c - d * .4, d, up, s0 * 2.25, s0 * 2.2, cell, t, (2, 2), fold=0, droop=0, segs=1, flip=f)
    return m


CONE = [("Spruce", "BarkPine", (.33, .44, .26), .24, .10, -.10), ("Pine", "BarkPine", (.42, .52, .28), .27, .50, .12), ("Spruce", "BarkPine", (.80, .56, .16), .25, .16, .05), ("Spruce", "BarkPine", (.28, .40, .30), .19, .06, -.02), ("Spruce", "BarkPine", (.36, .46, .24), .28, .14, -.22)]


def cone(i):
    cell, bark, hue, wide, start, lift = CONE[i - 10]; H = height(i); r = random.Random(70 + i); m = Plant(i); W = H * wide; m.crown = (V((0, 0, H * .5)), W * .95, H * .62); bt = (.95, .84, .74); base = .021 * H + .03
    trunk = [V((0, 0, -.4))] + bend(r, (0, 0, 0), (0, 0, 1), H * .985, 10, .018, .10); R = [base * 1.5, base * 1.25] + [max(.012, base * (1 - k / 10)) for k in range(1, 11)]
    for l, (n, st) in enumerate(((12, 1), (8, 1), (5, 5))): m.limb(trunk[::st] + ([trunk[-1]] if st > 1 else []), R[::st] + ([.012] if st > 1 else []), bark, bt, n, (l, l))
    jit = lambda: tuple(c * r.uniform(.82, 1.14) for c in hue)
    larch = i == 12; mat = "Leaf" if larch else "Needle"; pine = cell == "Pine"; dz = (.62 if pine else .40) * (H / 10) ** .5; z = H * start; w = 0
    # alt kuru dallar
    for k in range(9): a = r.uniform(0, 6.28); zz = r.uniform(.35, max(.5, H * start)); d = V((cos(a), sin(a), r.uniform(-.2, .15))); m.limb([trunk[1] + V((0, 0, zz)), trunk[1] + V((0, 0, zz)) + d * r.uniform(.3, .9)], [.018, .004], bark, bt, 3, (0, 0), .7)
    while z < H * .985:
        t = (z / H - start) / (1 - start); L = W * ((1 - t) ** (.85 if not pine else .5) * (1 if not pine else math.sin(pi * min(1, .3 + t))) + .06) * r.uniform(.92, 1.08); n = 7 if t < .7 else 5; ph = w * 1.1 + r.uniform(0, .5)
        for k in range(n):
            a = ph + tau * k / n + r.uniform(-.16, .16); l = L * r.uniform(.84, 1.1); up = lift + .55 * t; d = V((cos(a), sin(a), up)).normalized(); p = V((trunk[min(10, 1 + int(z / H * 10))].x, trunk[min(10, 1 + int(z / H * 10))].y, z + r.uniform(-.08, .08))); tt = jit(); wd = l * (.80 if not pine else .95)
            m.limb([p, p + d * l * .55 - V((0, 0, .06 * l))], [max(.008, base * .22 * (1 - t)), .005], bark, bt, 3, (0, 0), .6)
            if pine:
                for e in range(3): q = p + d * l * (.35 + .28 * e); dd = (d + V((r.uniform(-.6, .6), r.uniform(-.6, .6), r.uniform(.0, .7)))).normalized(); m.card(q, dd, V((0, 0, 1)), 1.05, 1.05, cell, tt, (0, 0), mat, .3, .02, 1, .55)
                m.card(p + d * l * .4, d, V((r.uniform(-.5, .5), 0, 1)), l * .85 + .3, l * .9 + .3, cell, tt, (1, 1), mat, 0, .02, 1, .55)
                if k % 2 == 0: m.card(p + d * l * .2, d, V((0, 0, 1)), l * 1.05, l * 1.3, cell, tt, (2, 2), mat, 0, .02, 1, .5)
                continue
            m.card(p, d, V((0, 0, 1)), l, wd, cell, tt, (0, 0), mat, .22, .14, 3, .5); m.card(p + d * l * .12 - V((0, 0, .03)), d, V((-sin(a), cos(a), .35)), l * .86, wd * .55, cell, tuple(c * .85 for c in tt), (0, 0), mat, 0, .20, 2, .5)
            m.card(p, d, V((0, 0, 1)), l, wd * 1.1, cell, tt, (1, 1), mat, .22, .14, 1, .5)
            if w % 2 == 0 and k % 2 == 0: m.card(p, d, V((0, 0, 1)), l * 1.06, wd * 2.0, cell, tt, (2, 2), mat, .25, .14, 1, .5)
        z += dz * (1 - .35 * t); w += 1
    m.card(V((trunk[-1].x, trunk[-1].y, H * .93)), V((0, 0, 1)), V((1, 0, 0)), H * .085, H * .05, cell, jit(), (0, 2), mat, 0, 0, 1, .3); m.card(V((trunk[-1].x, trunk[-1].y, H * .93)), V((0, 0, 1)), V((0, 1, 0)), H * .085, H * .05, cell, jit(), (0, 1), mat, 0, 0, 1, .3)
    return m


SHRUB = [("Bush", (.62, .20, .08), 1.1, 1.0), ("Bush", (.50, .46, .14), .9, 1.2), ("Heather", (.62, .28, .42), .55, .9), ("Fern", (.62, .44, .14), .8, 1.1), ("Bush", (.80, .44, .10), 1.4, 1.1), ("Willow", (.56, .54, .24), 1.6, 1.2), ("Fern", (.38, .46, .16), .9, 1.2), ("Heather", (.52, .36, .22), .5, .8), ("Broad", (.74, .26, .10), 1.5, 1.2), ("Spruce", (.28, .40, .24), .9, 1.0), ("Bush", (.44, .16, .14), .8, 1.0), ("Twigs", (.60, .50, .40), 1.1, .9)]


def shrub(i):
    cell, hue, h, w = SHRUB[i]; r = random.Random(100 + i); m = Plant(i); m.crown = (V((0, 0, h * .35)), w * .85, h * .85); jit = lambda: tuple(min(1, c * r.uniform(.78, 1.2)) for c in hue); mat = "Needle" if cell == "Spruce" else "Leaf"
    if cell == "Fern":
        for l, n in enumerate((13, 9, 5, 3)):
            r.seed(i)
            for k in range(n): a = tau * k / n + r.uniform(-.2, .2); e = r.uniform(.5, 1.05); d = V((cos(a) * e, sin(a) * e, 1)); m.card(V((cos(a) * .04, sin(a) * .04, 0)), d, V((0, 0, 1)), h * r.uniform(.95, 1.25), h * .55 * (1 if l < 2 else 1.6), cell, jit(), (l, l), mat, .15 if l < 2 else 0, .55, (4, 2, 1, 1)[l], .5)
        return m
    if cell in ("Heather", "Twigs"):
        for l, n in enumerate((11, 7, 4, 2)):
            r.seed(i)
            for k in range(n): a = pi * k / n * 2.4 + r.uniform(-.2, .2); q = V((cos(a * 2.3), sin(a * 2.3), 0)) * r.uniform(0, w * .4) * (l < 3); m.card(q, V((cos(a) * .25, sin(a) * .25, 1)), V((-sin(a), cos(a), 0)), h * r.uniform(.8, 1.15), w * .9, cell, jit(), (l, l), mat, .1 if l < 2 else 0, .05, 1, .7)
        return m
    n = 9; 
    for k in range(n):
        a = tau * k / n + r.uniform(-.3, .3); e = r.uniform(.25, 1.0); d = V((cos(a) * e, sin(a) * e, 1)).normalized(); L = h * r.uniform(.6, .95); B = bend(r, (cos(a) * .05, sin(a) * .05, -.1), d, L, 3, .2, .04); m.limb(B, [.022, .016, .010, .004], "Bark", (.9, .8, .7), 4, (0, 0), .6)
        for j in range(7):
            p = B[1 + j % 3].lerp(B[min(3, 2 + j % 3)], r.random()); dd = (d * .6 + V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-.1, .8)))).normalized(); s0 = r.uniform(.48, .72) * (h + w) / 2; t = jit(); m.card(p, dd, V((r.uniform(-.6, .6), r.uniform(-.6, .6), 1)), s0, s0, cell, t, (0, 0), mat, .2, .08, 2)
            if j % 2 == 0: m.card(p, dd, V((r.uniform(-.6, .6), r.uniform(-.6, .6), 1)), s0 * 1.35, s0 * 1.35, cell, t, (1, 1), mat, 0, .08, 1)
            if j == 0: m.card(p - dd * .2, dd, V((0, 0, 1)), s0 * 1.9, s0 * 1.9, cell, t, (2, 2), mat, 0, 0, 1)
    for k in range(3): a = pi * k / 3; m.card(V((0, 0, -.05)), V((0, 0, 1)), V((cos(a), sin(a), 0)), h * 1.15, w * 1.5, cell, hue, (3, 3), mat, 0, 0, 1, .8)
    return m


G = [("Blades", (.54, .52, .22), .55), ("Seeds", (.72, .60, .30), .72), ("Blades", (.44, .50, .18), .42), ("Blades", (.66, .56, .26), .62), ("Seeds", (.62, .56, .28), .85), ("Blades", (.40, .46, .16), .34), ("Blades", (.58, .50, .20), .50), ("Seeds", (.76, .62, .34), .60), ("Blades", (.48, .52, .22), .68), ("Fern", (.52, .46, .16), .40), ("Seeds", (.56, .46, .24), .95), ("Blades", (.62, .58, .30), .46), ("Blades", (.36, .44, .18), .58), ("Seeds", (.68, .52, .24), .70), ("Blades", (.70, .56, .28), .38)]


def grass(i):
    cell, hue, h = G[i]; r = random.Random(200 + i); m = Plant(i); m.crown = (V((0, 0, -.1)), 1.0, h * 1.4); up = V((0, 0, 1)); jit = lambda a=.8, b=1.2: tuple(min(1, c * r.uniform(a, b)) for c in hue)
    if cell == "Fern":
        for l, n in enumerate((8, 6, 4, 2)):
            for k in range(n): a = tau * k / n + l; m.card(V((0, 0, 0)), V((cos(a), sin(a), .9)), up, h * 1.2, h * .6, cell, jit(), (l, l), "Blade", 0, .5, (3, 2, 1, 1)[l], .5)
        return m
    for l, (n, s) in enumerate(((9, .62), (6, .8), (3, 1.0), (2, 1.15))):
        r.seed(i * 7 + 1)
        for k in range(n):
            a = r.uniform(0, 6.28); q = V((r.gauss(0, .30), r.gauss(0, .30), -.02)) * (1 if l < 2 else .4); hh = h * r.uniform(.75, 1.2); wd = s * r.uniform(.8, 1.1); d = V((r.uniform(-.2, .2), r.uniform(-.2, .2), 1)).normalized(); sd = V((cos(a), sin(a), 0)); t = jit(); rows = 3 if l == 0 else 2; W0 = []
            for j in range(rows): u = j / (rows - 1); c = q + d * hh * u + sd.cross(up) * (.18 * hh * u * u); W0.append((c, u))
            for (c0, u0), (c1, u1) in zip(W0, W0[1:]):
                P = [c0 - sd * wd / 2, c0 + sd * wd / 2, c1 + sd * wd / 2, c1 - sd * wd / 2]; m.put(P, [auv(cell, 0, u0), auv(cell, 1, u0), auv(cell, 1, u1), auv(cell, 0, u1)], "Blade", t, (l, l), [.45 + .55 * u0] * 2 + [.45 + .55 * u1] * 2, [u0, u0, u1, u1], [up] * 4)
    for k in range(34):       # yakında tek tek bıçaklar
        a = r.uniform(0, 6.28); q = V((r.gauss(0, .26), r.gauss(0, .26), -.02)); hh = h * r.uniform(.5, 1.1); ln = r.uniform(.1, .55); w = r.uniform(.004, .008); o = V((cos(a), sin(a), 0)); sd = V((-sin(a), cos(a), 0)); t = jit(.8, 1.3); prev = None
        for j in range(4):
            u = j / 3; c = q + V((0, 0, hh * u * (1 - .25 * ln * u))) + o * (ln * hh * u * u); W = w * (1 - u * .92); row = [c - sd * W, c + sd * W, u]
            if prev: m.put([prev[0], prev[1], row[1], row[0]], [(0, 0)] * 4, "Petal", tuple(v * .95 for v in t), (0, 0), [.45 + .55 * prev[2]] * 2 + [.45 + .55 * u] * 2, [prev[2]] * 2 + [u] * 2, [(up + o * .3).normalized()] * 4)
            prev = row
    return m


FL = [("daisy", (.95, .95, .90)), ("poppy", (.80, .10, .05)), ("bell", (.36, .30, .72)), ("yarrow", (.92, .90, .80)), ("butter", (.95, .74, .10)), ("clover", (.72, .34, .58)), ("aster", (.52, .36, .74)), ("thistle", (.62, .24, .56)), ("golden", (.90, .64, .08)), ("corn", (.18, .30, .78))]


def flower(i):
    kind, c = FL[i]; r = random.Random(300 + i); m = Plant(i); m.crown = (V((0, 0, 0)), .5, .6); green = (.32, .42, .16); up = V((0, 0, 1))
    def petal(p, d, n, L, w, t, lod):
        s = d.cross(n).normalized() * w / 2; m.put([p, p + d * L * .55 + s, p + d * L + n * L * .10, p + d * L * .55 - s], [(0, 0)] * 4, "Petal", t, lod, [.75, 1, 1, 1], [1] * 4, [n] * 4)
    for k in range(9):
        q = V((r.gauss(0, .15), r.gauss(0, .15), 0)); h = r.uniform(.26, .52) * (1.3 if kind in ("thistle", "golden", "yarrow") else 1); a = r.uniform(0, 6.28); P = [q, q + V((.02 * cos(a), .02 * sin(a), h * .5)), q + V((.07 * cos(a), .07 * sin(a), h))]; m.limb(P, [.005, .004, .003], "Plain", green, 3, (0, 1 if k < 5 else 0)); hd = P[-1]; n = V((.35 * cos(a), .35 * sin(a), 1)).normalized(); x = n.orthogonal().normalized(); y = n.cross(x); L = {"daisy": .045, "poppy": .05, "aster": .036, "corn": .034, "butter": .026}.get(kind, .02)
        for j in range(2): b = a + 2.4 * j + 1; petal(q + V((0, 0, h * (.15 + .2 * j))), V((cos(b), sin(b), .5)).normalized(), up, .10, .022, green, (0, 1))
        for lod, np_ in ((0, 11), (1, 6), (2, 4), (3, 3)):
            if lod > 1 and k % 2: continue
            big = (1, 1.15, 1.7, 2.4)[lod]
            if kind in ("daisy", "aster", "poppy", "butter", "corn"):
                np2 = {"poppy": 5, "butter": 5}.get(kind, np_) if lod == 0 else np_
                for j in range(np2): b = tau * j / np2; d = (x * cos(b) + y * sin(b) + n * (.5 if kind in ("poppy", "butter") else .15)).normalized(); petal(hd, d, n, L * big, L * big * (1.0 if kind in ("poppy", "butter") else .42), tuple(v * r.uniform(.9, 1.05) for v in c), (lod, lod))
                if lod < 2: [petal(hd + n * .006, x * cos(b) + y * sin(b), n, .013, .014, {"poppy": (.06, .05, .05), "corn": (.3, .2, .5)}.get(kind, (.88, .62, .08)), (lod, lod)) for b in (0, 1.57, 3.14, 4.71)]
            else:      # başaklı / küresel çiçekler
                for j in range(np_ * 2):
                    b = j * 2.4; u = j / (np_ * 2); o = {"bell": hd - V((0, 0, h * .5 * u)) + (x * cos(b) + y * sin(b)) * .02, "golden": hd - V((0, 0, h * .35 * u)) + (x * cos(b) + y * sin(b)) * .05 * u, "yarrow": hd + (x * cos(b) + y * sin(b)) * .06 * math.sqrt(u)}.get(kind, hd + (x * cos(b) * math.sin(u * 3) + y * sin(b) * math.sin(u * 3) + n * math.cos(u * 3)) * .016); petal(o, (x * cos(b) + y * sin(b) + n * .5).normalized(), n, .024 * big, .018 * big, tuple(v * r.uniform(.85, 1.1) for v in c), (lod, lod))
    return m


def boulder(m, seed, size=(1, .85, .72), lod=(5, 4, 3, 2), c=(0, 0, 0), mat="RockFace", tint=(1, 1, 1), facets=16, sink=.12, flat=False):
    import bmesh
    r = random.Random(seed); cuts = []
    for _ in range(facets): a, z = r.uniform(0, 6.28), r.uniform(-.55, 1); q = math.sqrt(max(0, 1 - z * z)); cuts.append((V((cos(a) * q, sin(a) * q, z)), r.uniform(.60, .92)))
    off = V((seed * 3.1, seed * 1.7, 0))
    for l, sd in enumerate(lod):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sd, radius=1)
        for v in bm.verts:
            p = v.co.normalized(); k = 1
            for n, d in cuts:
                t = p.dot(n)
                if t > .01: k = min(k, d / t)
            p = p * k; e = noise.noise(p * 1.3 + off) * .16 + noise.noise(p * 3.4 + off) * .055 + (noise.noise(p * 8 + off) * .022 if l == 0 else 0); p = p * (1 + e); v.co = V((p.x * size[0], p.y * size[1], (p.z + .55 - sink) * size[2])) + V(c)
        bm.normal_update()
        for f in bm.faces:
            P = [v.co.copy() for v in f.verts]; n = f.normal; ax = max(range(3), key=lambda i: abs(n[i])); u, v_ = [(1, 2), (0, 2), (0, 1)][ax]; s = LAYERS[mat][0]; m.q.append((P, [(p[u] / s, p[v_] / s) for p in P], INDEX[mat], tint, 1, not flat, l, l, [(max(.45, min(1, .45 + (p.z - c[2]) * 1.6 / size[2])), 0) for p in P], None))
        bm.free()


def rock(i):
    m = Mesh(); r = random.Random(500 + i); k = r.uniform(.9, 1.15); shape = [(1, .8, .72), (.8, .72, 1.0), (1.15, .75, .5), (.9, .9, .62)][i % 4]; g = r.uniform(.86, 1.06); t = (g, g * r.uniform(.96, 1.0), g * r.uniform(.90, .98)); boulder(m, 500 + i, tuple(s * k * .72 for s in shape), tint=t, facets=10 + i % 9)
    if i % 3 == 0: boulder(m, 900 + i, (.30, .26, .24), (4, 3, 2, 1), (.72, .28, 0), tint=t); boulder(m, 930 + i, (.20, .22, .15), (3, 2, 1, 1), (-.55, -.52, 0), tint=t)
    return m


def log(i):
    m = Plant(i); r = random.Random(600 + i); L = 2.6 + .35 * (i % 5); R = .15 + .03 * (i % 4); bark = ("Bark", "BarkPine", "BarkBirch", "Bark")[i % 4]; m.crown = (V((0, 0, 0)), 3, 1); P = [V((-L / 2 + L * k / 6, .10 * sin(k + i), R * .72 + .03 * r.uniform(-1, 1))) for k in range(7)]; Rr = [R * (1.15 - .07 * k) for k in range(7)]
    for l, (n, st) in enumerate(((16, 1), (10, 2), (7, 3), (5, 6))): m.limb(P[::st], Rr[::st], bark, (1, 1, 1), n, (l, l))
    for e, s in ((0, -1), (6, 1)):
        C = [P[e] + V((0, cos(tau * j / 12 * s) * Rr[e], sin(tau * j / 12 * s) * Rr[e])) for j in range(12)]; m.face([tuple(p) for p in C], "WoodCut", (.95, .88, .78), uv=[(p.y - P[e].y + .5 * LAYERS["WoodCut"][0], p.z - P[e].z + .5 * LAYERS["WoodCut"][0]) for p in C], lod=(0, 2))
    for k in range(5): j = 1 + k; a = r.uniform(.2, 2.9); d = V((r.uniform(.2, .7), cos(a), sin(a))).normalized(); l = r.uniform(.18, .7); m.limb([P[j], P[j] + d * (Rr[j] + l * .5), P[j] + d * (Rr[j] + l) + V((0, 0, .04))], [R * .32, R * .24, R * .10], bark, (1, 1, 1), 6, (0, 1))
    for k in range(9): x = r.uniform(-.45, .45) * L; w = r.uniform(.10, .22); a0 = r.uniform(.9, 2.2); m.pillow((x, cos(a0) * R * .8, R * .72 + sin(a0) * R * .9), (w * 2, w * 1.4, w * .5), "Moss", (.9, .95, .8), .6, 5, (0, 0, 0), (0, 1))
    if i % 2 == 0:
        for k in range(7): x = -L * .3 + .11 * k; m.lathe((x, -R * .85, R * (.7 + .3 * (k % 3))), [(.0, -.008), (.05 + .01 * (k % 3), 0), (.045, .014), (0, .022)], "Plain", (.72, .50, .28), 9, (0, 1))
    return m


def stump(i):
    m = Plant(i); r = random.Random(700 + i); R = .24 + .035 * (i % 4); H = .34 + .11 * (i % 5); bark = ("Bark", "BarkPine", "Bark", "BarkBirch")[i % 4]; ph = [r.uniform(.88, 1.12) for _ in range(24)]; cut = lambda a: H + .05 * sin(a + i) + (.10 * max(0, sin(a * 1.0 + i)) if i % 3 == 0 else 0)
    for l, n in enumerate((24, 14, 8, 6)):
        rows = []
        for u, k in ((-.15, 1.9), (.03, 1.5), (.18, 1.18), (.5, 1.03), (1, 1.0)):
            row = []
            for j in range(n + 1): a = tau * j / n; q = ph[int(24 * (j % n) / n)]; rr = R * (k * (1 + (.30 * max(0, cos(a * 5 + i)) if u < .3 else 0) * (1.2 - u)) * (.9 + .1 * q)); row.append(V((rr * cos(a), rr * sin(a), cut(a) * u if u > 0 else -.12)))
            rows.append(row)
        for a, b in zip(rows, rows[1:]):
            for j in range(n): m.face([a[j], a[j + 1], b[j + 1], b[j]], bark, uv=[(3 * j / n * LAYERS[bark][0], a[j].z), (3 * (j + 1) / n * LAYERS[bark][0], a[j + 1].z), (3 * (j + 1) / n * LAYERS[bark][0], b[j + 1].z), (3 * j / n * LAYERS[bark][0], b[j].z)], smooth=True, lod=(l, l))
        top = rows[-1][:-1]; s = .5 * LAYERS["WoodCut"][0] / (R * 1.1); m.face(top, "WoodCut", (.92, .86, .76), uv=[(p.x * s + .5 * LAYERS["WoodCut"][0], p.y * s + .5 * LAYERS["WoodCut"][0]) for p in top], lod=(l, l))
    for k in range(6): a = r.uniform(0, 6.28); m.pillow((R * 1.05 * cos(a), R * 1.05 * sin(a), r.uniform(.05, H * .7)), (.18, .18, .16), "Moss", (.9, .95, .8), .7, 5, (0, 0, 0), (0, 1))
    return m


def cap():
    m = Mesh(); r = random.Random(8)
    for k in range(9):
        x, y = r.gauss(0, .10), r.gauss(0, .10); h = r.uniform(.05, .13); w = h * r.uniform(.5, .72); t = ((.72, .16, .07), (.62, .40, .22), (.80, .66, .46))[k % 3 if k < 6 else 1]; lo = (0, 3) if k < 4 else (0, 1)
        m.lathe((x, y, 0), [(h * .13, -.02), (h * .10, h * .5), (h * .11, h * .95)], "Plain", (.90, .84, .72), 9, lo); m.lathe((x, y, h * .86), [(0, .0), (w * .6, -.004), (w, 0), (w * .96, h * .10), (w * .70, h * .28), (w * .3, h * .38), (0, h * .40)], "Plain", t, 14, lo)
        if k % 3 == 0 and k < 6: [m.pillow((x + w * .6 * cos(a) * q, y + w * .6 * sin(a) * q, h * .86 + h * (.40 - .22 * q * q)), (.012, .012, .006), "Plain", (.95, .92, .86), .8, 4, lod=(0, 0)) for a, q in ((0, .9), (1.3, .6), (2.4, .95), (3.6, .7), (5, .9))]
    return m


def ground_cards(name):
    m = Plant(5); r = random.Random(name); m.crown = (V((0, 0, -1)), 3, 3); up = V((0, 0, 1))
    if name == "Ivy":
        for l, n in enumerate((14, 8, 4, 2)):
            for k in range(n): a = r.uniform(0, 6.28); q = V((r.gauss(0, .34), r.gauss(0, .34), .03 + .012 * k)); s = r.uniform(.5, .8) * (1 + .3 * l); x, y = V((cos(a), sin(a), r.uniform(-.12, .12))) * s / 2, V((-sin(a), cos(a), r.uniform(-.12, .12))) * s / 2; m.put([q - x - y, q + x - y, q + x + y, q - x + y], [auv("Ivy", *u) for u in ((0, 0), (1, 0), (1, 1), (0, 1))], "Needle", (.22 * r.uniform(.8, 1.3), .36 * r.uniform(.8, 1.2), .14), (l, l), [.85] * 4, [.1] * 4, [up] * 4)
    else:
        hues = ((.64, .30, .09), (.80, .46, .10), (.52, .24, .10), (.86, .64, .16), (.70, .18, .06), (.42, .28, .16))
        for l, n in enumerate((90, 46, 20, 8)):
            r.seed(3)
            for k in range(n):
                a = r.uniform(0, 6.28); d = math.sqrt(r.random()) * .95; b = r.uniform(0, 6.28); q = V((d * cos(b), d * sin(b), .012 + .03 * r.random())); s = r.uniform(.10, .17) * (1 + .7 * l); tl = r.uniform(-.5, .5); x, y = V((cos(a), sin(a), tl * .5)) * s / 2, V((-sin(a), cos(a), r.uniform(-.4, .4))) * s / 2; c = r.randrange(4); u0, v0 = .5 * (c % 2), .5 * (c // 2); n_ = x.cross(y).normalized(); m.put([q - x - y, q + x - y, q + x + y, q - x + y], [auv("Single", u0 + .5 * u, v0 + .5 * v) for u, v in ((0, .1), (1, .1), (1, .9), (0, .9))], "Leaf", tuple(min(1, v * r.uniform(.8, 1.15)) for v in hues[k % 6]), (l, l), [r.uniform(.7, 1)] * 4, [.05] * 4, [(n_ * .5 + up).normalized()] * 4)
    return m


def moss():
    m = Mesh(); r = random.Random(4)
    for k in range(7): m.pillow((r.gauss(0, .32), r.gauss(0, .32), .0), (r.uniform(.4, .8), r.uniform(.4, .8), r.uniform(.08, .16)), "Moss", (r.uniform(.8, 1.05), 1, .82), .7, 7, (0, 0, r.uniform(0, 3)), (0, 3 if k < 3 else 1))
    return m


def pebble():
    m = Mesh(); r = random.Random(12)
    for k in range(13): s = r.uniform(.04, .15); g = r.uniform(.75, 1.1); boulder(m, 50 + k, (s, s * r.uniform(.7, 1), s * .6), (3 if s > .09 else 2, 2, 1, 1), (r.gauss(0, .36), r.gauss(0, .36), 0), tint=(g, g * .98, g * .94), facets=7) if k < 13 else None
    m.q = [q for q in m.q if not (q[6] >= 2 and max(p.z for p in q[0]) < .035)]
    return m


def twig():
    m = Plant(6); r = random.Random(21)
    for k in range(8):
        a = r.uniform(0, 6.28); q = V((r.gauss(0, .25), r.gauss(0, .25), .03)); P = bend(r, q, V((cos(a), sin(a), .04)), r.uniform(.5, 1.0), 4, .16, 0); P = [V((p.x, p.y, max(.012, p.z))) for p in P]; m.limb(P, [.016, .013, .010, .007, .003], "Bark", (.8, .72, .64), 5, (0, 1 if k < 5 else 0)); m.limb(P[::4], [.018, .004], "Bark", (.8, .72, .64), 3, (2, 3))
        for j in (2, 3): b = a + r.choice((-1, 1)) * r.uniform(.5, 1); m.limb([P[j], P[j] + V((cos(b), sin(b), r.uniform(0, .3))) * r.uniform(.12, .3)], [.007, .002], "Bark", (.8, .72, .64), 4, (0, 0))
    return m


def tree(i):
    m = broad(i) if i < 10 else cone(i); m.q = [q if q[7] < 3 else (*q[:7], 2, *q[8:]) for q in m.q]; s = .55 * height(i); lo = -.04 * height(i); u, e = i / 16, .002     # LOD3: tek kart, yönü gölgelendirici seçer
    m.put([(-s, 0, lo), (s, 0, lo), (s, 0, lo + 2 * s), (-s, 0, lo + 2 * s)], [(u + e, e), (u + 1 / 16 - e, e), (u + 1 / 16 - e, .125 - e), (u + e, .125 - e)], "Card", (1, 1, 1), (3, 3), [1] * 4, [0] * 4, [V((0, 0, 1))] * 4); return m


def grove():
    for i in range(15): yield f"Tree{i}", tree(i)
    for i in range(12): yield f"Shrub{i}", shrub(i)
    for i in range(20): yield f"Rock{i}", rock(i)


def floor():
    for i in range(15): yield f"Grass{i}", grass(i)
    for i in range(10): yield f"Flower{i}", flower(i)
    for i in range(8): yield f"Log{i}", log(i); yield f"Stump{i}", stump(i)
    yield "Cap", cap(); yield "Ivy", ground_cards("Ivy"); yield "Litter", ground_cards("Litter"); yield "Moss", moss(); yield "Pebble", pebble(); yield "Twig", twig()
