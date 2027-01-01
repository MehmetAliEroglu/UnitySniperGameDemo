"""Kar köyü: kütük evler, iç mekânlar, kar yüklü köknarlar ve köy eşyaları (Alpine.fbx).
Ev tabanı, saçak ve mahya ölçüleri eski Kar Vadisi kutularıyla aynıdır; görüş hatları ve siperler bu yüzden değişmez.
PLANS -> Alpine.plans.json -> LivingPlans.Alpine (plans.py)."""
from village import *
import flora
from mathutils import noise

# ad: genişlik x, saçak yüksekliği, derinlik z (Unity House(size) ile aynı), ahşap tonu, çerçeve, panjur
CABINS = [("Cabin0", 7, 3.2, 6, (.60, .43, .30), "white", "red"), ("Cabin1", 8, 3.2, 6, (.50, .36, .27), "cream", "green"), ("Cabin2", 9, 3.4, 7, (.56, .42, .31), "white", "navy"),
          ("Cabin3", 7, 3.2, 6, (.44, .33, .26), "cream", "teal"), ("Lodge", 11, 3.8, 8, (.48, .33, .23), "white", "green"), ("Hut0", 6, 3.0, 5, (.62, .46, .33), "white", "green"), ("Hut1", 6, 3.0, 5, (.46, .38, .32), "cream", "rust")]
ALPINE, LW, SNOW = {}, .27, (.97, .985, 1)
DW, DH = 1.04, 2.08            # kapı boşluğu
nz = lambda *p: noise.noise(V(p))


