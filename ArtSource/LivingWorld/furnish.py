"""Eşyalar ve kat planları. Her kat modülü zemini z=0 olan 7.46 x 6.74 m iç hacme göre kurulur.
Merdiven bölgesi (y > 2.2) ve kapıdan merdivene uzanan şerit boş kalır; check() bunu ve eşya çakışmasını ölçer."""
from kit import *
R = random.Random(3)


def at(m, c, yaw, fn, *a, item=None, size=None, solid=True, **k):
    """Eşyayı yerleştirir. size: (g, d, y) çarpışma/denetim kutusu, tabanı c'de"""
    old = m.M; m.M = old @ Matrix.Translation(V(c if len(c) == 3 else (*c, 0))) @ Matrix.Rotation(radians(yaw), 4, "Z")
    fn(m, *a, **k)
    if size:
        w, d, h = size; P = [m.M @ V((x * w / 2, y * d / 2, z * h)) for x in (-1, 1) for y in (-1, 1) for z in (0, 1)]
        m.items.append((item or fn.__name__, V(map(min, zip(*P))), V(map(max, zip(*P)))))
        if solid: m.block((0, 0, h / 2), (w, d, h))
    m.M = old


def legs(m, w, d, h, t=.06, mat="WoodBeam", tint="walnut", inset=.05):
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * (w / 2 - inset - t / 2), y * (d / 2 - inset - t / 2), h / 2), (t, t, h), mat, tint, bev=.006, lod=(0, 1), along=2)


def table_(m, w=1.5, d=.85, h=.76, tint="oak", cloth=None):
    m.box((0, 0, h - .02), (w, d, .04), "WoodFloor", tint, bev=.012, lod=(0, 2)); legs(m, w, d, h - .04, .07, tint=tint)
    for y in (-1, 1): m.box((0, y * (d / 2 - .09), h - .09), (w - .24, .025, .10), "WoodBeam", tint, lod=(0, 1))
    for x in (-1, 1): m.box((x * (w / 2 - .09), 0, h - .09), (.025, d - .24, .10), "WoodBeam", tint, lod=(0, 1))
    if cloth: m.box((0, 0, h + .004), (w * .45, d + .02, .006), "Fabric", cloth, lod=(0, 1)); [m.box((0, y * (d / 2 + .008), h - .08), (w * .45, .006, .16), "Fabric", cloth, lod=(0, 1)) for y in (-1, 1)]


def chair(m, tint="walnut", seat="linen"):
    legs(m, .44, .44, .43, .038, tint=tint, inset=.01); m.box((0, 0, .44), (.45, .45, .03), "WoodBeam", tint, bev=.01, lod=(0, 2)); m.pillow((0, 0, .475), (.41, .41, .06), "Fabric", seat, .2, 6, lod=(0, 1))
    for x in (-1, 1): m.box((x * .195, .205, .70), (.036, .034, .54), "WoodBeam", tint, rot=(-.08, 0, 0), bev=.006, lod=(0, 1))
    for z in (.62, .76, .91): m.box((0, .205 + (z - .7) * .08, z), (.36, .018, .075), "WoodBeam", tint, bev=.005, lod=(0, 1))
    m.box((0, 0, .2), (.38, .02, .025), "WoodBeam", tint, lod=(0, 0))


def sofa(m, w=2.0, tint="teal"):
    m.box((0, 0, .20), (w, .86, .22), "Fabric", tint, bev=.03, lod=(0, 2)); m.pillow((0, .33, .56), (w - .1, .26, .66), "Fabric", tint, .1, 8, (-.14, 0, 0), (0, 2))
    n = 3 if w > 1.7 else 2 if w > 1.2 else 1; iw = w - .40
    for i in range(n): x = -iw / 2 + iw * (i + .5) / n; m.pillow((x, -.06, .40), (iw / n - .015, .68, .20), "Fabric", tint, .1, 8, lod=(0, 1)); m.pillow((x, .20, .66), (iw / n - .03, .20, .42), "Fabric", tint, .4, 8, (-.2, 0, 0), (0, 1))
    for x in (-1, 1): m.pillow((x * (w / 2 - .10), -.02, .42), (.22, .86, .50), "Fabric", tint, .0, 8, lod=(0, 2))
    for x in (-1, 1):
        for y in (-1, 1): m.lathe((x * (w / 2 - .1), y * .34, 0), [(.018, 0), (.03, .10)], "WoodBeam", "walnut", 8, (0, 1))
    if n > 1: m.pillow((-w / 2 + .38, .02, .62), (.38, .14, .36), "Fabric", "ochre", .8, 7, (-.35, 0, .3), (0, 1)); m.pillow((w / 2 - .36, .03, .61), (.36, .13, .34), "Fabric", "linen", .8, 7, (-.4, 0, -.35), (0, 0))


def coffee(m):
    m.box((0, 0, .40), (1.0, .52, .035), "WoodFloor", "oak", bev=.01, lod=(0, 2)); legs(m, 1.0, .52, .38, .045); m.box((0, 0, .15), (.86, .40, .02), "WoodBeam", "walnut", lod=(0, 1)); books(m, (-.25, .02, .418), 3, flat=True); mug(m, (.2, -.1, .418)); mug(m, (.34, .08, .418), "teal")


def mug(m, c, tint="white"):
    x, y, z = c; m.lathe(c, [(0, .004), (.034, 0), (.040, .012), (.041, .09), (.036, .09), (.034, .02), (0, .018)], "Plain", tint, 12, (0, 0)); m.tube([(x + .038, y, z + .075), (x + .066, y, z + .066), (x + .066, y, z + .034), (x + .038, y, z + .024)], .006, "Plain", tint, 5, (0, 0), False)


def plate(m, c, r=.12, tint="white"): m.lathe(c, [(0, .004), (r * .6, .002), (r, .018), (r * .97, .022), (r * .6, .008), (0, .008)], "Plain", tint, 18, (0, 0))
def bottle(m, c, tint="green", h=.28): m.lathe(c, [(0, 0), (.036, 0), (.038, .02), (.038, h * .6), (.013, h * .78), (.013, h), (0, h)], "Plain", tint, 10, (0, 0))
def jar(m, c, tint="orange", h=.15): m.lathe(c, [(0, 0), (.045, 0), (.047, h * .82), (.036, h * .86)], "Plain", tint, 10, (0, 0)); m.lathe((c[0], c[1], c[2] + h * .84), [(.043, 0), (.043, h * .14), (0, h * .14)], "MetalPainted", "brass", 10, (0, 0))


BT = ("red", "navy", "green", "ochre", "brown", "teal", "linen", "rust", "olive", "black")
def books(m, c, n, w=None, flat=False, lod=(0, 0)):
    x, y, z = c
    if flat:
        for i in range(n): m.box((x + R.uniform(-.015, .015), y, z + .016 + .033 * i), (.21 - .01 * i, .15, .03), "Fabric", R.choice(BT), rot=(0, 0, R.uniform(-.3, .3)), lod=lod)
        return
    u = 0
    while u < w:
        t, h = R.uniform(.018, .05), R.uniform(.19, .27)
        if R.random() < .06: u += .06; continue
        m.box((x + u + t / 2, y, z + h / 2), (t - .002, R.uniform(.13, .18), h), "Fabric", R.choice(BT), rot=(0, R.uniform(-.03, .08) if R.random() < .15 else 0, 0), lod=lod); u += t


def bookcase(m, w=1.1, h=2.0, d=.30, tint="walnut", fill="books"):
    for x in (-1, 1): m.box((x * (w / 2 - .012), 0, h / 2), (.025, d, h), "WoodBeam", tint, bev=.004, lod=(0, 2))
    m.box((0, d / 2 - .008, h / 2), (w - .04, .012, h), "WoodPlank", tint, lod=(0, 2)); n = max(2, round(h / .36))
    for i in range(n + 1):
        z = .06 + (h - .075) * i / n; m.box((0, 0, z), (w - .04, d - .02, .022), "WoodBeam", tint, lod=(0, 1))
        if i == n: continue
        if fill == "books":
            books(m, (-w / 2 + .05, -.02, z + .012), 0, (w - .12) * R.uniform(.55, 1)); m.box((-.03, 0, z + .12), (w - .16, .15, .20), "Fabric", R.choice(BT), lod=(1, 1))
        elif fill == "jars":
            for k in range(int((w - .1) / .115)):
                if R.random() < .85: jar(m, (-w / 2 + .10 + .115 * k, R.uniform(-.05, .03), z + .012), R.choice(("orange", "red", "ochre", "green", "rust")), R.uniform(.13, .2))
            m.box((0, 0, z + .08), (w - .16, .1, .14), "Plain", "orange", lod=(1, 1))
        elif fill == "goods":
            u = -w / 2 + .06
            while u < w / 2 - .14:
                bw, bh = R.uniform(.08, .16), R.uniform(.12, .26); c = R.choice(("red", "yellow", "blue", "white", "green", "orange", "mint"))
                for r_ in (0, 1): m.box((u + bw / 2, -.06 + .12 * r_, z + .012 + bh / 2), (bw - .008, .10, bh), "Plain", c, lod=(0, 0) if r_ else (0, 1))
                m.box((u + bw / 2, -.112, z + .012 + bh * .55), (bw - .02, .003, bh * .4), "Plain", "white", lod=(0, 0)); u += bw
        else: box_(m, (0, 0, z + .012), (w * .4, d * .8, .22)); box_(m, (w * .28, 0, z + .012), (w * .26, d * .7, .16), "olive")


def box_(m, c, s, tint="oak"):
    m.box((c[0], c[1], c[2] + s[2] / 2), s, "Plain", {"oak": (.62, .47, .32), "olive": (.36, .38, .25)}.get(tint, tint), bev=.004, lod=(0, 1)); m.box((c[0], c[1], c[2] + s[2] + .001), (s[0], .05, .003), "Plain", "linen", lod=(0, 0))


