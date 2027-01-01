"""Sokak eşyaları, köprü, kule ve yaban hayatı"""
from kit import *
from furnish import crate, barrel, bench, haybale
R = random.Random(9)


def bridge(m):
    """x boyunca 10.44 m'lik taş kemer gözü. Yol üstü z=0; fizik yüzeyi araziden gelir."""
    L, w = 10.44, 3.48; n = 14
    m.quad((-L / 2, -w, .0), (L / 2, -w, .0), (L / 2, w, .0), (-L / 2, w, .0), "Asphalt")
    prof = [(-4.0 + 8 * i / n, -3.9 + 3.1 * math.sqrt(max(0, 1 - (-1 + 2 * i / n) ** 2))) for i in range(n + 1)]
    for l0, l1, st in ((0, 1, 1), (2, 3, 2)):
        P = prof[::st]
        for q in (-1, 1):
            y = q * (w + .16)
            for a, b in zip(P, P[1:]): f = [(a[0], y, a[1]), (b[0], y, b[1]), (b[0], y, .1), (a[0], y, .1)]; m.face(f if q < 0 else f[::-1], "StoneBlock", "ash", lod=(l0, l1))
            for x0, x1 in ((-L / 2, -4), (4, L / 2)): f = [(x0, y, -5.4), (x1, y, -5.4), (x1, y, .1), (x0, y, .1)]; m.face(f if q < 0 else f[::-1], "StoneBlock", "ash", lod=(l0, l1))
        for a, b in zip(P, P[1:]): m.face([(a[0], w + .16, a[1]), (b[0], w + .16, b[1]), (b[0], -w - .16, b[1]), (a[0], -w - .16, a[1])], "StoneBlock", "grey", lod=(l0, l1), ao=.6)
        for x, s in ((-4, 1), (4, -1)): f = [(x, -w - .16, -5.4), (x, w + .16, -5.4), (x, w + .16, -3.9), (x, -w - .16, -3.9)]; m.face(f if s > 0 else f[::-1], "StoneBlock", "grey", lod=(l0, l1), ao=.7)
    for q in (-1, 1):
        for i in range(n * 2):       # kemer taşları
            t = pi * (i + .5) / (n * 2); m.box((-4.1 * cos(t), q * (w + .20), -3.9 + 3.25 * sin(t)), (.46, .12, .42), "StoneBlock", "white", rot=(0, -(pi / 2 - t) * 1.0, 0), bev=.02, lod=(0, 1))
        m.box((0, q * (w + .16), .52), (L, .34, .86), "StoneBlock", "ash", lod=(0, 3)); m.box((0, q * (w + .16), .99), (L, .48, .12), "Concrete", "white", bev=.02, lod=(0, 2)); m.box((0, q * (w + .02), .06), (L, .30, .16), "Concrete", "grey", bev=.012, lod=(0, 1))
        for x in (-L / 2, L / 2):
            m.box((x, q * (w + .16), .62), (.72, .62, 1.30), "StoneBlock", "white", lod=(0, 2)); m.box((x, q * (w + .16), 1.31), (.84, .74, .10), "Concrete", "white", bev=.02, lod=(0, 1))
            m.lathe((x, q * (w + .95), -5.4), [(.95, 0), (.95, 3.2), (.0, 4.2)], "StoneBlock", "white", 10, (0, 2), flat=True)
        for x in (-2.6, 0, 2.6): m.box((x, q * (w + .35), .02), (.16, .2, .10), "Plain", "black", lod=(0, 0))
        m.block((0, q * (w + .16), .55), (L, .36, 1.1))