class Cabin(House):
    def __init__(s, name, w, h, d, tone, frame, shut):
        Mesh.__init__(s); random.seed(name); s.name, s.w, s.d, s.eh, s.tone, s.frame, s.shut, s.trim, s.kind = name, w / 2, d / 2, h, tone, frame, shut, "WoodBeam", "home"
        s.plan = dict(w=w, d=d, h=h, windows=[], chimney=None); ALPINE[name] = s.plan; W, D = s.w, s.d
        s.SIDES = dict(S=((-W, -D), (W, -D)), N=((W, D), (-W, D)), E=((W, -D), (W, D)), Q=((-W, D), (-W, -D)))
        s.t = .45 * d / (D + .3); s.cs = 1 / math.sqrt(1 + s.t ** 2)      # eski çatının eğimi
        s.top = lambda y: h + s.t * (D + .3 - abs(y))                     # eski çatının üst yüzeyi: karın üstü
        s.wood = lambda y: s.top(y) - .20 / s.cs                          # tahta çatının üstü
        s.under = lambda y: s.wood(y) - .11 / s.cs

    # kütük duvar: her sıra, boşluklarla bölünen silindirlerden oluşur
    def logs(s, k, wins, doors=()):
        a, b = s.SIDES[k]; L = hypot(b[0] - a[0], b[1] - a[1]); old = s.M; s.M = old @ s.local(a, b); ns = k in "SN"; zt = s.under(s.d) + (.12 if not ns else .02); n = round((zt - .10) / .252); step = (zt - .10) / n; r = step * .535
        H = [(x - w / 2 - .05, x + w / 2 + .05, z - .02, z + h + .02) for x, z, w, h in wins] + [(x0 - .05, x1 + .05, z0, z1 + .02) for x0, x1, z0, z1 in doors]
        for i in range(n):
            z = .10 + step * (i + .5) + (0 if ns else 0); ext = .20 + .05 * nz(i * 3.1, L, ns); cut = sorted((p, q) for p, q, z0, z1 in H if z0 - r * .55 < z < z1 + r * .55); x = -ext if (i % 2 == 0) == ns else -.02; end = L - x; seg = []
            for p, q in cut + [(end, end)]:
                if p - x > .06: seg.append((x, p))
                x = max(x, q)
            tn = tuple(c * (1 + .16 * nz(i * 1.7, L * .3, len(s.name) + (3 if ns else 9))) for c in s.tone)
            for p, q in seg:
                j = .012 * nz(p, i * 2.3, L); s.tube([(p, LW / 2 + j, z), ((p + q) / 2, LW / 2 - j, z), (q, LW / 2 + j * .5, z)] if q - p > 1.5 else [(p, LW / 2, z), (q, LW / 2, z)], r, "WoodBeam", tn, 9, (0, 1), caps=False)
                for e, sg in ((p, -1), (q, 1)):       # kesit yüzleri
                    c = [(e, LW / 2 + r * cos(tau * u / 9), z + r * sin(tau * u / 9)) for u in range(9)]; s.face(c if sg > 0 else c[::-1], "WoodCut", (.92, .80, .66), uv=[(.5 + .45 * cos(tau * u / 9), .5 + .45 * sin(tau * u / 9)) for u in range(9)], lod=(0, 1))
        s.M = old
        # derz, uzak LOD yüzü ve çarpışma
        s.wall(a, b, 0, zt, "PlasterWorn", None, H, LW, (.80, .74, .64), solid=False, lod=(9, 9)); T = tuple(c * .92 for c in s.tone)
        A, B = V((*a, 0)), V((*b, 0)); t = (B - A) / L; i_ = V((-t.y, t.x, 0)); a1, b1 = A + i_ * .085, B + i_ * .085
        s.wall(a1[:2], b1[:2], 0, zt, "PlasterWorn", "PlasterWorn", H, .10, (.80, .74, .64), (.80, .74, .64), solid=False, lod=(0, 1), caps=False)
        s.wall(a, b, 0, zt, "WoodPlank", None, [d for d in H if d[2] < .2], LW, T, solid=False, lod=(2, 3)); s.wall(a, b, -.4, zt, "WoodPlank", None, H, LW, T, lod=(9, 9))
        s.M = old @ s.local(a, b)
        for x, z, w, h in wins: s.window(x, z, w, h, "home"); s.box((x, -.06, z + .02), (w + .16, .20, .07), "Snow", SNOW, bev=.03, lod=(0, 1))
        s.M = old

    def gables(s, attic):
        """Dikey tahta kalkan; ortada küçük çatı penceresi"""
        z0 = s.under(s.d) + .12
        for k in "EQ":
            a, b = s.SIDES[k]; old = s.M; s.M = old @ s.local(a, b); D = s.d; n = int(2 * D / .19); T = tuple(c * 1.08 for c in s.tone); hw = .36; hz0, hz1 = z0 + .35, z0 + 1.05; hole = attic and s.under(0) > hz1 + .35
            for i in range(n):
                y0, y1 = 2 * D * i / n, 2 * D * (i + 1) / n; m = (y0 + y1) / 2; zt = min(s.under(y0 - D), s.under(y1 - D)); v = 1 + .22 * nz(i * 2.1, D, ord(k)); spans = [(z0 - .10, hz0), (hz1, zt)] if hole and abs(m - D) < hw else [(z0 - .10, zt)]
                for u0, u1 in spans:
                    if u1 - u0 > .05: s.box((m, .09, (u0 + u1) / 2), (y1 - y0 - .008, .035, u1 - u0), "WoodPlank", tuple(c * v for c in T), lod=(0, 1), along=2)
            q = [(0, .06, z0 - .1), (2 * D, .06, z0 - .1), (2 * D, .06, s.under(D)), (D, .06, s.under(0)), (0, .06, s.under(D))]; s.face(q, "WoodPlank", T, lod=(2, 3)); q = [(x, y + .10, z) for x, y, z in q]; s.face(q[::-1], "WoodPlank", "ash", lod=(0, 1) if not hole else (9, 9))
            if hole:
                for x0, x1, u0, u1 in ((0, D - hw, 0, 9), (D + hw, 2 * D, 0, 9), (D - hw, D + hw, 0, hz0), (D - hw, D + hw, hz1, 9)):
                    p = [(x, min(u, s.under(x - D))) for x, u in ((x0, max(u0, z0 - .1)), (x1, max(u0, z0 - .1)), (x1, u1), *([(D, u1)] if x0 < D < x1 else []), (x0, u1))]; s.face([(x, .16, z) for x, z in reversed(p)], "WoodPlank", "ash", lod=(0, 1))
                sh, s.shut = s.shut, None; s.window(D, hz0, 2 * hw, hz1 - hz0, "home"); s.shut = sh
            s.solid.append([s.M @ V(p) for p in [(0, 0, z0 - .1), (2 * D, 0, z0 - .1), (2 * D, 0, s.under(D)), (D, 0, s.under(0)), (0, 0, s.under(D))]]); s.box((D, .05, z0 - .06), (2 * D - .1, .16, .16), "WoodBeam", T, bev=.02, lod=(0, 1)); s.M = old

    def roof_(s, bare=None):
        W, D = s.w + .3, s.d + .3; T = tuple(c * .8 for c in s.tone)
        for q in (-1, 1):
            f = lambda p, **k: s.face(p if q < 0 else p[::-1], **k)
            hi, lo = [(-W, q * D, s.wood(D)), (W, q * D, s.wood(D)), (W, 0, s.wood(0)), (-W, 0, s.wood(0))], [(-W, q * D, s.under(D)), (W, q * D, s.under(D)), (W, 0, s.under(0)), (-W, 0, s.under(0))]
            f(hi, mat="WoodPlank", tint=T, lod=(0, 1)); f(lo[::-1], mat="WoodPlank", tint=(.80, .66, .50), lod=(0, 2), ao=.8)
            for a, b in ((0, 1), (1, 2), (3, 0)): f([lo[a], lo[b], hi[b], hi[a]], mat="WoodBeam", tint=T, lod=(0, 2))
            for x in (-W, W): s.box((x * 1.002, q * D / 2, (s.under(D) + s.wood(0)) / 2 + .0), (.05, D / s.cs + .04, .24), "WoodBeam", s.frame, rot=(-q * math.atan(s.t), 0, 0), bev=.01, lod=(0, 1))
            n = max(6, round(2 * s.w / .85))
            for i in range(n + 1): x = -s.w + .16 + (2 * s.w - .32) * i / n; s.box((x, q * D / 2, (s.under(D) + s.under(0)) / 2 - .07), (.09, D / s.cs - .04, .13), "WoodBeam", (.74, .58, .42), rot=(-q * math.atan(s.t), 0, 0), lod=(0, 1) if i % 2 == 0 else (0, 0))
            # kar örtüsü: üstü eski çatı yüzeyi, saçakta yuvarlanıp sarkan dudak
            for l, (nx, ny) in enumerate(((26, 9), (10, 5), (3, 1), (1, 1))):
                X = W + .05; thick = lambda x, v: (.88 + .34 * nz(x * .9, v * 3 + q * 5, s.w) + .16 * nz(x * 2.6, v * 7, q)) * .24
                def P(i, j):
                    x, v = -X + 2 * X * i / nx, j / ny; y = (D + .07) * (1 - v); e = min(1, (X - abs(x)) / .22, v / .12 + .15); th = thick(x, v) * math.sqrt(max(.12, e)); n_ = V((0, q * s.t * s.cs, s.cs)); p = V((x, q * y, s.wood(y) if y < D else s.wood(D) - .02)); return p + n_ * th
                g = [[P(i, j) for i in range(nx + 1)] for j in range(ny + 1)]
                for i in range(nx + 1): g[ny][i] = V((g[ny][i].x, 0, s.wood(0) + (thick(g[ny][i].x, 1) + .03) / s.cs * (.55 if i in (0, nx) else 1)))
                for j in range(ny):
                    for i in range(nx): f([g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]], mat="Snow", tint=SNOW, smooth=True, lod=(l, l))
                for i in range(nx): a, b = g[0][i], g[0][i + 1]; f([(a.x, q * (D + .02), s.under(D) + .05), (b.x, q * (D + .02), s.under(D) + .05), b, a], mat="Snow", tint=(.86, .91, .98), smooth=True, lod=(l, l))
                for i, sg in ((0, -1), (nx, 1)):
                    for j in range(ny):
                        a, b = g[j][i], g[j + 1][i]; p = [(a.x, a.y, s.wood(a.y) - .02), (b.x, b.y, s.wood(b.y) - .02), b, a]; f(p if sg > 0 else p[::-1], mat="Snow", tint=(.90, .94, .99), smooth=True, lod=(l, l))
            r = random.Random(s.name + str(q))
            for i in range(int(W * 2 / .16)):          # buz sarkıtları
                if r.random() < .38: continue
                x = -W + .08 + .16 * i + r.uniform(-.05, .05); Lc = r.uniform(.07, .20) + (.34 * r.random() if r.random() < .3 else 0); z = s.under(D) + .06; y = q * (D + .03)
                s.tube([(x, y, z), (x, y, z - Lc * .5), (x, y, z - Lc)], [.020, .012, .002], "Plain", (.80, .90, .97), 5, (0, 1 if Lc > .3 else 0), caps=False)
            s.solid.append([V(p) for p in ([(-W, q * D, s.top(D) - .05), (W, q * D, s.top(D) - .05), (W, 0, s.top(0) - .05), (-W, 0, s.top(0) - .05)] if q < 0 else [(W, D, s.top(D) - .05), (-W, D, s.top(D) - .05), (-W, 0, s.top(0) - .05), (W, 0, s.top(0) - .05)])]); s.solid.append([V(p) for p in (lo[::-1] if q < 0 else lo)])
        s.box((0, 0, s.under(0) - .10), (2 * s.w - .1, .14, .20), "WoodBeam", (.70, .54, .38), lod=(0, 1))
        for x in [-s.w + 2 * s.w * k / (3 if s.w < 4 else 4) for k in range(1, 3 if s.w < 4 else 4)]:       # gergi kirişleri
            s.box((x, 0, s.under(s.d) + .02), (.15, 2 * s.d - .3, .18), "WoodBeam", (.70, .54, .38), bev=.015, lod=(0, 1)); s.box((x, 0, (s.under(s.d) + s.under(0)) / 2), (.12, .12, s.under(0) - s.under(s.d) - .2), "WoodBeam", (.70, .54, .38), lod=(0, 1))

    def stack(s, x, y, mat="StoneBlock"):
        z0, z1 = s.under(y) - .3, s.top(0) + .52; s.plan["chimney"] = [round(x, 3), round(z1 + .3, 3), round(y, 3)]
        s.box((x, y, (z0 + z1) / 2), (.66, .56, z1 - z0), mat, "ash", lod=(0, 3)); s.box((x, y, z1 + .04), (.82, .72, .09), "Concrete", "grey", bev=.015, lod=(0, 1)); s.lathe((x, y, z1 + .08), [(.13, 0), (.11, .26), (.14, .28), (.14, .32), (.09, .32), (.09, .05), (0, .05)], "MetalPainted", "dark", 12, (0, 1))
        for q in (-1, 1): s.pillow((x + q * .31, y, z1 + .11), (.20, .72, .11), "Snow", SNOW, .2, 6, lod=(0, 1))
        s.box((x, y - .30 if y < 0 else y + .30, s.top(y) + .02), (.72, .12, .10), "MetalPainted", "dark", lod=(0, 0))

    def ground(s, porch=False):
        W, D = s.w - .02, s.d - .02; s.face([(-W, -D, F0), (W, -D, F0), (W, D, F0), (-W, D, F0)], "WoodFloor", (.80, .62, .46), lod=(0, 2)); s.solid.append([V(p) for p in ((-W, -D, F0), (W, -D, F0), (W, D, F0), (-W, D, F0))])
        for a, b in s.SIDES.values():
            old = s.M; s.M = old @ s.local(a, b); L = hypot(b[0] - a[0], b[1] - a[1]); s.box((L / 2, .13, -.13), (L + .06, .30, .46), "StoneBlock", "ash", lod=(0, 2)); s.M = old
        y = -s.d
        for q in (-1, 1): s.box((q * (DW / 2 + .06), y + .12, F0 + DH / 2), (.12, .32, DH), "WoodBeam", s.frame, bev=.01, lod=(0, 2), solid=True)
        s.box((0, y + .12, F0 + DH + .06), (DW + .26, .32, .12), "WoodBeam", s.frame, bev=.01, lod=(0, 2)); s.box((0, y - .42, .05), (1.7, .84, .12), "WoodPlank", (.62, .50, .40), bev=.012, lod=(0, 2)); s.box((0, y - .05, F0 - .02), (DW + .1, .4, .05), "WoodBeam", (.62, .50, .40), lod=(0, 1))
        s.solid.append([V(p) for p in ((-.85, y - 1.05, -.02), (.85, y - 1.05, -.02), (.85, y + .05, F0), (-.85, y + .05, F0))])
        s.box((0, y + .10, F0 + DH / 2), (DW, .05, DH), "WoodPlank", "walnut", lod=(2, 3), along=2)
        # kapı üstü sundurma ve fener; saçak çizgisinin altında kalır
        for q in (-1, 1): s.tube([(q * .82, y - .01, 2.10), (q * .82, y - .55, 2.44)], .04, "WoodBeam", (.60, .46, .34), 6, (0, 1)); s.box((q * .82, y - .36, 2.47), (.07, .74, .08), "WoodBeam", (.60, .46, .34), rot=(.16, 0, 0), lod=(0, 1))
        s.box((0, y - .38, 2.53), (1.95, .84, .05), "WoodPlank", (.60, .48, .38), rot=(.16, 0, 0), lod=(0, 2)); s.pillow((0, y - .39, 2.63), (2.0, .90, .20), "Snow", SNOW, .15, 9, (.16, 0, 0), (0, 2))
        s.box((.92, y - .10, 1.88), (.04, .20, .04), "MetalPainted", "black", lod=(0, 0)); s.box((.92, y - .18, 1.74), (.13, .13, .20), "Plain", (1, .80, .46), lod=(0, 1)); s.lathe((.92, y - .18, 1.84), [(.11, 0), (.02, .09), (0, .09)], "MetalPainted", "black", 4, (0, 1), flat=True)
        s.bank()

    def bank(s):
        """Duvar dibine savrulmuş kar (yalnız görsel). Kapı önü açık."""
        W, D = s.w, s.d; per = [((-W, -D), (W, -D)), ((W, -D), (W, D)), ((W, D), (-W, D)), ((-W, D), (-W, -D))]
        for l, (st, ny) in enumerate(((.30, 4), (.8, 2), (2.2, 1))):
            ring = []; u = 0
            for a, b in per:
                A, B = V(a), V(b); L = (B - A).length; n = max(1, round(L / st)); t = (B - A) / L; o = V((t.y, -t.x))
                for i in range(n): ring.append((A + t * L * i / n, o if i else (o + V((o.y, -o.x))).normalized() * 1.2 if 0 else o, u + L * i / n))
                ring.append((B, o, u + L)); u += L
            def pt(k, j):
                p, o, c = ring[k % len(ring)]; q, o2, _ = ring[(k + 1) % len(ring)]; v = j / ny; clear = 1 if p.y > -D + .01 or abs(p.x) > 1.5 else max(0, (abs(p.x) - .95) / .55); h = (.42 + .34 * nz(p.x * .7, p.y * .7, s.w) + .12 * nz(p.x * 2, p.y * 2, 3)) * clear; w = 1.25 + .5 * nz(p.x * .5, p.y * .5, 9); r = p + o * (w * v - .02); return V((r.x, r.y, h * (1 - v) ** 1.7 * (1 + .5 * v) - .05 * v - (.05 if clear < .05 else 0)))
            for k in range(len(ring)):
                for j in range(ny):
                    p = [pt(k, j), pt(k, j + 1), pt(k + 1, j + 1), pt(k + 1, j)]
                    if (p[1] - p[2]).length + (p[0] - p[3]).length > 1e-3: s.face(p, "Snow", SNOW, smooth=True, lod=(l, l if l < 2 else 3))

    def porch(s, x0, x1):
        """Giriş önü veranda korkuluğu: göz hizasının altında"""
        y = -s.d - 1.0
        for a, b in ((x0, -1.0), (1.0, x1)):
            if b - a < .8: continue
            for x in (a, b): s.box((x, y, .50), (.11, .11, 1.04), "WoodBeam", s.tone, bev=.012, lod=(0, 2), along=2); s.pillow((x, y, 1.05), (.17, .17, .09), "Snow", SNOW, .3, 5, lod=(0, 1))
            for z in (.45, .90): s.tube([(a, y, z), (b, y, z)], .045, "WoodBeam", s.tone, 7, (0, 2))
            s.tube([(a, y, .955), ((a + b) / 2, y, .965), (b, y, .955)], [.035, .05, .035], "Snow", SNOW, 6, (0, 1)); s.block(((a + b) / 2, y, .5), (b - a, .10, 1.0))