def crate(m, s=(.8, .6, .55), tint="oak"):
    w, d, h = s; m.box((0, 0, h / 2), (w - .05, d - .05, h - .04), "WoodPlank", tint, lod=(0, 2))
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * (w / 2 - .03), y * (d / 2 - .03), h / 2), (.06, .06, h), "WoodBeam", tint, bev=.005, lod=(0, 1))
    for z in (.035, h - .035):
        for y in (-1, 1): m.box((0, y * (d / 2 - .012), z), (w - .12, .024, .07), "WoodBeam", tint, lod=(0, 1))
        for x in (-1, 1): m.box((x * (w / 2 - .012), 0, z), (.024, d - .12, .07), "WoodBeam", tint, lod=(0, 1))
    a = atan2(h - .14, w - .14)
    for y in (-1, 1): m.box((0, y * (d / 2 - .014), h / 2), (hypot(w - .14, h - .14), .02, .06), "WoodBeam", tint, rot=(0, y * a, 0), lod=(0, 1))


def crates(m, c, n=3):
    at(m, c, 8, crate, item="kasa", size=(.8, .6, .55)); 
    if n > 1: at(m, (c[0] + .05, c[1] - .85), -6, crate, (.9, .7, .65), item="kasa", size=(.9, .7, .65))
    if n > 2: at(m, (c[0], c[1] - .02, .55), 20, crate, (.55, .45, .4), "ash")


def barrel(m, tint="olive", h=.88, r=.29):
    m.lathe((0, 0, 0), [(0, .02), (r - .02, .02), (r, 0), (r, .28), (r + .012, .30), (r, .32), (r, h - .32), (r + .012, h - .30), (r, h - .28), (r, h), (r - .02, h - .02), (0, h - .02)], "MetalPainted", tint, 20, (0, 3)); m.lathe((r * .55, 0, h - .02), [(.03, 0), (.03, .015), (0, .015)], "MetalPainted", "steel", 8, (0, 0))


def cask(m, r=.36, L=.9):
    P = [(0, 0), (r * .78, 0), (r * .92, L * .2), (r, L * .5), (r * .92, L * .8), (r * .78, L), (0, L)]
    m.lathe((0, -L / 2, r + .12), P, "WoodPlank", "oak", 20, (0, 2), "Y")
    for u, k in ((.06, .83), (.24, .945), (.76, .945), (.94, .83)): m.lathe((0, -L / 2 + L * u - .02, r + .12), [(r * k + .004, 0), (r * k + .008, .02), (r * k + .004, .04)], "MetalRust", "dark", 20, (0, 1), "Y")
    for y in (-.28, .28): m.box((0, y, .10), (.7, .09, .12), "WoodBeam", "walnut", lod=(0, 1))
    m.tube([(0, -L / 2, r * .45), (0, -L / 2 - .10, r * .45)], .014, "WoodBeam", "walnut", 6, (0, 0))


def haybale(m, c, k=0):
    m.box(c, (.95, 1.2, .62) if k % 2 else (1.15, .95, .62), "Fabric", (.86, .70, .36), bev=.05, lod=(0, 2), solid=True)
    r = random.Random(k)
    for i in range(60): p = V((c[0] + r.uniform(-.56, .56), c[1] + r.uniform(-.56, .56), c[2] + .31)); a = r.uniform(0, 6); d = V((cos(a), sin(a), r.uniform(.05, .5))) * .12; q = V((-sin(a), cos(a), 0)) * .006; m.face([p - q, p + q, p + d], "Plain", (.85, .72, .40), lod=(0, 0)); m.face([p + d, p + q, p - q], "Plain", (.80, .66, .34), lod=(0, 0))
    for x in (-.3, .3): m.box((c[0] + x, c[1], c[2]), (.012, 1.21 if k % 2 else .96, .63), "Plain", "brown", lod=(0, 0))


def bench(m, c, yaw=0):
    def f(m):
        for i in range(4): m.box((0, -.17 + .11 * i, .45), (1.6, .09, .035), "WoodBeam", "oak", bev=.008, lod=(0, 1))
        for i in range(3): m.box((0, .24 + .03 * i, .60 + .13 * i), (1.6, .03, .10), "WoodBeam", "oak", rot=(-.2, 0, 0), bev=.006, lod=(0, 1))
        for x in (-.66, .66): m.tube([(x, -.22, 0), (x, -.2, .42), (x, .20, .42), (x, .32, .92)], .022, "MetalPainted", "black", 6, (0, 1)); m.tube([(x, .22, 0), (x, .20, .42)], .022, "MetalPainted", "black", 6, (0, 1))
        m.box((0, 0, .45), (1.6, .45, .04), "WoodBeam", "oak", lod=(2, 2))
    at(m, c, yaw, f, item="bank", size=(1.6, .55, .9))


def bed(m, w=1.5, L=2.05, cover="teal"):
    m.box((0, 0, .24), (w, L, .16), "WoodBeam", "walnut", bev=.012, lod=(0, 2)); legs(m, w, L, .20, .08, inset=.02)
    m.box((0, L / 2 - .02, .62), (w + .06, .06, .95), "WoodBeam", "walnut", bev=.015, lod=(0, 2)); m.box((0, L / 2 - .056, .74), (w - .16, .02, .46), "WoodFloor", "oak", bev=.01, lod=(0, 0)); m.box((0, -L / 2 + .02, .42), (w + .06, .05, .50), "WoodBeam", "walnut", bev=.012, lod=(0, 1))
    m.pillow((0, 0, .44), (w - .06, L - .12, .26), "Fabric", "white", .05, 10, lod=(0, 2)); m.pillow((0, -.26, .50), (w + .05, L - .62, .24), "Fabric", cover, .12, 12, lod=(0, 2)); m.pillow((0, .44, .595), (w + .03, .30, .09), "Fabric", "linen", .2, 8, lod=(0, 0))
    k = 2 if w > 1.2 else 1
    for i in range(k): m.pillow(((i - (k - 1) / 2) * w * .47, L / 2 - .30, .64), (w * .43 if k > 1 else w * .7, .42, .17), "Fabric", "white", .7, 9, (.18, 0, R.uniform(-.06, .06)), (0, 1))


def bunk(m):
    for z in (0, 1.05):
        m.pillow((0, 0, z + .46), (.86, 1.9, .16), "Fabric", "olive", .1, 8, lod=(0, 2)); m.pillow((0, .72, z + .58), (.6, .34, .12), "Fabric", "linen", .7, 7, lod=(0, 0)); m.box((0, 0, z + .36), (.90, 1.96, .05), "MetalPainted", "olive", lod=(0, 1)); m.pillow((0, -.70, z + .58), (.80, .36, .09), "Fabric", "grey", .2, 6, lod=(0, 0))
    for x in (-.45, .45):
        for y in (-.98, .98): m.tube([(x, y, 0), (x, y, 1.85)], .024, "MetalPainted", "olive", 8, (0, 1))
    for y in (-.98, .98):
        for z in (.62, 1.67, 1.82): m.tube([(-.45, y, z), (.45, y, z)], .018, "MetalPainted", "olive", 6, (0, 1))
    for z in (.7, 1.0): m.tube([(.47, -.6, z), (.47, -.25, z)], .014, "MetalPainted", "olive", 5, (0, 0))


def wardrobe(m, w=1.3, h=2.05, d=.58, tint="oak"):
    m.box((0, 0, h / 2 + .04), (w, d, h - .08), "WoodBeam", tint, bev=.01, lod=(0, 2)); m.box((0, 0, h + .02), (w + .08, d + .05, .06), "WoodBeam", tint, bev=.018, lod=(0, 1)); m.box((0, 0, .04), (w - .06, d - .06, .08), "WoodBeam", "walnut", lod=(0, 1))
    n = 2 if w > .8 else 1
    for i in range(n):
        x = (i - (n - 1) / 2) * w / n
        m.box((x, -d / 2 - .008, h / 2 + .04), (w / n - .02, .022, h - .20), "WoodBeam", tint, bev=.006, lod=(0, 1)); [m.box((x, -d / 2 - .022, z), (w / n - .20, .012, hh), "WoodFloor", tint, bev=.005, lod=(0, 0)) for z, hh in ((h * .72, h * .38), (h * .27, h * .34))]
        m.lathe((x + (w / n / 2 - .06) * (1 if i == 0 and n > 1 else -1), -d / 2 - .02, h * .5), [(.010, 0), (.010, -.02), (.018, -.03), (0, -.04)], "MetalPainted", "brass", 8, (0, 0), "Y")


def dresser(m, w=1.1, h=.82, d=.46, tint="oak", n=3, cols=2):
    m.box((0, 0, h / 2 + .04), (w, d, h - .08), "WoodBeam", tint, bev=.008, lod=(0, 2)); m.box((0, 0, h - .01), (w + .05, d + .04, .03), "WoodFloor", tint, bev=.008, lod=(0, 1)); legs(m, w, d, .08, .05, inset=.0)
    for i in range(n):
        for j in range(cols):
            x = (j - (cols - 1) / 2) * w / cols; z = .12 + (h - .16) * (i + .5) / n; m.box((x, -d / 2 - .006, z), (w / cols - .03, .02, (h - .16) / n - .02), "WoodBeam", tint, bev=.005, lod=(0, 1)); m.box((x, -d / 2 - .028, z), (.10, .016, .012), "MetalPainted", "brass", bev=.003, lod=(0, 0))


def lamp(m, h=.46, shade="linen"):
    m.lathe((0, 0, 0), [(0, 0), (.075, 0), (.075, .012), (.02, .03), (.028, .10), (.045, .16), (.018, .24), (.010, h * .72)], "Plain", "teal", 14, (0, 1)); m.lathe((0, 0, h * .60), [(.15, 0), (.10, h * .42)], "Fabric", shade, 16, (0, 1)); m.lathe((0, 0, h * .60), [(.098, h * .42), (.148, 0)], "Fabric", (1, .9, .7), 16, (0, 0))


def floorlamp(m): m.lathe((0, 0, 0), [(0, 0), (.15, 0), (.15, .02), (.014, .03), (.012, 1.45)], "MetalPainted", "black", 12, (0, 1)); m.lathe((0, 0, 1.36), [(.22, 0), (.15, .30)], "Fabric", "linen", 18, (0, 1)); m.lathe((0, 0, 1.36), [(.148, .30), (.218, 0)], "Fabric", (1, .9, .7), 18, (0, 0))
def rug(m, w, d): m.face([(-w / 2, -d / 2, .012), (w / 2, -d / 2, .012), (w / 2, d / 2, .012), (-w / 2, d / 2, .012)], "Rug", uv=[(0, 0), (1, 0), (1, 1), (0, 1)], lod=(0, 2)); [m.box((x * (w / 2 + .02), 0, .008), (.05, d, .008), "Fabric", "linen", lod=(0, 0)) for x in (-1, 1)]


