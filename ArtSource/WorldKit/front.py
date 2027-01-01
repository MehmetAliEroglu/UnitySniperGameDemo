"""Dünya kurma paketinin modelleri: cephe unsurları, keskinci yuvaları, kaza sahnesi, yol ekleri.
Ön yüz +Y (Unity'de ileri), taban z=0, metre. Ölçüler oyuncuya göre: göz 1.65, çömelme 1.0, yatma .35."""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "LivingWorld"))
from kit import *
import flora
from furnish import at, crate, barrel
from village import House
OLIVE, DRAB, KHAKI, SACK = (.30, .33, .20), (.38, .36, .24), (.62, .56, .40), (.72, .63, .47)
text = House.text


def nz(x, y=0, s=0): return math.sin(x * 1.7 + s) * .5 + math.sin(x * 3.1 + y * 2.3 + s * 2.1) * .3 + math.sin(y * 4.7 - x * .9 + s) * .2
def thin(m): m.solid = [[V(p) for p in ((-.01, 0, 0), (.01, 0, 0), (0, 0, .02))]]      # çarpışmasız


# ------------------------------------------------------------------ kum torbası
def bag(m, c, yaw, r, s=(.60, .36, .20)):
    g = r.uniform(.80, 1.08); t = (SACK[0] * g, SACK[1] * g, SACK[2] * g * r.uniform(.92, 1.06)); a = yaw + r.uniform(-.09, .09)
    m.pillow(c, (s[0] * r.uniform(.95, 1.06), s[1] * r.uniform(.96, 1.06), s[2] * r.uniform(1.12, 1.28)), "Fabric", t, .5, 4, (r.uniform(-.06, .06), r.uniform(-.06, .06), a), (0, 0)); m.pillow(c, (s[0], s[1], s[2] * 1.2), "Fabric", t, .5, 3, (0, 0, yaw), (1, 1)); m.box(c, (s[0], s[1], s[2]), "Fabric", t, rot=(0, 0, yaw), lod=(2, 3), skip="-z")
    for q in (-1, 1): e = V(c) + V((cos(a), sin(a), 0)) * (q * s[0] * .47); m.tube([e - V((0, 0, .05)), e + V((cos(a) * q * .03, sin(a) * q * .03, 0)), e + V((0, 0, .05))], .014, "Fabric", (.46, .39, .28), 3, (0, 0), caps=False)


def bags(m, path, rows, r, close=False, wide=2, h=.20, skip=lambda p, k: False, block=True, z=0):
    """Bir yol boyunca örülmüş torba duvarı; üst sıralar kısalır, derzler şaşırtmalıdır"""
    P = [V((*p, 0)) for p in path]; P += [P[0]] if close else []; S = [0]
    for a, b in zip(P, P[1:]): S.append(S[-1] + (b - a).length)
    def pt(s):
        s = s % S[-1] if close else max(0, min(S[-1], s)); i = next((k for k in range(len(P) - 1) if s <= S[k + 1]), len(P) - 2); d = (P[i + 1] - P[i]).normalized(); return P[i] + d * (s - S[i]), d
    for k in range(rows):
        inset = 0 if close else .06 * k; n = max(1, round((S[-1] - 2 * inset) / .56)); w = wide if k < rows - 1 else max(1, wide - 1)
        for i in range(n):
            s = inset + (S[-1] - 2 * inset) * (i + .5 + (.5 if close and k % 2 else 0)) / n + (0 if close else (.14 if k % 2 else -.14)); p, d = pt(s); a = atan2(d.y, d.x); side = V((-d.y, d.x, 0))
            if skip(p, k): continue
            for j in range(w): bag(m, p + side * ((j - (w - 1) / 2) * .33) + V((0, 0, z + h * (k + .5))), a, r)
    if block:
        for a, b in zip(P, P[1:]): d = b - a; c = (a + b) / 2; m.block((c.x, c.y, z + rows * h / 2), (d.length + .1, .33 * wide + .05, rows * h), atan2(d.y, d.x))


def sandbags(m):        # hat modülü: 2.4 m, x boyunca
    r = random.Random(3); bags(m, [(-1.2, 0), (1.2, 0)], 5, r); m.box((0, 0, .5), (2.4, .66, 1.0), "Fabric", SACK, lod=(3, 3))