def tower(m):
    for i in range(4):
        a, b = tau * i / 4 + pi / 4, tau * (i + 1) / 4 + pi / 4; p = lambda a, z: ((2.5 - .09 * z) * cos(a), (2.5 - .09 * z) * sin(a), z)
        m.tube([p(a, 0), p(a, 7)], .11, "MetalPainted", "grey", 8, (0, 3)); m.box((*p(a, .1)[:2], .1), (.7, .7, .3), "Concrete", "grey", lod=(0, 2)); m.block((*p(a, 3)[:2], 3.5), (.24, .24, 7))
        for z0, z1 in ((.4, 3.4), (3.4, 6.7)):
            m.tube([p(a, z0), p(b, z1)], .028, "MetalPainted", "grey", 5, (0, 2)); m.tube([p(b, z0), p(a, z1)], .028, "MetalPainted", "grey", 5, (0, 2)); m.tube([p(a, z1), p(b, z1)], .05, "MetalPainted", "grey", 6, (0, 2))
    m.lathe((0, 0, 7), [(0, -.55), (1.2, -.25), (2.2, .15), (2.25, .2), (2.25, 3.4), (2.42, 3.42), (2.42, 3.5), (.12, 4.7), (0, 4.72)], "MetalPainted", "sage", 28, (0, 3)); m.tube([(0, 0, 6.5), (0, 0, 0)], .16, "MetalPainted", "grey", 10, (0, 2))
    for z in (7.9, 9.2): m.lathe((0, 0, z), [(2.26, 0), (2.29, .03), (2.26, .06)], "MetalRust", "white", 28, (0, 1))
    m.lathe((0, 0, 7.05), [(2.3, 0), (3.0, 0), (3.0, .05), (2.3, .05)], "MetalPainted", "grey", 24, (0, 2)); P = [(2.97 * cos(tau * i / 24), 2.97 * sin(tau * i / 24), 8.05) for i in range(24)]; m.tube(P, .022, "MetalPainted", "yellow", 6, (0, 1), close=True)
    for i in range(24): m.tube([(*P[i][:2], 7.08), P[i]], .012, "MetalPainted", "yellow", 4, (0, 0))
    for x in (-.2, .2): m.tube([(x + 1.2, -2.32, 0), (x + 1.2, -2.32, 10.6)], .022, "MetalPainted", "yellow", 5, (0, 1))
    for i in range(34): m.tube([(1.0, -2.32, .3 + .3 * i), (1.4, -2.32, .3 + .3 * i)], .012, "MetalPainted", "yellow", 4, (0, 0))


def door(m):
    """Menteşe x=0; kanat 1.86 m. Tabanı eşikte (z=0)."""
    w, h = 1.86, 2.36
    for i in range(2):      # çift kanat görünümü, tek menteşe
        x = w / 4 + i * w / 2
        for q in (-1, 1): m.box((x + q * (w / 4 - .055), 0, h / 2), (.10, .055, h), "WoodBeam", "walnut", bev=.006, lod=(0, 1), along=2)
        for z, t in ((.09, .18), (1.02, .14), (h - .06, .12)): m.box((x, 0, z), (w / 2 - .20, .055, t), "WoodBeam", "walnut", bev=.006, lod=(0, 1))
        m.box((x, 0, .56), (w / 2 - .20, .026, .80), "WoodPlank", "oak", lod=(0, 1), along=2)
        for q in (-1, 1): m.box((x, q * .022, .56), (w / 2 - .34, .014, .62), "WoodBeam", "oak", bev=.006, lod=(0, 0), along=2)
        m.box((x, 0, 1.69), (w / 2 - .20, .012, 1.22), "Plain", (.30, .38, .42), lod=(0, 1)); m.box((x, 0, 1.69), (.03, .04, 1.22), "WoodBeam", "walnut", lod=(0, 1), along=2)
        for z in (1.5, 1.9): m.box((x, 0, z), (w / 2 - .20, .04, .03), "WoodBeam", "walnut", lod=(0, 1))
    m.box((w / 2, 0, h / 2), (w, .05, h), "WoodPlank", "walnut", lod=(2, 3), along=2)
    for q in (-1, 1): m.box((w / 2 + .10, q * .034, 1.05), (.05, .012, .24), "MetalPainted", "brass", bev=.004, lod=(0, 1)); m.tube([(w / 2 + .10, q * .03, 1.08), (w / 2 + .10, q * .085, 1.08), (w / 2 + .22, q * .085, 1.07)], .011, "MetalPainted", "brass", 8, (0, 0))
    for z in (.3, 1.2, 2.1): m.tube([(0, .034, z - .06), (0, .034, z + .06)], .012, "MetalPainted", "steel", 6, (0, 0))


def pane(m): m.box((0, 0, 0), (1, .02, 1), "Plain", (.62, .74, .78))      # birim cam, oyunda ölçeklenir