def skis(m, tint="red"):
    for i in (0, 1): m.tube([(.16 * i, 0, .02), (.16 * i + .02, .10, 1.55), (.16 * i + .02, .06, 1.72)], [.028, .028, .012], "Plain", tint, 6, (0, 1), flat=True)
    for i in (0, 1): m.tube([(.36 + .1 * i, .02, .02), (.34 + .1 * i, .10, 1.25)], .010, "MetalPainted", "steel", 5, (0, 0))


def cabin(i):
    n, w, h, d, tone, fr, sh = CABINS[i]; s = Cabin(n, w, h, d, tone, fr, sh); W, D = s.w, s.d; z = .98; f = (z, 1.05, 1.08); hx = w * .3 if w < 10 else 3.0; big = w > 8.5
    front = [(W + q * hx, *f) for q in (-1, 1)] + ([(W + q * 4.45, *f) for q in ()] if big else []); gn = F0 + DH
    s.logs("S", front, [(W - DW / 2, W + DW / 2, -.1, gn)])
    s.logs("N", {0: [(W - 1.6, *f)], 1: [(W - 2.0, *f), (W + 1.6, *f)], 2: [(W - 2.4, *f), (W + 2.4, *f)], 3: [(W + 1.8, *f)], 4: [(W - 3.4, *f), (W + 3.4, *f)], 5: [], 6: [(W, 1.3, .8, .7)]}[i])
    s.logs("E", {0: [(D, *f)], 1: [(D - 1.2, *f)], 2: [(D - 1.4, *f), (D + 1.4, *f)], 3: [(D + 1.1, *f)], 4: [(D - 1.8, *f), (D + 1.8, *f)], 5: [(D, z, .9, 1.0)], 6: [(D, z, .9, 1.0)]}[i])
    s.logs("Q", {0: [(D + 1.0, *f)], 1: [(D, *f)], 2: [(D, *f)], 3: [(D, *f)], 4: [(D - 1.8, *f), (D + 1.8, *f)], 5: [(D - .8, z, .9, 1.0)], 6: []}[i])
    s.gables(i in (1, 2, 4)); s.roof_(); s.stack(*{0: (-2.2, 1.0), 1: (2.6, .9), 2: (-3.0, 1.0), 3: (2.2, -1.0), 4: (3.6, 1.3), 5: (1.6, .8), 6: (-1.6, .8)}[i]); s.ground()
    if i == 4: s.porch(-W + .3, W - .3)
    # yan donatılar evin gölgesinde kalır
    if i in (0, 2, 5): s.woodpile(-W - .30, .4, 2.0, 1.05); s.pillow((-W - .30, .4, 1.50), (.95, 2.4, .17), "Snow", SNOW, .15, 8, (0, -.2, 0), (0, 2))
    if i in (3, 4): old = s.M; s.M = Matrix.Translation(V((W + .30, .6, 0))) @ Matrix.Rotation(pi, 4, "Z"); s.woodpile(0, 0, 2.0, 1.05); s.pillow((0, 0, 1.50), (.95, 2.4, .17), "Snow", SNOW, .15, 8, (0, -.2, 0), (0, 2)); s.M = old
    if i in (0, 1, 3, 4, 6): old = s.M; s.M = Matrix.Translation(V((-W + .55, -D - .12, .02))); skis(s, ("red", "blue", "x", "orange", "teal", "x", "yellow")[i]); s.M = old
    if i == 4: s.text("DAĞ EVİ", (0, -D - .09, 3.02), .30, (.93, .84, .66)); s.box((0, -D - .05, 3.02), (1.9, .06, .46), "WoodBeam", (.34, .24, .17), bev=.02, lod=(0, 1))
    if i == 2:       # telsiz anteni; eski mahya + baca yüksekliğini aşan ince tel
        s.tube([(W - .4, D + .12, 1.0), (W - .4, D + .12, s.top(0) + 1.5)], .02, "MetalPainted", "steel", 6, (0, 1)); [s.tube([(W - .4 - k, D + .12, s.top(0) + zz), (W - .4 + k, D + .12, s.top(0) + zz)], .008, "MetalPainted", "steel", 4, (0, 0)) for k, zz in ((.5, .9), (.4, 1.1), (.3, 1.3))]
    # iç/dış ayrımı
    for j, q in enumerate(s.q):
        P = q[0]; c = sum(P, V()) / len(P); ins = abs(c.x) < W - .15 and abs(c.y) < D - .15 and c.z < s.under(c.y) + .01 and c.z > F0 - .05; s.q[j] = (*q[:8], [(q[4], 1 if ins else .5)] * len(P), None)
    s.q = [q for q in s.q if q[6] < 9]; return s