def picture(m, w=.7, h=.5, k=0, frame="walnut"):
    """Duvara -y yönünde bakar; manzara resmi"""
    m.box((0, 0, 0), (w, .03, h), "WoodBeam", frame, bev=.008, lod=(0, 1)); y = -.018; a, b = w - .08, h - .08
    pal = (((.62, .74, .86), (.42, .50, .56), (.30, .42, .26)), ((.92, .72, .48), (.50, .34, .34), (.30, .22, .20)), ((.70, .82, .86), (.80, .82, .84), (.36, .46, .36)))[k % 3]
    m.quad((-a / 2, y, -b / 2), (a / 2, y, -b / 2), (a / 2, y, b / 2), (-a / 2, y, b / 2), "Plain", pal[0], lod=(0, 1)); r = random.Random(k)
    for j, c in ((0, pal[1]), (1, pal[2])):
        P = [(-a / 2, y - .001 - .001 * j, -b / 2), (a / 2, y - .001 - .001 * j, -b / 2)] + [(a / 2 - a * i / 8, y - .001 - .001 * j, b * ((.18 if j == 0 else -.18) + r.uniform(-.16, .16))) for i in range(9)]
        for i in range(8): m.face([(P[2 + i][0], P[2 + i][1], -b / 2), P[2 + i], P[3 + i], (P[3 + i][0], P[3 + i][1], -b / 2)][::1], "Plain", c, lod=(0, 0))


def counter(m, w, parts, tint="sage", top="oak", d=.60):
    """Alt mutfak dolabı; parts: 'c' dolap 's' eviye 'o' ocak 'd' çekmece"""
    m.box((0, .02, .47), (w, d - .06, .78), "Paint", tint, lod=(0, 2)); m.box((0, .04, .05), (w, d - .12, .10), "Paint", "dark", lod=(0, 1)); n = len(parts); pw = w / n
    for i, k in enumerate(parts):
        x = -w / 2 + pw * (i + .5); y = -d / 2 + .03
        if k == "o":
            m.box((x, y, .47), (pw - .02, .03, .76), "MetalPainted", "dark", bev=.006, lod=(0, 1)); m.box((x, y - .02, .42), (pw - .14, .01, .34), "Plain", "black", lod=(0, 0)); m.tube([(x - pw * .36, y - .05, .66), (x + pw * .36, y - .05, .66)], .010, "MetalPainted", "steel", 6, (0, 0))
            m.box((x, 0, .908), (pw - .02, d - .06, .012), "Plain", "black", lod=(0, 1))
            for a in (-.13, .13):
                for b in (-.12, .12): m.lathe((x + a, b, .914), [(.085, 0), (.085, .006), (.03, .012), (0, .012)], "MetalPainted", "dark", 14, (0, 0))
                m.lathe((x + a, y - .016, .80), [(.018, 0), (.018, -.02), (0, -.02)], "MetalPainted", "steel", 8, (0, 0), "Y")
        elif k == "d":
            for j in range(3): m.box((x, y, .21 + .25 * j), (pw - .02, .022, .235), "Paint", tint, bev=.005, lod=(0, 1)); m.box((x, y - .025, .27 + .25 * j), (.12, .014, .012), "MetalPainted", "brass", lod=(0, 0))
        else:
            m.box((x, y, .47), (pw - .015, .022, .74), "Paint", tint, bev=.005, lod=(0, 1)); m.box((x, y - .013, .47), (pw - .13, .008, .60), "Paint", tint, bev=.003, lod=(0, 0)); m.box((x + pw * .36, y - .026, .74), (.012, .014, .12), "MetalPainted", "brass", lod=(0, 0))
    S = [i for i, k in enumerate(parts) if k in "so"]
    for i, k in enumerate(parts):
        x = -w / 2 + pw * (i + .5)
        if k == "s":
            e = (pw - .40) / 2
            for q in (-1, 1): m.box((x + q * (.20 + e / 2), 0, .90), (e, d, .035), "WoodFloor", top, lod=(0, 1)); m.box((x, q * (d / 2 - .06), .90), (.40, .12, .035), "WoodFloor", top, lod=(0, 1))
            z0, z1 = .74, .905; x0, x1, y0, y1 = x - .20, x + .20, -d / 2 + .12, d / 2 - .12
            m.quad((x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), "MetalPainted", "steel", lod=(0, 1))
            for p in ([(x0, y0), (x0, y1)], [(x0, y1), (x1, y1)], [(x1, y1), (x1, y0)], [(x1, y0), (x0, y0)]): m.quad((*p[0], z0), (*p[1], z0), (*p[1], z1), (*p[0], z1), "MetalPainted", "steel", lod=(0, 1))
            m.tube([(x, d / 2 - .07, .91), (x, d / 2 - .07, 1.14), (x, d / 2 - .12, 1.19), (x, d / 2 - .22, 1.17), (x, d / 2 - .23, 1.12)], .013, "MetalPainted", "steel", 8, (0, 1))
        elif k != "o": m.box((x, 0, .90), (pw + .002, d, .035), "WoodFloor", top, bev=0, lod=(0, 1))
    m.box((0, 0, .90), (w, d, .035), "WoodFloor", top, lod=(2, 2)); m.box((0, d / 2 - .006, .985), (w, .012, .13), "TileCeramic", "white", lod=(0, 1))


def uppers(m, w, n, tint="sage"):
    m.box((0, 0, 0), (w, .32, .66), "Paint", tint, lod=(0, 2))
    for i in range(n): x = -w / 2 + w * (i + .5) / n; m.box((x, -.168, 0), (w / n - .015, .02, .64), "Paint", tint, bev=.005, lod=(0, 1)); m.box((x, -.180, 0), (w / n - .14, .008, .50), "Paint", tint, bev=.003, lod=(0, 0)); m.box((x + w / n * .36, -.19, -.22), (.012, .014, .10), "MetalPainted", "brass", lod=(0, 0))


def fridge(m, tint="white"):
    m.box((0, 0, .90), (.62, .60, 1.76), "MetalPainted", tint, bev=.03, lod=(0, 2)); m.box((0, -.315, 1.42), (.60, .05, .66), "MetalPainted", tint, bev=.02, lod=(0, 1)); m.box((0, -.315, .56), (.60, .05, 1.02), "MetalPainted", tint, bev=.02, lod=(0, 1))
    for z in (1.22, .92): m.box((.24, -.36, z), (.03, .04, .22), "MetalPainted", "steel", bev=.008, lod=(0, 0))
    for i in range(4): m.box((R.uniform(-.2, .15), -.345, R.uniform(1.25, 1.65)), (.07, .004, .09), "Plain", R.choice(("ochre", "linen", "teal", "red")), rot=(0, R.uniform(-.2, .2), 0), lod=(0, 0))


def stove(m):
    m.box((0, 0, .50), (.62, .50, .62), "MetalPainted", "black", bev=.02, lod=(0, 2)); m.box((0, 0, .83), (.70, .58, .05), "MetalPainted", "black", bev=.012, lod=(0, 1)); m.box((0, -.262, .52), (.40, .03, .36), "MetalPainted", "dark", bev=.01, lod=(0, 1)); m.box((0, -.28, .54), (.28, .006, .22), "Plain", (1, .45, .12), lod=(0, 1))
    for x in (-1, 1):
        for y in (-1, 1): m.tube([(x * .26, y * .2, .2), (x * .30, y * .24, 0)], .025, "MetalPainted", "black", 6, (0, 1))
    m.tube([(0, .12, .85), (0, .12, 2.86)], .075, "MetalPainted", "black", 12, (0, 2)); m.box((0, -.02, .02), (1.0, .9, .03), "StoneBlock", "grey", lod=(0, 1)); m.lathe((.18, -.05, .855), [(0, 0), (.09, 0), (.11, .08), (.07, .14), (.02, .16), (0, .17)], "MetalPainted", "rust", 14, (0, 0))


def fireplace(m, w=1.6):
    """Sırtı +y duvarına dayalı"""
    for x in (-1, 1): m.box((x * (w / 2 - .17), 0, .55), (.34, .5, 1.1), "StoneBlock", "ash", bev=.02, lod=(0, 2))
    m.box((0, 0, 1.22), (w + .16, .56, .12), "WoodBeam", "walnut", bev=.02, lod=(0, 2)); m.box((0, 0, 1.03), (w - .1, .48, .26), "StoneBlock", "ash", lod=(0, 2)); m.box((0, .06, 2.07), (w - .30, .38, 1.60), "StoneBlock", "ash", lod=(0, 2)); m.box((0, .22, .5), (w - .6, .05, .9), "Brick", "black", lod=(0, 1)); m.box((0, -.32, .03), (w + .2, 1.1, .06), "StoneBlock", "grey", bev=.01, lod=(0, 1))
    for i in range(4): a = -.3 + .2 * i; m.tube([(-.24, a * .3, .12 + .05 * (i % 2)), (.24, -a * .3, .14 + .07 * (i % 2))], .045, "Bark", "white", 8, (0, 1))
    for i in range(9): x = R.uniform(-.2, .2); m.face([(x - .05, .0, .16), (x + .05, .0, .16), (x + R.uniform(-.04, .04), .02, R.uniform(.3, .52))], "Plain", (1, .42, .08), lod=(0, 0))
    lampc = [(-.55, .02), (.5, -.03)]
    for x, y in lampc: m.lathe((x, y, 1.28), [(0, 0), (.045, 0), (.02, .03), (.018, .16), (0, .16)], "MetalPainted", "brass", 10, (0, 0)); m.lathe((x, y, 1.44), [(.012, 0), (.012, .10), (0, .10)], "Plain", "linen", 8, (0, 0))
    m.lathe((0, .0, 1.28), [(0, 0), (.07, 0), (.09, .10), (.05, .22), (.06, .25)], "Plain", "blue", 14, (0, 1))