def cloth(m, w, h, tint, folds, depth):
    for l, n in enumerate((24, 14, 7, 3)):
        for i in range(n):
            a, b = i / n, (i + 1) / n; ya, yb = depth * sin(a * folds * tau), depth * sin(b * folds * tau)
            for j in range(3 if l < 2 else 1):
                k = 3 if l < 2 else 1; z0, z1 = h * j / k, h * (j + 1) / k; f = [(a * w, ya, z0), (b * w, yb, z0), (b * w, yb, z1), (a * w, ya, z1)]; m.face(f, "Fabric", tint, [(x + .3 * y, z) for x, y, z in f], True, (l, l))


def flag(m): cloth(m, 1.1, .67, "red", 1.2, .05); m.tube([(0, 0, -.9), (0, 0, .75)], .018, "MetalPainted", "white", 6, (0, 1))


def lampost(m):
    m.lathe((0, 0, 0), [(.17, -.3), (.17, .10), (.13, .16), (.10, .7), (.075, .78), (.055, 1.0), (.045, 4.2), (.06, 4.24), (.05, 4.34), (0, 4.36)], "MetalPainted", "black", 14, (0, 2)); m.tube([(0, 0, 4.2), (0, .25, 4.62), (0, .72, 4.66)], .026, "MetalPainted", "black", 8, (0, 2)); m.tube([(0, 0, 3.8), (0, .22, 4.1), (0, .34, 4.45)], .014, "MetalPainted", "black", 6, (0, 0))
    m.lathe((0, .72, 4.20), [(.27, .14), (.25, .16), (.09, .36), (.04, .46), (0, .46)], "MetalPainted", "black", 18, (0, 2)); m.lathe((0, .72, 4.20), [(0, -.06), (.10, -.02), (.15, .06), (.16, .15)], "Plain", (1, .90, .66), 14, (0, 1)); m.box((.10, 0, .5), (.03, .10, .22), "MetalPainted", "black", bev=.005, lod=(0, 0)); m.tube([(0, 0, 0), (0, 0, 4.3)], .07, "MetalPainted", "black", 5, (3, 3))


def pole(m):
    m.tube([(0, 0, -.4), (0, 0, 3), (.01, 0, 6.3)], [.13, .115, .09], "WoodBeam", "ash", 12, (0, 3), vert=True); m.box((0, -.09, 5.75), (2.0, .11, .13), "WoodBeam", "ash", bev=.01, lod=(0, 2)); [m.tube([(x, -.09, 5.7), (0, -.10, 5.25)], .018, "MetalRust", "steel", 5, (0, 1)) for x in (-.55, .55)]
    for x in (-.85, 0, .85): m.lathe((x, -.09, 5.81 if x else 6.28), [(.015, 0), (.015, .06), (.05, .07), (.055, .12), (.035, .14), (.045, .19), (.02, .22), (0, .22)], "Plain", "mint", 10, (0, 1))
    m.lathe((.26, .02, 4.45), [(0, 0), (.17, 0), (.18, .04), (.18, .62), (.16, .68), (0, .70)], "MetalPainted", "grey", 14, (0, 1)); [m.tube([(.26 + x, .02, 5.13), (.26 + x, .02, 5.27), (x * 6, -.09, 5.78)], .009, "Plain", "black", 4, (0, 0)) for x in (-.07, .07)]; m.box((0, -.13, 1.7), (.22, .006, .30), "Plain", "yellow", lod=(0, 0))


def sign(m): m.tube([(0, 0, -.2), (0, 0, 2.62)], .045, "WoodBeam", "walnut", 8, (0, 2)); m.box((0, -.03, 2.32), (1.44, .07, .52), "WoodBeam", "walnut", bev=.014, lod=(0, 3)); m.box((0, -.068, 2.32), (1.32, .012, .40), "Plain", "green", lod=(0, 1)); label(m, "ARŞİV →", (0, -.078, 2.32), .22)


def label(m, t, c, size, tint="white"):
    from village import House
    House.text(m, t, c, size, tint)


def mail(m): m.box((0, 0, .5), (.09, .09, 1.0), "WoodBeam", "ash", bev=.008, lod=(0, 2), along=2); m.box((0, -.04, 1.12), (.26, .46, .22), "MetalPainted", "navy", bev=.02, lod=(0, 3)); P = [(-.13 + .0, 0)]; m.lathe((0, .19, 1.22), [(0, 0), (.13, 0), (.13, -.46), (0, -.46)], "MetalPainted", "navy", 16, (0, 1), "Y"); m.box((.145, .05, 1.24), (.012, .05, .22), "Plain", "red", lod=(0, 0)); m.box((0, -.275, 1.16), (.16, .01, .10), "Plain", "white", lod=(0, 0))