# ------------------------------------------------------------------ iç mekânlar: zemin z=0 (F0 üstü)
def room(i):
    m = Mesh(); R.seed(i); n, w, h, d = CABINS[i][:4]; W, D = w / 2 - .27, d / 2 - .27; T = "walnut"; back, left, right = D, -W, W; H = h - .30
    ch = lambda x, y, a: at(m, (x, y), a + R.uniform(-9, 9), chair, "oak", item="sandalye", size=(.42, .42, .9), solid=False)
    def dine(x, y, L=1.6, cloth="red", yaw=0):
        at(m, (x, y), yaw, table_, L, .85, .76, T, cloth, item="masa", size=(L, .85, .76)); k = max(2, round(L / .75))
        for e in range(k):
            for q in (-1, 1): u = (e - (k - 1) / 2) * L / k; a = radians(yaw); ch(x + u * cos(a) - q * .66 * -sin(a) * -1, y + u * sin(a) + q * .66 * cos(a), yaw + (0 if q > 0 else 180)); plate(m, (x + u * cos(a) - q * .22 * sin(a), y + u * sin(a) + q * .22 * cos(a), .762)); mug(m, (x + u * cos(a) - q * .2 * sin(a) + .16, y + u * sin(a) + q * .2 * cos(a), .762), "red")
    hearth = lambda x, y, a: at(m, (x, y), a, fireplace, 1.5, item="şömine", size=(1.76, .56, 2.4))
    if i == 0:
        at(m, (left + .36, .95), 90, stove, item="soba", size=(.72, .62, 1.0)); at(m, (left + .32, -1.35), 90, counter, 1.8, "csd", "linen", T, item="tezgâh", size=(1.8, .60, .93)); at(m, (right - .85, back - 1.06), 0, bed, 1.4, 2.0, "red", item="yatak", size=(1.46, 2.04, .9)); dine(1.55, -1.45); at(m, (.95, back - .20), 0, dresser, .46, .55, .38, "oak", 2, 1, item="komodin", size=(.48, .42, .56)); at(m, (.95, back - .2, .57), 0, lamp); at(m, (-.7, .6), 0, rug, 1.5, 1.2); at(m, (-1.0, back - .20), 0, bookcase, 1.0, 1.5, .30, T, "jars", item="raf", size=(1.0, .34, 1.5))
    elif i == 1:
        hearth(right - .30, .9, -90); at(m, (1.6, .9), 90, sofa, 1.7, "teal", item="kanepe", size=(1.74, .92, .85)); at(m, (2.55, .9), 90, coffee, item="sehpa", size=(1.0, .52, .42)); at(m, (2.3, .9), 90, rug, 1.9, 1.5); dine(-2.3, -1.35, 1.5, "linen"); at(m, (left + .32, 1.25), 90, counter, 2.2, "csdc", "sage", "oak", item="tezgâh", size=(2.2, .60, .93)); at(m, (-1.6, back - .20), 0, bookcase, 1.1, 1.9, .30, T, item="kitaplık", size=(1.1, .34, 1.9)); at(m, (right - .3, -1.9), 0, plant, .9, item="saksı", size=(.4, .4, .9))
    elif i == 2:     # karargâh
        at(m, (-2.2, -.2), 0, table_, 2.2, 1.1, .78, T, item="harita masası", size=(2.2, 1.1, .78)); at(m, (-2.55, -.2, .782), 0, mapsheet); [ch(x, .70, 0) for x in (-2.8, -1.6)]; at(m, (2.6, back - .42), 0, desk, item="telsiz", size=(1.5, .75, .78)); at(m, (2.6, back - 1.35), 180, officechair, item="koltuk", size=(.56, .56, 1.05), solid=False); at(m, (right - .27, -.9), -90, bookcase, 1.3, 2.0, .32, T, item="kitaplık", size=(1.3, .34, 2.0)); at(m, (-1.0, back - .33), 0, cabinet, item="dosya", size=(.46, .62, 1.32)); at(m, (-.48, back - .33), 0, cabinet, item="dosya", size=(.46, .62, 1.32)); at(m, (left + .36, 1.9), 90, stove, item="soba", size=(.72, .62, 1.0)); at(m, (left + .1, -.0, 1.65), 90, noticeboard); at(m, (1.9, -2.55), 8, crate, (.9, .6, .5), "olive", item="kasa", size=(1.0, .75, .5)); at(m, (right - .3, -2.6), 0, barrel, "olive", item="varil", size=(.6, .6, .88))
    elif i == 3:     # koğuş
        for x in (left + .52, right - .52): at(m, (x, 1.55), 0, bunk, item="ranza", size=(.96, 2.02, 1.85))
        at(m, (left + .52, -1.4), 0, bunk, item="ranza", size=(.96, 2.02, 1.85)); at(m, (0, back - .27), 0, locker, 4, item="dolap", size=(1.52, .5, 1.82)); dine(1.75, -1.35, 1.3, None); at(m, (-1.3, .4), 90, crate, (.8, .42, .4), "olive", item="sandık", size=(.46, .84, .4)) if 0 else None; at(m, (1.45, .75), 90, crate, (.8, .42, .4), "olive", item="sandık", size=(.84, .46, .4))
    elif i == 4:     # dağ evi salonu
        hearth(0, back - .30, 0); at(m, (-1.75, 2.0), 90, sofa, 1.8, "red", item="kanepe", size=(1.84, .92, .85)); at(m, (1.75, 2.0), -90, sofa, 1.8, "olive", item="kanepe", size=(1.84, .92, .85)); at(m, (0, 1.95), 0, coffee, item="sehpa", size=(1.0, .52, .42)); at(m, (0, 1.9), 0, rug, 2.4, 1.8); dine(-3.2, -1.55, 2.4, "linen"); dine(3.2, -1.55, 2.4, "linen"); at(m, (right - .32, 1.7), -90, counter, 2.6, "cdsoc", "green", T, item="tezgâh", size=(2.6, .60, .93)); at(m, (left + .20, 1.7), 90, bookcase, 1.6, 2.1, .32, T, item="kitaplık", size=(1.6, .34, 2.1)); at(m, (-3.6, back - .37), 0, cask, item="fıçı", size=(.75, .95, .9)) if 0 else None
        at(m, (0, back - .60, 2.62), 0, antlers); [pendant(m, (x, -1.55, H + .1), "rust", .75) for x in (-3.2, 3.2)]
    elif i == 5:
        at(m, (right - .52, back - 1.05), 0, bunk, item="ranza", size=(.96, 2.02, 1.85)); at(m, (left + .36, back - .5), 90, stove, item="soba", size=(.72, .62, 1.0)); at(m, (-1.75, -1.35), 0, table_, 1.2, .75, .76, T, item="masa", size=(1.2, .75, .76)); ch(-1.75, -.70, 0); at(m, (-1.75, -1.35, .762), 0, lamp, .36); at(m, (right - .22, -1.2), -90, bookcase, 1.0, 1.5, .30, "ash", "goods", item="erzak", size=(1.0, .34, 1.5)); at(m, (0, .55), 0, rug, 1.3, 1.0)
    else:
        at(m, (0, back - .40), 0, workbench, 2.0, item="tezgâh", size=(2.0, .76, 1.7)); at(m, (right - .33, .1), -90, rack, 1.5, item="raf", size=(1.5, .62, 2.2)); at(m, (left + .55, 1.0), 0, sacks, 6, item="çuval", size=(1.0, .75, .6)); at(m, (-1.9, -1.35), 6, crate, (.9, .7, .6), item="kasa", size=(1.02, .84, .6)); at(m, (1.9, -1.45), 0, barrel, "blue", item="varil", size=(.6, .6, .88)); at(m, (left + .4, -.25), 0, barrel, "rust", item="varil", size=(.6, .6, .88))
    if i != 4: pendant(m, (0, .3, H + .1), ("red", "teal", "white", "linen", "x", "ochre", "rust")[i], .5)
    bad = []
    for j, (a, p, q) in enumerate(m.items):
        if min(p.x + W, W - q.x, p.y + D, D - q.y) < -.03: bad.append(f"{a} duvara giriyor {tuple(round(v, 2) for v in (p.x + W, W - q.x, p.y + D, D - q.y))}")
        if min(q.x, .55) - max(p.x, -.55) > .03 and p.y < -D + 1.5: bad.append(f"{a} kapıyı kapatıyor")
        for b, r, t in m.items[j + 1:]:
            o = min(q.x, t.x) - max(p.x, r.x), min(q.y, t.y) - max(p.y, r.y), min(q.z, t.z) - max(p.z, r.z)
            if min(o) > .02 and "sandalye" not in (a, b): bad.append(f"{a} x {b} {tuple(round(v, 2) for v in o)}")
    m.q = [(*q[:8], [(q[4], 1)] * len(q[0]), None) for q in m.q]; return m, bad