def bath(m, L=1.65):
    n = 24; k = lambda t, e: math.copysign(abs(t) ** e, t)
    def ring(sx, sy, z): return [(sx * k(cos(tau * i / n), .55), sy * k(sin(tau * i / n), .55), z) for i in range(n)]
    Rr = [ring(L / 2 * a, .37 * b, z) for a, b, z in ((.86, .82, .0), (.95, .93, .2), (.98, .97, .52), (1.0, 1.0, .55), (.985, .97, .57), (.92, .86, .55), (.86, .78, .35), (.76, .66, .16), (.3, .3, .13))]
    for a, b in zip(Rr, Rr[1:]):
        for i in range(n): j = (i + 1) % n; m.face([a[i], a[j], b[j], b[i]], "Plain", "white", smooth=True, lod=(0, 1))
    m.face(Rr[-1], "Plain", "white", lod=(0, 1)); m.box((0, 0, .28), (L, .74, .56), "Plain", "white", lod=(2, 2)); m.tube([(L / 2 - .06, 0, .56), (L / 2 - .06, 0, .78), (L / 2 - .18, 0, .78), (L / 2 - .20, 0, .72)], .016, "MetalPainted", "steel", 8, (0, 1))
    for q in (-.10, .10): m.lathe((L / 2 - .06, q, .56), [(.012, 0), (.012, .08), (.028, .085), (.028, .11), (0, .11)], "MetalPainted", "steel", 8, (0, 0))


def toilet(m):
    m.lathe((0, -.10, 0), [(.12, 0), (.10, .18), (.17, .34), (.20, .40), (.20, .42), (.14, .42), (.10, .28), (0, .24)], "Plain", "white", 18, (0, 1)); m.lathe((0, -.10, .42), [(.12, 0), (.205, 0), (.205, .02), (.12, .02), (.12, 0)], "Plain", "oak", 18, (0, 0)); m.box((0, .20, .60), (.40, .18, .36), "Plain", "white", bev=.03, lod=(0, 2)); m.box((0, .10, .20), (.22, .3, .40), "Plain", "white", bev=.03, lod=(0, 1)); m.box((0, .20, .79), (.42, .20, .03), "Plain", "white", bev=.01, lod=(0, 1)); m.lathe((0, .20, .805), [(.02, 0), (.02, .01), (0, .01)], "MetalPainted", "steel", 10, (0, 0))


def basin(m):
    m.lathe((0, 0, 0), [(.10, 0), (.07, .1), (.065, .66), (.10, .74)], "Plain", "white", 14, (0, 1)); m.lathe((0, 0, .70), [(.08, 0), (.24, .12), (.27, .16), (.25, .17), (.18, .09), (0, .05)], "Plain", "white", 22, (0, 2)); m.tube([(0, .20, .86), (0, .20, .99), (0, .08, 1.0), (0, .07, .95)], .012, "MetalPainted", "steel", 8, (0, 0))


def mirror_(m, w=.5, h=.7): m.box((0, 0, 0), (w, .025, h), "WoodBeam", "walnut", bev=.008, lod=(0, 1)); m.quad((-w / 2 + .04, -.016, -h / 2 + .04), (w / 2 - .04, -.016, -h / 2 + .04), (w / 2 - .04, -.016, h / 2 - .04), (-w / 2 + .04, -.016, h / 2 - .04), "Plain", (.62, .68, .70), lod=(0, 1))


def desk(m, w=1.5, d=.75, pc=True):
    m.box((0, 0, .745), (w, d, .035), "WoodFloor", "oak", bev=.01, lod=(0, 2))
    for x in (-1, 1):
        m.box((x * (w / 2 - .22), .02, .37), (.40, d - .10, .70), "WoodBeam", "walnut", bev=.008, lod=(0, 2))
        for i in range(3): m.box((x * (w / 2 - .22), -d / 2 + .06, .15 + .22 * i), (.37, .02, .20), "WoodBeam", "oak", bev=.004, lod=(0, 1)); m.box((x * (w / 2 - .22), -d / 2 + .04, .17 + .22 * i), (.10, .014, .012), "MetalPainted", "brass", lod=(0, 0))
    m.box((0, d / 2 - .08, .45), (w - .8, .02, .5), "WoodBeam", "walnut", lod=(0, 1))
    if pc:
        m.box((.0, .16, 1.02), (.52, .06, .36), "Plain", "dark", bev=.012, lod=(0, 1)); m.box((0, .128, 1.02), (.47, .004, .30), "Plain", (.12, .22, .30), lod=(0, 1)); m.box((0, .18, .82), (.05, .04, .12), "Plain", "dark", lod=(0, 0)); m.lathe((0, .18, .763), [(.12, 0), (.12, .012), (0, .02)], "Plain", "dark", 14, (0, 0)); m.box((0, -.12, .775), (.42, .15, .02), "Plain", "dark", bev=.005, lod=(0, 0)); m.pillow((.32, -.12, .775), (.06, .10, .035), "Plain", "dark", .6, 5, lod=(0, 0))
        for i in range(4): m.box((0, .125, .92 + .05 * i), (.38 - .06 * (i % 3), .002, .012), "Plain", (.45, .75, .62), lod=(0, 0))
    papers(m, (-.45, -.08, .763)); books(m, (.52, .12, .763), 3, flat=True); old = m.M; m.M = old @ Matrix.Translation((-.58, .20, .763)); lamp(m, .42, "green"); m.M = old


def papers(m, c, n=5):
    for i in range(n): m.box((c[0] + R.uniform(-.06, .06), c[1] + R.uniform(-.06, .06), c[2] + .002 * (i + 1)), (.21, .297, .0015), "Plain", "white" if i % 3 else "linen", rot=(0, 0, R.uniform(-.5, .5)), lod=(0, 0))


def officechair(m):
    m.pillow((0, 0, .48), (.50, .48, .11), "Fabric", "dark", .3, 8, lod=(0, 2)); m.pillow((0, .22, .82), (.46, .09, .56), "Fabric", "dark", .3, 8, (-.12, 0, 0), (0, 2)); m.tube([(0, 0, .10), (0, 0, .44)], .03, "MetalPainted", "steel", 8, (0, 1)); m.tube([(0, .1, .42), (0, .26, .5), (0, .28, .7)], .02, "MetalPainted", "black", 6, (0, 0))
    for i in range(5): a = tau * i / 5; m.tube([(0, 0, .11), (.28 * cos(a), .28 * sin(a), .07)], .02, "MetalPainted", "black", 6, (0, 1)); m.lathe((.28 * cos(a), .28 * sin(a), .0), [(0, 0), (.028, .01), (.028, .05), (0, .06)], "Plain", "black", 8, (0, 0))


def cabinet(m, h=1.32, n=4, tint="olive"):
    m.box((0, 0, h / 2), (.46, .60, h), "MetalPainted", tint, bev=.008, lod=(0, 2))
    for i in range(n): z = .04 + (h - .06) * (i + .5) / n; m.box((0, -.305, z), (.43, .02, (h - .06) / n - .02), "MetalPainted", tint, bev=.004, lod=(0, 1)); m.box((0, -.33, z + .06), (.12, .02, .016), "MetalPainted", "steel", lod=(0, 0)); m.box((0, -.318, z - .02), (.10, .004, .05), "Plain", "white", lod=(0, 0))


def locker(m, n=3, tint="olive"):
    w = .38
    for i in range(n):
        x = (i - (n - 1) / 2) * w; m.box((x, 0, .92), (w - .006, .48, 1.80), "MetalPainted", tint, bev=.006, lod=(0, 2)); m.box((x, -.244, .92), (w - .03, .014, 1.74), "MetalPainted", tint, bev=.003, lod=(0, 1)); m.box((x + .13, -.258, .95), (.02, .02, .12), "MetalPainted", "steel", lod=(0, 0))
        for k in range(4): m.box((x, -.253, 1.62 - .035 * k), (.2, .004, .012), "Plain", "black", lod=(0, 0))


def workbench(m, w=2.0):
    m.box((0, 0, .86), (w, .72, .07), "WoodPlank", "oak", bev=.012, lod=(0, 2)); legs(m, w, .72, .83, .10, tint="ash"); m.box((0, 0, .22), (w - .16, .56, .03), "WoodPlank", "ash", lod=(0, 1)); m.box((0, .34, 1.35), (w, .025, .86), "WoodPlank", "ash", lod=(0, 2))
    m.box((-w / 2 + .3, -.24, .97), (.12, .26, .14), "MetalPainted", "blue", bev=.01, lod=(0, 1)); m.tube([(-w / 2 + .3, -.44, .97), (-w / 2 + .3, -.3, .97)], .012, "MetalPainted", "steel", 6, (0, 0)); m.tube([(-w / 2 + .2, -.44, .97), (-w / 2 + .4, -.44, .97)], .007, "MetalPainted", "steel", 6, (0, 0))
    for i in range(7):
        x = -w / 2 + .35 + .22 * i; k = i % 3; z = 1.52
        if k == 0: m.box((x, .315, z), (.028, .02, .24), "WoodBeam", "red", lod=(0, 0)); m.box((x, .315, z + .13), (.12, .03, .035), "MetalPainted", "steel", lod=(0, 0))
        elif k == 1: m.box((x, .32, z), (.03, .008, .24), "MetalPainted", "steel", lod=(0, 0)); m.lathe((x, .322, z + .13), [(.03, 0), (.03, -.01), (0, -.01)], "MetalPainted", "steel", 8, (0, 0), "Y")
        else: m.tube([(x, .32, z - .12), (x, .32, z - .02)], .014, "Plain", "orange", 6, (0, 0)); m.tube([(x, .32, z - .02), (x, .32, z + .12)], .005, "MetalPainted", "steel", 5, (0, 0))
    m.box((w / 2 - .4, .05, 1.0), (.42, .22, .20), "MetalPainted", "red", bev=.012, lod=(0, 1)); m.lathe((.1, .1, .895), [(0, 0), (.05, 0), (.05, .13), (0, .13)], "MetalPainted", "steel", 10, (0, 0)); m.lathe((.24, .05, .895), [(0, 0), (.045, 0), (.02, .14), (.004, .2)], "MetalPainted", "yellow", 10, (0, 0))