def bagcorner(m): bags(m, [(-1.5, 0), (0, 0), (0, -1.5)], 5, random.Random(5)); m.box((-.7, 0, .5), (1.6, .66, 1), "Fabric", SACK, lod=(3, 3)); m.box((0, -.7, .5), (.66, 1.6, 1), "Fabric", SACK, lod=(3, 3))
def arc(r, a0, a1, n): return [(r * cos(radians(a0 + (a1 - a0) * i / n)), r * sin(radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def nest(m):        # ağır makineli mevzisi: önü alçak mazgallı yarım daire
    r = random.Random(7); bags(m, arc(1.95, -35, 215, 12), 5, r, skip=lambda p, k: k > 3 and abs(p.x) < .55 and p.y > 0, block=True); m.lathe((0, 0, .0), [(1.9, .0), (1.0, .03), (0, .03)], "Soil", (.9, .85, .8), 16, (0, 2))
    at(m, (.95, -.55), 24, ammobox); at(m, (1.0, -.5, .23), 10, ammobox); at(m, (-1.0, -.6), -35, ammobox)


def machinegun(m):       # üç ayaklı ağır makineli; namlu +Y, yükseklik 1.05
    d, k = (.16, .17, .17), "MetalPainted"; c = V((0, 0, .98))
    for a in (90, 218, 322): m.tube([c - V((0, .02, .14)), (.72 * cos(radians(a)), .72 * sin(radians(a)), .03)], .026, k, OLIVE, 8, (0, 2)); m.box((.72 * cos(radians(a)), .72 * sin(radians(a)), .02), (.14, .10, .04), k, OLIVE, rot=(0, 0, radians(a)), lod=(0, 1))
    m.lathe((0, 0, .78), [(.07, 0), (.09, .04), (.09, .10), (.05, .14)], k, OLIVE, 12, (0, 1)); m.box((0, -.12, 1.02), (.13, .62, .16), k, d, bev=.012, lod=(0, 2)); m.box((0, -.10, 1.115), (.11, .40, .035), k, d, bev=.008, lod=(0, 1)); m.tube([(0, .18, 1.03), (0, 1.22, 1.03)], .022, k, d, 10, (0, 2)); m.lathe((0, .20, 1.03), [(.042, 0), (.042, .62), (.028, .66)], k, d, 10, (0, 1), "Y")
    for i in range(6): m.lathe((0, .26 + .09 * i, 1.03), [(.043, 0), (.049, .01), (.043, .02)], k, d, 10, (0, 0), "Y")
    m.lathe((0, 1.20, 1.03), [(.022, 0), (.036, .02), (.036, .10), (.024, .12), (0, .12)], k, d, 10, (0, 1), "Y"); m.box((-.15, .02, 1.00), (.16, .22, .17), k, OLIVE, bev=.01, lod=(0, 1)); [m.tube([(-.07 + .02 * i, -.02, 1.09 - .004 * i), (-.07 + .02 * i, .05, 1.09 - .004 * i)], .008, k, "brass", 5, (0, 0)) for i in range(4)]
    for q in (-1, 1): m.tube([(q * .06, -.44, 1.02), (q * .10, -.55, 1.06), (q * .10, -.56, .94)], .013, k, d, 6, (0, 1))
    m.box((0, .10, 1.155), (.012, .02, .05), k, d, lod=(0, 0)); m.box((0, -.30, 1.16), (.05, .02, .06), k, d, lod=(0, 0)); m.block((0, .1, .55), (.5, .9, 1.1))


def pillbox(m):     # beton tahkimat 5x5, içine girilir; arkada kapı, üç yanda mazgal
    t, c = .5, (.92, .91, .88); w = 2.5; h = 2.35
    def side(a, b, z0, z1, x0=-w, x1=w): pass
    for name, rot in (("N", 0), ("E", -pi / 2), ("W", pi / 2)):
        old = m.M; m.M = old @ Matrix.Rotation(rot, 4, "Z"); m.box((0, w - t / 2, .62), (2 * w - (1.0 if name != "N" else 0), t, 1.24), "Concrete", c, lod=(0, 3), solid=True); m.box((0, w - t / 2, (1.62 + h) / 2), (2 * w - (1.0 if name != "N" else 0), t, h - 1.62), "Concrete", c, lod=(0, 3), solid=True)
        for q in (-1, 1): m.box((q * (w - .75 - (.25 if name != "N" else 0)), w - t / 2, 1.43), (1.5 - (.5 if name != "N" else 0), t, .38), "Concrete", c, lod=(0, 3), solid=True)
        m.box((0, w + .09, 1.67), (2.3, .22, .10), "Concrete", "white", bev=.02, lod=(0, 1)); m.M = old
    for q in (-1, 1): m.box((q * 1.50, -w + t / 2, h / 2), (2.0, t, h), "Concrete", c, lod=(0, 3), solid=True)
    m.box((0, -w + t / 2, 2.17), (1.0, t, .36), "Concrete", c, lod=(0, 3), solid=True); m.box((0, 0, h + .24), (5.7, 5.7, .48), "Concrete", "white", bev=.05, lod=(0, 3), solid=True); m.box((0, 0, h + .60), (4.4, 4.4, .24), "Soil", (.9, .85, .75), bev=.10, lod=(0, 2)); m.box((0, 0, .02), (4.9, 4.9, .06), "Concrete", "grey", lod=(0, 2), solid=True)
    for q in (-1, 1): m.box((q * 1.7, -w - .9, .75), (1.3, 1.9, 1.5), "Soil", (.9, .85, .75), bev=.25, lod=(0, 2)); m.block((q * 1.7, -w - .9, .75), (1.3, 1.9, 1.5))
    for i in range(9): x = -2.2 + .55 * i; m.tube([(x, w + .012, .1), (x, w + .012, .9 + .2 * nz(x))], .008, "MetalRust", "rust", 4, (0, 0))
    at(m, (-1.3, 1.45), 0, lambda m: m.box((0, 0, .95), (1.4, .5, .06), "WoodPlank", "ash", lod=(0, 1), solid=True)); at(m, (1.55, -1.3), 90, crate); at(m, (1.55, -.45), 84, ammobox); m.lathe((0, 0, h - .22), [(0, 0), (.09, .02), (.10, .12), (.02, .20)], "Plain", (1, .88, .6), 10, (0, 1)); text(m, "B-7", (1.6, -w - .004, 1.9), .28, (.25, .25, .24))


def wire(m):        # dikenli tel modülü: 3 m, x boyunca
    for x in (-1.5, 0): m.tube([(x, 0, -.3), (x + .02, 0, 1.15)], .020, "MetalRust", "rust", 5, (0, 2)); m.tube([(x + .02, 0, 1.15), (x + .05, .04, 1.18), (x + .05, -.02, 1.22)], .012, "MetalRust", "rust", 4, (0, 0))
    for q, rr, z, n in ((-.34, .36, .36, 9), (.34, .36, .36, 9), (0, .36, .86, 9)):
        for l, st in enumerate((18, 9, 6)):
            P = [(-1.5 + 3 * i / (n * st), q + rr * cos(tau * i / st + q), z + rr * sin(tau * i / st + q)) for i in range(n * st + 1)]; m.tube(P, .006 + .002 * l, "MetalRust", "steel", 3, (l, l if l < 2 else 3), caps=False, flat=True)
        for i in range(0, n * 18, 3): a = tau * i / 18 + q; p = V((-1.5 + 3 * i / (n * 18), q + rr * cos(a), z + rr * sin(a))); m.tube([p - V((.03, .012, .012)), p + V((.03, .012, .012))], .004, "MetalRust", "steel", 3, (0, 0), caps=False, flat=True)
    m.block((0, 0, .6), (3.0, .95, 1.2))


def hedgehog(m):     # çelik tank engeli
    r = .07
    for a, b in ((35, 0), (35, 120), (35, 240)):
        old = m.M; m.M = old @ Matrix.Translation(V((0, 0, .66))) @ Matrix.Rotation(radians(b), 4, "Z") @ Matrix.Rotation(radians(90 - a - 8), 4, "Y"); m.box((0, 0, 0), (.13, .016, 1.75), "MetalRust", "rust", lod=(0, 3)); [m.box((q * .065, 0, 0), (.016, .13, 1.75), "MetalRust", "rust", lod=(0, 2)) for q in (-1, 1)]; m.M = old
    m.box((0, 0, .66), (.30, .30, .30), "MetalRust", "dark", rot=(.5, .4, .2), bev=.02, lod=(0, 1)); m.block((0, 0, .6), (1.0, 1.0, 1.15))


def teeth(m):       # beton ejder dişleri: üçlü sıra
    for i, (x, y) in enumerate(((-1.7, 0), (0, .35), (1.7, 0))):
        old = m.M; m.M = old @ Matrix.Translation(V((x, y, 0))) @ Matrix.Rotation(.08 * (i - 1), 4, "Z"); a, b, h = .62, .24, 1.05; g = (.80 + .06 * i,) * 3
        for k in range(4): R = Matrix.Rotation(k * pi / 2, 4, "Z"); p = [R @ V(q) for q in ((-a, -a, -.3), (a, -a, -.3), (b, -b, h), (-b, -b, h))]; m.face(p, "Concrete", g); m.solid.append([m.M @ q for q in p])
        p = [V((-b, -b, h)), V((b, -b, h)), V((b, b, h)), V((-b, b, h))]; m.face(p, "Concrete", g); m.solid.append([m.M @ q for q in p]); m.tube([(0, 0, h - .05), (0, .02, h + .10), (.07, .03, h + .12)], .012, "MetalRust", "rust", 5, (0, 0)); m.M = old


def jersey(m):      # beton bariyer, 2 m, x boyunca
    P = [(-.30, 0), (-.30, .08), (-.17, .30), (-.10, .80), (.10, .80), (.17, .30), (.30, .08), (.30, 0)]; L = 1.0
    for a, b in zip(P, P[1:]): f = [(L, a[0], a[1]), (L, b[0], b[1]), (-L, b[0], b[1]), (-L, a[0], a[1])]; m.face(f[::-1], "Concrete", (.95, .94, .90)); m.solid.append([m.M @ V(q) for q in f[::-1]])
    for q in (-1, 1): f = [(q * L, y, z) for y, z in P]; f = f[::-1] if q > 0 else f; m.face(f, "Concrete", "grey"); m.solid.append([m.M @ V(p) for p in f])
    for i in range(4): x = -.75 + .5 * i; m.face([(x - .12, -.155, .40), (x + .05, -.155, .40), (x + .13, -.112, .72), (x - .04, -.112, .72)], "Paint", "red" if i % 2 else "yellow", lod=(0, 1)); m.face([(x - .04, .112, .72), (x + .13, .112, .72), (x + .05, .155, .40), (x - .12, .155, .40)], "Paint", "red" if i % 2 else "yellow", lod=(0, 1))


def hesco(m):       # içi toprak dolu tel kafes
    r = random.Random(2); w, d, h = 2.1, 1.05, 1.35; m.box((0, 0, h / 2), (w, d, h), "Fabric", (.66, .60, .46), bev=.05, lod=(0, 3), solid=True); m.pillow((0, 0, h - .02), (w * .97, d * .95, .26), "Soil", (.95, .88, .76), .2, 8, lod=(0, 2))
    for x in (-w / 2, 0, w / 2): [m.tube([(x, q * (d / 2 + .012), 0), (x, q * (d / 2 + .012), h)], .012, "MetalRust", "steel", 4, (0, 1)) for q in (-1, 1)]
    for i in range(7): z = .05 + .21 * i; [m.tube([(-w / 2, q * (d / 2 + .010), z), (w / 2, q * (d / 2 + .010), z)], .005, "MetalRust", "steel", 3, (0, 0), flat=True) for q in (-1, 1)]; [m.tube([(q * (w / 2 + .010), -d / 2, z), (q * (w / 2 + .010), d / 2, z)], .005, "MetalRust", "steel", 3, (0, 0), flat=True) for q in (-1, 1)]
    for i in range(11): x = -w / 2 + .21 * i; [m.tube([(x, q * (d / 2 + .010), 0), (x, q * (d / 2 + .010), h)], .005, "MetalRust", "steel", 3, (0, 0), flat=True) for q in (-1, 1)]


def boom(m):        # bariyer kolu: yol sağda, 5.4 m kol +X yönünde
    m.box((0, 0, .5), (.42, .42, 1.0), "MetalPainted", "grey", bev=.03, lod=(0, 3), solid=True); m.box((0, 0, 1.06), (.16, .50, .22), "MetalPainted", "dark", bev=.02, lod=(0, 2)); m.box((-.55, 0, 1.06), (.5, .22, .34), "Concrete", "grey", bev=.02, lod=(0, 2))
    for i in range(9): m.tube([(-.3 + .64 * i, 0, 1.06), (.34 + .64 * i, 0, 1.06)], .048 - .002 * i, "MetalPainted", "red" if i % 2 else "white", 10, (0, 3), caps=i in (0, 8))
    m.tube([(5.35, 0, 0), (5.35, 0, .95)], .03, "MetalPainted", "grey", 6, (0, 2)); m.tube([(5.25, 0, 1.06), (5.25, 0, .95), (5.45, 0, .95), (5.45, 0, 1.06)], .018, "MetalPainted", "grey", 5, (0, 1)); m.lathe((2.6, -.07, 1.06), [(0, 0), (.17, 0), (.17, .012), (0, .012)], "Paint", "red", 18, (0, 1), "Y"); m.block((2.6, 0, 1.0), (5.5, .14, .24)); text(m, "DUR", (2.6, -.075, 1.06), .13)


def booth(m):       # nöbetçi kulübesi 1.5x1.5
    for x in (-.72, .72): m.box((x, 0, 1.15), (.06, 1.5, 2.3), "WoodPlank", OLIVE, lod=(0, 3), solid=True, along=2)
    m.box((0, -.72, 1.15), (1.5, .06, 2.3), "WoodPlank", OLIVE, lod=(0, 3), solid=True, along=2); m.box((0, 0, .05), (1.5, 1.5, .10), "WoodPlank", "ash", lod=(0, 2), solid=True); m.box((0, .10, 2.40), (1.9, 2.0, .09), "Corrugated", "grey", rot=(.10, 0, 0), lod=(0, 3), solid=True)
    for x in (-.72, .72): m.box((x, .745, 1.15), (.09, .09, 2.3), "WoodBeam", "walnut", bev=.008, lod=(0, 1), along=2)
    m.box((0, -.45, 1.0), (1.3, .34, .04), "WoodPlank", "oak", lod=(0, 1)); m.box((-.35, -.45, 1.13), (.22, .18, .20), "MetalPainted", OLIVE, bev=.015, lod=(0, 1)); m.tube([(-.35, -.52, 1.2), (-.35, -.55, 1.6)], .006, "Plain", "black", 4, (0, 0))
    for x in (-.756, .756):
        for k in range(3): m.face([(x, -.7 + .1 * 0, .3 + .5 * k), (x, .7, .55 + .5 * k), (x, .7, .75 + .5 * k), (x, -.7, .50 + .5 * k)][:: 1 if x > 0 else -1], "Paint", "white" if k % 2 else "red", lod=(0, 1))


def camonet(m):     # direkler üstünde kamuflaj ağı 7x6
    r = random.Random(9); W, D = 3.5, 3.0; posts = [(-3.1, -2.6, 2.3), (3.1, -2.6, 2.3), (-3.1, 2.6, 2.3), (3.1, 2.6, 2.3), (0, 0, 2.95)]
    for x, y, z in posts: m.tube([(x, y, -.2), (x, y, z)], .035, "WoodBeam", "ash", 7, (0, 2)); m.block((x, y, z / 2), (.1, .1, z))
    def f(x, y):
        d = max(abs(x) / 3.1, abs(y) / 2.6); z = 2.95 - .55 * min(1, d) - .22 * sin(pi * min(1, d)); return z - max(0, d - 1) * 4.2 + .05 * nz(x * 2, y * 2)
    for l, (nx, ny) in enumerate(((26, 22), (13, 11), (7, 6))):
        for i in range(nx):
            for j in range(ny):
                h = nz(i * 1.9, j * 2.7, 4) + r.uniform(-.25, .25)
                if l == 0 and r.random() < .17: continue
                t = (OLIVE, (.22, .27, .15), (.42, .36, .23), (.34, .38, .22))[int((h + 1) * 2) % 4]; q = lambda a, b: (lambda x, y: (x, y, f(x, y) + (r.uniform(-.03, .03) if l == 0 else 0)))(-W + 2 * W * a / nx, -D + 2 * D * b / ny)
                p = [q(i, j), q(i + 1, j), q(i + 1, j + 1), q(i, j + 1)]; m.face(p, "Fabric", t, lod=(l, l if l < 2 else 3)); m.face([(x, y, z - .012) for x, y, z in p[::-1]], "Fabric", tuple(c * .6 for c in t), lod=(l, l if l < 2 else 3))
    for x, y, z in posts[:4]: m.tube([(x, y, z), (x * 1.38, y * 1.42, 0)], .008, "Fabric", KHAKI, 4, (0, 1))


def ammobox(m): m.box((0, 0, .11), (.44, .18, .22), "MetalPainted", OLIVE, bev=.012, lod=(0, 2)); m.box((0, 0, .225), (.45, .19, .03), "MetalPainted", OLIVE, bev=.006, lod=(0, 1)); m.tube([(-.10, 0, .24), (-.08, 0, .275), (.08, 0, .275), (.10, 0, .24)], .008, "MetalPainted", "dark", 5, (0, 0)); m.box((0, .092, .12), (.22, .004, .06), "Paint", "yellow", lod=(0, 0))
def ammo(m):        # cephane sandıkları yığını
    for x, y, z, a, s in ((-.55, 0, 0, 3, 1), (.55, .05, 0, -4, 1), (-.50, .02, .36, -2, 1), (.10, -.72, 0, 12, 1)):
        def box(m): m.box((0, 0, .17), (1.0, .46, .32), "WoodPlank", OLIVE, bev=.008, lod=(0, 2), along=0); [m.box((q * .36, 0, .17), (.07, .485, .345), "WoodBeam", OLIVE, lod=(0, 1)) for q in (-1, 1)]; [m.tube([(q * .50, -.10, .20), (q * .54, -.07, .18), (q * .54, .07, .18), (q * .50, .10, .20)], .010, "Fabric", KHAKI, 4, (0, 0)) for q in (-1, 1)]; text(m, "7.62", (0, -.236, .17), .10, "yellow", lod=(0, 0))
        at(m, (x, y, z), a, box, size=(1.0, .48, .36))
    at(m, (.55, .05, .36), 20, ammobox); at(m, (.62, -.14, .36), 28, ammobox)


def mortar(m):      # havan; namlu +Y'ye yatık
    k, d = "MetalPainted", OLIVE; a, b = V((0, -.30, .10)), V((0, .46, 1.22)); m.lathe((0, -.34, 0), [(0, .10), (.20, .08), (.30, .04), (.30, 0)], k, d, 14, (0, 2)); m.tube([a, b], .058, k, d, 14, (0, 3)); m.tube([b - (b - a) * .05, b + (b - a) * .005], .068, k, "dark", 14, (0, 1)); c = a + (b - a) * .72
    for q in (-1, 1): m.tube([c, (q * .42, .78, .02)], .020, k, d, 7, (0, 2))
    m.tube([(-.24, .66, .42), (.24, .66, .42)], .012, k, d, 6, (0, 1)); m.box(c, (.20, .10, .09), k, "dark", rot=(.97, 0, 0), bev=.01, lod=(0, 1)); m.box(c + V((-.15, 0, .05)), (.06, .07, .13), k, "dark", bev=.008, lod=(0, 0)); m.lathe(b + (b - a).normalized() * .002, [(.045, 0), (0, 0)], "Plain", "black", 12, (0, 1)); m.block((0, .15, .5), (.6, .9, 1.0))


def shell(m, c): x, y, z = c; m.lathe((x, y, z), [(.012, 0), (.030, .02), (.030, .08), (.014, .11), (.040, .17), (.040, .26), (.018, .36), (0, .385)], "MetalPainted", DRAB, 9, (0, 1))
def mortarpit(m):       # havan çukuru: halka siper + havan + mermiler
    r = random.Random(12); bags(m, arc(2.3, -62, 242, 16), 4, r); m.lathe((0, 0, 0), [(2.3, .0), (1.4, .03), (0, .03)], "Soil", (.9, .85, .78), 18, (0, 2)); at(m, (0, 0, .02), 0, mortar); at(m, (1.35, -.25), 78, crate, (1.0, .5, .34), OLIVE)
    for i in range(6): shell(m, (1.18 + .13 * (i % 3), -.52 + .5 * (i // 3) * .3, .34))
    for i in range(3): shell(m, (-1.3 + .13 * i, .5 - .1 * i, .02))


def wheel(m, R=.52, w=.28, mat="Plain", hub=OLIVE, lugs=18, lod=(0, 3)):
    """Merkez (0,0,0), eksen X, dış yüz +X"""
    m.lathe((-w / 2, 0, 0), [(R * .58, .01), (R * .80, 0), (R * .95, .02), (R, .05), (R, w - .05), (R * .95, w - .02), (R * .80, w), (R * .58, w - .01)], mat, (.10, .10, .105), 24, lod, "X"); m.lathe((-w / 2, 0, 0), [(R * .58, .01), (R * .55, .05), (R * .55, w - .05), (R * .58, w - .01)], "MetalPainted", hub, 20, (lod[0], 2), "X"); m.lathe((w * .04, 0, 0), [(R * .56, 0), (R * .40, .03), (R * .22, .02), (R * .20, .09), (0, .10)], "MetalPainted", hub, 18, (lod[0], 2), "X"); m.lathe((-w * .10, 0, 0), [(0, 0), (R * .56, 0)], "MetalPainted", "dark", 14, (lod[0], 2), "X")
    for i in range(lugs): a = tau * i / lugs; [m.box((q * w * .24, R * 1.004 * cos(a + q * .09), R * 1.004 * sin(a + q * .09)), (w * .42, R * .11, .03), mat, (.09, .09, .095), rot=(a + q * .09 - pi / 2, 0, 0), lod=(lod[0], lod[0])) for q in (-1, 1)]
    for i in range(8): a = tau * i / 8; m.lathe((w * .14, R * .30 * cos(a), R * .30 * sin(a)), [(.018, 0), (.018, .025), (0, .025)], "MetalPainted", "steel", 6, (lod[0], lod[0]), "X")


def truck(m, broken=False, burnt=False):
    """6x6 askerî kamyon, 6.9 m, burun +Y. broken: sağ ön teker sökük, kaput açık, krikoda. burnt: yanmış iskelet"""
    paint, c = ("MetalRust", (.42, .27, .20)) if burnt else ("MetalPainted", OLIVE); dk = (.12, .12, .125); cb = (.10, .08, .07) if burnt else dk; R = .53; old = m.M
    W = [(q, y) for y in (2.35, -1.05, -2.30) for q in (-1, 1)]
    for q, y in W:
        if broken and q > 0 and y > 0: continue
        m.M = old @ Matrix.Translation(V((q * 1.0, y, R - (.16 if burnt else 0)))) @ Matrix.Rotation(0 if q > 0 else pi, 4, "Z") @ Matrix.Rotation(y * .7, 4, "X"); wheel(m, R if not burnt else .36, .28, *(("MetalRust", (.3, .2, .16), 0) if burnt else ("Plain", OLIVE, 18)))
    m.M = old @ (Matrix.Translation(V((0, 0, .04))) @ Matrix.Rotation(-.045, 4, "Y") if broken else Matrix.Translation(V((0, 0, -.16))) @ Matrix.Rotation(.03, 4, "Y") if burnt else Matrix())
    for q in (-1, 1): m.box((q * .42, -.15, .74), (.10, 6.5, .18), paint, cb, lod=(0, 2), along=1)
    for y in (2.35, -1.05, -2.30): m.tube([(-.92, y, .53), (.92, y, .53)], .055, paint, cb, 8, (0, 2)); m.lathe((-.0, y, .36), [(0, 0), (.14, .05), (.17, .17), (.14, .29), (0, .34)], paint, cb, 12, (0, 1))
    if broken: m.lathe((.80, 2.35, .50), [(.05, 0), (.19, .02), (.19, .12), (.10, .14), (.08, .22), (0, .22)], "MetalRust", "steel", 18, (0, 2), "X"); [m.tube([(.94, 2.35 + .12 * cos(tau * i / 8), .50 + .12 * sin(tau * i / 8)), (1.0, 2.35 + .12 * cos(tau * i / 8), .50 + .12 * sin(tau * i / 8))], .011, "MetalPainted", "steel", 5, (0, 0)) for i in range(8)]
    # kaput ve çamurluklar
    m.box((0, 2.55, 1.02), (.98, 1.55, .56), paint, c, bev=.03, lod=(0, 3), skip="+z" if broken else "");
    if broken: m.box((0, 2.55, 1.00), (.72, 1.2, .38), "MetalRust", dk, bev=.03, lod=(0, 1)); m.lathe((0, 2.2, 1.18), [(0, 0), (.17, 0), (.17, .11), (0, .12)], "MetalPainted", "grey", 14, (0, 1)); [m.tube([(q * .3, 1.95, 1.1), (q * .36, 2.5, 1.24), (q * .1, 3.0, 1.18)], .022, "Plain", "black", 6, (0, 0)) for q in (-1, 1)]; m.box((-.28, 2.9, 1.16), (.20, .26, .20), "Plain", "navy", bev=.01, lod=(0, 1))
    hood = m.M
    if broken: m.M = hood @ Matrix.Translation(V((0, 1.80, 1.34))) @ Matrix.Rotation(1.02, 4, "X")
    else: m.M = hood @ Matrix.Translation(V((0, 1.80, 1.34)))
    if not burnt: m.box((0, .77, .0), (1.04, 1.54, .05), paint, c, bev=.015, lod=(0, 2)); [m.box((q * .25, .8, .032), (.05, 1.3, .015), paint, c, lod=(0, 0)) for q in (-1, 1)]; text(m, "★", (0, .8, .06), .01, "white") if 0 else None
    m.M = hood
    if broken: m.tube([(.46, 2.55, 1.28), (.46, 2.40, 2.02)], .010, "MetalPainted", "steel", 5, (0, 1))
    for q in (-1, 1):
        F = [(1.62, .78), (1.74, 1.02), (2.0, 1.17), (2.7, 1.17), (2.98, 1.02), (3.12, .74)]
        for a, b in zip(F, F[1:]): p = [(q * .49, a[0], a[1]), (q * 1.17, a[0], a[1]), (q * 1.17, b[0], b[1]), (q * .49, b[0], b[1])]; p = p if q > 0 else p[::-1]; m.face(p, paint, c, lod=(0, 3)); m.face([(x, y, z - .02) for x, y, z in p[::-1]], paint, cb, lod=(0, 2)); e = [(q * 1.17, a[0], a[1] - .07), (q * 1.17, b[0], b[1] - .07), (q * 1.17, b[0], b[1]), (q * 1.17, a[0], a[1])]; m.face(e if q > 0 else e[::-1], paint, c, lod=(0, 2))
        m.lathe((q * .83, 3.05, 1.06), [(0, -.02), (.10, 0), (.12, .09), (.10, .11)], paint, c, 14, (0, 2), "Y"); m.lathe((q * .83, 3.155, 1.06), [(.10, 0), (.06, .03), (0, .035)], "Plain", cb if burnt else (.92, .92, .86), 14, (0, 1), "Y"); m.box((q * .98, 1.30, .56), (.34, .62, .05), paint, cb, lod=(0, 2)); m.box((q * .98, 1.02, .80), (.34, .05, .5), paint, c, lod=(0, 2))
    for i in range(7): m.box((-.36 + .12 * i, 3.335, 1.02), (.045, .02, .46), paint, c, lod=(0, 1))
    m.box((0, 3.325, 1.02), (.9, .01, .5), "Plain", "black", lod=(0, 1)); m.box((0, 3.52, .70), (2.2, .12, .24), paint, c, bev=.02, lod=(0, 3)); [m.box((q * .42, 3.36, .70), (.10, .30, .14), paint, cb, lod=(0, 1)) for q in (-1, 1)]; [m.tube([(q * .7, 3.60, .70), (q * .7, 3.66, .70), (q * .7, 3.66, .60)], .018, "MetalPainted", "steel", 6, (0, 0)) for q in (-1, 1)]
    # kabin
    z0, zb, zt = .86, 1.50, 2.28; y0, y1 = .78, 1.80
    for q in (-1, 1):
        m.box((q * 1.03, (y0 + y1) / 2, (z0 + zb) / 2), (.06, y1 - y0, zb - z0), paint, c, bev=.012, lod=(0, 3)); m.box((q * 1.066, 1.28, 1.16), (.008, .78, .56), paint, tuple(v * .9 for v in c), lod=(0, 0)); m.tube([(q * 1.08, .98, 1.36), (q * 1.11, .98, 1.36), (q * 1.11, 1.10, 1.36)], .012, "MetalPainted", "steel", 5, (0, 0))
        for y in (y0 + .03, y1 - .03): m.box((q * 1.02, y, (zb + zt) / 2), (.06, .06, zt - zb), paint, c, lod=(0, 3), along=2)
        if not burnt: m.box((q * 1.03, 1.29, 1.88), (.010, .92, .70), "Plain", (.20, .24, .25), lod=(0, 3)); m.tube([(q * 1.06, 1.74, 1.6), (q * 1.30, 1.84, 1.72), (q * 1.30, 1.84, 1.95)], .012, paint, cb, 5, (0, 1)); m.box((q * 1.31, 1.84, 1.84), (.16, .025, .26), "Plain", "black", bev=.01, lod=(0, 1))
    m.box((0, y1 - .03, 1.42), (2.1, .07, .26), paint, c, lod=(0, 3)); m.box((0, y0 + .03, 1.50), (2.1, .05, 1.3), paint, c, lod=(0, 3)); m.box((0, 1.29, zt + .02), (2.16, 1.10, .07), paint, c, bev=.03, lod=(0, 3)); m.box((0, 1.29, .88), (2.04, 1.0, .05), paint, cb, lod=(0, 2))
    if not burnt:
        m.box((0, y1 - .02, 1.90), (1.98, .012, .68), "Plain", (.20, .24, .25), lod=(0, 3)); m.box((0, y1, 1.90), (.05, .03, .70), paint, c, lod=(0, 1)); [m.tube([(q * .2, y1 + .015, 1.58), (q * .62, y1 + .015, 1.82)], .008, "Plain", "black", 4, (0, 0)) for q in (-1, 1)]
        if broken:
            for i in range(7): a = i * .9; m.tube([(-.55, y1 + .002, 1.92), (-.55 + (.16 + .1 * (i % 3)) * cos(a), y1 + .002, 1.92 + (.14 + .09 * (i % 2)) * sin(a))], .004, "Plain", "white", 3, (0, 0), flat=True)
    for x in (-.5, .5): m.box((x, 1.08, 1.06), (.56, .50, .18), "Fabric", cb if burnt else (.24, .22, .17), bev=.03, lod=(0, 1)); m.box((x, .88, 1.38), (.56, .12, .56), "Fabric", cb if burnt else (.24, .22, .17), bev=.03, lod=(0, 1))
    m.tube([(-.5 + .2 * cos(tau * i / 14), 1.50 + .08 * sin(tau * i / 14), 1.50 + .17 * sin(tau * i / 14)) for i in range(14)], .015, "Plain", "black", 6, (0, 1), close=True)
    # kasa
    m.box((0, -1.55, .96), (2.3, 3.9, .08), "WoodPlank" if not burnt else paint, "ash" if not burnt else cb, lod=(0, 3), along=1); [m.box((0, -.0 - 1.0 * i, .87), (2.2, .08, .10), paint, cb, lod=(0, 1)) for i in range(4)]
    for q in (-1, 1):
        for z in (1.12, 1.34, 1.56): m.box((q * 1.13, -1.55, z), (.045, 3.9, .17), "WoodPlank" if not burnt else paint, OLIVE if not burnt else c, lod=(0, 2), along=1)
        m.box((q * 1.13, -1.55, 1.32), (.045, 3.9, .64), paint, c, lod=(3, 3))
        for i in range(4): m.box((q * 1.165, .25 - 1.2 * i, 1.30), (.05, .09, .74), paint, c, lod=(0, 1))
        m.box((q * 1.0, -1.66, .99 - .05), (.36, 2.45, .03), paint, cb, lod=(0, 2)); m.box((q * 1.0, -3.0, .62), (.40, .02, .5), "Plain", "black", lod=(0, 1)); m.lathe((q * .9, -3.53, .96), [(0, 0), (.05, 0), (.05, .02), (0, .03)][::-1], "Plain", "red", 10, (0, 1), "Y")
    m.box((0, .36, 1.34), (2.26, .05, .70), paint, c, lod=(0, 3)); m.box((0, -3.48, 1.30 if not broken else 1.30), (2.26, .05, .62), paint, c, lod=(0, 3)); m.box((0, -3.55, .78), (2.1, .08, .16), paint, cb, lod=(0, 2))
    if not burnt:       # tente
        pro = [(-1.14, 1.60), (-1.12, 2.30), (-.95, 2.62), (-.5, 2.78), (0, 2.82), (.5, 2.78), (.95, 2.62), (1.12, 2.30), (1.14, 1.60)]; t = (.36, .36, .24); st = [.36 - .548 * i for i in range(8)]
        for l in (0, 1, 2):
            P, Y = (pro, st) if l == 0 else (pro[::2], st[::7])
            sag = lambda i, z: -.035 * (i % 2) * (z > 2.2) if l == 0 else 0
            for i in range(len(Y) - 1):
                for a, b in zip(P, P[1:]): f = [(a[0], Y[i], a[1] + sag(i, a[1])), (b[0], Y[i], b[1] + sag(i, b[1])), (b[0], Y[i + 1], b[1] + sag(i + 1, b[1])), (a[0], Y[i + 1], a[1] + sag(i + 1, a[1]))]; m.face(f[::-1], "Fabric", t, smooth=True, lod=(l, l if l < 2 else 3)); m.face([(x * .985, y, z - .02) for x, y, z in f], "Fabric", tuple(v * .5 for v in t), smooth=True, lod=(l, l if l < 2 else 3))
        m.face([(x, .355, z) for x, z in pro], "Fabric", tuple(v * .8 for v in t), lod=(0, 3)); m.face([(x, .345, z) for x, z in pro[::-1]], "Fabric", tuple(v * .5 for v in t), lod=(0, 3))
        for i in range(5): y = .30 - .93 * i; m.tube([(x * .97, y, z - .03) for x, z in pro], .018, "MetalPainted", "dark", 5, (0, 1))
        for q in (-1, 1): at(m, (q * .75, -1.5, 1.0), 90, lambda m: m.box((0, 0, .38), (3.4, .34, .04), "WoodPlank", "ash", lod=(0, 1)))
        m.lathe((.0, .50, 1.2), [(0, 0), (R * .55, 0), (R, .04), (R, .22), (R * .55, .26), (0, .26)], "Plain", (.1, .1, .105), 18, (0, 2), "Y") if not broken else None; at(m, (.35, -.5, 1.0), 8, crate, (.9, .6, .5), OLIVE); at(m, (-.2, -2.3, 1.0), -14, ammobox)
    else:
        for i in range(4): y = .1 - 1.1 * i; m.tube([(-1.12, y, 1.6), (-1.1, y + .1 * i, 2.3), (-.5, y, 2.72 - .1 * i), (.5, y - .08 * i, 2.74), (1.1, y, 2.3 - .2 * i), (1.12, y, 1.6)], .02, "MetalRust", c, 5, (0, 2))
    m.block((0, 2.45, .95), (2.2, 2.2, .9)); m.block((0, 1.29, 1.5), (2.2, 1.1, 1.7)); m.block((0, -1.55, .98), (2.35, 4.0, .9 if burnt else 1.0))
    if not burnt: m.block((0, -1.55, 2.2), (2.3, 4.0, 1.25))
    m.M = old
    if broken: at(m, (.55, 2.35), 0, jack, .36)


def jack(m, h=.30): m.box((0, 0, .03), (.24, .24, .06), "MetalPainted", "red", bev=.008, lod=(0, 2)); m.lathe((0, 0, .05), [(.075, 0), (.075, h * .55), (.05, h * .58)], "MetalPainted", "red", 12, (0, 2)); m.tube([(0, 0, h * .6), (0, 0, h + .05)], .032, "MetalPainted", "steel", 10, (0, 1)); m.lathe((0, 0, h + .05), [(.05, 0), (.06, .03), (0, .03)], "MetalPainted", "steel", 10, (0, 1)); m.tube([(.07, 0, .12), (.62, .10, .22)], .014, "MetalPainted", "steel", 6, (0, 1))
def looseWheel(m): m.M = m.M @ Matrix.Translation(V((0, 0, .145))) @ Matrix.Rotation(-pi / 2, 4, "Y"); wheel(m, .53, .28); m.M = Matrix(); m.block((0, 0, .14), (.9, .9, .28))
def leanWheel(m): m.M = m.M @ Matrix.Translation(V((0, 0, .52))) @ Matrix.Rotation(.16, 4, "Y"); wheel(m, .53, .28); m.M = Matrix(); m.block((0, 0, .5), (.35, .95, 1.0))


def toolbox(m):
    for q, tilt in ((-1, .0), (1, .0)): m.box((0, 0, .09), (.52, .24, .18), "MetalPainted", "red", bev=.01, lod=(0, 2), skip="+z") if q < 0 else None
    m.box((0, 0, .11), (.49, .21, .13), "MetalPainted", "dark", lod=(0, 1)); m.box((0, -.20, .25), (.50, .16, .03), "MetalPainted", "red", rot=(.3, 0, 0), bev=.006, lod=(0, 1)); m.box((0, .20, .25), (.50, .16, .03), "MetalPainted", "red", rot=(-.3, 0, 0), bev=.006, lod=(0, 1))
    for i in range(7): m.tube([(-.2 + .065 * i, -.07, .19), (-.18 + .065 * i, .08, .20)], .010, "MetalPainted", "steel" if i % 3 else "yellow", 5, (0, 0))
    for x, y, a, L in ((.42, .05, .7, .30), (.48, -.16, -.4, .24), (-.44, .12, 1.9, .26), (.05, .42, .2, .34)): c, s = cos(a), sin(a); m.box((x, y, .012), (L, .026, .014), "MetalPainted", "steel", rot=(0, 0, a), lod=(0, 1)); [m.lathe((x + q * c * L / 2, y + q * s * L / 2, .004), [(.022, 0), (.030, .004), (.030, .016), (.018, .016)], "MetalPainted", "steel", 8, (0, 0)) for q in (-1, 1)]
    m.box((.1, -.46, .012), (.55, .40, .006), "Fabric", (.35, .30, .24), rot=(0, 0, .15), lod=(0, 1)); m.block((0, 0, .09), (.52, .30, .18))


def triangle(m):
    P = [(.24 * cos(radians(90 + 120 * i)), 0, .17 + .24 * sin(radians(90 + 120 * i))) for i in range(3)]
    for a, b in zip(P, P[1:] + P[:1]): d = V(b) - V(a); m.box((V(a) + V(b)) / 2, (d.length + .05, .014, .05), "Plain", (1, .16, .08), rot=(0, -atan2(d.z, d.x), 0), lod=(0, 3))
    for q in (-1, 1): m.tube([(0, 0, .06), (q * .12, .14 * q, .0)], .006, "MetalPainted", "dark", 4, (0, 1))
    thin(m)


def jerrycan(m): m.box((0, 0, .22), (.17, .34, .44), "MetalPainted", OLIVE, bev=.03, lod=(0, 3)); [m.box((q * .087, 0, .22), (.006, .22, .03), "MetalPainted", DRAB, rot=(a, 0, 0), lod=(0, 0)) for q in (-1, 1) for a in (.75, -.75)]; [m.tube([(x, -.06, .44), (x, -.05, .485), (x, .07, .485), (x, .08, .44)], .010, "MetalPainted", OLIVE, 5, (0, 1)) for x in (-.04, 0, .04)]; m.lathe((0, .13, .44), [(.032, 0), (.032, .03), (.036, .03), (.036, .05), (0, .05)], "MetalPainted", "dark", 8, (0, 1)); m.block((0, 0, .22), (.18, .34, .45))


def wrench(m): m.box((0, .13, 0), (.022, .30, .012), "MetalPainted", "steel", lod=(0, 2)); [m.lathe((0, y, -.008), [(.014, 0), (.026, .002), (.026, .014), (.014, .016)], "MetalPainted", "steel", 9, (0, 1)) for y in (-.02, .28)]; thin(m)      # elde, +Y boyunca
def binocular(m):      # göz önünde, +Y'ye bakar
    for q in (-1, 1): m.lathe((q * .036, -.05, 0), [(0, 0), (.019, .0), (.020, .035), (.026, .06), (.029, .135), (.024, .14), (0, .132)], "MetalPainted", "black", 12, (0, 2), "Y")
    m.box((0, .02, .004), (.05, .05, .02), "MetalPainted", "black", bev=.004, lod=(0, 1)); thin(m)


def skid(m):       # iki çekişli fren izi, zemine .5 cm
    for x0, s in ((-.95, 1), (.95, 2)):
        for k in range(18):
            f = lambda t: (x0 + .9 * (t / 18) ** 2, -5 + 10 * t / 18); (a, b), (c, d) = f(k), f(k + 1); w = .11
            if (k * 7 + s) % 11 == 3: continue
            g = .05 + .06 * abs(nz(k, s)); m.face([(a - w, b, .012), (a + w, b, .012), (c + w, d, .012), (c - w, d, .012)], "Asphalt", (g, g, g), lod=(0, 2))
    thin(m)


def oil(m):
    P = [(.55 * (1 + .35 * nz(i * .8, 3)) * cos(tau * i / 22), .42 * (1 + .35 * nz(i * .9, 1)) * sin(tau * i / 22), .013) for i in range(22)]; m.face(P, "Plain", (.03, .03, .035), lod=(0, 2)); m.face([(x * .25 + .8, y * .25 - .25, .013) for x, y, _ in P], "Plain", (.03, .03, .035), lod=(0, 1)); thin(m)


def debris(m):      # yola saçılan parçalar
    r = random.Random(31)
    for i in range(34):
        x, y = r.gauss(0, 1.1), r.gauss(0, 1.3); s = r.uniform(.03, .16)
        if i % 3 == 0: m.face([(x, y, .014), (x + s, y + .02, .016), (x + s * .5, y + s * .8, .022)], "Plain", (.55, .62, .64), lod=(0, 1))
        else: m.box((x, y, s * .15), (s * 1.6, s, s * .3), "MetalPainted", OLIVE if i % 2 else "dark", rot=(r.uniform(-.3, .3), r.uniform(-.3, .3), r.uniform(0, 3)), lod=(0, 1))
    m.box((.9, .6, .07), (1.3, .10, .14), "MetalPainted", OLIVE, rot=(.1, .06, .5), bev=.01, lod=(0, 2)); m.lathe((-.8, -.5, .0), [(.15, .0), (.16, .03), (.09, .05), (0, .05)], "MetalPainted", "steel", 14, (0, 1)); thin(m)


def railpost(m): m.box((0, -.05, .36), (.10, .07, .86), "MetalPainted", "grey", lod=(0, 3), along=2); m.box((0, 0, .62), (.14, .06, .20), "MetalPainted", "steel", lod=(0, 1)); m.box((0, .105, .62), (.05, .008, .09), "Plain", "orange", lod=(0, 1)); m.block((0, 0, .4), (.1, .15, .8))
def railbroken(m):      # içinden geçilmiş bariyer, 6 m; x boyunca, +Y'ye bükülmüş
    for x, lean in ((-3, 0), (-1, .5), (1, .95), (3, 0)): m.box((x, -.05 + lean * .5, .38 - lean * .14), (.10, .07, .86), "MetalPainted", "grey", rot=(-lean, 0, 0), lod=(0, 2), along=2)
    pro = [(.02, .46), (.10, .52), (.05, .62), (.10, .72), (.02, .78)]
    for q, P in ((-1, [(-3, 0, 0), (-2, .05, .0), (-1.2, .42, -.06), (-.55, 1.15, -.16), (-.35, 1.9, -.30)]), (1, [(3, 0, 0), (2.1, .03, 0), (1.2, .5, -.10), (.6, .95, -.22), (.5, 1.5, -.38)])):
        for a, b in zip(P, P[1:]):
            d = (V(b) - V(a)); s = V((d.y, -d.x, 0)).normalized() * (-1 if q < 0 else 1); s = -s if s.y < 0 and abs(d.x) > abs(d.y) else s; s = s if q > 0 or True else s
            for (o0, z0), (o1, z1) in zip(pro, pro[1:]):
                f = [V(a) + s * o0 + V((0, 0, z0)), V(b) + s * o0 + V((0, 0, z0)), V(b) + s * o1 + V((0, 0, z1)), V(a) + s * o1 + V((0, 0, z1))]; m.face(f, "MetalPainted", "grey", lod=(0, 3)); m.face(f[::-1], "MetalPainted", "steel", lod=(0, 3))
    for x in (-2.4, 2.4): m.block((x, .05, .4), (1.4, .2, .8))


def brokenwall(m, L, top, holes=(), th=.34, mat="Brick", inn="PlasterWorn", tint="white", base=-.4, n=None, r=None):
    """x boyunca yıkık duvar; top(x) yükseklik, holes (x0,x1,z0,z1). Dış yüz +Y"""
    n = n or round(L / .28); r = r or random.Random(4); X = [-L / 2 + L * i / n for i in range(n + 1)]; course = .15; H = [max(.15, round((top((a + b) / 2) + r.uniform(-.10, .10)) / course) * course) for a, b in zip(X, X[1:])]
    def spans(i):
        c = (X[i] + X[i + 1]) / 2; S = [(base, H[i])]
        for x0, x1, z0, z1 in holes:
            if x0 < c < x1: S = [p for a, b in S for p in ((a, min(b, z0)), (max(a, z1), b)) if p[1] - p[0] > .02]
        return S
    S = [spans(i) for i in range(n)]
    def face(P, k, t, **o): m.face(P, k, t, **o); m.solid.append([m.M @ V(p) for p in P])
    for i in range(n):
        x0, x1 = X[i], X[i + 1]
        for a, b in S[i]:
            face([(x1, th / 2, a), (x0, th / 2, a), (x0, th / 2, b), (x1, th / 2, b)], mat, tint); pb = max(a, b - .25 - .2 * abs(nz(x0 * 2, 1))); inner = [(a, pb, inn), (pb, b, mat)] if b == H[i] and pb > a else [(a, b, inn)]
            for u, v, k in inner: face([(x0, -th / 2, u), (x1, -th / 2, u), (x1, -th / 2, v), (x0, -th / 2, v)], k, "cream" if k == inn else tint)
            face([(x0, -th / 2, b), (x1, -th / 2, b), (x1, th / 2, b), (x0, th / 2, b)], mat, (.8, .75, .7)); 
            if a > base: face([(x0, th / 2, a), (x1, th / 2, a), (x1, -th / 2, a), (x0, -th / 2, a)], mat, "grey")
        for q, j in ((-1, i - 1), (1, i + 1)):      # komşusundan açıkta kalan yanlar
            other = S[j] if 0 <= j < n else []; x = x0 if q < 0 else x1
            for a, b in S[i]:
                free = [(a, b)]
                for u, v in other: free = [p for s, t in free for p in ((s, min(t, u)), (max(s, v), t)) if p[1] - p[0] > .02]
                for s, t in free: f = [(x, -th / 2, s), (x, th / 2, s), (x, th / 2, t), (x, -th / 2, t)]; face(f if q > 0 else f[::-1], mat, (.85, .8, .76))
    for x0, x1, z0, z1 in holes:
        if z1 < top((x0 + x1) / 2) - .1: m.box(((x0 + x1) / 2, 0, z1 + .06), (x1 - x0 + .4, th + .05, .14), "Concrete", "grey", bev=.01, lod=(0, 2))
        if z0 > .2: m.box(((x0 + x1) / 2, .03, z0 - .02), (x1 - x0 + .1, th + .12, .07), "Concrete", "grey", bev=.01, lod=(0, 1))


def rubble(m, R=1.4, h=.5, seed=6, n=60, c=(0, 0)):
    r = random.Random(seed); K = 14
    for l, (a, b) in enumerate(((K, 5), (9, 3), (6, 2))):
        q = lambda i, j: (c[0] + R * (1 - j / b) * (1 + .22 * nz(i * .9, 2, seed)) * cos(tau * i / a), c[1] + R * (1 - j / b) * (1 + .22 * nz(i * .9, 2, seed)) * sin(tau * i / a), h * sin(j / b * pi / 2) * (.85 + .3 * nz(i, j, seed)) - (.06 if j == 0 else 0))
        for i in range(a):
            ii = (i + 1) % a
            for j in range(b): f = [q(i, j), q(ii, j), q(ii, j + 1), q(i, j + 1)]; f = f[:3] if j == b - 1 else f; f = [*f[:2], (c[0], c[1], h)] if j == b - 1 else f; m.face(f, "Gravel", (.86, .74, .66), lod=(l, l if l < 2 else 3)); (m.solid.append([m.M @ V(p) for p in f]) if l == 1 else None)
    for i in range(n): a, d = r.uniform(0, tau), R * r.uniform(0, 1.15); z = h * max(0, 1 - (d / R) ** 1.4); s = r.uniform(.6, 1.2); k = i % 7; m.box((c[0] + d * cos(a), c[1] + d * sin(a), z + .03), (.24 * s, .12 * s, .09 * s) if k else (.55 * s, .36 * s, .12), "Brick" if k else "Concrete", (1, .9, .85) if k else "grey", rot=(r.uniform(-.6, .6), r.uniform(-.6, .6), r.uniform(0, 3.1)), lod=(0, 0 if i % 2 else 1))


def ruinA(m): brokenwall(m, 7, lambda x: 3.1 + .9 * nz(x * .9, 1) - max(0, x - 1.6) * .75, [(-2.3, -1.2, 1.0, 2.2), (.2, 1.3, .0, 2.15)]); rubble(m, 1.5, .55, 6, 46, (2.7, -.9))
def ruinB(m):        # köşe: iki duvar
    brokenwall(m, 5, lambda x: 2.9 - .55 * (x + 2.5) * .5 + .4 * nz(x * 1.3, 2), [(-.9, .3, .95, 2.05)]); old = m.M; m.M = old @ Matrix.Translation(V((-2.33, -2.5, 0))) @ Matrix.Rotation(pi / 2, 4, "Z"); brokenwall(m, 4.66, lambda x: 2.1 + .42 * x + .4 * nz(x * 1.1, 5), [(-1.2, -.2, 1.0, 1.9)]); m.M = old; rubble(m, 1.7, .7, 8, 56, (-.9, -1.3))
def ruinC(m): brokenwall(m, 4, lambda x: .95 + .5 * nz(x * 1.4, 3)); rubble(m, 1.0, .35, 9, 26, (.8, .7))
def rubblepile(m): rubble(m, 1.8, .85, 11, 90)


def tent(m):        # çadır 4.2 x 6.4, ağzı +Y
    t = (.40, .40, .27); W, L, h, e = 2.1, 3.2, 2.55, 1.35; pro = [(-W - .05, 0), (-W, e), (0, h), (W, e), (W + .05, 0)]
    for l, n in enumerate((8, 4, 1)):
        for i in range(n):
            ya, yb = -L + 2 * L * i / n, -L + 2 * L * (i + 1) / n; s = lambda y, z: z - (.07 * sin(pi * ((y + L) / (2 * L) * 4 % 1)) if l == 0 and z > 1 else 0)
            for a, b in zip(pro, pro[1:]): f = [(a[0], ya, s(ya, a[1])), (b[0], ya, s(ya, b[1])), (b[0], yb, s(yb, b[1])), (a[0], yb, s(yb, a[1]))]; m.face(f, "Fabric", t, smooth=True, lod=(l, l if l < 2 else 3)); m.face([(x * .985, y, z - .02) for x, y, z in f[::-1]], "Fabric", tuple(c * .6 for c in t), smooth=True, lod=(l, l if l < 2 else 3))
    f = [(x, -L, z) for x, z in pro]; m.face(f[::-1], "Fabric", t); m.face([(x, y + .02, z) for x, y, z in f], "Fabric", tuple(c * .6 for c in t))
    for q in (-1, 1): f = [(q * .55, L, 0), (q * (W + .05), L, 0), (q * W, L, e), (0, L, h)]; m.face(f if q < 0 else f[::-1], "Fabric", t); m.face([(x, y - .02, z) for x, y, z in (f[::-1] if q < 0 else f)], "Fabric", tuple(c * .6 for c in t)); m.solid.append([V(p) for p in f]); m.block((q * W, 0, .68), (.10, 2 * L, 1.36)); m.solid.append([V(p) for p in ((q * W, -L, e), (q * W, L, e), (0, L, h), (0, -L, h))]); [m.tube([(q * W, y, e), (q * 3.1, y * 1.08, 0)], .009, "Fabric", KHAKI, 4, (0, 1)) for y in (-L, -1, 1, L)]
    m.block((0, -L, 1.2), (2 * W, .08, 2.4)); [m.tube([(0, y, 0), (0, y, h)], .035, "WoodBeam", "ash", 7, (0, 1)) for y in (-L + .1, L - .1)]
    for q, y in ((-1, -1.9), (-1, .6), (1, -1.9)):       # portatif yataklar
        def cot(m): m.pillow((0, 0, .44), (.75, 1.95, .10), "Fabric", DRAB, .1, 7, lod=(0, 1)); m.pillow((0, .80, .52), (.5, .30, .12), "Fabric", KHAKI, .5, 6, lod=(0, 1)); [m.tube([(x, y2, 0), (-x, y2, .42)], .016, "WoodBeam", "oak", 5, (0, 1)) for x in (-.34, .34) for y2 in (-.8, 0, .8)]
        at(m, (q * 1.45, y), 0, cot, size=(.75, 1.95, .5))
    at(m, (1.4, .9), 90, crate); m.lathe((0, 0, h - .55), [(0, 0), (.07, .02), (.07, .16), (.02, .20)], "Plain", (1, .86, .55), 9, (0, 1)); m.tube([(0, 0, h - .35), (0, 0, h)], .005, "Plain", "black", 3, (0, 0))


def dugout(m):      # siper üstü sığınak çatısı: kütük + toprak, 3.2 (x) x 3.6 (y); siper x boyunca altından geçer
    for i in range(12): m.tube([(-1.65 + .30 * i, -1.9, .46), (-1.65 + .30 * i, 1.9, .46)], .15, "Bark", (.8, .72, .64), 8, (0, 2))
    m.box((0, 0, .74), (3.7, 3.5, .30), "Soil", (.95, .88, .78), bev=.12, lod=(0, 2)); bags(m, [(-1.8, -1.5), (-1.8, 1.5)], 2, random.Random(4), wide=1, z=.55, block=False); bags(m, [(1.8, -1.5), (1.8, 1.5)], 2, random.Random(8), wide=1, z=.55, block=False); m.box((0, 0, .6), (3.6, 3.7, .6), "Soil", (.95, .88, .78), lod=(3, 3)); m.block((0, 0, .6), (3.6, 3.7, .58))


def maptable(m):    # harita masası, telsiz ve fener
    m.box((0, 0, .76), (1.7, .95, .05), "WoodPlank", "ash", bev=.008, lod=(0, 2), along=0); [m.tube([(x, -.38, 0), (x, .38, .74)], .025, "WoodBeam", "ash", 6, (0, 2)) for x in (-.7, .7)]; [m.tube([(x, .38, 0), (x, -.38, .74)], .025, "WoodBeam", "ash", 6, (0, 2)) for x in (-.7, .7)]; m.box((-.1, .02, .79), (1.0, .70, .004), "Paint", (.86, .80, .62), rot=(0, 0, .05), lod=(0, 2))
    for i in range(6): a, b = V((-.5 + .17 * i, -.22 + .07 * (i % 3), .795)), V((-.42 + .15 * i, .28 - .05 * (i % 2), .795)); m.tube([a, (a + b) / 2 + V((.06, 0, 0)), b], .004, "Plain", ("red", "navy", "green")[i % 3], 3, (0, 0), flat=True)
    m.box((.62, .12, .93), (.34, .28, .28), "MetalPainted", OLIVE, bev=.015, lod=(0, 2)); [m.lathe((.52 + .09 * i, -.025, .97), [(0, -.015), (.02, -.012), (.02, 0)], "Plain", "black", 8, (0, 0), "Y") for i in range(3)]; m.tube([(.74, .2, 1.06), (.78, .22, 2.0)], .005, "Plain", "black", 4, (0, 1)); m.tube([(.62, -.05, .80), (.45, -.20, .80), (.32, -.28, .81)], .008, "Plain", "black", 4, (0, 0)); m.box((.30, -.30, .81), (.16, .05, .04), "Plain", "black", bev=.01, lod=(0, 0)); m.lathe((-.70, .28, .785), [(.06, 0), (.06, .02), (.04, .03), (.05, .06), (.05, .15), (.03, .19), (0, .20)], "Plain", (1, .84, .5), 10, (0, 1)); m.block((0, 0, .4), (1.7, .95, .82))


def howitzer(m):        # çekili top; namlu +Y
    k = "MetalPainted"; old = m.M
    for q in (-1, 1):
        m.M = old @ Matrix.Translation(V((q * .98, 0, .58))) @ Matrix.Rotation(0 if q > 0 else pi, 4, "Z"); wheel(m, .58, .24); m.M = old; m.tube([(q * .28, -.1, .62), (q * 1.05, -2.9, .16)], [.10, .075], k, OLIVE, 8, (0, 3)); m.box((q * 1.08, -2.98, .14), (.34, .10, .50), k, OLIVE, rot=(.3, 0, 0), lod=(0, 2)); p = [(q * .22, .36, .55), (q * 1.02, .30, .55), (q * .98, .22, 1.50), (q * .22, .27, 1.62)]; p = p if q < 0 else p[::-1]; m.face(p, k, OLIVE); m.face([(x, y - .02, z) for x, y, z in p[::-1]], k, tuple(c * .7 for c in OLIVE)); m.block((q * .65, .29, 1.05), (.85, .1, 1.1)); m.block((q * .68, -1.5, .4), (.3, 2.8, .4), q * -.27 + 0)
    m.box((0, 0, .66), (1.6, .26, .22), k, OLIVE, bev=.02, lod=(0, 2)); a, b = V((0, -.55, 1.0)), V((0, 3.05, 1.55)); d = (b - a).normalized(); m.tube([a, a + d * .5, a + d * .52, b], [.15, .15, .085, .068], k, OLIVE, 14, (0, 3)); m.tube([b - d * .02, b + d * .32], .11, k, "dark", 12, (0, 2)); m.tube([a + V((0, .25, .20)), a + d * 1.9 + V((0, 0, .20))], .065, k, OLIVE, 10, (0, 2)); m.tube([a + V((0, .25, -.18)), a + d * 1.5 + V((0, 0, -.18))], .07, k, OLIVE, 10, (0, 2)); m.box(a - d * .06, (.30, .30, .34), k, "dark", rot=(.15, 0, 0), bev=.02, lod=(0, 2)); m.lathe((-.42, -.15, 1.0), [(.11, 0), (.12, .015), (.11, .03)], k, "dark", 14, (0, 1), "X"); m.box((-.32, -.05, 1.30), (.10, .16, .16), k, "dark", bev=.01, lod=(0, 1)); m.block((0, .9, 1.2), (.35, 3.2, .7))


def tank(m):        # yanmış tank, 6.6 m; burun +Y
    k, c, d = "MetalRust", (.52, .36, .26), (.16, .13, .12); old = m.M; prof = [(-3.1, .75), (-3.2, 1.05), (-3.0, 1.42), (1.9, 1.42), (3.15, .98), (2.7, .48), (-2.8, .48)]
    for a, b in zip(prof, prof[1:] + prof[:1]): f = [(1.05, a[0], a[1]), (1.05, b[0], b[1]), (-1.05, b[0], b[1]), (-1.05, a[0], a[1])]; m.face(f, k, c)
    for q in (-1, 1): f = [(q * 1.05, y, z) for y, z in prof]; m.face(f[::-1] if q > 0 else f, k, c)
    for q in (-1, 1):
        T = [(-2.75, .05), (2.1, .05), (2.75, .42), (2.95, .72), (2.7, .98), (2.3, 1.05), (-2.6, 1.05), (-3.05, .85), (-3.1, .55)]; x0, x1 = q * 1.12, q * 1.58
        if q > 0: T = T[1:]       # sağ palet kopuk
        for i, (a, b) in enumerate(zip(T, T[1:] + (T[:1] if q < 0 else []))):
            f = [(max(x0, x1), *a), (max(x0, x1), *b), (min(x0, x1), *b), (min(x0, x1), *a)]; m.face(f[::-1], k, d, lod=(0, 3)); m.face(f, k, d, lod=(0, 3)); L = hypot(b[0] - a[0], b[1] - a[1]); n = max(1, round(L / .16)); an = atan2(b[1] - a[1], b[0] - a[0])
            for j in range(n): t = (j + .5) / n; m.box(((x0 + x1) / 2, a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), (.48, .11, .05), k, (.22, .17, .14), rot=(an, 0, 0), lod=(0, 0))
        for i in range(6): m.lathe((q * 1.35 - .16, -2.15 + .84 * i, .42), [(0, 0), (.30, 0), (.34, .04), (.34, .28), (.30, .32), (.10, .30), (0, .34)], k, c, 16, (0, 2), "X")
        m.lathe((q * 1.35 - .14, 2.6, .70), [(0, 0), (.26, 0), (.26, .28), (0, .30)], k, c, 14, (0, 2), "X"); m.lathe((q * 1.35 - .14, -2.75, .72), [(0, 0), (.28, 0), (.28, .28), (0, .30)], k, c, 14, (0, 2), "X"); m.box((q * 1.36, -.3, 1.16), (.62, 5.2, .04), k, c, rot=(0, q * .05, 0), lod=(0, 2)); m.block((q * 1.34, 0, .55), (.5, 6.0, 1.1))
    m.tube([(1.35, 2.2, .06), (1.5, 3.2, .05), (1.9, 4.0, .05)], .03, k, d, 4, (0, 0)); [m.box((1.38 + .05 * i ** 1.3, 2.3 + .16 * i, .05), (.48, .12, .05), k, (.22, .17, .14), rot=(0, 0, -.05 * i), lod=(0, 1)) for i in range(11)]
    m.M = old @ Matrix.Translation(V((.05, -.1, 1.42))) @ Matrix.Rotation(-.55, 4, "Z") @ Matrix.Rotation(.05, 4, "Y")       # taret yana dönmüş
    P = [(1.15 * cos(radians(a)) * (1.0 if abs(a - 90) > 40 else .9), 1.25 * sin(radians(a))) for a in range(0, 360, 30)]; n = len(P)
    for i in range(n): a, b = P[i], P[(i + 1) % n]; m.face([(*a, 0), (*b, 0), (b[0] * .72, b[1] * .72 - .05, .68), (a[0] * .72, a[1] * .72 - .05, .68)], k, c)
    m.face([(x * .72, y * .72 - .05, .68) for x, y in P], k, c); m.lathe((-.35, -.30, .66), [(.30, 0), (.30, .12), (.26, .12), (.26, .02), (0, .02)], k, d, 16, (0, 2)); m.box((-.35, -.66, .92), (.54, .05, .54), k, c, rot=(.25, 0, 0), lod=(0, 2)); m.box((0, 1.15, .34), (.70, .35, .44), k, c, bev=.05, lod=(0, 2)); m.tube([(0, 1.2, .34), (0, 2.6, .24), (0, 4.3, .02)], [.10, .085, .075], k, c, 12, (0, 3)); m.tube([(0, 4.25, .02), (0, 4.55, -.02)], .11, k, d, 12, (0, 2)); m.block((0, 0, .34), (2.0, 2.2, .7)); m.block((0, 2.8, .2), (.22, 3.4, .24)); m.M = old
    m.block((0, -.1, .95), (2.1, 6.0, .95))


def crater(m): # patlama çukurunun kenarına saçılan toprak; zemini KitForm çukuru verir
    r = random.Random(17)
    for i in range(40): a, d = r.uniform(0, tau), r.uniform(.3, 2.6); s = r.uniform(.06, .26); m.pillow((d * cos(a), d * sin(a), s * .2), (s * 1.5, s, s * .8), "Soil", (.72, .66, .58), .4, 3, (r.uniform(-.4, .4), 0, a), (0, 1 if s > .15 else 0))
    thin(m)


def searchlight(m): m.lathe((0, 0, 0), [(.30, 0), (.30, .06), (.06, .10), (.05, .95)], "MetalPainted", OLIVE, 12, (0, 2)); m.tube([(-.32, 0, 1.35), (-.32, 0, 1.05), (0, 0, .95), (.32, 0, 1.05), (.32, 0, 1.35)], .025, "MetalPainted", OLIVE, 6, (0, 2)); m.lathe((0, -.22, 1.35), [(0, 0), (.20, .03), (.30, .18), (.31, .44), (.28, .44)], "MetalPainted", OLIVE, 20, (0, 2), "Y"); m.lathe((0, .20, 1.35), [(.28, 0), (0, .02)], "Plain", (1, .96, .82), 18, (0, 2), "Y"); m.block((0, 0, .8), (.6, .5, 1.6))
def antenna(m):
    m.box((0, 0, .32), (.7, .5, .6), "MetalPainted", OLIVE, bev=.02, lod=(0, 3), solid=True); m.tube([(0, 0, .6), (0, 0, 7.6)], [.045, .02], "MetalPainted", "grey", 8, (0, 3)); [m.tube([(0, 0, 5.4), (2.4 * cos(a), 2.4 * sin(a), 0)], .006, "MetalRust", "steel", 3, (0, 1)) for a in (.5, 2.6, 4.7)]; [m.tube([(-.6 + .1 * i, 0, 6.2 + .3 * i), (.6 - .1 * i, 0, 6.2 + .3 * i)], .012, "MetalPainted", "steel", 5, (0, 2)) for i in range(4)]; m.tube([(.3, .2, .1), (.9, .8, .02), (1.6, .9, .02)], .014, "Plain", "black", 5, (0, 1))


def ladder(m): # siper merdiveni, 2.1 m, +Y'ye yaslanır
    for x in (-.24, .24): m.box((x, .0, .95), (.05, .07, 2.2), "WoodBeam", "ash", rot=(-.28, 0, 0), lod=(0, 2), along=2)
    for i in range(7): z = .08 + .29 * i; m.box((0, -.25 + .28 * z, z), (.50, .04, .05), "WoodBeam", "ash", lod=(0, 1))
    m.solid = [[V(p) for p in ((-.3, -.45, 0), (.3, -.45, 0), (.3, .45, 2.0), (-.3, .45, 2.0))]]


def pylon(m): # elektrik direği; teller 7.75 (±.95) ve 8.35
    m.tube([(0, 0, -.6), (0, 0, 8.25)], [.15, .10], "WoodBeam", "ash", 10, (0, 3), vert=True); m.box((0, 0, 7.55), (.11, 2.2, .13), "WoodBeam", "ash", bev=.01, lod=(0, 3)); [m.tube([(.06, y, 7.5), (.06, 0, 6.95)], .016, "MetalRust", "steel", 5, (0, 1)) for y in (-.7, .7)]
    for y, z in ((-.95, 7.61), (.95, 7.61), (0, 8.22)): m.lathe((0, y, z), [(.02, 0), (.05, .02), (.05, .05), (.03, .07), (.045, .10), (.02, .14), (0, .14)], "Plain", "mint", 9, (0, 1))
    m.block((0, 0, 4), (.28, .28, 8)); m.box((-.13, 0, 1.8), (.01, .22, .30), "Plain", "yellow", lod=(0, 0))


def paling(m): # karsız çit gözü 2.8 m, x boyunca merkezde
    m.tube([(-1.4, 0, -.3), (-1.39, 0, 1.32)], [.075, .062], "Bark", (.72, .62, .52), 8, (0, 3))
    for z, a in ((1.12, .03), (.60, -.025)): m.tube([(-1.46, -.07, z - a), (0, -.07, z + .01), (1.46, -.07, z + a)], [.05, .055, .045], "Bark", (.78, .68, .58), 7, (0, 3))
    m.block((0, 0, .6), (2.8, .12, 1.2))
def palingend(m): m.tube([(0, 0, -.3), (.01, 0, 1.32)], [.075, .062], "Bark", (.72, .62, .52), 8, (0, 3)); m.block((0, 0, .6), (.14, .14, 1.2))


# ------------------------------------------------------------------ yol levhaları
def post(m, h=2.5): m.tube([(0, 0, -.3), (0, 0, h)], .032, "MetalPainted", "grey", 8, (0, 3)); m.block((0, 0, h / 2), (.07, .07, h))
def disc(m, n, R, c, y=.04, rot=0, z=2.15, k=(0, 2)): P = [(R * cos(tau * i / n + rot), y, z + R * sin(tau * i / n + rot)) for i in range(n)]; m.face(P[::-1], "Paint", c, lod=k)
def back(m, n, R, rot=0, z=2.15): P = [(R * cos(tau * i / n + rot), .030, z + R * sin(tau * i / n + rot)) for i in range(n)]; m.face(P, "MetalPainted", "grey")
def words(m, t, s, c="white", z=2.15, y=.052): old = m.M; m.M = old @ Matrix.Rotation(pi, 4, "Z"); text(m, t, (0, -y, z), s, c); m.M = old
def signstop(m): post(m); back(m, 8, .40, pi / 8); disc(m, 8, .40, "white", .034, pi / 8, k=(0, 3)); disc(m, 8, .37, "red", .040, pi / 8); words(m, "DUR", .24)
def signspeed(m): post(m); back(m, 24, .36); disc(m, 24, .36, "red", .034, k=(0, 3)); disc(m, 24, .28, "white", .040); words(m, "50", .32, "black")
def signwarn(m, t="!"): post(m); back(m, 3, .48, pi / 2); disc(m, 3, .48, "red", .034, pi / 2, k=(0, 3)); disc(m, 3, .34, "white", .040, pi / 2); words(m, t, .30, "black", 2.13)
def signtown(m): [m.tube([(x, 0, -.3), (x, 0, 2.3)], .032, "MetalPainted", "grey", 8, (0, 3)) for x in (-.8, .8)]; m.box((0, .03, 2.05), (2.0, .03, .62), "MetalPainted", "grey", lod=(0, 3)); m.box((0, .05, 2.05), (1.94, .006, .56), "Paint", (.06, .18, .42), lod=(0, 2)); words(m, "CEPHE  3 km", .20, "white", 2.05, .056); m.block((0, 0, 1.2), (1.8, .08, 2.4))
def signmine(m): m.tube([(0, 0, -.3), (.03, 0, 1.15)], .025, "WoodBeam", "ash", 6, (0, 2)); m.box((.02, .03, 1.0), (.62, .03, .36), "WoodPlank", "red", rot=(0, .06, 0), lod=(0, 3)); words(m, "MAYIN", .15, "white", 1.0, .049); thin(m)
def bollard(m): m.box((0, 0, .42), (.11, .05, .95), "Plain", "white", bev=.012, lod=(0, 3)); m.box((0, .028, .68), (.09, .006, .16), "Plain", "red", lod=(0, 1)); m.box((0, -.028, .68), (.09, .006, .16), "Plain", "white", lod=(0, 1)); m.box((0, 0, .80), (.112, .052, .06), "Plain", "black", lod=(0, 1)); thin(m)


# ------------------------------------------------------------------ keskinci yuvaları
def mat(m, c=(0, 0, 0)): x, y, z = c; m.box((x, y - .55, z + .015), (.72, 1.9, .03), "Fabric", DRAB, bev=.008, lod=(0, 2)); m.tube([(x - .3, y - 1.55, z + .07), (x + .3, y - 1.55, z + .07)], .06, "Fabric", DRAB, 8, (0, 1))
def nestmat(m): mat(m); bags(m, [(-.45, .62), (.45, .62)], 1, random.Random(2), wide=1, block=False); at(m, (.62, -.25), 70, ammobox); m.block((0, .62, .1), (1.1, .36, .2))


def branch(m, a, b, r, rnd):
    a, b = V(a), V(b); m.tube([a, (a + b) / 2 + V((rnd.uniform(-.06, .06), rnd.uniform(-.06, .06), rnd.uniform(0, .05))), b], [r, r * .8, r * .4], "Bark", (.66, .56, .46), 5, (0, 1))
def ghillie(m, f, n, r, lod=(0, 0), s=.16):
    for _ in range(n):
        p, d = f(); t = (OLIVE, (.24, .30, .15), (.46, .40, .25), (.34, .40, .20), (.52, .46, .28))[r.randrange(5)]; w = V((r.uniform(-1, 1), r.uniform(-1, 1), .2)).normalized() * .035; e = V(p) + V(d).normalized() * s * r.uniform(.6, 1.5) + V((r.uniform(-.06, .06), r.uniform(-.06, .06), 0)); q = [V(p) - w, V(p) + w, e + w * .4, e - w * .4]; m.face(q, "Fabric", t, lod=lod); m.face(q[::-1], "Fabric", t, lod=lod)


def nesthide(m):        # çalı gizleneği: alçak dal çatı, önünde .45 m yarık; yatarak atış
    r = random.Random(21); mat(m, (0, .2, 0)); m.lathe((0, 0, 0), [(1.5, 0), (.9, .015), (0, .015)], "PineLitter", "white", 14, (0, 1))
    z = lambda x, y: .98 * math.sqrt(max(0, 1 - (x / 1.55) ** 2)) * (1 - .22 * max(0, y / 1.3)) - .12 * max(0, -y / 1.6)
    for y in (-1.5, -.9, -.3, .3, .9): P = [(1.5 * cos(pi * i / 10), y, z(1.5 * cos(pi * i / 10), y)) for i in range(11)]; m.tube(P, .022, "Bark", (.6, .5, .42), 5, (0, 2))
    for i in range(-3, 4): x = i * .42; branch(m, (x, -1.6, z(x, -1.6) + .03), (x * 1.05, 1.0, z(x, 1.0) + .03), .024, r)
    for l, (a, b) in enumerate(((14, 10), (7, 5), (4, 3))):
        for i in range(a):
            for j in range(b):
                u = lambda i, j: (lambda x, y: (x, y, z(x, y) + .05 + .04 * nz(x * 5, y * 5)))(1.5 * cos(pi * i / a), -1.7 + 2.7 * j / b); t = (OLIVE, (.25, .30, .16), (.44, .38, .24), (.30, .34, .19))[int((nz(i * 2.1, j * 1.7) + 1) * 2) % 4]; f = [u(i, j), u(i, j + 1), u(i + 1, j + 1), u(i + 1, j)]; k = dict(lod=(l, l if l < 2 else 3)); m.face(f[::-1], "Fabric", t, **k); m.face([(x, y, h - .015) for x, y, h in f], "Fabric", tuple(c * .5 for c in t), **k)
    def on(): a = r.uniform(.05, pi - .05); x = 1.52 * cos(a); y = r.uniform(-1.75, 1.05); return (x, y, z(x, y) + .05), (x * .5, .0, .5)
    ghillie(m, on, 900, r, (0, 0), .22); ghillie(m, on, 260, r, (1, 1), .30); ghillie(m, lambda: ((r.uniform(-1.3, 1.3), 1.05, r.uniform(.42, .85)), (0, .4, -1)), 160, r, (0, 1), .12)
    for i in range(9): x = r.uniform(-1.5, 1.5); branch(m, (x, 1.25, -.02), (x + r.uniform(-.2, .2), 1.2, r.uniform(.12, .22)), .012, r)
    for q in (-1, 1): m.block((q * 1.42, -.3, .32), (.12, 2.6, .64))
    m.block((0, -.3, .99), (1.9, 2.6, .06)); m.block((0, -1.68, .45), (2.6, .08, .9)); at(m, (.75, -.5), 80, ammobox)


def nestnet(m):      # kayalar arasında ağ örtülü yuva; çömelerek atış
    r = random.Random(25); mat(m, (0, .1, 0))
    for i, (x, y, s) in enumerate(((-1.35, .55, .95), (1.30, .50, 1.0), (-1.65, -.9, .8), (1.7, -.85, .78), (-.55, 1.15, .42), (.60, 1.20, .46))): flora.boulder(m, 40 + i, (s, s * .8, s * .85), (4, 3, 2, 1), (x, y, 0), tint=(.9, .88, .84)); m.block((x, y, s * .45), (s * 1.3, s * 1.1, s * .9))
    z = lambda x, y: 1.50 - .22 * (x / 1.7) ** 2 - .12 * (y / 1.4) ** 2 - .10 * sin((x + 1.7) * 2.2) ** 2
    for x, y in ((-1.6, -1.3), (1.6, -1.3), (-1.5, 1.0), (1.5, 1.0)): m.tube([(x, y, 0), (x, y, z(x, y))], .022, "Bark", (.6, .5, .42), 5, (0, 2))
    for l, n in enumerate((12, 6, 3)):
        for i in range(n):
            for j in range(n):
                if l == 0 and r.random() < .10: continue
                u = lambda a, b: (lambda x, y: (x, y, z(x, y)))(-1.8 + 3.6 * a / n, -1.6 + 2.9 * b / n); t = (OLIVE, (.25, .30, .16), (.44, .38, .24), (.30, .34, .19))[r.randrange(4)]; f = [u(i, j), u(i + 1, j), u(i + 1, j + 1), u(i, j + 1)]; k = dict(lod=(l, l if l < 2 else 3)); m.face(f, "Fabric", t, **k); m.face([(x, y, h - .01) for x, y, h in f[::-1]], "Fabric", tuple(c * .55 for c in t), **k)
    def rim(): a = r.random() * 4; s = a % 1; k = int(a); x, y = ((-1.8 + 3.6 * s, 1.3), (-1.8 + 3.6 * s, -1.6), (-1.8, -1.6 + 2.9 * s), (1.8, -1.6 + 2.9 * s))[k]; return (x, y, z(x, y)), (0, 0, -1)
    ghillie(m, rim, 260, r, (0, 1), .20); ghillie(m, lambda: ((lambda x, y: (x, y, z(x, y)))(r.uniform(-1.7, 1.7), r.uniform(-1.5, 1.2)), (0, 0, .6)), 320, r, (0, 0), .10); at(m, (.7, -.7), 30, ammobox)


def rail3(m, a, b, h=1.0):      # korkuluk
    a, b = V(a), V(b); d = b - a; n = max(1, round(d.length / 1.3)); ang = atan2(d.y, d.x); pitch = atan2(d.z, hypot(d.x, d.y))
    for i in range(n + 1): p = a + d * (i / n); m.box(p + V((0, 0, h / 2)), (.08, .08, h), "WoodBeam", "ash", lod=(0, 2), along=2)
    for z in (.5, h): m.box((a + b) / 2 + V((0, 0, z)), (d.length + .08, .05, .11), "WoodBeam", "ash", rot=(0, -pitch, ang), lod=(0, 2), along=0)
def stair(m, a, b, w):      # a'dan b'ye düz merdiven; çarpışması rampa
    a, b = V(a), V(b); d = b - a; f = V((d.x, d.y, 0)).normalized(); s = V((-f.y, f.x, 0)) * (w / 2); n = round(d.z / .25); run = hypot(d.x, d.y); ang = atan2(f.y, f.x)
    for i in range(n): p = a + f * (run * (i + .5) / n) + V((0, 0, d.z * (i + 1) / n - .02)); m.box(p, (run / n + .04, w, .045), "WoodPlank", "ash", rot=(0, 0, ang), lod=(0, 2), along=1)
    for q in (-1, 1): m.box((a + b) / 2 + s * q - V((0, 0, .10)), (d.length, .06, .24), "WoodBeam", "ash", rot=(0, -atan2(d.z, run), ang), lod=(0, 3), along=0)
    m.solid.append([m.M @ p for p in (a - s, b - s, b + s, a + s)][::-1 if False else 1]); m.solid.append([m.M @ p for p in (a - s, a + s, b + s, b - s)])


def nesttower(m, H=6.0, cap=True):       # ahşap gözetleme kulesi: iki kollu merdiven, mazgallı platform
    w = 1.7; mid = H / 2; run = mid / tan(radians(39)); L = [(x * w, y * w) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; top = H + 2.35 if cap else H + 1.0
    for i, (x, y) in enumerate(L):
        m.tube([(x * 1.12, y * 1.12, -.4), (x, y, H), (x, y, top)], [.13, .11, .10], "Bark", (.82, .72, .60), 9, (0, 3)); m.block((x * 1.06, y * 1.06, H / 2), (.26, .26, H)); m.block((x, y, (H + top) / 2), (.2, .2, top - H)); x2, y2 = L[(i + 1) % 4]
        for z0, z1 in ((.3, mid), (mid, H - .2)): k = lambda z: 1.12 - .12 * z / H; m.tube([(x * k(z0), y * k(z0), z0), (x2 * k(z1), y2 * k(z1), z1)], .05, "Bark", (.82, .72, .60), 6, (0, 2)); m.tube([(x2 * k(z0), y2 * k(z0), z0), (x * k(z1), y * k(z1), z1)], .05, "Bark", (.82, .72, .60), 6, (0, 2))
    for i in range(13): m.box((-1.80 + .30 * i, 0, H - .03), (.285, 3.75, .06), "WoodPlank", "ash", lod=(0, 2), along=1)
    m.box((0, 0, H - .03), (3.9, 3.75, .06), "WoodPlank", "ash", lod=(3, 3)); [m.tube([(-1.95, y, H - .16), (1.95, y, H - .16)], .10, "Bark", (.82, .72, .60), 7, (0, 2)) for y in (-1.6, 0, 1.6)]; m.block((0, 0, H - .08), (3.9, 3.75, .16))
    # merdiven doğu yanında: y- -> y+ sonra dönüp y+ -> y-
    xa, xb = w + 1.55, w + .62; y0 = -2.05; y1 = y0 + run; stair(m, (xa, y0, 0), (xa, y1, mid), .88); m.box(((xa + xb) / 2, y1 + .5, mid - .03), (1.9, 1.05, .06), "WoodPlank", "ash", lod=(0, 3), solid=True); stair(m, (xb, y1, mid), (xb, y0, H), .88); m.box((1.68, y0 - .44, H - .03), (2.36, 1.24, .06), "WoodPlank", "ash", lod=(0, 3), solid=True)
    for x, y in ((xa + .42, y1 + .95), (xb - .40, y1 + .95)): m.tube([(x, y, -.3), (x, y, mid + 1.0)], .07, "Bark", (.82, .72, .60), 7, (0, 2))
    for x in (.58, xb + .42): m.tube([(x, y0 - .95, -.3), (x, y0 - .95, H + 1.0)], .08, "Bark", (.82, .72, .60), 7, (0, 2))
    rail3(m, (xa + .46, y0, 0), (xa + .46, y1, mid)); rail3(m, (xa + .46, y1, mid), (xa + .46, y1 + 1.0, mid)); rail3(m, (xa + .46, y1 + 1.0, mid), (xb - .46, y1 + 1.0, mid)); rail3(m, (xb + .46, y1, mid), (xb + .46, y0, H)); rail3(m, (xb + .46, y0, H), (xb + .46, y0 - 1.0, H)); rail3(m, (xb + .46, y0 - 1.0, H), (.55, y0 - 1.0, H)); rail3(m, (.55, y0 - 1.0, H), (.55, -1.9, H))
    m.block((xb + .46, y0 - .5, H + .5), (.06, 1.0, 1.0)); m.block((1.66, y0 - 1.0, H + .5), (2.3, .06, 1.0)); m.block((.55, y0 - .45, H + .5), (.06, 1.1, 1.0))
    for a, b in (((xa + .46, y0, 0), (xa + .46, y1, mid)), ((xb + .46, y1, mid), (xb + .46, y0, H)), ((xb - .46, y1, mid), (xb - .46, y0, H))): m.solid.append([m.M @ V(p) for p in (a, b, (*b[:2], b[2] + 1), (*a[:2], a[2] + 1))]); m.solid.append(m.solid[-1][::-1])
    # parapet: kuzey/batı/güney dolu tahta + torba, merdiven ağzı güneydoğu köşede, 1 m
    for a, b, q in (((-1.9, 1.82), (1.9, 1.82), 0), ((-1.9, -1.82), (.52, -1.82), 0), ((-1.9, -1.82), (-1.9, 1.82), 1), ((1.9, -1.82), (1.9, 1.82), 1)):
        c = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); S = abs(b[0] - a[0]) + abs(b[1] - a[1])
        for k in range(4): m.box((*c, H + .12 + .22 * k), ((.045, S, .20) if q else (S, .045, .20)), "WoodPlank", "ash", lod=(0, 2), along=q)
        m.box((*c, H + .45), ((.045, S, .88) if q else (S, .045, .88)), "WoodPlank", "ash", lod=(3, 3)); m.block((*c, H + .45), ((.08, S, .9) if q else (S, .08, .9)))
    bags(m, [(-1.5, 1.52), (1.5, 1.52)], 4, random.Random(14), wide=1, z=H, skip=lambda p, k: k > 2 and abs(p.x) < .5); 
    if cap:
        for q in (-1, 1): f = [(q * 2.4, -2.4, top - .25), (q * 2.4, 2.4, top - .25), (0, 2.4, top + .75), (0, -2.4, top + .75)]; f = f if q > 0 else f[::-1]; m.face(f, "WoodPlank", (.62, .52, .42)); m.face([(x, y, z - .05) for x, y, z in f[::-1]], "WoodPlank", "walnut"); m.solid.append([m.M @ V(p) for p in f])
        for y in (-w, w): m.tube([(-2.2, y, top - .16), (2.2, y, top - .16)], .07, "Bark", (.82, .72, .60), 7, (0, 2)); m.tube([(0, y, top - .1), (0, y, top + .7)], .06, "Bark", (.82, .72, .60), 7, (0, 1))
    at(m, (-1.35, -1.2, H), 90, crate); at(m, (-1.3, -.2, H), 80, ammobox); mat(m, (.1, .85, H))


def neststand(m): nesttower(m, 3.0, False)       # alçak atış platformu


def nestroof(m):      # düz çatı/üst kat için parapet yuvası
    r = random.Random(33); bags(m, [(-1.35, -.7), (-1.35, .9), (1.35, .9), (1.35, -.7)], 4, r, wide=1, skip=lambda p, k: k > 2 and abs(p.x) < .45 and p.y > .7); mat(m, (0, .25, 0)); at(m, (.85, -.35), 75, ammobox); at(m, (-.9, -.2), 95, ammobox)


def nestrubble(m):        # yıkık ev köşesi: mazgallı duvar, arkada 1.1 m tahta platform ve rampa
    brokenwall(m, 5.2, lambda x: 3.0 + .5 * nz(x * 1.1, 2) - max(0, x - .8) * .5, [(-.95, .35, 1.75, 2.15)]); old = m.M; m.M = old @ Matrix.Translation(V((-2.43, -2.25, 0))) @ Matrix.Rotation(pi / 2, 4, "Z"); brokenwall(m, 4.16, lambda x: 1.5 + .45 * x + .3 * nz(x, 7), [(-.1, .7, 1.7, 2.05)], r=random.Random(9)); m.M = old
    for i in range(8): m.box((-2.0 + .36 * i, -1.1, 1.05), (.34, 1.8, .06), "WoodPlank", "ash", rot=(0, 0, .01 * (i % 3 - 1)), lod=(0, 2), along=1)
    m.block((-.75, -1.1, 1.03), (2.9, 1.8, .1)); [m.box((x, y, .5), (.14, .14, 1.02), "WoodBeam", "ash", lod=(0, 2), along=2) for x in (-2.0, .5) for y in (-.35, -1.9)]; stair(m, (2.05, -1.1, 0), (.68, -1.1, 1.08), .9); rubble(m, 1.5, .6, 15, 50, (1.9, 1.1)); rubble(m, 1.0, .5, 18, 30, (-1.3, 1.0)); mat(m, (-.3, -.75, 1.08)); bags(m, [(-.95, -.28), (.35, -.28)], 2, random.Random(3), wide=1, z=1.08, block=False); at(m, (-1.6, -1.2, 1.08), 20, ammobox); m.box((-1.4, .05, 3.0), (.10, 2.6, .12), "WoodBeam", "walnut", rot=(.5, .1, .2), lod=(0, 2))


def nesttrench(m):      # siper başı atış yeri: kalkan ve torba; siper setinin üstüne konur
    bags(m, [(-1.1, 0), (-.28, 0)], 3, random.Random(6), wide=2); bags(m, [(.28, 0), (1.1, 0)], 3, random.Random(16), wide=2); m.box((-.16, .02, .28), (.26, .03, .56), "MetalRust", "steel", lod=(0, 3)); m.box((.16, .02, .28), (.26, .03, .56), "MetalRust", "steel", lod=(0, 3)); m.box((0, .02, .50), (.10, .03, .12), "MetalRust", "steel", lod=(0, 2)); m.box((0, 0, .66), (1.5, .55, .09), "WoodBeam", "ash", lod=(0, 2)); bags(m, [(-.8, 0), (.8, 0)], 1, random.Random(26), wide=2, z=.70, block=False); m.block((0, 0, .78), (2.2, .6, .30))


# ------------------------------------------------------------------ tamamlayıcılar
def culvert(m):     # dere/nehir kıyısı için taş menfez ağzı
    m.box((0, 0, .35), (3.0, .5, 1.7), "StoneBlock", "ash", lod=(0, 3), solid=True); m.lathe((0, .24, .25), [(.62, 0), (.62, .05), (.50, .05), (.50, -.6), (0, -.6)], "Concrete", "grey", 20, (0, 2), "Y"); [m.box((q * 1.75, .65, .2), (.4, 1.6, 1.2), "StoneBlock", "ash", rot=(0, 0, q * -.35), lod=(0, 3), solid=True) for q in (-1, 1)]; m.box((0, 0, 1.24), (3.2, .62, .10), "Concrete", "white", bev=.02, lod=(0, 2))
def grave(m): m.box((0, 0, .55), (.10, .07, 1.3), "WoodBeam", "ash", lod=(0, 3), along=2); m.box((0, 0, .85), (.62, .06, .10), "WoodBeam", "ash", lod=(0, 3)); m.pillow((0, -.95, .04), (.8, 1.8, .34), "Soil", (.9, .84, .74), .3, 8, lod=(0, 2)); m.lathe((0, .0, 1.16), [(.155, 0), (.15, .06), (.11, .12), (0, .15)], "MetalPainted", OLIVE, 14, (0, 1)); m.block((0, 0, .5), (.3, .2, 1.0))
def flagpole(m): m.lathe((0, 0, 0), [(.32, 0), (.32, .12), (.06, .14), (.045, 7.0), (.07, 7.04), (0, 7.12)], "MetalPainted", "white", 12, (0, 3)); m.block((0, 0, 3.5), (.12, .12, 7))


FRONT = dict(Sandbags=sandbags, BagCorner=bagcorner, Nest=nest, MachineGun=machinegun, Pillbox=pillbox, Wire=wire, Hedgehog=hedgehog, Teeth=teeth, Jersey=jersey, Hesco=hesco, Boom=boom, Booth=booth, CamoNet=camonet, AmmoBox=ammobox, Ammo=ammo, Mortar=mortar, MortarPit=mortarpit,
             Howitzer=howitzer, Tank=tank, CraterRim=crater, Searchlight=searchlight, Antenna=antenna, Ladder=ladder, Tent=tent, Dugout=dugout, MapTable=maptable, RuinA=ruinA, RuinB=ruinB, RuinC=ruinC, Rubble=rubblepile, Grave=grave, FlagPole=flagpole,
             Truck=truck, TruckBroken=lambda m: truck(m, True), TruckBurnt=lambda m: truck(m, burnt=True), WheelFlat=looseWheel, WheelLean=leanWheel, Toolbox=toolbox, Jack=jack, Triangle=triangle, Jerrycan=jerrycan, Wrench=wrench, Binocular=binocular, Skid=skid, Oil=oil, Debris=debris, RailBroken=railbroken,
             RailPost=railpost, Pylon=pylon, Paling=paling, PalingEnd=palingend, SignStop=signstop, SignSpeed=signspeed, SignWarn=signwarn, SignTown=signtown, SignMine=signmine, Bollard=bollard, Culvert=culvert,
             NestMat=nestmat, NestHide=nesthide, NestNet=nestnet, NestTower=nesttower, NestStand=neststand, NestRoof=nestroof, NestRubble=nestrubble, NestTrench=nesttrench)