def wreck(m):
    """Yanmış, lastiksiz otomobil"""
    c = "rust"; prof = [(-2.05, .38), (-2.08, .72), (-1.95, .92), (-1.05, .98), (-.62, 1.40), (.42, 1.44), (.95, 1.02), (1.95, .88), (2.06, .66), (2.02, .36)]; w = .86
    for a, b in zip(prof, prof[1:]):
        k = lambda z: w - max(0, z - .95) * .36
        roofed = not (a[0] in (-1.05, .42))
        f = [(-k(a[1]), a[0], a[1]), (-k(b[1]), b[0], b[1]), (k(b[1]), b[0], b[1]), (k(a[1]), a[0], a[1])]
        if roofed: m.face(f[::-1], "MetalRust", c, lod=(0, 3)); m.face([(x * .985, y, z - .014) for x, y, z in f], "MetalRust", "black", lod=(0, 2))
        else:
            for q in (-1, 1): m.tube([(q * k(a[1]), a[0], a[1]), (q * k(b[1]), b[0], b[1])], .035, "MetalRust", c, 6, (0, 2))
    for q in (-1, 1):
        body = [(y, z) for y, z in prof if z < 1.0]
        for y0, y1, z0, z1 in ((-2.05, -1.62, .36, .93), (-1.62, -.98, .74, .95), (-.98, .82, .30, .98), (.82, 1.62, .74, .95), (1.62, 2.02, .36, .88)):
            f = [(q * w, y0, z0), (q * w, y1, z0), (q * w, y1, z1), (q * w, y0, z1)]; m.face(f if q > 0 else f[::-1], "MetalRust", c, lod=(0, 3)); g = [(x - q * .014, y, z) for x, y, z in f]; m.face(g[::-1] if q > 0 else g, "MetalRust", "black", lod=(0, 1))
        m.tube([(q * .82, -.10, .98), (q * .70, -.12, 1.42)], .035, "MetalRust", c, 6, (0, 1)); m.box((q * (w + .008), -.12, .64), (.012, .012, .6), "Plain", "black", lod=(0, 0))
        for y in (-1.3, 1.22):
            m.lathe((q * .70 - .09, y, .26), [(.10, 0), (.18, .01), (.24, .02), (.24, .17), (.18, .18), (.06, .16)], "MetalRust", "dark", 16, (0, 2), "X")
            for i in range(5): a = tau * i / 5; m.box((q * .78, y + .11 * cos(a), .26 + .11 * sin(a)), (.03, .05, .15), "MetalRust", "dark", rot=(a - pi / 2, 0, 0), lod=(0, 0))
        m.lathe((q * .58, -2.09 if 0 else 2.05, .68), [(.11, 0), (.12, .03), (.08, -.04), (0, -.05)], "MetalRust", "black", 12, (0, 1), "Y")
    m.box((0, 0, .32), (1.6, 3.6, .06), "MetalRust", "dark", lod=(0, 2)); [m.pillow((x, .15 + y, .62 + z), s_, "MetalRust", "black", .1, 5, r_, (0, 1)) for x in (-.38, .38) for y, z, s_, r_ in ((0, 0, (.5, .5, .14), (0, 0, 0)), (-.30, .32, (.5, .12, .6), (.25, 0, 0)))]; m.tube([(-.38 + .17 * cos(tau * i / 12), .62 + .05 * sin(tau * i / 12), .98 + .16 * sin(tau * i / 12)) for i in range(12)], .014, "MetalRust", "black", 5, (0, 0), close=True)
    m.block((0, 0, .75), (1.75, 4.0, 1.1))


def fence(m):
    for i in range(4): m.box((-1.32 + .88 * i + 1.32, .05, .62), (.10, .10, 1.34), "WoodBeam", "ash", rot=(R.uniform(-.03, .03), R.uniform(-.03, .03), 0), bev=.012, lod=(0, 2), along=2)
    for z in (.32, .72, 1.08): m.box((1.32, -.02, z), (2.84, .04, .12), "WoodPlank", "ash", rot=(0, R.uniform(-.015, .015), 0), lod=(0, 3), along=0)
    m.block((1.32, 0, .6), (2.8, .14, 1.2))