def rack(m, w=2.0, h=2.2, d=.6):
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * (w / 2 - .02), y * (d / 2 - .02), h / 2), (.045, .045, h), "MetalPainted", "blue", lod=(0, 1), along=2)
    for i in range(4):
        z = .12 + .66 * i; m.box((0, 0, z), (w, d, .035), "WoodPlank", "ash", lod=(0, 2)); [m.box((0, y * (d / 2), z - .03), (w, .03, .09), "MetalPainted", "orange", lod=(0, 1)) for y in (-1, 1)]
        u = -w / 2 + .1
        while i < 3 and u < w / 2 - .35: s = (R.uniform(.28, .5), R.uniform(.34, .5), R.uniform(.22, .48)); box_(m, (u + s[0] / 2, 0, z + .018), s, R.choice(("oak", "oak", "olive", "blue"))); u += s[0] + .04


def generator(m):
    m.box((0, 0, .12), (2.6, 1.15, .24), "Concrete", "grey", lod=(0, 2)); m.box((-.55, 0, .75), (1.3, .80, .95), "MetalPainted", "yellow", bev=.03, lod=(0, 2)); m.lathe((.12, 0, .74), [(0, 0), (.42, 0), (.44, .03), (.44, .85), (.42, .88), (.16, .90), (.16, 1.0), (0, 1.0)], "MetalPainted", "green", 26, (0, 2), "X")
    for i in range(10): a = tau * i / 10; m.box((.56, .45 * cos(a), .74 + .45 * sin(a)), (.76, .03, .03), "MetalPainted", "green", rot=(a, 0, 0), lod=(0, 0))
    for i in range(6): m.lathe((-1.02 + .19 * i, 0, 1.22), [(.07, 0), (.07, .12), (.05, .14), (0, .14)], "MetalPainted", "steel", 10, (0, 1))
    m.tube([(-1.0, -.3, 1.2), (-1.0, -.3, 1.7), (-.6, -.3, 1.8), (-.6, -.3, 2.85)], .07, "MetalRust", "white", 10, (0, 1)); m.box((-.55, -.42, .80), (.5, .06, .34), "MetalPainted", "dark", bev=.01, lod=(0, 1))
    for k in (-.14, 0, .14): m.lathe((-.55 + k, -.452, .86), [(0, -.012), (.05, -.012), (.055, 0)], "Plain", "white", 12, (0, 0), "Y")


def panel_(m, n=3):
    for i in range(n):
        x = (i - (n - 1) / 2) * .82; m.box((x, 0, 1.05), (.80, .50, 2.10), "MetalPainted", "grey", bev=.01, lod=(0, 2)); m.box((x, -.255, 1.05), (.74, .015, 1.98), "MetalPainted", "grey", bev=.004, lod=(0, 1))
        for j in range(3): m.lathe((x - .2 + .2 * j, -.268, 1.68), [(0, -.012), (.07, -.012), (.078, 0)], "Plain", "white", 14, (0, 0), "Y"); m.lathe((x - .2 + .2 * j, -.268, 1.42), [(0, -.02), (.018, -.015), (.02, 0)], "Plain", ("red", "yellow", "green")[j], 8, (0, 0), "Y")
        m.box((x, -.275, 1.12), (.42, .02, .16), "Plain", "yellow", lod=(0, 0)); m.box((x + .30, -.28, .95), (.03, .03, .2), "MetalPainted", "black", lod=(0, 0))


def pew(m, w=2.3):
    m.box((0, 0, .44), (w, .40, .04), "WoodFloor", "walnut", bev=.01, lod=(0, 2)); m.box((0, .20, .72), (w, .035, .56), "WoodPlank", "walnut", rot=(-.12, 0, 0), lod=(0, 2)); m.box((0, .30, .80), (w, .16, .025), "WoodBeam", "walnut", lod=(0, 1))
    for x in (-1, 1): m.box((x * w / 2, .04, .47), (.05, .50, .94), "WoodBeam", "walnut", bev=.012, lod=(0, 2))


def altar(m):
    m.box((0, 0, .08), (3.2, 1.7, .16), "StoneBlock", "white", bev=.02, lod=(0, 2)); m.box((0, .1, .62), (1.7, .7, .92), "StoneBlock", "ash", bev=.02, lod=(0, 2)); m.box((0, .1, 1.10), (1.95, .85, .07), "StoneBlock", "white", bev=.02, lod=(0, 1)); m.box((0, .1, 1.142), (.7, .87, .008), "Fabric", "white", lod=(0, 1)); m.box((0, -.33, .95), (.7, .008, .40), "Fabric", "white", lod=(0, 1))
    m.box((0, .38, 1.65), (.05, .05, .9), "MetalPainted", "brass", bev=.008, lod=(0, 1)); m.box((0, .38, 1.82), (.44, .05, .05), "MetalPainted", "brass", bev=.008, lod=(0, 1))
    for x in (-.7, .7): m.lathe((x, .1, 1.14), [(0, 0), (.07, 0), (.02, .04), (.02, .26), (.05, .28), (0, .29)], "MetalPainted", "brass", 12, (0, 0)); m.lathe((x, .1, 1.42), [(.02, 0), (.02, .22), (0, .22)], "Plain", "linen", 8, (0, 0))


def till(m, w=2.0):
    m.box((0, 0, .50), (w, .62, 1.0), "WoodPlank", "oak", lod=(0, 2)); m.box((0, 0, 1.02), (w + .06, .70, .05), "WoodFloor", "walnut", bev=.012, lod=(0, 2)); m.box((-.45, .02, 1.15), (.38, .36, .20), "MetalPainted", "dark", bev=.02, lod=(0, 1)); m.box((-.45, .06, 1.32), (.26, .04, .16), "Plain", "dark", rot=(-.3, 0, 0), lod=(0, 1)); m.box((-.45, .036, 1.32), (.22, .004, .11), "Plain", (.3, .7, .5), rot=(-.3, 0, 0), lod=(0, 0))
    m.lathe((.3, .05, 1.045), [(0, 0), (.10, 0), (.12, .16), (.08, .18), (0, .19)], "Plain", "red", 14, (0, 0)); m.box((.65, .05, 1.10), (.30, .22, .10), "MetalPainted", "steel", bev=.01, lod=(0, 0))


