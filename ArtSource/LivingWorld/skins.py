"""Döşenebilir PBR yüzeyler. python3 skins.py <çıktı klasörü> [ad ...]
<Ad>_C.jpg: renk (sRGB). <Ad>_N.jpg: R,G = teğet normal, B = yükseklik/oyuk maskesi (doğrusal).
Pürüzlülük ve metaliklik, katman sırasına göre layers.py içindeki tablodan gelir. Bütün gürültüler dalga boyu
kaynağında üretildiği için kenarlar kendiliğinden birleşir."""
import sys, os, zlib
import numpy as np
from scipy.spatial import cKDTree
from scipy import ndimage as nd
from PIL import Image
from layers import LAYERS
S = 1024
Y, X = np.mgrid[0:S, 0:S] / S
rng = np.random.default_rng(1)


def noise(lo=2, hi=400, beta=1.0, sx=1, sy=1):
    """Tayfı 1/f^beta olan, lo-hi çevrim/döşeme bandında gürültü. 0-1, ortalama .5. sx>1: X boyunca uzar, sy>1: Y boyunca."""
    f = np.fft.fft2(rng.standard_normal((S, S)))
    k = np.fft.fftfreq(S, 1 / S)
    r = np.hypot(k[None] * sx, k[:, None] * sy)
    with np.errstate(divide="ignore"):
        g = np.where((r >= lo) & (r <= hi), 1 / np.maximum(r, 1) ** beta, 0)
    n = np.real(np.fft.ifft2(f * g))
    return np.clip(.5 + n / (n.std() * 5), 0, 1)