def antlers(m):
    m.pillow((0, .06, 0), (.34, .08, .46), "WoodBeam", "walnut", .3, 6, lod=(0, 1))
    for q in (-1, 1):
        m.tube([(q * .05, 0, .05), (q * .22, -.08, .20), (q * .42, -.06, .46), (q * .46, -.02, .70)], [.026, .022, .016, .005], "Plain", "linen", 6, (0, 1))
        for a, b in (((.22, -.08, .20), (.20, -.20, .42)), ((.34, -.07, .36), (.56, -.10, .50)), ((.42, -.06, .46), (.34, -.12, .68))): m.tube([(q * a[0], a[1], a[2]), (q * b[0], b[1], b[2])], [.016, .004], "Plain", "linen", 5, (0, 0))


# ------------------------------------------------------------------ köy eşyaları
def cap(m, c, s, puff=.25, rot=(0, 0, 0), lod=(0, 2), n=7): m.pillow(c, s, "Snow", SNOW, puff, n, rot, lod)


def pen(m):
    """2.8 m çit gözü, yükseklik 1.4; x boyunca, merkezde"""
    r = random.Random(4); t = (.52, .42, .34)
    for x in (-1.4,): m.tube([(x, 0, -.3), (x + .01, 0, 1.36)], [.075, .062], "Bark", (.9, .82, .74), 8, (0, 3)); cap(m, (x, 0, 1.38), (.19, .19, .12))
    for z, a in ((1.19, .03), (.63, -.025)):
        m.tube([(-1.46, -.07, z - a), (0, -.07, z + .01), (1.46, -.07, z + a)], [.05, .055, .045], "Bark", (.95, .86, .76), 7, (0, 3)); m.tube([(-1.36, -.07, z - a + .05), (-.5, -.07, z + .055), (.5, -.07, z + .06), (1.36, -.07, z + a + .045)], [.018, .042, .046, .016], "Snow", SNOW, 6, (0, 2))
    m.tube([(-1.3, -.03, .30), (1.3, -.03, 1.22)], .035, "Bark", (.9, .82, .74), 6, (0, 2)); m.solid = [[V(p) for p in ((-.01, 0, 0), (.01, 0, 0), (0, 0, .02))]]
    n = 12          # çitin rüzgâr altındaki kar yığını
    for l, k in enumerate((12, 6, 3)):
        for i in range(k):
            for j in range(3):
                q = lambda a, b: (-1.4 + 2.8 * a / k, -.55 + 1.25 * b / 3, max(0, sin(pi * b / 3)) * (.26 + .10 * sin(a / k * tau)) - .03); m.face([q(i, j), q(i + 1, j), q(i + 1, j + 1), q(i, j + 1)], "Snow", SNOW, smooth=True, lod=(l, l if l < 2 else 3))


def penend(m):
    m.tube([(0, 0, -.3), (.01, 0, 1.36)], [.075, .062], "Bark", (.9, .82, .74), 8, (0, 3)); cap(m, (0, 0, 1.38), (.19, .19, .12)); m.solid = [[V(p) for p in ((-.01, 0, 0), (.01, 0, 0), (0, 0, .02))]]


def timber(m):
    """Eski log_stack ile aynı dış ölçü (en büyük kenar 2.2 m)"""
    r = random.Random(8); k = 0
    for row, n in enumerate((4, 3, 2)):
        for i in range(n):
            y = (i - (n - 1) / 2) * .36; z = .18 + row * .31; e = r.uniform(-.05, .05); R_ = r.uniform(.155, .178); m.tube([(-1.05 + e, y, z), (1.05 + e, y, z)], R_, "BarkPine", (.9, .82, .74), 11, (0, 3), caps=False)
            for q in (-1, 1): p = [(q * 1.05 + e, y + R_ * cos(tau * u / 11), z + R_ * sin(tau * u / 11)) for u in range(11)]; m.face(p if q > 0 else p[::-1], "WoodCut", (.98, .86, .70), uv=[(.5 + .5 * cos(tau * u / 11), .5 + .5 * sin(tau * u / 11)) for u in range(11)], lod=(0, 3))
            if i in (0, n - 1) or row == 2: m.tube([(-.98 + e, y * (1.05 if row < 2 else 1), z + R_ * .8), (0, y * (1.05 if row < 2 else 1), z + R_ * .95), (.98 + e, y * (1.05 if row < 2 else 1), z + R_ * .8)], [.05, .11, .05], "Snow", SNOW, 7, (0, 2))
    for x in (-.7, .7):
        for q in (-1, 1): m.box((x, q * .80, .32), (.08, .08, .72), "WoodBeam", (.5, .4, .3), rot=(q * -.12, 0, 0), lod=(0, 1), along=2)
    cap(m, (0, 0, .02), (2.7, 2.1, .16), .3); m.block((0, 0, .46), (2.1, 1.45, .92))