def sacks(m, n=5):
    for i in range(n): m.pillow(((i % 2) * .5 - .25, (i // 2 % 2) * .34 - .17, .14 + .24 * (i // 4)), (.62, .40, .28), "Fabric", (.72, .60, .42), .5, 8, (0, 0, R.uniform(-.3, .3)), (0, 2))


def boiler(m):
    m.lathe((0, 0, .1), [(0, 0), (.30, 0), (.32, .04), (.32, 1.35), (.24, 1.48), (0, 1.52)], "MetalPainted", "blue", 22, (0, 2)); [m.tube([(.2 * cos(a), .2 * sin(a), 0), (.2 * cos(a), .2 * sin(a), .12)], .03, "MetalPainted", "black", 6, (0, 1)) for a in (0, 2.1, 4.2)]
    m.tube([(0, 0, 1.6), (0, 0, 2.3), (0, .3, 2.5), (0, .5, 2.5)], .06, "MetalPainted", "steel", 10, (0, 1)); m.tube([(.33, 0, .5), (.48, 0, .5), (.48, 0, 2.5)], .024, "MetalPainted", "rust", 8, (0, 1)); m.tube([(.33, .1, 1.2), (.56, .1, 1.2), (.56, .1, 2.5)], .024, "MetalPainted", "blue", 8, (0, 1)); m.box((0, -.32, .5), (.24, .08, .28), "MetalPainted", "dark", bev=.01, lod=(0, 1)); m.lathe((0, -.33, 1.1), [(0, -.02), (.05, -.02), (.05, 0)], "Plain", "white", 12, (0, 0), "Y")


def pendant(m, c, shade="linen", h=.7):
    x, y, z = c; m.tube([(x, y, z), (x, y, z - h)], .005, "Plain", "black", 4, (0, 0)); m.lathe((x, y, z - h - .16), [(.20, 0), (.08, .14), (.03, .17), (0, .17)], "MetalPainted", shade, 18, (0, 1)); m.lathe((x, y, z - h - .16), [(0, .01), (.045, .03), (.045, .07), (.02, .12)], "Plain", (1, .92, .7), 10, (0, 0))


def shelf(m, w=.9, what="mix"):
    m.box((0, 0, 0), (w, .22, .03), "WoodBeam", "oak", bev=.005, lod=(0, 1)); [m.box((x * w * .35, .04, -.07), (.03, .14, .10), "WoodBeam", "oak", lod=(0, 0)) for x in (-1, 1)]
    for i in range(int(w / .13)):
        x = -w / 2 + .09 + .13 * i; k = (i + len(what)) % 4; jar(m, (x, 0, .015), R.choice(("orange", "linen", "rust", "green"))) if k == 0 else mug(m, (x, 0, .015), R.choice(("white", "teal", "ochre"))) if k == 1 else bottle(m, (x, 0, .015), R.choice(("green", "brown", "blue")), .24) if k == 2 else m.lathe((x, 0, .015), [(0, 0), (.04, 0), (.055, .05), (.05, .09)], "Plain", R.choice(("white", "mint")), 10, (0, 0))


def plant(m, h=.9):
    m.lathe((0, 0, 0), [(0, 0), (.13, 0), (.18, .28), (.19, .30), (.16, .30), (.15, .26), (0, .26)], "RoofTile", "white", 16, (0, 1)); r = random.Random(h)
    for i in range(16):
        a = i * 2.4; L = h * r.uniform(.5, .9); d = V((cos(a), sin(a), 0)); q = V((-sin(a), cos(a), 0)); p0 = V((0, 0, .26)); p1 = p0 + d * L * .25 + V((0, 0, L * .6)); p2 = p0 + d * L * .62 + V((0, 0, L * .62)); w = .055
        for s in (1, -1):
            for A, B, wa, wb in ((p0, p1, .01, w), (p1, p2, w, .004)): f = [A - q * wa, A + q * wa, B + q * wb, B - q * wb]; m.face(f[::s], "Plain", (.20 + .06 * (i % 3), .42, .16), lod=(0, 1), smooth=True)


def divide(m, a, b, doors=(), h=2.86, mat="Paint", tint="cream"):
    """İnce bölme duvarı; doors: (s0, s1)"""
    m.wall(a, b, 0, h, mat, mat, [(p, q, 0, 2.08) for p, q in doors], .10, tint, tint, lod=(0, 1)); t = (V((*b, 0)) - V((*a, 0))).normalized(); n = V((t.y, -t.x, 0)); yaw = atan2(t.y, t.x)
    old = m.M; m.M = old @ Matrix.Translation(V((*a, 0))) @ Matrix.Rotation(yaw, 4, "Z")
    for p, q in doors:
        for x in (p, q): m.box((x, .05, 1.04), (.07, .14, 2.08), "WoodBeam", "white", bev=.006, lod=(0, 1), along=2)
        m.box(((p + q) / 2, .05, 2.10), (q - p + .14, .14, .08), "WoodBeam", "white", bev=.006, lod=(0, 1))
    for y in (-.008, .108):
        s = 0; L = (V((*b, 0)) - V((*a, 0))).length
        for p, q in [*doors, (L, L)]: 
            if p - s > .1: m.box(((s + p) / 2, y, .06), (p - s - .06, .016, .12), "WoodBeam", "white", lod=(0, 0))
            s = q
    m.M = old


def leaf(m, c, yaw, w=.84, tint="white"):
    """Açık duran iç kapı kanadı; c menteşe"""
    old = m.M; m.M = old @ Matrix.Translation(V((*c, 0))) @ Matrix.Rotation(radians(yaw), 4, "Z"); m.box((w / 2, 0, 1.03), (w, .04, 2.02), "WoodBeam", tint, bev=.004, lod=(0, 1), along=2)
    for q in (-1, 1):
        for z, h in ((1.5, .84), (.55, .78)): m.box((w / 2, q * .022, z), (w - .24, .012, h), "WoodBeam", tint, bev=.005, lod=(0, 0), along=2)
        m.tube([(w - .08, 0, 1.02), (w - .08, q * .05, 1.02), (w - .18, q * .055, 1.02)], .009, "MetalPainted", "brass", 6, (0, 0))
    m.block((w / 2, 0, 1.03), (w, .05, 2.02)); m.M = old


# ------------------------------------------------------------------ kat modülleri
XW, YS = 3.73, -3.37
H = 2.86


def g_lounge(m):
    at(m, (-2.35, 1.55), 180, fireplace, size=(1.0, .1, .1), solid=False) if 0 else None
    at(m, (-3.46, -.55), 90, fireplace, item="şömine", size=(1.76, .56, 2.8)); at(m, (-1.75, -2.35), 180, sofa, 1.9, item="koltuk", size=(1.95, .92, .8)) if 0 else None
    at(m, (-1.75, -.75), 0, rug, 1.9, 1.5); at(m, (-1.55, -2.68), 180, sofa, 1.75, "teal", item="kanepe", size=(1.78, .92, .85)); at(m, (-1.9, -1.35), 0, coffee, item="sehpa", size=(1.0, .52, .42)); at(m, (-1.55, .55), -12, sofa, .92, "ochre", item="berjer", size=(.95, .92, .85))
    at(m, (-3.4, -3.05), 0, floorlamp, item="abajur", size=(.36, .36, 1.6)); at(m, (3.43, .30), -90, counter, 2.4, "cdsoc", item="tezgâh", size=(2.4, .60, .93)); at(m, (3.56, -.40, 1.95), -90, uppers, .92, 2); at(m, (3.41, -1.28), -90, fridge, item="buzdolabı", size=(.64, .64, 1.8))
    at(m, (1.85, -2.05), 0, table_, 1.5, .85, .76, "oak", "red", item="masa", size=(1.5, .85, .76))
    for x, y, a in ((1.5, -2.72, 180), (2.25, -2.72, 180), (1.5, -1.38, 0), (2.25, -1.38, 0)): at(m, (x, y), a + R.uniform(-9, 9), chair, item="sandalye", size=(.42, .42, .9), solid=False)
    for x, y in ((1.5, -2.3), (2.25, -2.3), (1.5, -1.8), (2.25, -1.8)): plate(m, (x, y, .762)); mug(m, (x + .2, y + .08, .762), "teal")
    pendant(m, (1.85, -2.05, H)); pendant(m, (-1.8, -.9, H), "teal", .35); at(m, (-3.70, 1.72, 1.55), 90, picture, .8, .55, 1); at(m, (3.70, -2.9, 1.6), -90, picture, .5, .6, 2); at(m, (-3.42, 1.72), 0, plant, .9, item="saksı", size=(.4, .4, .9))


def g_farm(m):
    at(m, (-3.40, .15), 90, stove, item="soba", size=(.72, .62, 1.0)); at(m, (-3.43, -1.75), 90, counter, 2.3, "csdc", "linen", "walnut", item="tezgâh", size=(2.3, .60, .93)); at(m, (-3.56, -.64, 1.75), 90, shelf, .5)
    at(m, (2.0, -.95), 90, table_, 2.2, .95, .76, "walnut", "linen", item="masa", size=(2.2, .95, .76))
    for y in (-1.7, -.95, -.2): at(m, (1.30, y), 90 + R.uniform(-8, 8), chair, "oak", item="sandalye", size=(.42, .42, .9), solid=False); at(m, (2.72, y), -90 + R.uniform(-8, 8), chair, "oak", item="sandalye", size=(.42, .42, .9), solid=False)
    for y in (-1.7, -.95, -.2): plate(m, (1.78, y, .762)); plate(m, (2.24, y, .762)); 
    m.lathe((2.0, -1.3, .762), [(0, 0), (.06, 0), (.11, .07), (.10, .08), (.05, .02), (0, .015)], "WoodBeam", "oak", 14, (0, 0)); [m.lathe((2.0 + .05 * cos(i * 2), -1.3 + .05 * sin(i * 2), .79), [(0, 0), (.035, .02), (.035, .05), (0, .07)], "Plain", "red", 8, (0, 0)) for i in range(3)]
    at(m, (3.55, -.64), -90, bookcase, 1.2, 1.95, .34, "oak", "jars", item="kiler", size=(1.2, .34, 1.95)); at(m, (3.35, -2.95), 0, cask, .30, .7, item="fıçı", size=(.62, .7, .75)); at(m, (-1.75, -2.9), 0, sacks, item="çuval", size=(1.0, .75, .55)); pendant(m, (2.0, -.95, H), "rust", .8); at(m, (-3.70, 1.72, 1.6), 90, picture, .7, .5, 0)
    at(m, (-1.7, -.35), 0, rug, 1.5, 1.2); at(m, (-1.75, .1), 20, sofa, .9, "rust", item="berjer", size=(1.05, 1.05, .85))


def g_shop(m):
    at(m, (-2.3, -2.35), 0, till, 1.9, item="kasa", size=(1.96, .70, 1.05)); at(m, (-2.35, -2.98), 180, officechair, item="koltuk", size=(.5, .5, 1.05), solid=False) if 0 else None
    for y in (-.9, .55):
        for x in (-2.55,): at(m, (x, y - .16), 0, bookcase, 1.7, 1.5, .30, "ash", "goods", item="reyon", size=(1.7, .30, 1.5)); at(m, (x, y + .16), 180, bookcase, 1.7, 1.5, .30, "ash", "goods", item="reyon", size=(1.7, .30, 1.5))
    for y, w, h in ((-2.12, 1.55, .88), (-.64, 1.32, 2.1), (.80, 1.45, .88)): at(m, (3.55, y), -90, bookcase, w, h, .32, "ash", "goods", item="reyon", size=(w, .32, h))
    at(m, (1.85, -1.75), 90, bookcase, 1.5, 1.5, .30, "ash", "goods", item="reyon", size=(1.5, .30, 1.5)); at(m, (2.15, -1.75), -90, bookcase, 1.5, 1.5, .30, "ash", "goods", item="reyon", size=(1.5, .30, 1.5)); at(m, (2.0, .55), 0, crate, (.9, .7, .6), item="sebze", size=(.9, .7, .6))
    for i in range(12): m.lathe((1.7 + .2 * (i % 4), .35 + .2 * (i // 4), .60), [(0, 0), (.06, .02), (.075, .07), (.05, .12), (0, .13)], "Plain", ("red", "orange", "ochre")[i // 4], 8, (0, 0))
    for x in (-2, 2): m.box((x, -.8, H - .05), (.18, 2.4, .06), "Plain", (1, .98, .9), lod=(0, 1))


def g_office(m):
    at(m, (-2.35, -.75), 180, desk, item="masa", size=(1.5, .75, .78)); at(m, (-2.35, -1.62), 160, officechair, item="koltuk", size=(.56, .56, 1.05), solid=False); at(m, (2.35, -1.05), 180, desk, item="masa", size=(1.5, .75, .78)); at(m, (2.35, -1.95), 190, officechair, item="koltuk", size=(.56, .56, 1.05), solid=False)
    for y in (.15, .68, 1.21): at(m, (-3.42, y), 90, cabinet, item="dosya", size=(.46, .62, 1.32))
    at(m, (3.55, -.64), -90, bookcase, 1.3, 2.1, .32, "walnut", item="kitaplık", size=(1.3, .32, 2.1)); at(m, (3.42, .62), -90, cabinet, item="dosya", size=(.46, .62, 1.32))
    at(m, (-3.72, -.64, 1.7), 90, noticeboard); at(m, (3.4, -3.05), 0, plant, 1.1, item="saksı", size=(.4, .4, 1.1)); at(m, (-3.35, -3.0), 0, bookcase, .7, 1.2, .34, "walnut", item="kitaplık", size=(.7, .34, 1.2))
    for x in (-2.3, 2.3): m.box((x, -.9, H - .05), (1.2, .20, .06), "Plain", (1, .98, .9), lod=(0, 1))
    at(m, (-1.75, .85), 0, chair, item="sandalye", size=(.42, .42, .9)); at(m, (1.75, .55), 0, chair, item="sandalye", size=(.42, .42, .9))


def noticeboard(m):
    m.box((0, 0, 0), (1.4, .03, .9), "WoodBeam", "oak", bev=.008, lod=(0, 1)); m.box((0, -.016, 0), (1.32, .006, .82), "Fabric", "ochre", lod=(0, 1))
    for i in range(9): m.box((-.5 + .25 * (i % 5) + R.uniform(-.04, .04), -.022 - .0006 * i, .2 - .38 * (i // 5) + R.uniform(-.05, .05)), (R.uniform(.14, .22), .002, R.uniform(.18, .28)), "Plain", R.choice(("white", "linen", "mint", "ochre")), rot=(0, R.uniform(-.1, .1), 0), lod=(0, 0))
    for a, b in (((-.45, .2), (.1, .25)), ((.1, .25), (.45, -.1)), ((-.45, .2), (-.2, -.2))): m.tube([(a[0], -.032, a[1]), (b[0], -.032, b[1])], .003, "Plain", "red", 4, (0, 0))


def g_work(m):
    at(m, (-3.33, -.6), 90, workbench, 2.4, item="tezgâh", size=(2.4, .76, 1.7)); at(m, (3.40, -.64), -90, rack, 1.36, item="raf", size=(1.36, .62, 2.2)); at(m, (2.2, -2.75), 6, crate, (.95, .7, .7), item="kasa", size=(1.05, .8, .7)); at(m, (3.2, -2.75), -4, crate, (.7, .7, .55), "ash", item="kasa", size=(.78, .78, .55))
    for x, y, c in ((-3.35, -2.95, "olive"), (-2.7, -3.02, "rust"), (-3.38, 1.05, "blue")): at(m, (x, y), 0, barrel, c, item="varil", size=(.6, .6, .88))
    at(m, (1.9, .55), 0, sacks, 6, item="çuval", size=(1.0, .75, .6)); at(m, (-1.75, -2.35), 25, crate, (.6, .6, .5), item="kasa", size=(.78, .78, .5)); [m.box((x, -.8, H - .05), (.2, 1.8, .07), "Plain", (1, .98, .9), lod=(0, 1)) for x in (-1.9, 1.9)]


def g_nave(m):
    for i in range(3):
        for x in (-2.35, 2.35): at(m, (x, -1.9 + 1.2 * i), 180, pew, item="sıra", size=(2.35, .62, 1.0))
    at(m, (0, 2.35), 0, altar, item="sunak", size=(3.2, 1.7, 1.2)); at(m, (2.7, 2.2), 0, lectern, item="kürsü", size=(.55, .45, 1.2))
    m.box((0, -.7, .008), (1.1, 5.0, .012), "Fabric", "red", lod=(0, 2))
    for y in (-1.6, .8):
        m.tube([(0, y, 5.6), (0, y, 3.6)], .012, "MetalPainted", "black", 5, (0, 1)); P = [(.5 * cos(tau * i / 16), y + .5 * sin(tau * i / 16), 3.5) for i in range(16)]; m.tube(P, .022, "MetalPainted", "black", 6, (0, 1), close=True)
        for i in range(8): a = tau * i / 8; m.lathe((.5 * cos(a), y + .5 * sin(a), 3.5), [(.018, 0), (.018, .14), (0, .15)], "Plain", (1, .95, .8), 7, (0, 0))
        for i in range(4): a = tau * i / 4; m.tube([(.5 * cos(a), y + .5 * sin(a), 3.52), (0, y, 4.1)], .006, "MetalPainted", "black", 4, (0, 0))


def lectern(m): m.box((0, 0, .55), (.10, .10, 1.0), "WoodBeam", "walnut", bev=.01, lod=(0, 1), along=2); m.box((0, 0, .03), (.45, .40, .06), "WoodBeam", "walnut", bev=.012, lod=(0, 1)); m.box((0, 0, 1.08), (.52, .40, .03), "WoodFloor", "walnut", rot=(.35, 0, 0), bev=.006, lod=(0, 1)); m.box((0, -.01, 1.11), (.34, .24, .04), "Plain", "white", rot=(.35, 0, 0), lod=(0, 0))


def g_barracks(m):
    for y in (-2.2, .1): at(m, (-3.2, y), 0, bunk, item="ranza", size=(.96, 2.02, 1.85)); at(m, (3.2, y), 0, bunk, item="ranza", size=(.96, 2.02, 1.85))
    at(m, (-1.9, 3.1), 0, locker, 4, item="dolap", size=(1.52, .5, 1.82)); at(m, (1.9, 3.1), 0, locker, 4, item="dolap", size=(1.52, .5, 1.82)); at(m, (0, 1.95), 0, table_, 1.6, .8, .76, "ash", item="masa", size=(1.6, .8, .76)); at(m, (-.4, 1.95, .762), 0, mapsheet)
    for x in (-.45, .45): at(m, (x, 2.62), 0, chair, item="sandalye", size=(.42, .42, .9), solid=False)
    for y in (-2.2, .1): at(m, (-2.35, y - .3), 90, crate, (.8, .42, .4), "olive", item="sandık", size=(.8, .42, .4)); at(m, (2.35, y - .3), 90, crate, (.8, .42, .4), "olive", item="sandık", size=(.8, .42, .4))
    at(m, (-3.5, 2.0), 0, barrel, "olive", item="varil", size=(.44, .6, .88)); [m.box((0, y, H - .02), (.18, 1.4, .06), "Plain", (1, .98, .9), lod=(0, 1)) for y in (-2, .8)]


def mapsheet(m):
    m.box((.35, 0, .001), (.95, .62, .002), "Plain", "linen", lod=(0, 0))
    for i in range(6): m.box((R.uniform(0, .7), R.uniform(-.2, .2), .003), (R.uniform(.1, .4), .006, .001), "Plain", R.choice(("blue", "red", "olive")), rot=(0, 0, R.uniform(-1, 1)), lod=(0, 0))


def g_power(m):
    at(m, (-2.35, -.55), 90, generator, item="jeneratör", size=(2.6, 1.15, 1.3)); at(m, (3.42, -.64), -90, panel_, 2, item="pano", size=(1.66, .55, 2.12)); at(m, (1.85, -2.75), 0, crate, (.8, .6, .5), item="kasa", size=(.8, .6, .5)); at(m, (3.3, 1.22), 0, barrel, "red", item="varil", size=(.6, .6, .88)); at(m, (-3.35, -2.85), 0, barrel, "blue", item="varil", size=(.6, .6, .88))
    for y in (-2.9, -2.6): m.tube([(-3.62, y, 2.6), (3.6, y, 2.6)], .05, "MetalPainted", "steel", 10, (0, 1))
    m.box((0, -2.2, 2.72), (7.3, .34, .06), "MetalPainted", "grey", lod=(0, 1)); [m.tube([(-3.6, -2.3 + .05 * i, 2.76), (3.6, -2.3 + .05 * i, 2.76)], .016, "Plain", ("black", "red", "blue", "black")[i], 5, (0, 0)) for i in range(4)]
    m.box((2.0, -.7, .006), (.10, 3.4, .008), "Plain", "yellow", lod=(0, 1))


def upper(m, split=.1):
    """Koridor + iki oda. Koridor y 1.15..2.25; güney odaları kapılarla açılır."""
    divide(m, (XW, 1.10), (-XW, 1.10), ((1.0, 1.86), (5.35, 6.21))); divide(m, (split, 1.10), (split, YS))
    leaf(m, (XW - 1.02, 1.02), -96); leaf(m, (XW - 6.19, 1.02), -84); pendant(m, (0, 1.65, H), "linen", .25)
    m.face([(-3.4, 1.35, .010), (3.4, 1.35, .010), (3.4, 2.05, .010), (-3.4, 2.05, .010)], "Fabric", "rust", lod=(0, 1)); at(m, (0.1, 1.21, 1.6), 180, picture, .6, .8, 2)


def u_bedrooms(m):
    upper(m); at(m, (-2.55, -2.28), 180, bed, 1.5, 2.05, "teal", item="yatak", size=(1.56, 2.08, .9)); at(m, (-1.47, -3.10), 180, dresser, .46, .55, .40, "oak", 2, 1, item="komodin", size=(.48, .42, .56)); at(m, (-1.47, -3.10, .57), 0, lamp)
    at(m, (-.28, -1.15), -90, wardrobe, 1.4, item="dolap", size=(1.42, .62, 2.08)); at(m, (-3.45, -.62), 90, dresser, 1.1, item="şifonyer", size=(1.12, .50, .83)); at(m, (-3.71, -.62, 1.45), 90, mirror_); at(m, (-1.75, -.55), 90, rug, 1.2, 1.5)
    at(m, (3.18, -2.30), 180, bed, .95, 2.0, "red", item="yatak", size=(1.02, 2.04, .9)); at(m, (1.05, -2.98), 180, desk, 1.3, .62, False, item="masa", size=(1.3, .66, .78)); at(m, (1.05, -2.25), 0, chair, item="sandalye", size=(.42, .42, .9), solid=False); at(m, (.42, -.55), 90, bookcase, 1.1, 1.9, .30, "oak", item="kitaplık", size=(1.1, .32, 1.92)); at(m, (3.42, .2), -90, dresser, .9, item="şifonyer", size=(.94, .5, .83)); at(m, (2.0, -.9), 0, rug, 1.4, 1.1)
    pendant(m, (-1.9, -1.2, H), "linen", .3); pendant(m, (2.0, -1.2, H), "red", .3)


def u_bath(m):
    upper(m, .6); at(m, (-2.55, -2.28), 180, bed, 1.5, 2.05, "olive", item="yatak", size=(1.56, 2.08, .9)); at(m, (.22, -1.4), -90, wardrobe, 1.5, item="dolap", size=(1.52, .62, 2.08)); at(m, (-3.45, .15), 90, dresser, 1.1, item="şifonyer", size=(1.12, .50, .83)); at(m, (-1.35, -3.06), 180, dresser, .5, .55, .42, "oak", 2, 1, item="komodin", size=(.5, .44, .56)); at(m, (-1.35, -3.06, .57), 0, lamp); at(m, (-1.4, -.9), 0, rug, 1.6, 1.2)
    x0, x1, y0, y1 = .62, XW, YS, 1.0; m.quad((x0, y0, .008), (x1, y0, .008), (x1, y1, .008), (x0, y1, .008), "TileCeramic", "mint", lod=(0, 1))
    for a, b in (((x0, y1), (x0, y0)), ((x0, y0), (x1, y0)), ((x1, y0), (x1, y1))):
        if a[1] == b[1]: continue   # pencere duvarları açık kalır
        if a[0] == x1: continue
        A, B = V((*a, 0)), V((*b, 0)); m.quad(A + V((.004, 0, 0)), B + V((.004, 0, 0)), B + V((.004, 0, 1.4)), A + V((.004, 0, 1.4)), "TileCeramic", "white", lod=(0, 1))
    at(m, (2.75, -2.92), 0, bath, item="küvet", size=(1.7, .78, .58)); at(m, (3.38, -1.2), -90, toilet, item="klozet", size=(.42, .66, .82)); at(m, (3.42, -.25), -90, basin, item="lavabo", size=(.55, .55, .9)); at(m, (3.71, -.25, 1.55), -90, mirror_); at(m, (.90, -2.2), 90, wardrobe, .7, 1.7, .4, "mint", item="dolap", size=(.74, .46, 1.75)); at(m, (2.4, -1.75), 0, bathmat)
    m.tube([(.68, -1.35, 1.1), (.68, -.55, 1.1)], .012, "MetalPainted", "steel", 6, (0, 0)); m.box((.69, -.95, .80), (.02, .5, .62), "Fabric", "teal", bev=.008, lod=(0, 1)); pendant(m, (2.2, -1.2, H), "white", .15); pendant(m, (-1.9, -1.2, H), "linen", .3)


def bathmat(m): m.pillow((0, 0, .015), (.8, .5, .03), "Fabric", "teal", .1, 6, lod=(0, 1))


def u_office(m):
    upper(m, -.9); at(m, (-2.3, -1.6), 180, desk, item="masa", size=(1.5, .75, .78)); at(m, (-2.3, -2.45), 170, officechair, item="koltuk", size=(.56, .56, 1.05), solid=False); at(m, (-3.55, -.64), 90, bookcase, 1.3, 2.1, item="kitaplık", size=(1.3, .32, 2.1)); at(m, (-1.12, -2.2), -90, bookcase, 1.8, 2.1, item="kitaplık", size=(1.8, .32, 2.1)); at(m, (-2.2, -.6), 0, rug, 1.5, 1.0)
    at(m, (2.0, -1.55), 0, table_, 2.0, 1.0, .76, "walnut", item="toplantı", size=(2.0, 1.0, .76)); at(m, (1.7, -1.55, .762), 0, mapsheet)
    for x in (1.4, 2.0, 2.6): at(m, (x, -.75), 0, chair, item="sandalye", size=(.42, .42, .9), solid=False); at(m, (x, -2.35), 180, chair, item="sandalye", size=(.42, .42, .9), solid=False)
    at(m, (-.82, -1.0, 1.65), 90, noticeboard); [at(m, (3.42, y), -90, cabinet, item="dosya", size=(.46, .62, 1.32)) for y in (-.88, -.38)]; [m.box((x, -1.5, H - .05), (1.2, .20, .06), "Plain", (1, .98, .9), lod=(0, 1)) for x in (-2, 2)]


def u_store(m):
    for sg in (-1, 1): at(m, (sg * 3.38, -.64), -90 * sg, rack, 1.36, item="raf", size=(1.36, .62, 2.2)); at(m, (sg * 3.2, .62), 0, crate, (.8, .7, .7), item="kasa", size=(.88, .78, .7))
    at(m, (-1.2, -2.6), 4, crate, (1.0, .8, .75), item="kasa", size=(1.1, .9, .75)); at(m, (-1.2, -2.6, .75), 22, crate, (.6, .5, .4), "ash"); at(m, (1.3, -2.4), -8, crate, (.9, .7, .6), item="kasa", size=(1.05, .85, .6)); at(m, (1.2, -.4), 0, sacks, 7, item="çuval", size=(1.0, .75, .6)); at(m, (-1.3, -.2), 90, workbench, 1.6, item="tezgâh", size=(1.6, .76, 1.7)); at(m, (2.2, 1.0), 0, barrel, "rust", item="varil", size=(.6, .6, .88)); [m.box((x, -.9, H - .05), (.2, 1.8, .07), "Plain", (1, .98, .9), lod=(0, 1)) for x in (-2, 2)]


def a_attic(m):
    at(m, (-2.4, -1.35), 12, crate, (1.0, .6, .55), item="sandık", size=(1.15, .85, .55)); at(m, (-3.35, -2.35), -5, crate, (.6, .6, .5), "ash", item="kasa", size=(.68, .68, .5)); at(m, (-3.25, .6), 90, bookcase, 1.1, 1.25, .30, "walnut", item="kitaplık", size=(1.1, .32, 1.25)); at(m, (2.6, -1.9), 90, bed, .9, 1.95, "linen", item="yatak", size=(.98, 2.0, .9)); at(m, (2.5, .55), 30, sofa, .9, "rust", item="berjer", size=(1.2, 1.2, .85)); at(m, (-.6, -2.2), 0, dresser, 1.0, item="şifonyer", size=(1.05, .5, .83)); at(m, (.6, -.4), 0, rug, 1.6, 1.2)
    [box_(m, c, s) for c, s in (((-1.5, .8, 0), (.5, .4, .35)), ((-1.45, .8, .35), (.4, .34, .28)), ((1.2, -2.6, 0), (.45, .45, .4)))]; m.items += [("kutu", V((-1.75, .6, 0)), V((-1.25, 1.0, .63))), ("kutu", V((.97, -2.83, 0)), V((1.43, -2.37, .4)))]
    m.tube([(0, 0, 4.0), (0, 0, 3.2)], .005, "Plain", "black", 4, (0, 0)); m.lathe((0, 0, 3.05), [(0, 0), (.05, .03), (.05, .08), (.02, .14)], "Plain", (1, .92, .7), 10, (0, 0))


def b_cellar(m):
    for y in (-2.45, -1.0, .45): at(m, (3.52, y), -90, bookcase, 1.4, 1.9, .36, "ash", "jars", item="kavanoz", size=(1.4, .36, 1.9))
    for y in (-2.4, -1.35, -.3): at(m, (-3.1, y), 90, cask, item="fıçı", size=(.75, .95, .9))
    at(m, (-3.2, 1.0), 0, boiler, item="kazan", size=(.7, .7, 1.6)); at(m, (1.3, -2.8), 0, sacks, 7, item="çuval", size=(1.0, .75, .6)); at(m, (-1.0, -2.85), 5, crate, (.9, .7, .6), item="kasa", size=(1.0, .8, .6)); at(m, (.2, -.4), 0, table_, 1.3, .7, .76, "ash", item="masa", size=(1.3, .7, .76)); at(m, (.0, -.4, .762), 0, lamp, .36)
    [m.box((0, y, H - .28), (7.4, .16, .2), "WoodBeam", "walnut", lod=(0, 1)) for y in (-2.2, -.4, 1.4)]


def b_bunker(m):
    at(m, (-3.2, -2.2), 0, bunk, item="ranza", size=(.96, 2.02, 1.85)); at(m, (-3.42, -.4), 90, locker, 3, item="dolap", size=(1.14, .5, 1.82)); at(m, (3.38, -1.9), -90, rack, 2.2, item="raf", size=(2.2, .62, 2.2)); at(m, (3.34, .45), -90, workbench, 1.8, item="tezgâh", size=(1.8, .76, 1.7)); at(m, (.2, -2.85), 0, desk, item="telsiz", size=(1.5, .75, .78)); at(m, (.2, -2.1), 0, officechair, item="koltuk", size=(.56, .56, 1.05), solid=False); at(m, (1.6, -2.95), 0, barrel, "olive", item="varil", size=(.6, .6, .88))
    at(m, (-1.7, -.2), 8, crate, (1.0, .6, .5), "olive", item="mühimmat", size=(1.1, .75, .5)); at(m, (-1.7, -.2, .5), -6, crate, (.8, .5, .4), "olive"); at(m, (.2, -3.33, 1.6), 180, noticeboard); [m.box((x, -1, H - .32), (.16, 1.6, .06), "Plain", (1, .98, .9), lod=(0, 1)) for x in (-1.8, 1.8)]


MODULES = dict(GLounge=g_lounge, GFarm=g_farm, GShop=g_shop, GOffice=g_office, GWork=g_work, GNave=g_nave, GBarracks=g_barracks, GPower=g_power,
               UBedrooms=u_bedrooms, UBath=u_bath, UOffice=u_office, UStore=u_store, Attic=a_attic, Cellar=b_cellar, Bunker=b_bunker)


def check(name, m):
    """Eşya çakışması, duvardan taşma ve yürüme şeridi denetimi"""
    bad = []
    for i, (a, p, q) in enumerate(m.items):
        if min(p.x + XW, XW - q.x, p.y - YS, 3.37 - q.y) < -.03: bad.append(f"{a} duvara giriyor {tuple(round(v, 2) for v in (p.x, q.x, p.y, q.y))}")
        for b, r, s in m.items[i + 1:]:
            o = min(q.x, s.x) - max(p.x, r.x), min(q.y, s.y) - max(p.y, r.y), min(q.z, s.z) - max(p.z, r.z)
            if min(o) > .02: bad.append(f"{a} x {b} {tuple(round(v, 2) for v in o)}")
    lanes = [((-3.6, 1.45), (3.6, 3.3))] if name in ("UStore", "Attic", "Cellar", "Bunker") else [((-3.6, 1.2), (3.6, 3.3))] if name[0] == "U" else [((-.62, -3.3), (.62, 1.2))] + ([] if name in ("GNave", "GBarracks") else [((-3.1, 1.6), (3.6, 3.3))])
    for lo, hi in lanes:
        for a, p, q in m.items:
            o = min(q.x, hi[0]) - max(p.x, lo[0]), min(q.y, hi[1]) - max(p.y, lo[1])
            if min(o) > .03: bad.append(f"{a} geçişi kapatıyor {tuple(round(v, 2) for v in o)}")
    return bad


def rooms():
    out = []
    for k, f in MODULES.items():
        R.seed(k); m = Mesh(); f(m); b = check(k, m)
        print("[ROOM]", k, "eşya", len(m.items), "sorun", len(b), *b[:6], sep="  "); out.append((k, m, b))
    return out