def st(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def blur(a, s): return nd.gaussian_filter(a, s, mode="wrap")
def mix(a, b, t): return a + (b - a) * (t[..., None] if np.ndim(a) == 3 or np.ndim(b) == 3 or np.ndim(b) == 1 else t)
def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255


def ramp(t, *stops):
    """stops: (konum, 'RRGGBB')"""
    p = [s[0] for s in stops]
    c = np.array([rgb(s[1]) for s in stops])
    return np.stack([np.interp(t, p, c[:, i]) for i in range(3)], -1)


def cells(n, jitter=1.0, rows=None, warp=0.0):
    """Sarmal Voronoi: (F1, F2, hücre no)"""
    if jitter < 1:
        q = int(np.sqrt(n))
        g = (np.stack(np.meshgrid(np.arange(q), np.arange(q)), -1).reshape(-1, 2) + .5 + (rng.random((q * q, 2)) - .5) * jitter) / q
    else:
        g = rng.random((n, 2))
    g %= 1
    P = np.stack([X, Y], -1)
    if warp:
        P = P + warp * (np.stack([noise(2, 16, 1.2), noise(2, 16, 1.2)], -1) - .5)
    d, i = cKDTree(g, boxsize=1).query((P % 1).reshape(-1, 2), k=2)
    return d[:, 0].reshape(S, S) * np.sqrt(len(g)), d[:, 1].reshape(S, S) * np.sqrt(len(g)), i[:, 0].reshape(S, S)


def rnd(i, k=0):
    """Hücre numarasından 0-1 rastgele"""
    h = (np.asarray(i, np.int64) * 2654435761 + k * 40503 + 12345) & 0xffffffff
    h = ((h ^ (h >> 15)) * 2246822519) & 0xffffffff
    return ((h ^ (h >> 13)) & 0xffff) / 65535


def courses(nx, ny, gap, shift=.5, wob=0.0, rand=0.0):
    """Tuğla/tahta örgüsü: (kenara uzaklık [0-1], hücre no, u, v)"""
    y = Y * ny + (noise(2, 20, 1) - .5) * wob
    r = np.floor(y).astype(int)
    off = shift * (r % 2) + (rnd(r % ny, 7) * rand)
    x = X * nx + off + (noise(2, 20, 1) - .5) * wob
    c = np.floor(x).astype(int)
    u, v = x - c, y - r
    asp = ny / nx  # bir hücrenin genişlik/yükseklik oranı
    e = np.minimum(np.minimum(u, 1 - u) * asp, np.minimum(v, 1 - v))
    return st(e, gap * .4, gap * 1.6), (r % ny) * 977 + (c % nx), u, v


def stamp(H, C, sprites, count, rises, size, colors, keep=None):
    """Yaprak/iğne damgaları: yükseklik sırasına göre üst üste."""
    for k in range(count):
        sp = sprites[rng.integers(len(sprites))]
        s = int(size[0] + (size[1] - size[0]) * rng.random())
        a = nd.rotate(np.asarray(Image.fromarray((sp * 255).astype("u1")).resize((s, s), Image.BILINEAR)) / 255., rng.random() * 360, reshape=False, order=1)
        y0, x0 = rng.integers(S), rng.integers(S)
        if keep is not None and rng.random() > keep[y0, x0]:
            continue
        yy, xx = (np.arange(s) + y0) % S, (np.arange(s) + x0) % S
        ix = np.ix_(yy, xx)
        m = a > .3
        g = np.linspace(-1, 1, s)
        tilt = rng.normal(size=2) * .35
        curl = rises * (.55 + a * .45 + tilt[0] * g[None] * .4 + tilt[1] * g[:, None] * .4)
        base = np.median(H[ix][m]) if m.any() else 0
        new = base * .8 + curl
        over = m & (new > H[ix] - .05)
        c = colors[rng.integers(len(colors))] * (.72 + .5 * rng.random())
        vein = .78 + .3 * a
        blk, hb = C[ix], H[ix]
        # temas gölgesi
        sh = nd.gaussian_filter(m.astype(float), max(1.2, s * .05))
        blk *= (1 - .33 * sh * ~over)[..., None]
        blk[over] = (c[None, None] * vein[..., None])[over]
        hb[over] = new[over]
        C[ix], H[ix] = blk, hb


def leafsprite(kind):
    n = 96
    y, x = np.mgrid[-1:1:n * 1j, -1:1:n * 1j]
    if kind == "oval":
        w = .42 * np.sqrt(np.clip(1 - y ** 2, 0, 1)) * (1 - .25 * y)
        m = np.abs(x) < w
    elif kind == "maple":
        a = np.arctan2(x, -y); r = np.hypot(x, y)
        lim = .34 + .5 * np.abs(np.cos(a * 2.5)) ** 1.6 * np.where(np.abs(a) > 2.6, .5, 1) + .05 * np.abs(np.cos(a * 11))
        m = r < lim
    elif kind == "oak":
        w = (.24 + .13 * np.cos(y * 13)) * np.sqrt(np.clip(1 - y ** 2, 0, 1)) * (1.15 - .3 * y)
        m = np.abs(x) < w
    else:  # iğne
        m = (np.abs(x) < .05) & (np.abs(y) < .95)
    a = np.where(m, .62 + .38 * np.clip(np.abs(x) * 3, 0, 1), 0)
    if kind != "needle":
        a = np.where(m & (np.abs(((np.abs(x) - y) * 5) % 1 - .5) < .08), a * .84, a)
    return nd.gaussian_filter(a, .8)


OAKS = [leafsprite(k) for k in ("oval", "maple", "oak", "oval")]


def weather(c, amt=.3, tint="4a4336"):
    """Geniş ölçekli kir ve akıntı"""
    g = st(noise(1, 9, 1.2), .45, .85) * .6 + st(noise(2, 160, .9, .8, 9), .58, .85) * .5
    return mix(c, c * rgb(tint) * 1.6, np.clip(g * amt, 0, 1))


# ------------------------------------------------------------------ yapılar
def Plaster():
    n = noise(2, 500, .8); f = noise(40, 500, .2)
    tro = noise(3, 90, 1.0, 1.5, 1)
    f1, f2, i = cells(24, warp=.16)
    crack = 1 - st(f2 - f1, .0, .022); crack *= st(noise(1, 6, 1), .52, .62)
    h = .55 + (tro - .5) * .5 + (f - .5) * .3 - crack * .5
    c = ramp(n, (.2, "cfc8ba"), (.5, "dcd6c9"), (.8, "e6e1d6"))
    c = weather(c * (.94 + .12 * tro)[..., None], .34)
    return h, c * (1 - .5 * crack)[..., None], .9


def brick(nx=8, ny=24, tone=(("7d3f2c", "9a5238", "b0674a", "6a3527")), mort="a39a8a", wob=.10):
    e, i, u, v = courses(nx, ny, .07, .5, wob)
    chip = st(noise(8, 200, .9), .30, .44)
    e = e * np.clip(chip + st(e, .8, 1) * .75, 0, 1)
    r = rnd(i); g = noise(20, 500, .3)
    c = ramp(r, (0, tone[3]), (.3, tone[0]), (.7, tone[1]), (1, tone[2])) * (.82 + .36 * g)[..., None]
    burnt = st(rnd(i, 3), .9, .97)
    c = mix(c, c * .55, burnt)
    m = ramp(noise(30, 500, .4), (.2, "8d8475"), (.8, "b5ab99")) * (rgb(mort) / rgb("a39a8a"))
    h = e * (.62 + .22 * rnd(i, 5)) + (g - .5) * .16 + (1 - e) * (.12 + .1 * noise(40, 400, .4))
    return h, weather(mix(m, c, e), .42), e, i


def Brick():
    h, c, e, i = brick(); return h, c, 2.0


def PlasterWorn():
    h1, c1, _ = Plaster(); h2, c2, e, i = brick(12, 36)
    f = noise(1, 160, 1.15)
    m = st(f, .635, .655)
    rim = st(f, .59, .635) * (1 - m)
    h = np.maximum(h1 * .35 + .62, 0) * (1 - m) + h2 * .5 * m
    c = mix(c1 * (1 - .22 * rim)[..., None], c2 * .92, m)
    # döküntü altındaki pul pul boya halkası
    c = mix(c, rgb("b9ac96") * np.ones_like(c), st(f, .62, .635) * (1 - m) * .6)
    return h, c, 2.2


def StoneBlock():
    e, i, u, v = courses(6, 12, .085, .5, .34, .9)
    chip = noise(6, 90, .9); e = np.clip(e * 1.15 - st(chip, .60, .78) * (1 - st(e, .75, 1)) * .9, 0, 1)
    ew = blur(e, 2.2); dome = blur(e, 11)
    g = noise(6, 500, .7)
    c = ramp(rnd(i), (0, "6e675c"), (.35, "8b8374"), (.7, "9d917c"), (1, "7b7a75")) * (.7 + .6 * g)[..., None]
    m = ramp(noise(30, 400, .4), (.2, "716a5d"), (.8, "938a79"))
    h = ew * (.34 + .34 * dome + .22 * rnd(i, 2)) + (g - .5) * .3 * ew + .08
    c = mix(m, c, ew)
    mo = st(noise(2, 60, 1.1), .64, .80) * (1 - .5 * ew)
    return h, weather(mix(c, ramp(g, (0, "39431f"), (1, "66703a")), mo * .7), .3), 3.0


def Concrete():
    n = noise(1, 400, 1.0); f = noise(60, 510, 0)
    f1, f2, i = cells(500)
    pore = (1 - st(f1, .05, .16)) * (rnd(i) > .6)
    joint = 1 - st(np.minimum(np.abs((X * 2) % 1 - .5), .5 - 0) * 0 + np.minimum((X * 2) % 1, 1 - (X * 2) % 1), .003, .010)
    joint = np.maximum(joint, 1 - st(np.minimum((Y * 2) % 1, 1 - (Y * 2) % 1), .003, .010))
    dy = np.minimum(((X * 2 + .25) % .5), .5 - ((X * 2 + .25) % .5)); dz = np.minimum(((Y * 2 + .25) % .5), .5 - ((Y * 2 + .25) % .5))
    tie = 1 - st(np.hypot(dy, dz), .018, .026)
    h = .6 + (n - .5) * .22 + (f - .5) * .12 - pore * .3 - joint * .35 - tie * .4
    c = ramp(n, (.15, "7d7b75"), (.5, "96938b"), (.85, "a9a69d")) * (.93 + .14 * f)[..., None]
    c = c * (1 - .3 * pore - .38 * joint - .45 * tie)[..., None]
    streak = st(noise(2, 200, .8, .6, 9), .60, .85)
    return h, weather(mix(c, c * .62, streak * .6), .35), 1.2


def grain(sx=22, cx="x"):
    """Damar yönü X"""
    w = noise(1, 14, 1.4, 6, 1)
    l = noise(3, 500, .5, sx, .7)
    rings = .5 + .5 * np.sin((Y * 34 + w * 9) * 2 * np.pi * 1.0)
    return l * .72 + rings * .28


def boards(ny, nx, gap=.03, tones=("6f5640", "8c7053", "a28562"), nails=True, grey=.0):
    e, i, u, v = courses(nx, ny, gap, 0, 0, 1.0)
    y0 = rnd(i, 4)
    l = noise(3, 500, .55, 26, .7); l = nd.map_coordinates(l, [((Y + y0) % 1) * S, ((X + y0 * 3) % 1) * S], order=1, mode="wrap")
    w = noise(1, 20, 1.3, 7, 1); w = nd.map_coordinates(w, [((Y + y0) % 1) * S, ((X + y0) % 1) * S], order=1, mode="wrap")
    ring = .5 + .5 * np.sin((v * 3.2 + w * 9 + y0 * 6) * 2 * np.pi)
    kx, ky = rnd(i, 8), .25 + .5 * rnd(i, 9)
    kd = np.hypot((u - kx) * ny / nx, v - ky); knot = (1 - st(kd, .05, .17)) * (rnd(i, 11) > .55)
    g = l * .7 + ring * .3
    c = ramp(rnd(i), (0, tones[0]), (.5, tones[1]), (1, tones[2])) * (.66 + .62 * g)[..., None]
    c = mix(c, c * .42, knot * .9)
    if grey:
        c = mix(c, ramp(g, (0, "57534c"), (1, "a09a8e")), st(noise(1, 60, 1.1), .35, .7) * grey)
    h = e * (.6 + .2 * rnd(i, 5) + (g - .5) * .28 - knot * .1)
    if nails:
        d = np.minimum(np.hypot((u - .03) * ny / nx, v - .25), np.hypot((u - .03) * ny / nx, v - .75))
        d = np.minimum(d, np.minimum(np.hypot((u - .97) * ny / nx, v - .25), np.hypot((u - .97) * ny / nx, v - .75)))
        n = 1 - st(d, .03, .05); c = mix(c, rgb("2b211b") * np.ones_like(c), n); h = h - n * .2
    return h, c * (.35 + .65 * e)[..., None], g


def WoodPlank():
    h, c, g = boards(12, 1, .05, grey=.75); return h, weather(c, .35), 1.9


def WoodFloor():
    h, c, g = boards(14, 2, .022, ("6b452b", "85593a", "9a6b48"), False); return .5 + h * .4, c, .9


def WoodBeam():
    l = noise(3, 500, .5, 24, .7); w = noise(1, 12, 1.4, 6, 1)
    ring = .5 + .5 * np.sin((Y * 16 + w * 10) * 2 * np.pi); g = l * .7 + ring * .3
    crack = st(noise(3, 160, .8, 30, .8), .68, .76)
    c = ramp(g, (.1, "75573e"), (.5, "9a7756"), (.9, "b8956e"))
    return .6 + (g - .5) * .4 - crack * .45, c * (1 - .6 * crack)[..., None], 1.3


def RoofTile():
    nx, ny = 10, 8
    x = X * nx; y = Y * ny + 0 * X
    r = np.floor(y).astype(int); x = x + .0 * (r % 2)
    c = np.floor(x).astype(int); u, v = x - c, y - r
    i = r * 71 + (c % nx)
    prof = np.where(u < .62, np.sin(np.clip(u / .62, 0, 1) * np.pi) ** .6, -.35 * np.sin((u - .62) / .38 * np.pi))
    lap = v ** 1.4  # alt kenar üstte: v=1 alt
    lip = st(v, .0, .05)
    h = .30 + .34 * prof + .3 * lap * lip + .06 * rnd(i, 2) + (noise(20, 400, .5) - .5) * .06
    edge = 1 - st(v, .0, .07)
    g = noise(10, 500, .6)
    cc = ramp(rnd(i), (0, "713826"), (.4, "92492f"), (.8, "ab6140"), (1, "5e3529")) * (.72 + .56 * g)[..., None]
    lichen = st(noise(4, 260, .8), .64, .72)
    cc = mix(cc, ramp(g, (0, "6f6c4e"), (1, "a7a37f")), lichen * .65)
    cc = cc * (1 - .62 * edge)[..., None] * (1 - .45 * st(-prof, .1, .35))[..., None]
    return h, weather(cc, .4), 5.0


def RoofSlate():
    e, i, u, v = courses(8, 14, .03, .5)
    g = noise(6, 500, .7, 1, 2)
    h = .25 + .45 * v + .14 * rnd(i, 1) + (g - .5) * .16
    h = h * st(e, 0, .5) + 0
    c = ramp(rnd(i), (0, "3d4247"), (.5, "50565b"), (1, "646663")) * (.7 + .6 * g)[..., None]
    c = c * (.4 + .6 * e)[..., None] * (1 - .4 * (1 - st(v, 0, .1)))[..., None]
    return h, weather(c, .35), 3.2


def Corrugated():
    n = 16
    w = .5 + .5 * np.cos(X * n * 2 * np.pi)
    lap = 1 - st(np.abs(Y - .5), .0, .006)
    f = noise(2, 300, 1.0); rust = st(f + .30 * lap + .10 * (1 - w), .60, .74)
    g = noise(20, 500, .4)
    bolt = 1 - st(np.hypot(((X * 4) % 1 - .5) / 4, (np.minimum(np.abs(Y - .52), 1)) * 1), .004, .0065)
    c = ramp(noise(1, 12, 1), (0, "b9bcb9"), (1, "d4d6d2")) * (.92 + .12 * g)[..., None]
    c = mix(c, ramp(g, (.1, "4a2817"), (.5, "7a4424"), (.9, "a4643a")), rust)
    c = mix(c, c * .5, np.clip(lap + bolt, 0, 1) * .7)
    return .15 + .7 * w + .1 * bolt + .05 * rust * g, weather(c * (.7 + .3 * w)[..., None], .4), 5.5


def MetalPainted():
    f = noise(2, 400, 1.0); chip = st(f, .775, .79); g = noise(20, 500, .3)
    scr = st(noise(3, 500, .3, 30, .5), .80, .88) * .5
    c = ramp(noise(1, 20, 1), (0, "c9c9c6"), (1, "dcdcd9")) * (.95 + .08 * g)[..., None]
    c = mix(c, rgb("a0a09d") * np.ones_like(c), scr); c = mix(c, ramp(g, (.1, "4d2e1d"), (.9, "8a5231")), chip)
    return .6 - chip * .25 + (g - .5) * .05, weather(c, .3), .8


def MetalRust():
    f = noise(2, 500, .9); g = noise(30, 500, .2)
    c = ramp(f, (.15, "2f1d15"), (.4, "5b331e"), (.6, "85492a"), (.85, "a8693c")) * (.8 + .4 * g)[..., None]
    return .5 + (f - .5) * .5 + (g - .5) * .25, c, 1.4


def TileCeramic():
    e, i, u, v = courses(8, 8, .035, 0)
    c = mix(rgb("8b8880") * np.ones((S, S, 3)), ramp(rnd(i), (0, "dadbd6"), (1, "ebebe6")), e)
    c = c * (.97 + .06 * noise(2, 60, 1))[..., None]
    return .25 + .5 * e + .05 * rnd(i, 3), weather(c, .16), 1.1


def Fabric():
    n = 96
    a = np.sin(X * n * 2 * np.pi); b = np.sin(Y * n * 2 * np.pi)
    ck = (np.floor(X * n) + np.floor(Y * n)) % 2
    w = np.where(ck > 0, np.abs(a), np.abs(b)); g = noise(2, 80, .9)
    c = np.ones((S, S, 3)) * rgb("d8d4cb") * (.70 + .34 * w)[..., None] * (.86 + .28 * g)[..., None]
    return .3 + .4 * w + (g - .5) * .5, c, .9


def Rug():
    x, y = np.abs(X - .5) * 2, np.abs(Y - .5) * 2
    d = np.maximum(x, y)
    band = lambda a, b: (st(d, a - .004, a) * (1 - st(d, b, b + .004)))
    base = np.ones((S, S, 3)) * rgb("6d2320")
    c = mix(base, rgb("1f2b3c") * np.ones_like(base), band(.76, .93)); 
    for a in (.75, .935, .60): c = mix(c, rgb("c7a765") * np.ones_like(c), band(a, a + .014))
    m = (np.abs(((X * 12) % 1) - .5) + np.abs(((Y * 12) % 1) - .5)); dia = (np.abs(m - .32) < .07) & (d > .78) & (d < .92)
    c = mix(c, rgb("c7a765") * np.ones_like(c), dia * 1.0)
    r = x + y; med = (np.abs((r * 5) % 1 - .5) < .1) & (d < .58); c = mix(c, rgb("2f4358") * np.ones_like(c), med * .9)
    ro = (np.hypot(((X * 8) % 1) - .5, ((Y * 8) % 1) - .5) < .13) & (d < .56); c = mix(c, rgb("b8925a") * np.ones_like(c), ro * .9)
    k = noise(100, 510, 0); knot = .5 + .5 * np.sin(Y * 256 * 2 * np.pi)
    c = c * (.7 + .4 * k + .14 * knot)[..., None]
    return .4 + .3 * k + .2 * knot, weather(c, .18), .8


def Paint():
    n = noise(60, 510, .1); g = noise(1, 20, 1)
    c = np.ones((S, S, 3)) * rgb("deDBd3".lower()) * (.96 + .06 * g + .03 * n)[..., None]
    return .5 + (blur(n, 1.2) - .5) * .7, weather(c, .12), .35


def Plain():
    n = noise(60, 510, .1); g = noise(2, 40, 1)
    return .5 + (n - .5) * .1, np.ones((S, S, 3)) * rgb("dcdcda") * (.95 + .07 * g)[..., None], .3


# ------------------------------------------------------------------ kabuk, kaya
def Bark():
    r = noise(3, 70, .9, .6, 4.5)  # düşey yarıklar (gövde ekseni = Y)
    ridg = 1 - np.abs(r - .5) * 5; ridg = np.clip(ridg, 0, 1)
    g = noise(8, 500, .6, 1, 2.2)
    fine = noise(3, 200, .7, 1.8, .8)
    h = .75 - ridg * .55 + (g - .5) * .35 + (fine - .5) * .2
    c = ramp(h, (.15, "231a14"), (.45, "4c3d31"), (.75, "75655403"[:6]), (1, "8f8070"))
    mo = st(noise(2, 80, 1), .66, .8)
    return h, mix(c, ramp(g, (0, "3b4222"), (1, "6d7444")), mo * .55), 4.0


def BarkPine():
    f1, f2, i = cells(140, warp=.05)
    P = noise(2, 30, 1)
    g0 = rng.random((90, 2)); q = np.stack([X * 1.9 % 1.9, Y], -1)
    d, k = cKDTree(np.concatenate([g0 * [1.9, 1]]), boxsize=[1.9, 1]).query((q + .03 * (P[..., None] - .5)) % [1.9, 1], k=2)
    e = st((d[..., 1] - d[..., 0]) * 10, .06, .45); i = k[..., 0]
    lay = noise(6, 500, .7, .8, 1.8)
    h = e * (.55 + .25 * rnd(i) + (lay - .5) * .5) + .05
    c = ramp(rnd(i, 1) * .5 + lay * .5, (.1, "6a4330"), (.5, "8a5b41"), (.9, "ab7b58"))
    return h, c * (.28 + .72 * e)[..., None], 4.2


def BarkBirch():
    g = noise(2, 300, .8, 1, 1)
    c = ramp(g, (.2, "c9c4b8"), (.8, "ece9df"))
    l = st(noise(6, 260, .5, 6, .8), .70, .76); big = st(noise(2, 40, 1, 1.7, .8), .74, .80)
    m = np.clip(l + big, 0, 1)
    c = mix(c, ramp(g, (.2, "1f1b19"), (.8, "4b433b")), m)
    return .6 - m * .2 + (g - .5) * .2, c, 1.5


def RockFace():
    a = noise(1, 300, 1.05); strat = noise(2, 260, .95, 2.6, .55)
    def facets(n, w):
        gp = rng.random((n, 2)); P = (np.stack([X, Y], -1) + w * (np.stack([noise(2, 14, 1.2), noise(2, 14, 1.2)], -1) - .5)) % 1
        d, k = cKDTree(gp, boxsize=1).query(P.reshape(-1, 2), k=2); k = k.reshape(S, S, 2); d = d.reshape(S, S, 2) * np.sqrt(n)
        off = (P - gp[k[..., 0]] + .5) % 1 - .5; t = rng.normal(size=(n, 2))[k[..., 0]]
        return k[..., 0], (off * t).sum(-1) * np.sqrt(n), st(d[..., 1] - d[..., 0], 0, .10)
    i, p1, f = facets(26, .10); j, p2, fq = facets(170, .05); q, p3, _ = facets(900, .02)
    h = .5 + p1 * .16 + p2 * .08 + p3 * .03 + (a - .5) * .3 + (strat - .5) * .25 - (1 - f) * .12 - (1 - fq) * .05
    h = np.clip(h, 0, 1.1); g = noise(30, 510, .3)
    c = ramp(strat * .5 + a * .3 + rnd(i, 6) * .2, (.2, "5b564d"), (.5, "7d766a"), (.8, "9d9586")) * (.8 + .4 * g)[..., None]
    c = c * (.7 + .3 * f)[..., None] * (.86 + .14 * fq)[..., None]
    li = st(noise(3, 300, .8), .66, .72); c = mix(c, ramp(g, (0, "8d8f78"), (1, "b9b79c")), li * .5)
    return h, c, 7.0


def WoodCut():
    x, y = (X - .5) * 2, (Y - .5) * 2; r = np.hypot(x, y) + (noise(1, 12, 1.2) - .5) * .12
    ring = .5 + .5 * np.sin(r * 2 * np.pi * 26); a = np.arctan2(y, x)
    cr = np.zeros((S, S))
    for t in (.6, 2.9, 4.4): cr = np.maximum(cr, (1 - st(np.abs(np.sin(a - t)) * r, (.0), .009)) * (np.cos(a - t) > 0) * (r > .1) * (r < .55 + .4 * rng.random()))
    c = ramp(ring * .6 + r * .4, (0, "c9a573"), (.6, "a57f52"), (1, "7a5a39")) * (.85 + .3 * noise(20, 500, .4))[..., None]
    return .5 + .15 * ring - cr * .4, c * (1 - .6 * cr)[..., None], .9


def Fur():
    g = noise(4, 510, .35, 1, 7); b = noise(2, 40, 1)
    c = ramp(g * .7 + b * .3, (.2, "8f887d"), (.5, "bdb6aa"), (.85, "e0dacf")); return .3 + .6 * g, c, 1.0


# ------------------------------------------------------------------ zeminler
def soilbase(tones=("3a2c20", "553f2d", "705640"), grit=.5):
    a = noise(2, 400, 1.0); g = noise(30, 510, .3)
    f1, f2, i = cells(5200, warp=.012); peb = st(f2 - f1, .1, .4) * (rnd(i) > .88)
    h = .35 + (a - .5) * .7 + (g - .5) * .28 * grit + peb * .14
    c = ramp(a * .6 + g * .4, (.2, tones[0]), (.5, tones[1]), (.8, tones[2]))
    c = mix(c, ramp(rnd(i, 1), (0, "5d5348"), (1, "9b8d7a")), peb * .75)
    return h, c


def Soil(): h, c = soilbase(); return h, c, 2.6
def Mud():
    h, c = soilbase(("2a2018", "3d2e21", "524031"), .3)
    a = noise(1, 60, 1.3); return blur(h, 2) * .5 + a * .5, c * .92, 3.0


def blades(H, C, count, tones, ln=(22, 60), w=1.5, lift=.25, patch=None):
    """Ot: rastgele yönlü, uca doğru incelip açılan kıvrık çizgiler (vektörel yazım)"""
    t = np.linspace(0, 1, 26)
    p = rng.random((count, 2)) * S
    if patch is not None:
        ok = rng.random(count) < patch[p[:, 1].astype(int) % S, p[:, 0].astype(int) % S]; p = p[ok]; count = len(p)
    a = rng.random(count) * 6.283; b = rng.normal(0, .9, count); L = ln[0] + (ln[1] - ln[0]) * rng.random(count) ** 1.5
    ang = a[:, None] + b[:, None] * t[None]
    dx = np.cumsum(np.cos(ang), 1) * L[:, None] / 26; dy = np.cumsum(np.sin(ang), 1) * L[:, None] / 26
    col = np.array([rgb(x) for x in tones]); ci = rng.integers(len(col), size=count); br = .7 + .55 * rng.random(count)
    z0 = rng.random(count) * .5
    for o in np.arange(-w, w + .01, .5):
        wd = np.abs(o) <= w * (1 - t[None] * .9) + .01
        px = p[:, :1] + dx - np.sin(ang) * o; py = p[:, 1:] + dy + np.cos(ang) * o
        ix = np.round(px).astype(int) % S; iy = np.round(py).astype(int) % S
        z = .3 + z0[:, None] + lift * np.sin(t[None] * 2.6) - np.abs(o) * .02
        m = np.broadcast_to(wd, ix.shape) & (z > H[iy, ix])
        cc = col[ci][:, None] * (br[:, None] * (.55 + .6 * t[None]) * (1 - .1 * abs(o)))[..., None]
        yy, xx, zz, cv = iy[m], ix[m], np.broadcast_to(z, ix.shape)[m], cc[m]
        s = np.argsort(zz); H[yy[s], xx[s]] = zz[s]; C[yy[s], xx[s]] = cv[s]


def Grass():
    h, c = soilbase(("2c2a17", "3d3a20", "52492c")); h = h * .4
    for tones, n, ln in ((("2c3f17", "38501d", "455c24"), 16000, (18, 46)), (("4a6528", "5c7a31", "6d8637", "7d8a45"), 15000, (22, 60)), (("83904a", "a19a5c"), 1500, (26, 60))):
        blades(h, c, n, tones, ln)
    return h, c * (.8 + .4 * noise(1, 14, 1))[..., None], 3.4


def DryGrass():
    h, c = soilbase(("4a3a26", "64503a", "7a654a")); h = h * .4
    blades(h, c, 13000, ("77643c", "8d7747", "a08a56"), (20, 50)); blades(h, c, 11000, ("b39c64", "c4ae76", "97894e", "7f7d42"), (24, 66))
    return h, c * (.82 + .36 * noise(1, 14, 1))[..., None], 3.4


AUT = [rgb(x) for x in ("7c3d1f", "935326", "a56c34", "ab8242", "62391f", "6d2f1c", "8f7443", "533823")]
def ForestFloor():
    h, c = soilbase(("241a12", "36281c", "4a3828")); h *= .35
    blades(h, c, 1500, ("5c4a33", "3f3222"), (30, 90), 1.2, .1)
    stamp(h, c, OAKS, 1500, .16, (44, 92), AUT[4:]); stamp(h, c, OAKS, 1500, .2, (40, 88), AUT)
    blades(h, c, 700, ("4a5c26", "5f6d2d"), (20, 44), 1.3, .5)
    return np.clip(h, 0, 1.4) / 1.4, c, 4.2


def PineLitter():
    h, c = soilbase(("241a12", "382a1d", "4d3b2a")); h *= .4
    blades(h, c, 14000, ("5c3f26", "7a5532", "94693e", "4a3422"), (26, 58), .6, .2)
    m = noise(2, 80, 1.1); mo = st(m, .62, .72)
    stamp(h, c, OAKS, 160, .15, (36, 60), AUT[4:]); g = noise(40, 510, .2)
    return h + mo * g * .3, mix(c, ramp(g, (0, "2f3a17"), (1, "61702f")), mo * .8), 3.0


def Moss():
    f1, f2, i = cells(900); g = noise(60, 510, .1); a = noise(2, 60, 1.1)
    d = np.clip(1 - f1 * 1.1, 0, 1) ** .6
    h = .2 + .4 * d + .25 * a + .2 * g
    c = ramp(h, (.2, "202a0e"), (.5, "3f511b"), (.8, "6a7c2f"), (1, "8a9845")); return h, c, 3.0


def pebbles(n, tones, warp=.02, jit=1.0, seedk=0):
    f1, f2, i = cells(n, jit, warp=warp); e = st(f2 - f1, .04, .30); dome = np.clip((f2 - f1) * 1.3, 0, 1) ** .5
    g = noise(10, 510, .5); c = ramp(rnd(i, 1 + seedk), *[(k / (len(tones) - 1), t) for k, t in enumerate(tones)]) * (.75 + .5 * g)[..., None]
    return e, dome * (.6 + .4 * rnd(i, 3)) + (g - .5) * .1, c, i


def Gravel():
    h, c = soilbase(("4d4338", "655a4c", "7b6f5f"))
    H = h * .25
    for n, k in ((2200, 0), (700, 5)):
        e, d, cc, i = pebbles(n, ("5f5a52", "847b6d", "9f9483", "716a62", "b0a593"), .03, 1, k)
        m = e * (rnd(i, 9) > (.15 if n > 1000 else .55)); hh = .2 + d * (.45 if n > 1000 else .75); t = (m > .3) & (hh > H)
        w = m * t; H = H * (1 - w) + hh * w; c = mix(c * (1 - .4 * (1 - w) * (n < 1000))[..., None], cc, w)
    return H, c, 4.5


def Cobble():
    e, d, c, i = pebbles(196, ("5a564f", "746e64", "8a8276", "67645f"), .035, .5)
    s = noise(20, 510, .4); m = ramp(s, (0, "3a3127"), (1, "5e5141")); mo = st(noise(2, 80, 1), .55, .7); m = mix(m, ramp(s, (0, "313b18"), (1, "5d6a2f")), mo)
    return .12 + e * (.25 + .6 * d) + (1 - e) * s * .1, mix(m, c, st(e, .2, .7)), 4.0


def Sand():
    w = noise(1, 6, 1.6); rip = .5 + .5 * np.sin((Y * 24 + (w - .5) * 4.5) * 2 * np.pi); g = noise(80, 511, -.1); a = noise(2, 60, 1.2)
    c = ramp(rip * .35 + a * .45 + g * .2, (.2, "a8835a"), (.5, "c49d70"), (.8, "d9b688")); return .2 + .42 * rip ** .8 + a * .3 + (g - .5) * .06, c, 2.4


def Snow():
    a = noise(1, 60, 1.4); g = noise(80, 511, -.1); w = noise(2, 30, 1.3, 1.8, .8)
    c = ramp(a * .5 + w * .5, (.2, "cdd9e4"), (.6, "e6edf2"), (.9, "f4f7f9")); return .3 + .4 * a + .25 * w + (g - .5) * .08, c, 1.8


def Asphalt():
    f1, f2, i = cells(26000); s = st(f2 - f1, .02, .3); g = noise(30, 510, .2); a = noise(1, 30, 1.1)
    c = ramp(rnd(i), (0, "3a3a3a"), (.6, "4b4a48"), (.93, "636059"), (1, "8b867a")) * (.75 + .3 * s)[..., None] * (.8 + .4 * a)[..., None]
    q1, q2, j = cells(14, warp=.22); cr = (1 - st(q2 - q1, 0, .016)) * st(noise(1, 8, 1), .5, .6)
    pt = st(noise(1, 20, 1.3), .69, .70); c = mix(c, c * .66, pt)
    h = .5 + .2 * s * rnd(i, 1) + (g - .5) * .2 - cr * .5
    return h, c * (1 - .65 * cr)[..., None], 1.5


def DirtRoad():
    h, c = soilbase(("5a4733", "745d45", "8c7358"), .4); e, d, cc, i = pebbles(1500, ("6d6458", "8d8272", "a69a86"), .03)
    m = e * (rnd(i, 9) > .72); H = blur(h, 1.5) * .5; hh = .3 + d * .3; return H * (1 - m) + hh * m, mix(c, cc, m), 2.6


def Field():
    h, c = soilbase(("33251a", "4a3726", "614a35")); f = .5 + .5 * np.sin((X * 8 + (noise(2, 20, 1.2) - .5) * .5) * 2 * np.pi)
    f1, f2, i = cells(700, warp=.05); clod = np.clip(1 - f1, 0, 1)
    H = .15 + .5 * f + .25 * clod * rnd(i) + (h - .4) * .3; c = c * (.6 + .5 * f)[..., None]
    blades(H, c, 2600, ("a8925a", "bca669", "8b7a45"), (18, 46), 1.1, .35, patch=st(f, .55, .9)); return H, c, 5.0


def make(name, out):
    global rng
    rng = np.random.default_rng(zlib.crc32(name.encode()))
    h, c, k = globals()[name]()
    h = np.clip(h, -.2, 1.5)
    # k: yüksekliğin santimetre cinsinden genliği; metres: bir döşemenin gerçek boyu
    px = LAYERS[name][0] * 100 / S
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k / (2 * px); dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k / (2 * px)
    # görüntü satırı aşağı artar, V yukarı artar: teğet uzayda y ters
    n = np.stack([-dx, dy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    occ = np.clip(1 + (h - blur(h, 9)) * 1.1, .55, 1.12)
    c = np.clip(c * occ[..., None], 0, 1)
    lo, hi = np.percentile(h, 1), np.percentile(h, 99); hh = np.clip((h - lo) / max(hi - lo, .02), 0, 1)
    nm = np.stack([n[..., 0] * .5 + .5, n[..., 1] * .5 + .5, hh], -1)
    Image.fromarray((c * 255 + .5).astype("u1")).save(f"{out}/{name}_C.jpg", quality=91, subsampling=0)
    Image.fromarray((np.clip(nm, 0, 1) * 255 + .5).astype("u1")).save(f"{out}/{name}_N.jpg", quality=90, subsampling=0)
    print(name, round(float(np.abs(dx).mean()), 2), flush=True)


if __name__ == "__main__":
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for nm in (sys.argv[2:] or LAYERS):
        make(nm, out)