def campfire(m):
    r = random.Random(5)
    for i in range(11): a = tau * i / 11; flora.boulder(m, 60 + i, (.15, .12, .11), (2, 1, 1, 0), (.62 * cos(a), .62 * sin(a), .02), tint=(.62, .60, .58))
    for i in range(6): a = tau * i / 6 + .3; m.tube([(.50 * cos(a), .50 * sin(a), .05), (.05 * cos(a), .05 * sin(a), .46)], [.055, .04], "Bark", (.34, .28, .24), 7, (0, 3))
    for i in range(3): a = i * 1.1; m.tube([(.42 * cos(a), .42 * sin(a), .09), (-.42 * cos(a), -.42 * sin(a), .10)], .06, "Bark", (.22, .17, .15), 7, (0, 2))
    m.lathe((0, 0, .0), [(.0, .10), (.30, .08), (.46, .03), (.60, .0)], "Soil", (.30, .28, .28), 14, (0, 2))
    for i in range(16): a, d = r.uniform(0, 6.28), r.uniform(0, .30); m.pillow((d * cos(a), d * sin(a), .11), (.10, .08, .06), "Plain", ((1, .36, .08), (1, .55, .14), (.35, .10, .05))[i % 3], .4, 3, (0, 0, a), (0, 1))
    for a in (.8, 2.7, 4.6):       # oturma kütükleri
        c = V((1.75 * cos(a), 1.75 * sin(a), .22)); t = V((-sin(a), cos(a), 0)) * .75; m.tube([c - t, c + t], .20, "BarkPine", (.86, .78, .70), 10, (0, 3)); m.tube([c - t * .92 + V((0, 0, .16)), c + V((0, 0, .18)), c + t * .9 + V((0, 0, .16))], [.05, .10, .06], "Snow", SNOW, 7, (0, 1))
    m.solid = [[V(p) for p in ((-.01, 0, 0), (.01, 0, 0), (0, 0, .02))]]