def pallet(m):
    for k in range(2):
        z = .145 * k
        for i in range(6): m.box((-.5 + .2 * i, 0, z + .13), (.12, 1.0, .022), "WoodPlank", "oak", lod=(0, 2), along=1)
        for y in (-.44, 0, .44): m.box((0, y, z + .07), (1.18, .10, .09), "WoodBeam", "ash", lod=(0, 2)); 
    for i in range(3): m.pillow((-.28 + .28 * i, .0, .42), (.36, .8, .26), "Fabric", "linen", .4, 6, lod=(0, 2))
    m.block((0, 0, .27), (1.2, 1.0, .54))


def drain(m): m.box((.3, 0, .0), (.78, .82, .03), "Concrete", "grey", lod=(0, 2)); [m.box((.02 + .08 * i, 0, .018), (.034, .66, .02), "MetalRust", "steel", lod=(0, 1)) for i in range(8)]; m.box((.3, 0, .012), (.66, .68, .008), "Plain", "black", lod=(0, 1))
def drum(m): barrel(m, "rust")
def bin_(m): m.box((0, 0, .52), (.56, .56, .86), "MetalPainted", "green", bev=.03, lod=(0, 3)); m.box((0, 0, 1.0), (.62, .62, .09), "MetalPainted", "green", bev=.025, lod=(0, 2)); m.tube([(-.24, .30, .9), (.24, .30, .9)], .016, "MetalPainted", "black", 6, (0, 0)); [m.lathe((x, .26, .09), [(0, -.03), (.09, -.03), (.09, .03), (0, .03)], "Plain", "black", 12, (0, 1), "X") for x in (-.24, .24)]; m.box((0, -.285, .62), (.26, .006, .26), "Plain", "white", lod=(0, 0))
def seat(m): bench(m, (0, 0), 0)
def cone(m): m.box((0, 0, .015), (.36, .36, .03), "Plain", "orange", bev=.01, lod=(0, 2)); m.lathe((0, 0, .03), [(.13, 0), (.098, .17)], "Plain", "orange", 14, (0, 3)); m.lathe((0, 0, .20), [(.098, 0), (.07, .15)], "Plain", "white", 14, (0, 3)); m.lathe((0, 0, .35), [(.07, 0), (.028, .22), (0, .22)], "Plain", "orange", 14, (0, 3))


def tyres(m):
    for i, (x, y) in enumerate(((0, 0), (.03, -.02), (-.04, .03), (.62, .1))):
        m.lathe((x, y, .19 * i if i < 3 else 0), [(.20, .02), (.27, 0), (.32, .02), (.335, .06), (.335, .13), (.32, .17), (.27, .19), (.20, .17), (.22, .10), (.20, .02)], "Plain", "black", 20, (0, 2))
        if i in (2, 3): [m.box((x + .337 * cos(tau * k / 20), y + .337 * sin(tau * k / 20), (.19 * i if i < 3 else 0) + .095), (.012, .035, .15), "Plain", "black", rot=(0, 0, tau * k / 20), lod=(0, 0)) for k in range(20)]


def cart(m):
    m.box((0, 0, .78), (1.3, 2.2, .06), "WoodPlank", "ash", lod=(0, 2), along=1); [m.box((x, 0, 1.0), (.04, 2.2, .40), "WoodPlank", "ash", rot=(0, x * .3, 0), lod=(0, 2), along=1) for x in (-.68, .68)]; m.box((0, 1.1, .98), (1.3, .04, .36), "WoodPlank", "ash", lod=(0, 2)); [m.tube([(x, -1.0, .74), (x * .8, -2.4, .42)], .035, "WoodBeam", "ash", 8, (0, 1)) for x in (-.5, .5)]
    for x in (-.80, .80):
        P = [(x, .2 + .52 * cos(tau * i / 24), .55 + .52 * sin(tau * i / 24)) for i in range(24)]; m.tube(P, .034, "WoodBeam", "walnut", 6, (0, 2), close=True); m.tube([(x - .06, .2, .55), (x + .06, .2, .55)], .08, "WoodBeam", "walnut", 10, (0, 1)); [m.tube([(x, .2, .55), (x, .2 + .5 * cos(tau * i / 10), .55 + .5 * sin(tau * i / 10))], .018, "WoodBeam", "walnut", 5, (0, 1)) for i in range(10)]
    haybale(m, (0, .25, 1.12), 1); m.block((0, .1, .7), (1.7, 2.4, 1.2))


STREET = dict(Bridge=bridge, Tower=tower, Door=door, Pane=pane, Curtain=lambda m: cloth(m, 1.1, 1.52, "linen", 5, .035), Flag=flag, Lamp=lampost, Pole=pole, Sign=sign, Mail=mail, Wreck=wreck, Fence=fence, Pallet=pallet, Drain=drain, Barrel=drum, Bin=bin_, Bench=seat, Cone=cone, Tyres=tyres, Cart=cart)


# ------------------------------------------------------------------ yaban hayatı (ileri +Y)
def spine(m, P, mat, tint, n=16, lod=(0, 3), belly=None, caps=True):
    """P: (y, z, rx, rz) kesitleri; Catmull-Rom ile yumuşatılır"""
    def cr(k, t):
        a, b, c, d = (P[max(0, min(len(P) - 1, k + i))] for i in (-1, 0, 1, 2)); return [.5 * (2 * b[i] + (c[i] - a[i]) * t + (2 * a[i] - 5 * b[i] + 4 * c[i] - d[i]) * t * t + (3 * b[i] - a[i] - 3 * c[i] + d[i]) * t ** 3) for i in range(4)]
    for l in range(lod[0], lod[1] + 1):
        s, k = ((4, n), (2, max(6, n * 5 // 8)), (1, 6), (1, 4))[l]; Q = [cr(i, j / s) for i in range(len(P) - 1) for j in range(s)] + [list(P[-1])]
        ring = lambda q: [V((max(q[2], .001) * cos(tau * j / k), q[0], q[1] + max(q[3], .001) * sin(tau * j / k))) for j in range(k)]
        Rr = [ring(q) for q in Q]
        for a, b in zip(Rr, Rr[1:]):
            for j in range(k):
                jj = (j + 1) % k; f = [a[j], a[jj], b[jj], b[j]]; low = sin(tau * (j + .5) / k) < -.35; m.face(f, mat, belly if belly and low else tint, None, True, (l, l))


def leg(m, hip, knee, foot, r, phase, tint, hoof="black", n=9):
    top, bot = hip[2], foot[2]; m.rig = lambda p: (min(1, max(0, (top - p.z) / (top - bot + .001))), phase)
    m.tube([hip, tuple((V(hip) * .45 + V(knee) * .55)), knee, tuple((V(knee) + V(foot)) / 2), (foot[0], foot[1], foot[2] + r[2] * 1.6)], [r[0], r[0] * .72, r[1], r[1] * .8, r[2]], "Fur", tint, n, (0, 3)); m.lathe((foot[0], foot[1] + r[2] * .4, foot[2]), [(r[2] * 1.35, 0), (r[2] * .95, r[2] * 2.2), (0, r[2] * 2.2)], "Plain", hoof, 8, (0, 1)); m.rig = None


def still(m): m.rig = lambda p: (0, .5)


def deer(m):
    c, b = (.56, .43, .31), (.92, .82, .66); still(m)
    spine(m, [(-.80, .98, .02, .03), (-.74, 1.0, .13, .16), (-.50, 1.04, .205, .235), (-.15, .99, .20, .245), (.22, .99, .195, .26), (.46, 1.04, .165, .235), (.60, 1.12, .12, .17), (.70, 1.20, .09, .12)], "Fur", c, 18, belly=b)
    P = [(0, .52, 1.10), (0, .68, 1.28), (0, .76, 1.45), (0, .80, 1.58)]; m.tube(P, [.135, .095, .075, .07], "Fur", c, 14, (0, 3), caps=False)
    spine(m, [(.70, 1.60, .03, .04), (.76, 1.625, .075, .085), (.86, 1.60, .078, .085), (.98, 1.545, .050, .055), (1.08, 1.505, .042, .042), (1.12, 1.50, .028, .028)], "Fur", c, 14, belly=b); m.lathe((0, 1.115, 1.508), [(0, .015), (.026, .008), (.02, -.02)], "Plain", "black", 8, (0, 1), "Y")
    for s in (-1, 1):
        m.pillow((s * .066, .87, 1.63), (.03, .04, .04), "Plain", "black", .9, 5, lod=(0, 1)); m.face([(s * .05, .76, 1.66), (s * .13, .74, 1.70), (s * .21, .72, 1.80), (s * .11, .75, 1.76)], "Fur", c, lod=(0, 2)); m.face([(s * .11, .752, 1.76), (s * .21, .722, 1.80), (s * .13, .742, 1.70), (s * .05, .762, 1.66)], "Fur", b, lod=(0, 2))
        A = [(s * .04, .77, 1.68), (s * .13, .70, 1.84), (s * .24, .66, 2.02), (s * .25, .72, 2.18), (s * .19, .80, 2.28)]; m.tube(A, [.018, .016, .013, .010, .004], "Bark", "ash", 7, (0, 2)); [m.tube([A[i], tuple(V(A[i]) + V(d))], [.012, .003], "Bark", "ash", 6, (0, 1)) for i, d in ((1, (s * .02, .16, .06)), (2, (s * .06, .15, .10)), (3, (s * .10, -.02, .14)))]
        leg(m, (s * .10, .36, .94), (s * .105, .40, .50), (s * .105, .38, 0), (.075, .034, .024), 0 if s > 0 else .5, c); leg(m, (s * .11, -.52, 1.0), (s * .115, -.66, .54), (s * .115, -.60, 0), (.105, .036, .025), .5 if s > 0 else 0, c)
    still(m); m.pillow((0, -.82, .98), (.07, .06, .20), "Fur", b, .6, 6, (.3, 0, 0), (0, 1)); m.rig = None


def hare(m):
    c, b = (.58, .46, .34), (.86, .80, .70); still(m)
    spine(m, [(-.24, .15, .01, .01), (-.21, .16, .055, .07), (-.12, .175, .085, .105), (0, .17, .078, .09), (.10, .18, .06, .075), (.17, .215, .042, .05)], "Fur", c, 14, belly=b); spine(m, [(.13, .25, .02, .02), (.17, .265, .042, .046), (.23, .255, .038, .04), (.285, .238, .020, .022)], "Fur", c, 12, belly=b); m.pillow((0, -.25, .17), (.06, .06, .06), "Fur", "white", .9, 5, lod=(0, 1))
    for s in (-1, 1):
        m.pillow((s * .036, .21, .272), (.014, .018, .018), "Plain", "black", .9, 4, lod=(0, 1)); e = [(s * .012, .15, .29), (s * .035, .15, .29), (s * .055, .10, .40), (s * .042, .085, .45), (s * .022, .10, .40)]; m.face(e, "Fur", c, lod=(0, 3)); m.face([(x, y + .002, z) for x, y, z in e[::-1]], "Fur", b, lod=(0, 2))
        leg(m, (s * .045, .10, .15), (s * .045, .12, .08), (s * .045, .13, 0), (.026, .015, .012), 0, c, c, 7); leg(m, (s * .065, -.12, .17), (s * .075, -.03, .07), (s * .072, -.10, 0), (.052, .024, .015), .5, c, c, 7)
    m.rig = None


def bird(m, k=1.0, c=(.36, .30, .25), b=(.74, .58, .42), beak=(.8, .6, .2), fly=True):
    still(m); q = lambda *a: tuple(v * k for v in a); old = m.M; m.M = old @ Matrix.Scale(k, 4)
    spine(m, [(-.16, .01, .004, .004), (-.12, .012, .022, .020), (-.05, 0, .046, .046), (.03, .002, .052, .054), (.09, .022, .036, .040), (.125, .042, .034, .036), (.16, .044, .022, .022), (.175, .042, .006, .006)], "Fur", c, 12, belly=b); m.tube([(0, .168, .042), (0, .205, .036)], [.010, .001], "Plain", beak, 6, (0, 1))
    for s in (-1, 1): m.pillow((s * .028, .145, .052), (.009, .010, .010), "Plain", "black", .9, 4, lod=(0, 0))
    T = [(-.02, -.12, .014), (.02, -.12, .014), (.045, -.27, .012), (.0, -.25, .012), (-.045, -.27, .012)]; m.face(T, "Fur", c, lod=(0, 3)); m.face(T[::-1], "Fur", c, lod=(0, 3))
    for s in (-1, 1):
        if fly:
            m.rig = lambda p, k=k: (min(1, abs(p.x) / (.34 * k)), .25)
            W = [(s * .03, .07, .02), (s * .16, .10, .03), (s * .26, .06, .03), (s * .36, -.06, .02), (s * .24, -.07, .02), (s * .14, -.08, .018), (s * .03, -.07, .015)]
            for i in range(3): f = [W[i], W[i + 1], W[5 - i], W[6 - i]]; f = f if s < 0 else f[::-1]; m.face(f, "Fur", c, lod=(0, 3)); m.face([(x, y, z - .004) for x, y, z in f[::-1]], "Fur", b if i < 1 else c, lod=(0, 3))
            still(m)
        else:
            m.pillow((s * .046, -.03, .008), (.022, .20, .066), "Fur", tuple(v * .8 for v in c), .4, 7, (.12, 0, -s * .10), (0, 2)); m.tube([(s * .016, .01, -.045), (s * .018, .02, -.085), (s * .018, .045, -.088)], .004, "Plain", beak, 4, (0, 0))
    m.M = old; m.rig = None


def moth(m):
    m.rig = lambda p: (min(1, abs(p.x) / .045), .25); spine(m, [(-.02, 0, .001, .001), (0, 0, .003, .003), (.02, 0, .003, .003), (.026, 0, .001, .001)], "Plain", "black", 6, (0, 1))
    for s in (-1, 1):
        for W, c in (([(0, .012), (.028, .040), (.046, .034), (.040, .008), (.014, 0)], (.90, .50, .12)), ([(0, .002), (.030, -.002), (.034, -.022), (.018, -.034), (.004, -.014)], (.94, .62, .20))):
            f = [(s * x, y, .001) for x, y in W]; f = f if s < 0 else f[::-1]; m.face(f, "Plain", c, lod=(0, 3)); m.face(f[::-1], "Plain", tuple(v * .8 for v in c), lod=(0, 3)); g = [(s * (x * .8 + .009), y, .0016) for x, y in W[1:4]]; m.face(g if s < 0 else g[::-1], "Plain", "black", lod=(0, 0))
    m.rig = None


def insect(m): m.rig = lambda p: (min(1, abs(p.x) / .012), .25); spine(m, [(-.012, 0, .001, .001), (-.004, 0, .003, .003), (.006, 0, .003, .003), (.010, 0, .001, .001)], "Plain", "black", 6, (0, 2)); [m.face([(0, .002, .002), (s * .012, .004, .004), (s * .011, -.006, .004)][::s], "Plain", (.7, .74, .78), lod=(0, 3)) for s in (-1, 1)]; [m.face([(0, .002, .002), (s * .012, .004, .004), (s * .011, -.006, .004)][::-s], "Plain", (.7, .74, .78), lod=(0, 3)) for s in (-1, 1)]; m.rig = None


def fish(m):
    c, b = (.40, .44, .34), (.86, .84, .74); m.rig = lambda p: (min(1, max(0, (.10 - p.y) / .34)), .0)
    spine(m, [(.22, 0, .002, .002), (.18, .002, .018, .024), (.08, 0, .032, .052), (-.02, 0, .028, .048), (-.12, 0, .014, .024), (-.18, 0, .006, .014)], "Plain", c, 12, belly=b)
    for F in ([(0, -.17, 0), (0, -.27, .062), (0, -.24, 0), (0, -.27, -.058)], [(0, .06, .046), (0, 0, .092), (0, -.05, .044)], [(0, -.02, -.044), (0, -.06, -.078), (0, -.08, -.034)]): m.face(F, "Plain", c, lod=(0, 3)); m.face(F[::-1], "Plain", c, lod=(0, 3))
    for s in (-1, 1): m.pillow((s * .020, .165, .008), (.008, .012, .012), "Plain", "black", .9, 4, lod=(0, 0)); m.face([(s * .028, .09, -.02), (s * .07, .04, -.05), (s * .03, .05, -.03)][::s], "Plain", c, lod=(0, 1))
    m.rig = None


WILD = dict(Deer=deer, Hare=hare, Bird=lambda m: bird(m), BirdSit=lambda m: bird(m, fly=False), Crow=lambda m: bird(m, 1.7, (.07, .07, .08), (.09, .09, .10), (.10, .10, .11)), CrowSit=lambda m: bird(m, 1.7, (.07, .07, .08), (.09, .09, .10), (.10, .10, .11), False), Moth=moth, Insect=insect, Fish=fish)