def mast(m):
    """18 m kafes direk; dört ayağı eski direklerle aynı yerde (±1.2), yukarıda da dik"""
    P = [(x * 1.2, y * 1.2) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for k, (x, y) in enumerate(P):
        x2, y2 = P[(k + 1) % 4]; m.tube([(x, y, -.3), (x, y, 18)], .075, "MetalPainted", "grey", 8, (0, 3)); m.block((x, y, 9), (.15, .15, 18)); m.box((x, y, .12), (.6, .6, .36), "Concrete", "grey", bev=.02, lod=(0, 2)); cap(m, (x, y, .32), (.6, .6, .14))
        for i in range(12):
            z0, z1 = .4 + 1.46 * i, .4 + 1.46 * (i + 1); a, b = ((x, y, z0), (x2, y2, z1)) if i % 2 else ((x2, y2, z0), (x, y, z1)); m.tube([a, b], .026, "MetalPainted", "red" if i % 4 < 2 else "white", 5, (0, 2)); m.tube([(x, y, z1), (x2, y2, z1)], .030, "MetalPainted", "red" if i % 4 < 2 else "white", 5, (0, 3))
            if i % 2: c = ((x + x2) / 2, (y + y2) / 2, z1 + .04); m.tube([(x, y, z1 + .03), c, (x2, y2, z1 + .03)], [.015, .032, .015], "Snow", SNOW, 5, (0, 1))
    for z in (6, 12, 17.9): m.box((0, 0, z), (2.4, 2.4, .05), "MetalRust", "grey", lod=(0, 3)); cap(m, (0, 0, z + .06), (2.2, 2.2, .14), .1)
    for i in range(58): m.tube([(-.2, -1.26, .4 + .3 * i), (.2, -1.26, .4 + .3 * i)], .011, "MetalPainted", "steel", 4, (0, 0))
    for x in (-.2, .2): m.tube([(x, -1.26, .2), (x, -1.26, 17.9)], .018, "MetalPainted", "steel", 5, (0, 1))
    m.tube([(0, 0, 17.9), (0, 0, 18.15)], .05, "MetalPainted", "steel", 6, (0, 1))
    for a, z, r_ in ((.6, 13.4, .62), (3.6, 15.0, .45), (2.2, 10.6, .5)):
        c = V((1.25 * cos(a), 1.25 * sin(a), z)); old = m.M; m.M = old @ Matrix.Translation(c) @ Matrix.Rotation(a, 4, "Z"); m.lathe((.12, 0, 0), [(0, 0), (r_ * .6, .06), (r_, .20), (r_ * .97, .22), (r_ * .55, .09), (0, .04)], "MetalPainted", "white", 18, (0, 2), "X"); m.tube([(-.1, 0, 0), (.36, 0, 0)], .022, "MetalPainted", "dark", 6, (0, 1)); m.M = old
    for x, y in ((.9, .9), (-.9, .9)): m.tube([(x, y, 14), (x, y, 17.2)], .03, "Plain", "white", 6, (0, 1))
    m.box((0, 1.0, .85), (1.1, .5, 1.3), "MetalPainted", "sage", bev=.02, lod=(0, 3)); cap(m, (0, 1.0, 1.55), (1.15, .56, .16)); m.block((0, 1.0, .75), (1.1, .5, 1.5)); m.tube([(.3, 1.0, 1.5), (.3, 1.05, 3), (1.1, 1.15, 3.4), (1.13, 1.13, 14)], .022, "Plain", "black", 5, (0, 1))


def sandwall(m):
    """8.2 x .75 x 1.1 m: çarpışması eski siperle aynı"""
    r = random.Random(3); rows = 5; h = 1.1 / rows
    for i in range(rows):
        for j in (-1, 1):
            n = 14; off = .29 * (i % 2)
            for k in range(n + (i % 2 == 0)):
                x = -4.1 + .293 + .586 * k + off - (.29 if i % 2 == 0 and k == n else 0)
                if abs(x) > 3.95: continue
                g = r.uniform(.78, 1.10); t = (.86 * g, .75 * g, .58 * g * r.uniform(.92, 1.06)); y = j * (.185 - .012 * i); w_ = r.uniform(.56, .66)
                m.pillow((x + r.uniform(-.03, .03), y + r.uniform(-.03, .03), h * (i + .5) + r.uniform(-.012, .012)), (w_, r.uniform(.35, .41), h * r.uniform(1.18, 1.38)), "Fabric", t, .5, 5, (r.uniform(-.10, .10), r.uniform(-.09, .09), r.uniform(-.13, .13)), (0, 0)); m.pillow((x, y, h * (i + .5)), (.62, .38, h * 1.25), "Fabric", t, .5, 3, (0, 0, 0), (1, 1))
                if j < 0: u = x + w_ * .40; m.tube([(u, y - .165, h * (i + .5) - .06), (u, y - .185, h * (i + .5)), (u, y - .165, h * (i + .5) + .06)], .012, "Fabric", (.45, .38, .28), 4, (0, 0))
    for k in range(17): x = -3.95 + .49 * k + r.uniform(-.08, .08); cap(m, (x, r.uniform(-.06, .06), 1.09), (r.uniform(.55, .85), .62, r.uniform(.07, .12)), .4, (0, 0, r.uniform(-.2, .2)), (0, 1), 5)
    m.box((0, 0, .55), (8.2, .70, 1.1), "Fabric", (.78, .74, .66), lod=(2, 3)); m.block((0, 0, .55), (8.2, .75, 1.1))
    for j in (-1, 1):
        for k in range(20):
            q = lambda a, b: (-4.2 + .42 * a, j * (.36 + .55 * b / 2), (.34 + .10 * nz(a * .5, j, 2)) * (1 - b / 2) ** 1.6 - .04 * b); p = [q(k, 0), q(k, 1), q(k + 1, 1), q(k + 1, 0)]; m.face(p if j < 0 else p[::-1], "Snow", SNOW, smooth=True, lod=(0, 2)); p = [q(k, 1), q(k, 2), q(k + 1, 2), q(k + 1, 1)]; m.face(p if j < 0 else p[::-1], "Snow", SNOW, smooth=True, lod=(0, 2))


def box1(m):
    """1 m'lik birim kasa; oyunda ölçeklenir"""
    crate(m, (.96, .96, .92), "oak"); m.solid = []; m.block((0, 0, .48), (.96, .96, .96)); cap(m, (0, 0, .96), (.94, .94, .15), .15, n=8)


def sled(m):
    for q in (-1, 1): m.tube([(q * .24, -.62, .04), (q * .24, .45, .04), (q * .24, .70, .14), (q * .24, .78, .32)], .020, "WoodBeam", "oak", 6, (0, 2)); [m.box((q * .24, y, .15), (.03, .03, .22), "WoodBeam", "oak", lod=(0, 1)) for y in (-.4, .1, .45)]
    for i in range(5): m.box((-.20 + .10 * i, -.05, .27), (.075, 1.15, .018), "WoodPlank", "red" if i % 2 == 0 else "oak", lod=(0, 2), along=1)
    m.box((0, .76, .32), (.52, .03, .03), "WoodBeam", "oak", lod=(0, 1)); cap(m, (0, -.1, .30), (.46, .95, .10)); m.block((0, 0, .2), (.5, 1.2, .3))


def guide(m):
    m.tube([(0, 0, -.3), (.01, 0, 2.25)], .055, "Bark", (.9, .8, .7), 8, (0, 3)); cap(m, (.01, 0, 2.28), (.17, .17, .12))
    for t, z, a, c in (("DAĞ EVİ", 1.95, .12, "red"), ("TELSİZ", 1.60, -2.6, "navy"), ("DERE", 1.25, 1.2, "green")):
        old = m.M; m.M = old @ Matrix.Rotation(a, 4, "Z"); m.box((.42, -.06, z), (.92, .035, .24), "WoodPlank", (.72, .56, .40), bev=.008, lod=(0, 2)); House.text(m, t, (.44, -.082, z), .13, (.16, .10, .07)); m.pillow((.42, -.06, z + .13), (.86, .07, .05), "Snow", SNOW, .3, 5, lod=(0, 1)); m.M = old


def plankway(m):
    """Donmuş derenin üstündeki 5.2 m tahta geçit (z boyunca -> y)"""
    r = random.Random(2)
    for x in (-.75, .75): m.tube([(x, -2.75, -.02), (x, 0, .06), (x, 2.75, -.02)], .11, "BarkPine", (.8, .7, .6), 8, (0, 3))
    for i in range(24): y = -2.6 + .226 * i; m.box((r.uniform(-.03, .03), y, .16 + .03 * cos(y * .55)), (1.9, .20, .05), "WoodPlank", (.62 * r.uniform(.85, 1.1), .52, .42), lod=(0, 1), along=0)
    m.box((0, 0, .17), (1.9, 5.3, .05), "WoodPlank", (.62, .52, .42), lod=(2, 3)); m.solid = []
    for a, b, z0, z1 in ((-3.2, -2.4, -.05, .19), (-2.4, 2.4, .19, .19), (2.4, 3.2, .19, -.05)): m.solid.append([V(p) for p in ((-.95, a, z0), (.95, a, z0), (.95, b, z1), (-.95, b, z1))])
    for x in (-.93, .93):
        for y in (-2.4, 0, 2.4): m.box((x, y, .62), (.09, .09, 1.0), "WoodBeam", (.6, .5, .4), lod=(0, 2), along=2); cap(m, (x, y, 1.14), (.14, .14, .08))
        m.tube([(x, -2.5, 1.02), (x, 2.5, 1.02)], .04, "Bark", (.9, .8, .7), 7, (0, 3)); m.tube([(x, -2.3, 1.06), (x, 0, 1.07), (x, 2.3, 1.06)], [.02, .04, .02], "Snow", SNOW, 6, (0, 1)); m.block((x, 0, .6), (.08, 5.0, 1.0))
        for i in range(8): y = -2.4 + .62 * i; cap(m, (x * .80, y, .21), (.36, .55, .08), .3, lod=(0, 1), n=5)


def leafdoor(m):
    """Kütük ev kapısı, menteşe x=0"""
    w, h = DW - .03, DH - .03; t = (.42, .20, .14)
    for i in range(6): m.box((w * (i + .5) / 6, 0, h / 2), (w / 6 - .008, .045, h), "WoodPlank", t, bev=.006, lod=(0, 1), along=2)
    m.box((w / 2, 0, h / 2), (w - .01, .020, h - .01), "WoodPlank", tuple(c * .5 for c in t), lod=(0, 1), along=2); m.box((w / 2, 0, h / 2), (w, .045, h), "WoodPlank", t, lod=(2, 3), along=2)
    for q in (-1, 1):
        for z in (.32, h - .32): m.box((w / 2, q * .035, z), (w - .10, .03, .13), "WoodBeam", (.34, .16, .11), bev=.006, lod=(0, 1)); m.box((w * .36, q * .054, z), (w * .62, .008, .045), "MetalRust", "dark", lod=(0, 0))
        m.tube([(w - .09, q * .03, 1.0), (w - .09, q * .10, 1.0), (w - .09, q * .10, 1.16), (w - .09, q * .03, 1.16)], .011, "MetalPainted", "black", 6, (0, 0))
    m.block((w / 2, 0, h / 2), (w, .06, h))


def crag(i):
    """Karlı kaya; en büyük kenarı 1 m, oyunda ölçeklenir. Kar ayrı kabuk olarak üste oturur"""
    m = Mesh(); r = random.Random(740 + i); sh = [(1, .80, .72), (.80, .74, .98), (1.1, .74, .50), (.92, .90, .60), (1.05, .66, .78), (.86, .96, .56)][i]; g = r.uniform(.80, .98); flora.boulder(m, 740 + i, tuple(q * .72 for q in sh), (4, 3, 2, 1), tint=(g, g, g * 1.02), facets=11 + i)
    P = [p for q in m.q for p in q[0]]; k = 1 / max(max(p[a] for p in P) - min(p[a] for p in P) for a in range(3)); base = min(p.z for p in P); out = []
    for q in m.q:
        pts = [p * k for p in q[0]]; out.append((pts, *q[1:])); n = (pts[1] - pts[0]).cross(pts[2] - pts[0]).normalized()
        if n.z > .52 and q[6] < 3:
            f = lambda p: p + V((0, 0, .055 * min(1, max(0, (p.z - .06) * 5)) * (1 + .5 * nz(p.x * 5, p.y * 5, i)) + .004)); T = [f(p) for p in pts]; out.append((T, [(p.x * .33, p.y * .33) for p in T], INDEX["Snow"], SNOW, 1, True, q[6], q[7], None, None))
    m.q = out; m.solid = [[p.copy() for p in q[0]] for q in out if q[6] == 2 and q[2] == INDEX["RockFace"]]; return m


PROPS = dict(CabinDoor=leafdoor, Pen=pen, PenEnd=penend, Timber=timber, Campfire=campfire, Mast=mast, SandWall=sandwall, SnowCrate=box1, Sled=sled, Guide=guide, Plankway=plankway)

# ------------------------------------------------------------------ kar yüklü köknarlar
FIR = [(12.4, .205, (.24, .34, .24), .045, -.16), (10.8, .235, (.27, .37, .25), .05, -.22), (13.6, .175, (.22, .32, .25), .05, -.10), (9.4, .25, (.28, .38, .27), .035, -.26), (11.6, .19, (.23, .33, .22), .10, -.14), (12.9, .225, (.25, .36, .27), .06, -.20)]


def fir(i):
    H, wide, hue, start, lift = FIR[i]; r = random.Random(170 + i); m = flora.Plant(i); W = H * wide; m.crown = (V((0, 0, H * .5)), W * .95, H * .62); bt = (.92, .82, .74); base = .020 * H + .03; Up = V((0, 0, 1)); snow = (.93, .96, 1)
    trunk = [V((0, 0, -.6))] + flora.bend(r, (0, 0, 0), (0, 0, 1), H * .985, 10, .014, .10); Rr = [base * 1.5, base * 1.25] + [max(.012, base * (1 - k / 10)) for k in range(1, 11)]
    for l, (n, st) in enumerate(((10, 1), (7, 1), (5, 5))): m.limb(trunk[::st] + ([trunk[-1]] if st > 1 else []), Rr[::st] + ([.012] if st > 1 else []), "BarkPine", bt, n, (l, l))
    jit = lambda: tuple(c * r.uniform(.82, 1.14) for c in hue); dz = .44 * (H / 10) ** .5; z = H * start; w = 0

    def pad(p, d, L, wd, droop, lod, rows, th):
        """Dalın sırtına oturan kar yastığı"""
        sd = d.cross(Up).normalized(); g = []; k0 = r.uniform(.10, .22); seed = r.random() * 50
        for j in range(rows + 1):
            t = k0 + (.97 - k0) * j / rows; c = p + d * (L * t) - Up * (droop * L * t * t); prof = math.sin(pi * min(1, .12 + .86 * j / rows)) ** .6; hw = wd * .40 * prof * (1 + .5 * noise.noise(V((t * 6, seed, 1)))); up = th * prof * (1 + .6 * noise.noise(V((t * 5, seed, 2)))); g.append([c - sd * hw - Up * (.10 * hw + .02), c + Up * up, c + sd * hw - Up * (.10 * hw + .02)])
        for j in range(rows):
            for q in (0, 1):
                P = [g[j][q], g[j][q + 1], g[j + 1][q + 1], g[j + 1][q]]; side = [-1 + q, q, q, -1 + q]      # -1 sol kenar, 0 sırt, 1 sağ kenar
                m.put(P, [(v.x / 3, v.y / 3) for v in P], "Snow", snow, lod, [max(.72, m.shade(v)[0]) for v in P], [0] * 4, [(Up + sd * (.75 * e) + d * .12).normalized() for e in side])

    while z < H * .985:
        t = (z / H - start) / (1 - start); L = W * ((1 - t) ** .85 + .06) * r.uniform(.92, 1.08); n = 7 if t < .72 else 5; ph = w * 1.1 + r.uniform(0, .5)
        for k in range(n):
            a = ph + tau * k / n + r.uniform(-.16, .16); l = L * r.uniform(.84, 1.12); d = V((cos(a), sin(a), lift + .62 * t)).normalized(); kz = min(10, 1 + int(z / H * 10)); p = V((trunk[kz].x, trunk[kz].y, z + r.uniform(-.08, .08))); tt = jit(); wd = l * .80; heavy = r.uniform(.7, 1.25)
            m.limb([p, p + d * l * .55 - V((0, 0, .06 * l))], [max(.008, base * .22 * (1 - t)), .005], "BarkPine", bt, 3, (0, 0), .6)
            m.card(p, d, Up, l, wd, "Spruce", tt, (0, 0), "Needle", .22, .22, 3, .5); m.card(p + d * l * .10 - V((0, 0, .05)), d, V((-sin(a), cos(a), .35)), l * .86, wd * .55, "Spruce", tuple(c * .82 for c in tt), (0, 0), "Needle", 0, .28, 2, .5)
            m.card(p, d, Up, l, wd * 1.1, "Spruce", tt, (1, 1), "Needle", .22, .22, 1, .5)
            if w % 2 == 0 and k % 2 == 0: m.card(p, d, Up, l * 1.06, wd * 2.0, "Spruce", tt, (2, 2), "Needle", .25, .22, 1, .5); pad(p + V((0, 0, .06)), d, l * 1.02, wd * 1.5 * heavy, .22, (2, 2), 1, .12)
            if r.random() < .90:
                pad(p + V((0, 0, .035)), d, l, wd * heavy, .22, (0, 0), 4, .055 + .055 * heavy * min(1, l)); pad(p + V((0, 0, .04)), d, l, wd * heavy * 1.05, .22, (1, 1), 1, .10)
        z += dz * (1 - .35 * t); w += 1
    tip = V((trunk[-1].x, trunk[-1].y, H * .93))
    for u in (V((1, 0, 0)), V((0, 1, 0))): m.card(tip, Up, u, H * .085, H * .045, "Spruce", jit(), (0, 2), "Needle", 0, 0, 1, .3)
    q_ = .55 * H; lo = -.04 * H; u, e = (10 + i) / 16, .002       # LOD3 kartı: Frost_C atlası, sütun 10-15
    m.put([(-q_, 0, lo), (q_, 0, lo), (q_, 0, lo + 2 * q_), (-q_, 0, lo + 2 * q_)], [(u + e, e), (u + 1 / 16 - e, e), (u + 1 / 16 - e, .125 - e), (u + e, .125 - e)], "Card", (1, 1, 1), (3, 3), [1] * 4, [0] * 4, [V((0, 0, 1))] * 4)
    # taç çarpışması: eski modeldeki gibi mermi ve görüşü keser; gözle görülen sık bölgenin biraz içinde
    prof = [(0, base * 1.2), (H * start + .15, base * 1.2), (H * start + .35, W * .66), (H * .45, W * .42), (H * .97, .05)]
    for (z0, r0), (z1, r1) in zip(prof, prof[1:]):
        for j in range(8): a, b = tau * j / 8, tau * (j + 1) / 8; m.solid.append([V((r0 * cos(a), r0 * sin(a), z0)), V((r0 * cos(b), r0 * sin(b), z0)), V((r1 * cos(b), r1 * sin(b), z1)), V((r1 * cos(a), r1 * sin(a), z1))])
    return m


def alpine():
    bad = 0
    for i, c in enumerate(CABINS): yield c[0], cabin(i)
    for i, c in enumerate(CABINS): m, b = room(i); bad += len(b); print("[ODA]", c[0], len(m.items), *b[:8], sep="  "); yield "In" + c[0], m
    for k, f in PROPS.items(): m = Mesh(); random.seed(k); R.seed(k); f(m); yield k, m
    for i in range(6): yield f"Crag{i}", crag(i)
    for i in range(6): yield f"Fir{i}", fir(i)
    assert not bad, "yerleşim sorunu"
