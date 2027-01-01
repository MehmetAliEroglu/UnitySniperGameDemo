"""Bina kabukları: gerçek duvar kalınlığı, açılmış pencere/kapı boşlukları, kat döşemeleri, merdiven, bodrum ve çatı katı.
Ölçü sözleşmesi: dış x=±3.95, y=±3.59; döşeme üstü .14 + 3.1*kat; giriş güneyde (y=-3.59), kapı x ±.94.
PLANS, oyunun kullandığı pencere/kat verisidir ve LivingPlans.cs olarak yazılır."""
from kit import *
from furnish import *

W, D, F0, FH, TH = 3.95, 3.59, .14, 3.1, .22
HOLE = (-1.9, 1.0, 2.30, D - TH)      # merdiven boşluğu
PLANS = {}


class House(Mesh):
    def __init__(s, name, floors=1, wall="Plaster", tint="cream", roof="gable", rmat="RoofTile", rtint="white", pitch=38, knee=0, cellar=False, stairs=True,
                 frame="white", shut="teal", trim="StoneBlock", kind="home", inn="Paint", itint="cream", floor="WoodFloor", height=None, door=True):
        super().__init__()
        random.seed(name); s.name, s.floors, s.kind, s.wallm, s.tint, s.frame, s.shut, s.trim = name, floors, kind, wall, tint, frame, shut, trim
        s.inn, s.itint, s.floorm = inn, itint, floor
        s.h = height or F0 + FH * floors + .02; s.knee, s.pitch, s.roof, s.rmat, s.rtint = knee, radians(pitch), roof, rmat, rtint
        s.eave = s.h + knee; s.plan = dict(floors=floors, attic=knee > 1, cellar=cellar, windows=[], door=door, kind=kind)
        s.stairs = stairs and (floors > 1 or knee > 1); s.cellar = cellar; PLANS[name] = s.plan

    # duvar yerel çerçevesi: x duvar boyunca, y içeri, z yukarı
    def local(s, a, b):
        a, b = V((*a, 0)), V((*b, 0)); t = (b - a).normalized(); i = V((-t.y, t.x, 0))
        return Matrix(((t.x, i.x, 0, a.x), (t.y, i.y, 0, a.y), (0, 0, 1, 0), (0, 0, 0, 1)))

    SIDES = dict(S=((-W, -D), (W, -D)), N=((W, D), (-W, D)), E=((W, -D), (W, D)), Q=((-W, D), (-W, -D)))

    def side(s, k, z0, z1, wins=(), doors=(), top=None, mat=None, tint=None, inn=None):
        """wins: (s merkez, z taban, genişlik, yükseklik[, stil])"""
        a, b = s.SIDES[k]; mat, tint = mat or s.wallm, tint or s.tint
        H = [(w[0] - w[2] / 2, w[0] + w[2] / 2, w[1], w[1] + w[3]) for w in wins] + list(doors)
        s.wall(a, b, z0, z1, mat, inn or s.inn, H, TH, tint, s.itint, top, lod=(0, 1))
        s.wall(a, b, z0, z1, mat, None, doors, TH, tint, top=top, solid=False, lod=(2, 3))
        old = s.M; s.M = s.local(a, b)
        for w in wins: s.window(*w[:4], w[4] if len(w) > 4 else s.kind)
        s.M = old

    def window(s, x, z, w, h, style):
        f = s.frame; g = .055
        s.box((x, -.012, z + h / 2), (w - .04, .012, h - .04), "Plain", (.13, .17, .20), lod=(2, 3), skip="+x-x+y+z-z"); s.box((x, -.02, z + h * .55), (w, .012, .06), "WoodBeam", f, lod=(2, 2), skip="+x-x+y+z-z")
        for q in (-1, 1): s.box((x + q * (w / 2 - g / 2), .10, z + h / 2), (g, .09, h), "WoodBeam" if style != "work" else "MetalPainted", f, bev=.006, lod=(0, 1), skip="-y" if 0 else "")
        for q in (0, 1): s.box((x, .10, z + g / 2 + q * (h - g)), (w - 2 * g, .09, g), "WoodBeam" if style != "work" else "MetalPainted", f, bev=.006, lod=(0, 1))
        nx = 1 if w < 1 else 2 if style != "work" else 4; nz = 2 if style == "home" else 3 if style in ("work", "civic") else 1
        for i in range(1, nx): s.box((x - w / 2 + w * i / nx, .10, z + h / 2), (.045 if nx == 2 else .028, .06, h - 2 * g), "WoodBeam" if style != "work" else "MetalPainted", f, lod=(0, 1))
        for i in range(1, nz): s.box((x, .10, z + (h * i / nz if style != "home" else h * .68)), (w - 2 * g, .05, .03), "WoodBeam" if style != "work" else "MetalPainted", f, lod=(0, 1))
        s.box((x, .0, z - .04), (w + .22, .26, .075), s.trim if style != "work" else "Concrete", "white", bev=.012, lod=(0, 2))           # denizlik
        s.box((x, .215, z - .02), (w + .06, .11, .035), "WoodBeam", f, bev=.006, lod=(0, 0))                                               # iç eşik
        if style in ("home", "civic"):
            s.box((x, -.005, z + h + .10), (w + .28, .10, .20), s.trim, "white", bev=.014, lod=(0, 1))
            if style == "civic": s.box((x, -.03, z + h + .225), (w + .42, .20, .06), s.trim, "white", bev=.012, lod=(0, 1))
        if style == "home" and s.shut and w > .8:
            for q in (-1, 1):
                sw = w / 2; cx = x + q * (w / 2 + sw / 2 + .03); fr = .055
                s.box((cx, -.028, z + h / 2), (sw - .03, .02, h), "WoodBeam", s.shut, lod=(0, 2), along=2)
                for e in (-1, 1): s.box((cx + e * (sw / 2 - fr / 2 - .01), -.045, z + h / 2), (fr, .035, h), "WoodBeam", s.shut, bev=.005, lod=(0, 1))
                for e in (0, .5, 1): s.box((cx, -.045, z + fr / 2 + e * (h - fr)), (sw - 2 * fr, .035, fr), "WoodBeam", s.shut, lod=(0, 1))
                n = int((h - .2) / .075)
                for i in range(n): s.box((cx, -.044, z + .10 + (h - .2) * (i + .5) / n), (sw - 2 * fr, .034, .012), "WoodBeam", s.shut, rot=(-.6, 0, 0), lod=(0, 0))
                for e in (.2, .8): s.box((x + q * (w / 2 + .05), -.066, z + h * e), (.16, .012, .03), "MetalRust", "dark", lod=(0, 0))
        c = s.M @ V((x, .10, z + h / 2)); t = s.M.to_3x3() @ V((1, 0, 0)); i = s.M.to_3x3() @ V((0, 1, 0))
        s.plan["windows"].append([round(c.x, 3), round(c.y, 3), round(c.z, 3), 0 if abs(t.x) > .5 else 90, round(w - .10, 3), round(h - .10, 3), round(i.x), round(i.y), int(style == "home")])

    def door(s, x=0, w=1.88, h=2.38, hood=True, trans=True):
        """Güney kapı kasası. Kanat oyunda ayrı düğümdür."""
        z = F0; y = -D
        for q in (-1, 1): s.box((x + q * (w / 2 + .055), y + .06, z + h / 2), (.11, .24, h), "WoodBeam", s.frame, bev=.008, lod=(0, 2), solid=True)
        s.box((x, y + .06, z + h + .055), (w + .22, .24, .11), "WoodBeam", s.frame, bev=.008, lod=(0, 2))
        s.box((x, y - .28, .07), (w + .5, .62, .14), s.trim if s.trim != "WoodBeam" else "Concrete", "white", bev=.02, lod=(0, 2))
        s.solid.append([s.M @ V(p) for p in ((x - 1.2, y - .95, 0), (x + 1.2, y - .95, 0), (x + 1.2, y + .05, F0), (x - 1.2, y + .05, F0))])
        if hood:
            for q in (-1, 1):
                s.tube([(x + q * (w / 2 + .1), y - .02, 2.45), (x + q * (w / 2 + .1), y - .5, 2.75), (x + q * (w / 2 + .1), y - .95, 2.93)], .035, "WoodBeam", "walnut", 6, (0, 1))
                s.box((x + q * (w / 2 + .1), y - .52, 2.95), (.07, 1.05, .08), "WoodBeam", "walnut", rot=(.16, 0, 0), lod=(0, 1))
            s.box((x, y - .52, 3.02), (w + .75, 1.16, .07), s.rmat, s.rtint, rot=(.16, 0, 0), lod=(0, 3), solid=True)
        s.box((x + w / 2 + .32, y - .02, 1.62), (.20, .03, .13), "Plain", "navy", bev=.005, lod=(0, 0))
        s.text(str(random.randint(2, 98)), (x + w / 2 + .32, y - .038, 1.62), .09, "white")
        s.lathe((x + w / 2 + .32, y - .06, 2.12), [(.0, -.09), (.055, -.09), (.075, .06), (.03, .10), (0, .10)], "Plain", (1, .86, .60), 10, (0, 1)); s.box((x + w / 2 + .32, y - .03, 2.24), (.06, .10, .03), "MetalPainted", "black", lod=(0, 1))

    def text(s, t, c, size, tint="white", mat="Plain", lod=(0, 1), yaw=0):
        cu = bpy.data.curves.new("t", "FONT"); cu.body = t; cu.size = size; cu.align_x = cu.align_y = "CENTER"; cu.resolution_u = 2; cu.extrude = .004
        cu.font = bpy.data.fonts.load("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", check_existing=True)
        o = bpy.data.objects.new("t", cu); bpy.context.scene.collection.objects.link(o)
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        old = s.M; s.M = old @ Matrix.Translation(V(c)) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Rotation(pi / 2, 4, "X")
        for p in me.polygons: s.face([me.vertices[i].co for i in p.vertices], mat, tint, lod=lod)
        s.M = old; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)

    # ------------------------------------------------------------ döşeme, merdiven
    def slab(s, z, th, hole, floor=None, ceil="Paint", under=True):
        x0, x1, y0, y1 = -W + TH - .01, W - TH + .01, -D + TH - .01, D - TH + .01
        R = [(x0, x1, y0, y1)] if not hole else [(x0, x1, y0, HOLE[2]), (x0, HOLE[0], HOLE[2], y1), (HOLE[1], x1, HOLE[2], y1)]
        for a, b, c, d in R:
            s.face([(a, c, z), (b, c, z), (b, d, z), (a, d, z)], floor or s.floorm, lod=(0, 2))
            if under: s.face([(a, d, z - th), (b, d, z - th), (b, c, z - th), (a, c, z - th)], ceil, lod=(0, 1), ao=.85)
            s.solid.append([V(p) for p in ((a, c, z), (b, c, z), (b, d, z), (a, d, z))]); s.solid.append([V(p) for p in ((a, d, z - th), (b, d, z - th), (b, c, z - th), (a, c, z - th))])
        if hole:
            a, b, c, d = HOLE
            for p in ([(a, c, z), (b, c, z), (b, c, z - th), (a, c, z - th)], [(a, d, z), (a, c, z), (a, c, z - th), (a, d, z - th)], [(b, c, z), (b, d, z), (b, d, z - th), (b, c, z - th)]):
                s.face(p[::-1], "WoodBeam", "walnut", lod=(0, 1)); s.face(p, "WoodBeam", "walnut", lod=(0, 1)); s.solid.append([V(q) for q in p])
            # korkuluk
            s.rail([(a + .02, c - .03, z), (b + .03, c - .03, z), (b + .03, d, z)])

    def rail(s, P, h=.95, tint="walnut"):
        P = [V(p) for p in P]
        for a, b in zip(P, P[1:]):
            L = (b - a).length; n = max(2, round(L / .13))
            for i in range(n + 1):
                q = a.lerp(b, i / n); post = i in (0, n)
                s.box((q.x, q.y, q.z + h / 2), (.075, .075, h + .06) if post else (.026, .026, h), "WoodBeam", tint, bev=.006 if post else 0, lod=(0, 1) if post or i % 2 == 0 else (0, 0))
            c = (a + b) / 2; d = b - a
            s.box((c.x, c.y, c.z + h + .02), (abs(d.x) + .08 if abs(d.x) > abs(d.y) else .07, .07 if abs(d.x) > abs(d.y) else abs(d.y) + .08, .05), "WoodBeam", tint, bev=.012, lod=(0, 1))
            s.block((c.x, c.y, c.z + h / 2), (max(abs(d.x), .06), max(abs(d.y), .06), h))

    def flight(s, z, tint="walnut", tread="WoodBeam"):
        """x=2.3 altında başlar, x=-1.9 üstünde biter"""
        n = 16; run = 4.2; g = run / n; r = FH / n; y0, y1 = HOLE[2] + .02, HOLE[3] - .01; ym = (y0 + y1) / 2; w = y1 - y0
        for i in range(n):
            x = 2.3 - g * i; zt = z + r * (i + 1)
            s.box((x - g / 2 + .015, ym, zt - .02), (g + .03, w, .04), tread, "oak", bev=.008, lod=(0, 1), along=1)
            s.box((x - .008, ym, zt - r / 2 - .02), (.016, w, r - .04), "WoodBeam", tint, lod=(0, 1), along=1)
        sl = atan2(FH, run); c = ((2.3 - 1.9) / 2, 0, z + FH / 2)
        for y in (y0 + .015, y1 - .015): s.box((c[0], y, c[2] - .02), (hypot(run, FH) - .1, .035, .30), "WoodBeam", tint, rot=(0, sl, 0), lod=(0, 1))
        s.solid.append([V(p) for p in ((2.42, y0, z), (2.42, y1, z), (-1.9, y1, z + FH), (-1.9, y0, z + FH))])
        s.solid.append([V(p) for p in ((2.42, y1, z - .22), (2.42, y0, z - .22), (-1.9, y0, z + FH - .22), (-1.9, y1, z + FH - .22))])
        s.face([(2.3, y1, z - .16), (2.3, y0, z - .16), (-1.9, y0, z + FH - .16), (-1.9, y1, z + FH - .16)], "WoodPlank", "ash", lod=(0, 1))
        # tırabzan
        for i in range(0, n, 1):
            x = 2.3 - g * (i + .5); zb = z + r * (i + 1)
            if zb + .9 < z + FH - .25: s.box((x, y0 + .03, zb + .44), (.026, .026, .88), "WoodBeam", tint, lod=(0, 0) if i % 2 else (0, 1))
        k = .74; s.box((2.3 - run * k / 2, y0 + .03, z + r + .90 + FH * k / 2 - .06), (hypot(run, FH) * k, .06, .05), "WoodBeam", tint, rot=(0, sl, 0), bev=.012, lod=(0, 1))
        s.box((2.33, y0 + .03, z + .58), (.09, .09, 1.16), "WoodBeam", tint, bev=.012, lod=(0, 1))

    def structure(s):
        s.slab(F0, .25, s.cellar)
        for k in range(1, s.floors): s.slab(F0 + FH * k, .24, True)
        for k in range(s.floors - 1 + (1 if s.knee > 1 else 0)): s.flight(F0 + FH * k)
        if s.knee > 1: s.slab(F0 + FH * s.floors, .24, True, "WoodPlank")
        elif s.roof != "open" and s.floors * FH + F0 + .2 >= s.h: s.slab(s.h - .01, .1, False, "WoodPlank")
        if s.cellar:
            s.flight(F0 - FH, "dark", "StoneBlock")
            z = F0 - FH; x0, x1, y0, y1 = -W + TH, W - TH, -D + TH, D - TH
            s.quad((x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z), "Concrete", "grey", lod=(0, 1))
            for p in ([(x0, y0), (x1, y0)], [(x1, y0), (x1, y1)], [(x1, y1), (x0, y1)], [(x0, y1), (x0, y0)]):
                a, b = p; q = [(*b, z), (*a, z), (*a, F0 - .25), (*b, F0 - .25)]
                s.face(q, "StoneBlock", "ash", lod=(0, 1), ao=.8); s.solid.append([V(v) for v in q])
            s.solid.append([V(p) for p in ((x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z))])
        # temel ve süpürgelik
        s.plinth()

    def plinth(s, h=.42, mat=None):
        m = mat or s.trim; m = m if m != "WoodBeam" else "Concrete"
        for a, b in (((-W, -D), (-1.05, -D)), ((1.05, -D), (W, -D)), ((W, -D), (W, D)), ((W, D), (-W, D)), ((-W, D), (-W, -D))) if s.plan["door"] is not None else (s.SIDES.values()):
            old = s.M; s.M = s.local(a, b); L = hypot(b[0] - a[0], b[1] - a[1])
            s.box((L / 2, 0, h / 2 - .45), (L + .10, .10, h + .9), m, "grey", lod=(0, 2)); s.box((L / 2, -.055, h + .015), (L + .13, .05, .03), m, "white", rot=(-.3, 0, 0), lod=(0, 0)); s.M = old

    def quoins(s, z0, z1, mat=None, tint="white"):
        n = int((z1 - z0) / .34)
        for i in range(n):
            z = z0 + (z1 - z0) * (i + .5) / n; a, b = (.44, .28) if i % 2 else (.28, .44)
            for x in (-1, 1):
                for y in (-1, 1):
                    s.box((x * (W - a / 2 + .025), y * (D + .012), z), (a, .05, (z1 - z0) / n - .012), mat or s.trim, tint, bev=.01, lod=(0, 1)); s.box((x * (W + .012), y * (D - b / 2 + .025), z), (.05, b, (z1 - z0) / n - .012), mat or s.trim, tint, bev=.01, lod=(0, 1))

    def band(s, z, h=.16, out=.05, mat=None, tint="white"):
        for q in (-1, 1): s.box((0, q * (D + out / 2), z), (2 * W + 2 * out, out, h), mat or s.trim, tint, bev=.01, lod=(0, 2)); s.box((q * (W + out / 2), 0, z), (out, 2 * D, h), mat or s.trim, tint, bev=.01, lod=(0, 2))

    # ------------------------------------------------------------ çatılar
    def gable(s, over=.48, ox=.42, chimney=True, dormers=(), th=.16):
        t = tan(s.pitch); zr = s.eave + t * D; L = 2 * (W + ox); sl = (D + over) / cos(s.pitch)
        s.gut = s.eave - t * over
        for q in (-1, 1):
            c = V((0, q * (D + over) / 2, s.eave + t * (D - (D + over) / 2))); n = V((0, q * sin(s.pitch), cos(s.pitch)))
            y0, y1 = q * (D + over), 0; z0, z1 = s.eave - t * over, zr; X = L / 2; up = n * th
            low = [V((-X, y0, z0)), V((X, y0, z0)), V((X, y1, z1)), V((-X, y1, z1))]
            hi = [p + up for p in low]; hi[2].y = hi[3].y = 0; hi[2].z = hi[3].z = zr + th / cos(s.pitch)
            if q > 0: hi = [hi[1], hi[0], hi[3], hi[2]]; low = [low[1], low[0], low[3], low[2]]
            s.face(hi, s.rmat, s.rtint, lod=(0, 3)); s.face(low[::-1], "WoodPlank", "ash", lod=(0, 2), ao=.7); s.solid.append(hi); s.solid.append(low[::-1])
            for a, b in ((0, 1), (1, 2), (3, 0)): s.face([low[a], low[b], hi[b], hi[a]], "WoodBeam", s.frame, lod=(0, 2))
            for x in (-X, X): s.box((x + (.02 if x > 0 else -.02), (y0 + y1) / 2, (z0 + z1) / 2 + .02), (.045, sl + .06, .24), "WoodBeam", s.frame, rot=(-q * s.pitch, 0, 0), lod=(0, 1))       # rüzgâr tahtası
            # oluk + iniş
            yg = q * (D + over + .05); zg = z0 - .0
            for k in range(6):
                a0, a1 = pi + pi * k / 6, pi + pi * (k + 1) / 6; r = .075
                p = [(-X, yg + r * cos(a0), zg + r * sin(a0)), (X, yg + r * cos(a0), zg + r * sin(a0)), (X, yg + r * cos(a1), zg + r * sin(a1)), (-X, yg + r * cos(a1), zg + r * sin(a1))]
                s.face(p[::-1], "MetalPainted", "steel", lod=(0, 1), smooth=True); s.face(p, "MetalPainted", "dark", lod=(0, 0), smooth=True)
            for x in (-W + .12, W - .12):
                s.tube([(x, yg, zg - .05), (x, yg, zg - .16), (x, q * (D + .08), zg - .16 - over * .55), (x, q * (D + .08), .22), (x, q * (D + .22), .12)], .042, "MetalPainted", "steel", 8, (0, 1))
                for z in (1, 2.6, s.h - .5):
                    if z < zg - .5: s.box((x, q * (D + .05), z), (.12, .08, .03), "MetalRust", "dark", lod=(0, 0))
            for i in range(13):       # mertek uçları
                x = -W + .1 + (2 * W - .2) * i / 12; s.box((x, q * (D + over * .48), s.eave - t * over * .48 - .07), (.08, over * 1.05 / cos(s.pitch), .13), "WoodBeam", "walnut", rot=(-q * s.pitch, 0, 0), lod=(0, 0))
            # tek tek saçak kiremitleri
            if s.rmat == "RoofTile":
                for i in range(int(L / .26)):
                    x = -X + .13 + .26 * i; s.lathe((x, q * (D + over + .02), z0 + th * .8), [(.085, -.02), (.10, .16)], "RoofTile", s.rtint, 8, (0, 0), "Y")
        n = int(L / .36)
        for i in range(n):          # mahya
            x = -L / 2 + L * (i + .5) / n; s.tube([(x - .19, 0, zr + th * 1.12), (x + .17, 0, zr + th * 1.12 + .025)], [.125, .14], s.rmat if s.rmat != "Corrugated" else "MetalPainted", s.rtint, 10, (0, 1), caps=True)
        s.box((0, 0, zr + th + .06), (L, .22, .12), s.rmat, s.rtint, lod=(2, 3))
        if s.knee > 1 or s.floors > 1 or s.kind == "home":
            for x in (-2.5, -1.25, 0, 1.25, 2.5):
                for q in (-1, 1): s.box((x, q * D / 2, s.eave + t * D / 2 - .10), (.10, D / cos(s.pitch), .16), "WoodBeam", "walnut", rot=(-q * s.pitch, 0, 0), lod=(0, 1) if s.knee > 1 else (0, 0))
            s.box((0, 0, zr - .16), (2 * W - .4, .12, .18), "WoodBeam", "walnut", lod=(0, 1))
        for x in dormers: s.dormer(x, t)
        if chimney: s.chimney(2.6, .9, s.eave + t * (D - .9) - .5, zr + .95)
        return zr

    def dormer(s, x, t, w=1.5, h=1.25):
        """Güney çatı penceresi"""
        z0 = s.eave + .42; yf = -(D - .62); zt = z0 + h; yb = -(D - (zt - s.eave) / t)
        zr = zt + .62; ybr = max(-.05, 0) if False else -(D - (zr - s.eave) / t); ybr = min(ybr, -.05)
        a, b = (x - w / 2, yf), (x + w / 2, yf); hole = [(.26, w - .26, z0 + .22, z0 + 1.12)]
        s.wall(a, b, s.eave + .30, zt, s.wallm, "Paint", hole, .12, s.tint, "cream", top=lambda q: zt + .62 * (1 - abs(q - w / 2) / (w / 2)), solid=False, lod=(0, 1)); s.wall(a, b, s.eave + .30, zt, s.wallm, None, (), .12, s.tint, top=lambda q: zt + .62 * (1 - abs(q - w / 2) / (w / 2)), solid=False, lod=(2, 3))
        for q in (-1, 1):
            p = [(x + q * w / 2, yf, s.eave + .30), (x + q * w / 2, yf, zt), (x + q * w / 2, yb, zt)]; s.face(p[::-1] if q > 0 else p, s.wallm, s.tint, lod=(0, 3))
            o = .2; e = .62 / (w / 2)
            r = [(x + q * (w / 2 + o), yf - .24, zt - o * e), (x + q * (w / 2 + o), yb, zt - o * e), (x, ybr, zr), (x, yf - .24, zr)]; r = r if q > 0 else r[::-1]
            s.face([(p[0], p[1], p[2] + .09) for p in r], s.rmat, s.rtint, lod=(0, 3)); s.face([p for p in r[::-1]], "WoodPlank", "ash", lod=(0, 2), ao=.7)
            A, B = V(r[3 if q > 0 else 0]), V(r[0 if q > 0 else 3]); s.face([A, B, B + V((0, 0, .09)), A + V((0, 0, .09))] if q > 0 else [B, A, A + V((0, 0, .09)), B + V((0, 0, .09))], "WoodBeam", s.frame, lod=(0, 1))
        old = s.M; sh = s.shut; s.shut = None; s.M = s.local(a, b); s.window(w / 2, z0 + .22, w - .52, .90, "home"); s.M = old; s.shut = sh

    def chimney(s, x, y, z0, z1, mat="Brick"):
        s.box((x, y, (z0 + z1) / 2), (.62, .52, z1 - z0), mat, "white", lod=(0, 3)); s.box((x, y, z1 + .04), (.80, .70, .10), "Concrete", "white", bev=.015, lod=(0, 2)); s.box((x, y, z1 - .16), (.70, .60, .07), mat, "white", lod=(0, 1))
        for q in (-.14, .14): s.lathe((x + q, y, z1 + .09), [(.10, 0), (.085, .24), (.105, .26), (.105, .30), (.07, .30), (.07, .05), (0, .05)], "RoofTile", "white", 12, (0, 1))
        s.box((x, y, z0 + .55), (.72, .62, .04), "MetalPainted", "dark", lod=(0, 0))

    def flat(s, par=.55, mat=None):
        """Parapetli düz çatı"""
        z = s.h; s.slab(z + .10, .1, False, "Concrete", under=False)
        for k, (a, b) in s.SIDES.items(): s.wall(a, b, s.h - .02, z + par, mat or s.wallm, mat or s.wallm, (), TH, s.tint, s.tint)
        for q in (-1, 1): s.box((0, q * (D - .11), z + par + .035), (2 * W + .12, .34, .07), "Concrete", "white", bev=.012, lod=(0, 2)); s.box((q * (W - .11), 0, z + par + .035), (.34, 2 * D - .4, .07), "Concrete", "white", bev=.012, lod=(0, 2))
        for x in (-W + .3, W - .3):
            s.tube([(x, D + .02, z + .14), (x, D + .16, z + .05), (x, D + .10, z - .3), (x, D + .10, .2), (x, D + .24, .1)], .05, "MetalPainted", "steel", 8, (0, 1)); s.box((x, D + .12, z + .02), (.26, .22, .24), "MetalPainted", "steel", lod=(0, 1))

    def barrel(s, rise=1.9, mat="Corrugated", n=12, over=.25):
        """Tonoz çatı: tepe x ekseni boyunca"""
        R = (D * D + rise * rise) / (2 * rise); a0 = math.asin(D / R); c = s.eave + rise - R; prev = None; X = W + over
        for i in range(n + 1):
            a = -a0 * 1.06 + 2 * a0 * 1.06 * i / n; p = (R * sin(a), c + R * cos(a)); 
            if prev:
                for l0, l1, k in ((0, 1, 1),):
                    q = [(-X, prev[0], prev[1]), (X, prev[0], prev[1]), (X, p[0], p[1]), (-X, p[0], p[1])]
                    u0, u1 = R * a, R * a_; uv = [(-X, u1), (X, u1), (X, u0), (-X, u0)]
                    s.face([(x, y, z + .07) for x, y, z in q], mat, s.rtint, uv, True, (0, 3)); s.face(q[::-1], mat, "grey", uv[::-1], True, (0, 2), .7); s.solid.append([V(v) for v in q])
                if i % 2 == 0: s.box((0, 0, 0), (.01,) * 3, mat, lod=(0, 0))
            prev = p; a_ = a
        for x in (-2.6, -.9, .9, 2.6):
            P = [(x, R * sin(-a0 + 2 * a0 * i / 12), c + R * cos(-a0 + 2 * a0 * i / 12) - .09) for i in range(13)]; s.tube(P, .055, "MetalPainted", "rust", 6, (0, 1), flat=True)
        return lambda q: c + math.sqrt(max(R * R - (q - D) ** 2, 0))

    # ------------------------------------------------------------ yan donatılar
    def balcony(s, z, w=3.2, x=0, d=1.05):
        y = -D - d / 2; s.box((x, y, z - .08), (w, d, .16), "Concrete", "white", bev=.012, lod=(0, 3), solid=True)
        for q in (-1, 1): s.box((x + q * (w / 2 - .35), -D - d * .38, z - .34), (.14, d * .7, .36), s.trim, "white", lod=(0, 1), rot=(0, 0, 0))
        P = [(x - w / 2 + .04, -D - .02), (x - w / 2 + .04, -D - d + .04), (x + w / 2 - .04, -D - d + .04), (x + w / 2 - .04, -D - .02)]
        for a, b in zip(P, P[1:]):
            L = hypot(b[0] - a[0], b[1] - a[1]); n = round(L / .115)
            for i in range(n + 1): u = i / n; s.tube([(a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, z), (a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, z + .98)], .009, "MetalPainted", "black", 4, (0, 0) if i % 3 else (0, 1), caps=False)
            for h in (.08, .99): s.tube([(*a, z + h), (*b, z + h)], .02 if h > .5 else .013, "MetalPainted", "black", 6, (0, 1))
            s.block(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, z + .5), (abs(b[0] - a[0]) + .05, abs(b[1] - a[1]) + .05, 1))
        for i in range(5): flowerbox(s, (x - w / 2 + .45 + (w - .9) * i / 4, -D - d - .08, z + .55)) if i % 2 == 0 else None

    def meter(s, x=W, y=-2.6):
        s.box((x + .07, y, 1.35), (.14, .38, .52), "MetalPainted", "grey", bev=.01, lod=(0, 1)); s.box((x + .145, y, 1.42), (.01, .20, .16), "Plain", "dark", lod=(0, 0))
        s.tube([(x + .05, y, 1.6), (x + .05, y, s.h - .3)], .022, "MetalPainted", "dark", 6, (0, 1)); s.tube([(x + .05, y + .1, 1.1), (x + .05, y + .1, 0)], .018, "MetalPainted", "dark", 6, (0, 0))

    def ac(s, x, y, z, side=1):
        s.box((x + side * .19, y, z), (.32, .84, .58), "MetalPainted", "white", bev=.018, lod=(0, 2)); s.lathe((x + side * .352, y - .12, z), [(.0, .0), (.21, 0), (.225, .012), (.24, .0)], "MetalPainted", "dark", 18, (0, 0), "X")
        for i in range(7): s.box((x + side * .366, y - .12, z - .2 + .066 * i), (.006, .44, .01), "MetalPainted", "steel", lod=(0, 0))
        for q in (-.3, .3): s.box((x + side * .16, y + q, z - .32), (.34, .04, .05), "MetalPainted", "dark", lod=(0, 1))
        s.tube([(x + side * .1, y + .4, z - .1), (x + side * .04, y + .5, z - .1), (x + side * .04, y + .5, z + .5)], .02, "Plain", "white", 6, (0, 0))

    def woodpile(s, x, y, L=2.2, h=1.1):
        for i in range(int(L / .15)):
            for j in range(int(h / .14)):
                r = random.uniform(.055, .078); u = y - L / 2 + .15 * i + (.07 if j % 2 else 0); z = .08 + .135 * j; e = random.uniform(-.04, .04)
                s.tube([(x - .2 + e, u, z), (x + .22 + e, u, z)], r, "Bark", "white", 7, (0, 0), caps=False)
                for q in (0, 1):
                    p = [(x + (.22 if q else -.2) + e, u + r * cos(tau * k / 7), z + r * sin(tau * k / 7)) for k in range(7)]; s.face(p if q else p[::-1], "WoodCut", uv=[(.5 + .5 * cos(tau * k / 7), .5 + .5 * sin(tau * k / 7)) for k in range(7)], lod=(0, 0))
        s.box((x, y, h / 2 + .02), (.40, L, h), "Bark", "ash", lod=(1, 2)); s.block((x, y, h / 2), (.44, L, h)); s.box((x + .02, y, h + .34), (.86, L + .3, .05), "Corrugated", "white", rot=(0, .2, 0), lod=(0, 2))
        for q in (-1, 1): s.box((x + .3, y + q * (L / 2 + .08), (h + .3) / 2), (.07, .07, h + .3), "WoodBeam", "ash", lod=(0, 1))

    def sign(s, t, z, w=3.6, h=.55, back="navy", fore="white", y=-D, x=0):
        s.box((x, y - .07, z), (w, .10, h), "MetalPainted", back, bev=.015, lod=(0, 3)); s.box((x, y - .125, z), (w - .10, .012, h - .10), "Plain", back, lod=(0, 1)); s.text(t, (x, y - .137, z), h * .62, fore)
        for q in (-1, 1): s.tube([(x + q * w * .36, y, z + h / 2 + .1), (x + q * w * .36, y - .35, z + h / 2 + .24), (x + q * w * .36, y - .45, z + h / 2 + .12)], .014, "MetalPainted", "black", 6, (0, 0)); s.lathe((x + q * w * .36, y - .45, z + h / 2 + .02), [(.09, 0), (.03, .10), (0, .10)], "MetalPainted", "black", 10, (0, 1))

    def awning(s, z=2.95, w=6.6, d=1.5, c=("red", "linen")):
        n = 18
        for i in range(n):
            x0, x1 = -w / 2 + w * i / n, -w / 2 + w * (i + 1) / n; y0, y1 = -D, -D - d; k = c[i % 2]
            s.face([(x0, y1, z - .52), (x1, y1, z - .52), (x1, y0, z), (x0, y0, z)], "Fabric", k, lod=(0, 3)); s.face([(x0, y0, z - .01), (x1, y0, z - .01), (x1, y1, z - .53), (x0, y1, z - .53)], "Fabric", k, lod=(0, 2), ao=.7)
            s.face([(x0, y1 - .002, z - .70), ((x0 + x1) / 2, y1 - .002, z - .76), (x1, y1 - .002, z - .70), (x1, y1, z - .52), (x0, y1, z - .52)], "Fabric", k, lod=(0, 1))
        for q in (-1, 1): s.tube([(q * w / 2, -D, z - .75), (q * w / 2, -D - d, z - .53)], .018, "MetalPainted", "white", 6, (0, 1))


def flowerbox(m, c):
    x, y, z = c; m.box((x, y, z), (.62, .20, .18), "WoodPlank", "green", bev=.008, lod=(0, 1))
    r = random.Random(x * 7 + z)
    for i in range(16):
        p = (x + r.uniform(-.27, .27), y + r.uniform(-.07, .07), z + .09 + r.uniform(.02, .16)); a = r.uniform(0, 6)
        for j in range(3): b = a + j * 2.1; m.face([p, (p[0] + .05 * cos(b), p[1] + .05 * sin(b), p[2] + .02), (p[0] + .05 * cos(b + .9), p[1] + .05 * sin(b + .9), p[2] + .02)], "Plain", [(.8, .12, .16), (.9, .5, .55), (.95, .86, .5), (.24, .42, .16), (.24, .42, .16)][r.randrange(5)], lod=(0, 0))


# -------------------------------------------------------------------- binalar
FW = [(W - 2.42, .92, 1.48, 1.54), (W + 2.42, .92, 1.48, 1.54)]     # güney duvarında standart pencereler
DOOR = [(W - .94, W + .94, 0, F0 + 2.38)]


def storeys(b, zs=None, side=(1.7, 4.2), back=(1.1, 6.8), w=1.2, h=1.42, front_up=(1.5, 3.95, 6.4), style=None, front=True):
    """Katların dört cephesini standart pencerelerle örer"""
    st = style or b.kind
    for k in range(b.floors):
        z0 = -.5 if k == 0 else F0 + FH * k - .02; z1 = F0 + FH * (k + 1) - .02; zf = F0 + FH * k + .86
        if k == b.floors - 1: z1 = b.eave
        t = tan(b.pitch) if b.roof == "gable" else 0
        top = (lambda s_, e=b.eave, t=t: e + t * (D - abs(s_ - D))) if k == b.floors - 1 and b.roof == "gable" else None
        if front:
            b.side("S", z0, z1, [(*w_, st) for w_ in FW] if k == 0 else [(x, zf, w, h, st) for x in front_up], DOOR if k == 0 and b.plan["door"] is not False else ())
        b.side("N", z0, z1, [(x, zf + .1, .9, 1.2, st) for x in back])
        extra = [(D, b.eave - .55 + .2, 1.1, 1.3, st)] if top and b.knee > 1 else []
        b.side("E", z0, z1, [(x, zf, w, h, st) for x in side] + extra, top=top)
        b.side("Q", z0, z1, [(2 * D - x, zf, w, h, st) for x in side] + extra, top=top)


def house():
    b = House("House", 1, "Plaster", "cream", knee=1.5, pitch=40, cellar=True, shut="teal")
    storeys(b); b.structure(); b.door(); b.quoins(.45, b.eave); b.gable(dormers=(-2.0, 2.0)); b.meter(); b.woodpile(-W - .34, 1.2)
    for x in (-2.42, 2.42): flowerbox(b, (x, -D - .16, .80)); 
    return b


def farm():
    b = House("Farm", 2, "StoneBlock", "ash", cellar=True, pitch=35, shut="green", trim="WoodBeam", frame="linen", rtint=(.9, .86, .8))
    storeys(b); b.structure(); b.door(); b.gable(); b.meter(); b.woodpile(W + .34, 1.0)
    for z in (F0 + FH - .1,): b.band(z, .20, .05, "WoodBeam", "walnut")
    for x in range(9):       # üst kat ahşap giydirme
        pass
    return b


def flats():
    b = House("Flats", 3, "PlasterWorn", "ochre", cellar=True, pitch=30, shut=None, trim="Concrete", rmat="RoofSlate")
    storeys(b); b.structure(); b.door(hood=False); b.gable(over=.35, chimney=True); b.meter()
    b.box((0, -D - .5, 2.95), (2.6, 1.0, .12), "Concrete", "white", bev=.012, lod=(0, 3), solid=True)
    for k in (1, 2): b.band(F0 + FH * k - .1); b.balcony(F0 + FH * k + .1, 3.3)
    b.ac(W, 0, 4.4); b.ac(W, .2, 7.5); b.ac(-W, -.2, 4.4, -1)
    b.tube([(-W - .06, -2.9, .1), (-W - .06, -2.9, b.h - .5)], .055, "MetalRust", "white", 8, (0, 1))
    return b


def market():
    b = House("Market", 2, "Plaster", "rose", cellar=True, pitch=33, shut="navy", trim="StoneBlock", kind="home")
    b.wallm = "Plaster"; storeys(b); b.structure(); b.door(hood=False); b.quoins(.45, b.eave); b.gable(); b.awning(2.98); b.sign("BAKKAL · MARKET", 3.38, 4.2, .52, "green"); b.meter()
    for i, x in enumerate((-3.1, -2.3, 2.1, 2.9)):
        b.box((x, -D - .62, .34), (.72, .5, .10), "WoodPlank", "oak", lod=(0, 2), rot=(.28, 0, 0)); b.box((x, -D - .55, .16), (.66, .42, .30), "WoodPlank", "oak", lod=(0, 2), solid=True)
        for j in range(20): b.lathe((x - .28 + .14 * (j % 5), -D - .80 + .11 * (j // 5), .36 + .035 * (j // 5)), [(0, 0), (.05, .02), (.062, .055), (.045, .10), (0, .11)], "Plain", [(.75, .10, .07), (.85, .45, .08), (.35, .55, .15), (.80, .68, .20)][i], 7, (0, 0))
    return b


def chapel():
    b = House("Chapel", 1, "Plaster", "white", pitch=46, rmat="RoofSlate", stairs=False, shut=None, kind="civic", height=4.6, inn="Plaster")
    z = b.eave
    arch = lambda x: (x, 1.3, .86, 2.1, "civic"); t = tan(b.pitch); top = lambda q: z + t * (D - abs(q - D))
    b.side("S", -.5, z, [], DOOR); b.side("N", -.5, z, [(1.4, 1.6, .8, 1.8, "civic"), (6.5, 1.6, .8, 1.8, "civic")]); b.side("E", -.5, z, [arch(x) for x in (1.3, 3.59, 5.9)], top=top); b.side("Q", -.5, z, [arch(x) for x in (1.3, 3.59, 5.9)], top=top)
    b.structure(); b.door(hood=False); b.quoins(.45, z); zr = b.gable(chimney=False)
    for q in (-1, 1):
        for y in (-2.4, 0, 2.4): b.box((q * (W + .22), y, 1.5), (.44, .42, 3.0), "StoneBlock", "white", lod=(0, 3), solid=True); b.box((q * (W + .20), y, 3.12), (.56, .52, .10), "StoneBlock", "white", rot=(0, q * .5, 0), lod=(0, 2))
    # çan kulesi
    y = -D + .4; w = 1.25; z0, z1 = z - .4, zr + 2.4
    for a, c in (((-w, y - w), (w, y - w)), ((w, y - w), (w, y + w)), ((w, y + w), (-w, y + w)), ((-w, y + w), (-w, y - w))):
        L = 2 * w; b.wall(a, c, z0, z1, "Plaster", "Plaster", [(L / 2 - .38, L / 2 + .38, z1 - 1.75, z1 - .5)], .2, "white", "white", lod=(0, 2)); b.wall(a, c, z0, z1, "Plaster", None, (), lod=(3, 3), solid=False)
        old = b.M; b.M = b.local(a, c)
        P = [(L / 2 + .38 * cos(pi * i / 10), -.02, z1 - .5 + .38 * sin(pi * i / 10)) for i in range(11)]; b.tube(P, .06, "StoneBlock", "white", 6, (0, 1)); b.box((L / 2, -.03, z1 - 1.8), (1.0, .2, .1), "StoneBlock", "white", bev=.012, lod=(0, 1))
        for i in range(9): b.box((L / 2, .1, z1 - 1.68 + .13 * i), (.76, .16, .02), "WoodBeam", "walnut", rot=(-.6, 0, 0), lod=(0, 1))
        b.box((L / 2, -.02, z1 + .05), (L + .3, .24, .16), "StoneBlock", "white", bev=.02, lod=(0, 2)); b.M = old
    for i in range(4):
        a, c = tau * i / 4 + pi / 4, tau * (i + 1) / 4 + pi / 4; r = w * 1.62
        p = [(r * cos(a), y + r * sin(a), z1 + .10), (r * cos(c), y + r * sin(c), z1 + .10), (0, y, z1 + 4.6)]; b.face(p, "RoofSlate", "white", lod=(0, 3)); b.solid.append([V(v) for v in p])
    b.tube([(0, y, z1 + 4.5), (0, y, z1 + 5.7)], .035, "MetalPainted", "brass", 6, (0, 2)); b.box((0, y, z1 + 5.35), (.5, .05, .05), "MetalPainted", "brass", lod=(0, 2)); b.lathe((0, y, z1 + 4.6), [(0, -.12), (.12, 0), (0, .12)], "MetalPainted", "brass", 10, (0, 1))
    P = [(.62 * cos(tau * i / 24), -D - .06, z - .1 + .62 * sin(tau * i / 24)) for i in range(24)]; b.tube(P, .06, "StoneBlock", "white", 6, (0, 1), close=True); b.lathe((0, -D - .01, z - .1), [(0, -.03), (.6, -.03), (.6, 0)], "Plain", "navy", 20, (0, 2), "Y")
    return b


def archive():
    b = House("Archive", 2, "StoneBlock", "white", roof="flat", cellar=True, shut=None, kind="civic", trim="Concrete", door=None)
    storeys(b); b.structure(); b.flat(.7); b.door(hood=False); b.band(F0 + FH - .08, .22, .07, "Concrete"); b.band(b.h + .35, .3, .12, "Concrete")
    for x in (-3.5, -1.5, 1.5, 3.5):
        b.lathe((x, -D - 1.15, 0), [(.30, 0), (.30, .14), (.24, .20), (.21, .28), (.185, 2.75), (.24, 2.85), (.29, 2.95), (.29, 3.05), (0, 3.05)], "Concrete", "white", 18, (0, 2)); b.block((x, -D - 1.15, 1.5), (.42, .42, 3)); b.box((x, -D - 1.15, 1.5), (.4, .4, 3), "Concrete", lod=(3, 3))
    b.box((0, -D - .78, 3.28), (7.7, 1.46, .44), "Concrete", "white", bev=.02, lod=(0, 3), solid=True); b.box((0, -D - .8, 3.55), (7.95, 1.62, .10), "Concrete", "white", bev=.02, lod=(0, 2)); b.text("DEVLET ARŞİVİ", (0, -D - 1.53, 3.28), .27, "dark")
    b.box((0, -D - .8, .05), (8.1, 1.7, .10), "Concrete", "grey", bev=.02, lod=(0, 2)); b.ac(W, .1, 4.3); b.meter()
    return b


def station():
    b = House("Station", 2, "Brick", "white", pitch=28, rmat="RoofSlate", shut=None, trim="Concrete", kind="civic", frame="green")
    storeys(b); b.structure(); b.door(hood=False); b.quoins(.45, b.eave, "Concrete"); b.gable(over=.6); b.band(F0 + FH - .08, .2, .06, "Concrete")
    for x in (-3.6, -1.6, 1.6, 3.6): b.lathe((x, -D - 2.1, 0), [(.12, 0), (.12, .3), (.07, .36), (.06, 2.7), (.12, 2.8), (0, 2.8)], "MetalPainted", "green", 10, (0, 2)); b.tube([(x, -D - 2.1, 2.3), (x, -D - 1.7, 2.72)], .03, "MetalPainted", "green", 6, (0, 1)); b.block((x, -D - 2.1, 1.4), (.2, .2, 2.8))
    b.box((0, -D - 1.25, 2.98), (8.4, 2.6, .07), "Corrugated", "sage", rot=(.10, 0, 0), lod=(0, 3), solid=True); b.box((0, -D - 2.1, 2.82), (7.6, .10, .14), "MetalPainted", "green", lod=(0, 2))
    b.sign("KUZEY VADİSİ GARI", 3.62, 4.6, .5, "navy"); b.lathe((3.0, -D - .22, 3.65), [(0, -.12), (.34, -.12), (.36, -.06), (.36, .06), (.0, .06)], "MetalPainted", "black", 20, (0, 1), "Y"); b.lathe((3.0, -D - .29, 3.65), [(0, -.065), (.30, -.065), (.30, 0)], "Plain", "white", 20, (0, 1), "Y")
    for a, L in ((.6, .22), (2.2, .15)): b.box((3.0 + sin(a) * L / 2, -D - .36, 3.65 + cos(a) * L / 2), (.02, .008, L), "Plain", "black", rot=(0, a, 0), lod=(0, 0))
    # hat ve travers
    b.box((0, -D - 2.75, .12), (9.2, .5, .5), "Concrete", "grey", lod=(0, 2))
    for j in range(-9, 10): b.box((.6 * j, -D - 4.1, .06), (.24, 2.2, .16), "WoodBeam", "brown", bev=.01, lod=(0, 1))
    for q in (-1, 1): b.box((0, -D - 4.1 + q * .72, .21), (11.2, .07, .13), "MetalRust", "steel", lod=(0, 2))
    bench(b, (-2.9, -D - .55), 0); bench(b, (2.9, -D - .55), 0)
    return b


def mill():
    b = House("Mill", 2, "Brick", "ash", pitch=26, rmat="Corrugated", shut=None, trim="Concrete", kind="work", frame="dark", inn="Brick", itint="linen", floor="Concrete")
    storeys(b, w=1.5, h=1.6); b.structure(); b.door(hood=False); b.gable(over=.3, chimney=False); b.band(F0 + FH - .08, .18, .05, "Concrete"); b.sign("DEĞİRMEN · 1952", 3.3, 3.8, .5, "rust")
    b.lathe((2.6, 1.2, b.eave), [(.55, 0), (.46, 5.2), (.54, 5.3), (.54, 5.5), (.40, 5.5), (.40, 5.0)], "Brick", "white", 16, (0, 3))
    for z in (1.2, 2.6, 4.0): b.lathe((2.6, 1.2, b.eave + z), [(.56 - z * .017, 0), (.56 - z * .017, .08)], "MetalRust", "white", 16, (0, 1))
    b.lathe((-W - 1.1, 0, .5), [(.75, 0), (.75, 4.4), (.12, 5.3), (0, 5.3)], "Corrugated", "white", 20, (0, 3)); b.block((-W - 1.1, 0, 2.5), (1.4, 1.4, 5))
    for i in range(4): a = tau * i / 4 + .78; b.tube([(-W - 1.1 + .62 * cos(a), .62 * sin(a), 0), (-W - 1.1 + .62 * cos(a), .62 * sin(a), .7)], .05, "MetalRust", "white", 6, (0, 1))
    b.tube([(-W - 1.1, 0, 5.7), (-W - .6, 0, 6.3), (-W + .2, 0, 6.2)], .14, "MetalPainted", "steel", 10, (0, 2))
    return b


def depot():
    b = House("Depot", 1, "Corrugated", "sage", roof="barrel", rmat="Corrugated", stairs=False, shut=None, trim="Concrete", kind="work", frame="dark", inn="Corrugated", itint="grey", floor="Concrete", height=3.5)
    b.eave = 3.5; top = b.barrel(1.5)
    b.side("S", -.5, 3.5, [(*w, "work") for w in FW], DOOR); b.side("N", -.5, 3.5, [(x, 2.2, 1.5, .8, "work") for x in (1.6, 3.95, 6.3)])
    b.side("E", -.5, 3.5, [(x, 2.2, 1.4, .8, "work") for x in (1.7, 5.4)]); b.side("Q", -.5, 3.5, [(x, 2.2, 1.4, .8, "work") for x in (1.7, 5.4)])
    for q in (-1, 1): cap(b, q, 3.5, top, "Corrugated", "sage")
    b.structure(); b.door(hood=False); b.sign("DEPO 04", 3.05, 2.6, .5, "orange", "black")
    for x in (-3.7, 3.7): b.box((x, -D - .8, .45), (.18, .18, .9), "MetalPainted", "yellow", bev=.015, lod=(0, 2), solid=True)
    crates(b, (W + .8, 1.4), 3)
    return b


def cap(b, q, z, top, mat, tint):
    """Tonozun kalkan duvarı"""
    P = [(q * W, -D + 2 * D * i / 12, top(2 * D * i / 12)) for i in range(13)]; f = [(q * W, D, z), (q * W, -D, z)] + P; f = f if q < 0 else f[::-1]
    b.face(f, mat, tint, lod=(0, 3)); g = [(x - q * .06, y, zz) for x, y, zz in f[::-1]]; b.face(g, mat, "grey", lod=(0, 2)); b.solid.append([V(p) for p in f]); b.solid.append([V(p) for p in g])


def hangar():
    b = House("Hangar", 1, "Concrete", "sage", roof="barrel", rmat="Corrugated", rtint=(.62, .68, .5), stairs=False, shut=None, trim="Concrete", kind="work", frame="olive", inn="Paint", itint="mint", floor="Concrete", height=3.1)
    b.eave = 3.1; top = b.barrel(2.3)
    b.side("S", -.5, 3.1, [(*w, "work") for w in FW], DOOR); b.side("N", -.5, 3.1, [(x, 1.6, 1.3, .9, "work") for x in (1.6, 6.3)]); b.side("E", -.5, 3.1, [(x, 1.6, 1.3, .9, "work") for x in (1.7, 5.4)]); b.side("Q", -.5, 3.1, [(x, 1.6, 1.3, .9, "work") for x in (1.7, 5.4)])
    for q in (-1, 1): cap(b, q, 3.1, top, "Corrugated", (.62, .68, .5)); b.lathe((q * (W + .0), 0, 4.35), [(0, q * .05), (.38, q * .05), (.42, 0)], "MetalPainted", "dark", 14, (0, 1), "X")
    b.structure(); b.door(hood=False); b.sign("KIŞLA", 2.82, 2.2, .42, "olive", "yellow"); b.meter()
    for j in range(3):
        for i in range(7 - j): b.pillow((-3.7 + .46 * i + .23 * j, -D - .75, .12 + .2 * j), (.50, .30, .22), "Fabric", "linen", .3, 5, lod=(0, 2))
    b.block((-2.3, -D - .75, .35), (3.2, .3, .7))
    return b


def barn():
    b = House("Barn", 1, "WoodPlank", (.80, .34, .27), pitch=42, rmat="Corrugated", stairs=False, shut=None, trim="WoodBeam", kind="work", frame="linen", inn="WoodPlank", itint="ash", floor="Soil", height=3.9)
    z = b.eave; t = tan(b.pitch); top = lambda q: z + t * (D - abs(q - D))
    b.side("S", -.5, z, [(*w, "home") for w in FW], DOOR); b.side("N", -.5, z, [(1.6, 1.6, 1.0, .9, "home"), (6.3, 1.6, 1.0, .9, "home")]); b.side("E", -.5, z, [(1.9, 1.5, 1.0, 1.0, "home"), (5.3, 1.5, 1.0, 1.0, "home"), (D, z + .5, 1.3, 1.5, "home")], top=top); b.side("Q", -.5, z, [(1.9, 1.5, 1.0, 1.0, "home"), (5.3, 1.5, 1.0, 1.0, "home"), (D, z + .5, 1.3, 1.5, "home")], top=top)
    b.structure(); b.door(hood=True); b.gable(over=.5, ox=.6, chimney=False)
    for q in (-1, 1):
        for k in (0, 1): b.box((q * (W + .03), 0, .9 + 2.6 * k), (.05, 2 * D, .16), "WoodBeam", "linen", lod=(0, 2))
        for a in (-1, 1): b.box((q * (W + .03), a * 1.75, 2.2), (.045, 4.4, .15), "WoodBeam", "linen", rot=(a * .62, 0, 0), lod=(0, 2))
        for x in (-W, W): b.box((x + (.02 if x > 0 else -.02), q * D, z / 2), (.18, .18, z), "WoodBeam", "linen", bev=.01, lod=(0, 2))
    for i in range(4): haybale(b, (W + .85, -1.8 + 1.25 * (i % 3), .33 + .66 * (i // 3)), i)
    return b


def pump():
    b = House("Pump", 1, "Plaster", "white", roof="flat", stairs=False, shut=None, trim="Concrete", kind="work", frame="red", floor="TileCeramic", height=3.3)
    storeys(b, style="work", side=(5.2,)); b.structure(); b.flat(.5); b.door(hood=False)
    b.box((0, -6.3, 4.35), (9.4, 5.2, .5), "MetalPainted", "white", bev=.03, lod=(0, 3), solid=True)
    for q in (0, 1): b.box((0, -8.92 + q * 5.24, 4.35), (9.44, .03, .34), "MetalPainted", "red", lod=(0, 2))
    for q in (-1, 1): b.box((q * 4.72, -6.3, 4.35), (.03, 5.24, .34), "MetalPainted", "red", lod=(0, 2))
    for i in range(6): b.box((-3 + 3 * (i % 3), -5.2 - 2.2 * (i // 3), 4.09), (.9, .4, .03), "Plain", (1, .97, .88), lod=(0, 1))
    for x in (-3.6, 3.6):
        b.box((x, -7.6, 2.05), (.34, .34, 4.1), "MetalPainted", "white", bev=.02, lod=(0, 3), solid=True); b.box((x, -7.6, .5), (.40, .40, 1.0), "MetalPainted", "red", bev=.02, lod=(0, 2))
    b.text("RIDGE FUEL", (0, -8.945, 4.35), .30, "white"); b.sign("MARKET 7/24", 3.05, 3.4, .42, "red")
    b.box((0, -6.3, .02), (9.6, 5.4, .10), "Concrete", "grey", lod=(0, 2)); b.ac(W, .4, 2.5)
    b.lathe((2.9, -D - .5, 0), [(.26, 0), (.28, .75), (.30, .78), (.24, .86), (0, .90)], "MetalPainted", "green", 14, (0, 2))
    return b


def power():
    b = House("Power", 2, "Concrete", "white", roof="flat", stairs=True, shut=None, trim="Concrete", kind="work", frame="dark", inn="Paint", itint="mint", floor="Concrete")
    storeys(b, w=1.5, h=1.5); b.structure(); b.flat(.6); b.door(hood=False); b.sign("TRAFO MERKEZİ", 3.32, 3.6, .48, "yellow", "black"); b.band(F0 + FH - .05, .2, .06, "Concrete")
    for i, y in enumerate((-1.6, .7)):
        x = W + 1.3; b.box((x, y, .15), (1.7, 1.7, .30), "Concrete", "grey", lod=(0, 2), solid=True); b.box((x, y, 1.05), (1.1, 1.2, 1.5), "MetalPainted", "sage", bev=.03, lod=(0, 3), solid=True)
        for k in range(8): b.box((x + .64, y - .52 + .15 * k, 1.0), (.18, .05, 1.2), "MetalPainted", "sage", lod=(0, 1)); b.box((x - .64, y - .52 + .15 * k, 1.0), (.18, .05, 1.2), "MetalPainted", "sage", lod=(0, 1))
        for k in (-.34, 0, .34): b.lathe((x + k, y, 1.8), [(.09, 0), (.13, .06), (.07, .10), (.12, .18), (.065, .22), (.11, .30), (.06, .34), (.09, .42), (.03, .48), (.02, .62), (0, .62)], "Plain", "brown", 10, (0, 1)); b.tube([(x + k, y, 2.4), (x + k * .7, y, 3.6), (W, y + k * .4, 4.6)], .014, "MetalPainted", "black", 4, (0, 1))
    for q in (-1, 1): b.lathe((q * 2.0, 1.4, b.h + .1), [(.42, 0), (.42, 2.6), (.48, 2.62), (.48, 2.8), (.36, 2.8), (.36, 2.2)], "MetalPainted", "steel", 16, (0, 3))
    b.tube([(-W - .15, -2.6, .1), (-W - .15, -2.6, 4.8), (-W + .3, -2.6, 5.2)], .16, "MetalPainted", "steel", 12, (0, 2)); b.tube([(-W - .15, -2.1, .1), (-W - .15, -2.1, 3.0), (-W + .3, -2.1, 3.3)], .10, "MetalRust", "white", 10, (0, 2))
    return b


def ruin():
    b = House("Ruin", 2, "PlasterWorn", "grey", roof="open", stairs=False, shut=None, trim="Brick", inn="Brick", itint="grey", floor="Concrete", door=False)
    random.seed(4); r = random.Random(12)
    def jag(L, lo, hi):
        S = [L * i / 14 for i in range(15)]; z = r.uniform(lo, hi); Zs = []
        for _ in S: z = min(hi, max(lo, z + r.uniform(-.55, .55))); Zs.append(z)
        return S, Zs
    def rag(k, lo, hi, wins):
        a, c = b.SIDES[k]; L = hypot(c[0] - a[0], c[1] - a[1]); H = [(w[0] - w[2] / 2, w[0] + w[2] / 2, w[1], w[1] + w[3]) for w in wins] + (DOOR if k == "S" else [])
        z0 = min(lo) if isinstance(lo, list) else lo
        b.side(k, -.5, z0, [], [(h[0], h[1], h[2], min(h[3], z0)) for h in H if h[2] < z0])
        t = V(((c[0] - a[0]) / L, (c[1] - a[1]) / L, 0)); n = V((t.y, -t.x, 0)); o = V((*a, 0)); S, Zs = jag(L, z0 + .1, hi)
        for i in range(14):
            s0, s1 = S[i], S[i + 1]; m = (s0 + s1) / 2
            if any(h[0] - .1 < m < h[1] + .1 and h[3] > z0 for h in H): Zs[i + 1] = z0 + .15 * r.random(); 
            A, B = o + t * s0, o + t * s1; p = lambda q, z, k_: q + V((0, 0, z)) - n * k_
            for f, m_ in (([p(A, z0, 0), p(B, z0, 0), p(B, Zs[i + 1], 0), p(A, Zs[i], 0)], "PlasterWorn"), ([p(B, z0, TH), p(A, z0, TH), p(A, Zs[i], TH), p(B, Zs[i + 1], TH)], "Brick"), ([p(A, Zs[i], 0), p(B, Zs[i + 1], 0), p(B, Zs[i + 1], TH), p(A, Zs[i], TH)], "Brick")):
                b.face(f, m_, "grey", lod=(0, 3)); b.solid.append([V(v) for v in f])
    rag("S", 1.9, 3.3, [(*w, "home") for w in FW]); rag("N", 3.2, 6.1, [(2, 1, 1, 1.4)]); rag("E", 1.2, 3.1, []); rag("Q", 3.1, 5.6, [(4.2, 1, 1.2, 1.4)])
    b.slab(F0, .25, False); b.plinth()
    # yanmış kirişler, moloz
    for i in range(5): x = -3 + 1.4 * i; b.box((x, 1.2, 2.6 - .25 * i), (.16, 4.6, .2), "WoodBeam", (.13, .11, .10), rot=(-.12 - .09 * i, 0, r.uniform(-.2, .2)), lod=(0, 2), solid=True)
    b.face([(-3.7, .4, 3.14), (-.8, 1.6, 3.14), (-.8, 3.35, 3.14), (-3.7, 3.35, 3.14)], "WoodPlank", "grey", lod=(0, 2)); b.face([(-3.7, 3.35, 3.0), (-.8, 3.35, 3.0), (-.8, 1.6, 3.0), (-3.7, .4, 3.0)], "Paint", "grey", lod=(0, 2))
    rubble(b, (2.4, 1.8), 1.5, 90, r); rubble(b, (-2.2, -1.2), 1.0, 50, r); rubble(b, (W + .7, 0), 1.2, 60, r)
    return b


def rubble(b, c, rad, n, r):
    for i in range(n):
        d = rad * math.sqrt(r.random()); a = r.uniform(0, tau); s_ = (r.uniform(.12, .30), r.uniform(.10, .2), r.uniform(.06, .16)); h = max(0, (rad - d) * .38)
        b.box((c[0] + d * cos(a), c[1] + d * sin(a), F0 * .7 + h * r.random() + .04), s_, r.choice(("Brick", "Brick", "Concrete", "PlasterWorn")), "white", rot=(r.uniform(-.6, .6), r.uniform(-.6, .6), r.uniform(0, 6)), lod=(0, 0) if i % 3 else (0, 2))
    b.solid.append([V((c[0] + rad * .8 * cos(tau * k / 6), c[1] + rad * .8 * sin(tau * k / 6), F0)) for k in range(6)]); m = V((c[0], c[1], F0 + rad * .4))
    for k in range(6): b.solid.append([V((c[0] + rad * cos(tau * k / 6), c[1] + rad * sin(tau * k / 6), F0 - .05)), V((c[0] + rad * cos(tau * (k + 1) / 6), c[1] + rad * sin(tau * (k + 1) / 6), F0 - .05)), m])


def rock(cave):
    b = Mesh(); random.seed(5 + cave); nm = "Cave" if cave else "Arch"; PLANS[nm] = dict(floors=0, attic=False, cellar=False, windows=[], door=False, kind="rock")
    from mathutils import noise
    def skin(fn, nu, nv, l, closeu=False):
        P = [[fn(i / nu, j / nv) for j in range(nv + 1)] for i in range(nu + 1)]
        for i in range(nu):
            for j in range(nv):
                f = [P[i][j], P[i + 1][j], P[i + 1][j + 1], P[i][j + 1]]; b.face(f, "RockFace", "white", smooth=True, lod=(l, l))
                if l == 1: b.solid.append([V(p) for p in f])
    def rough(p, k): p = V(p); return p + noise.noise_vector(p * .55 + V((cave * 9, 0, 0))) * k + noise.noise_vector(p * 1.7) * k * .4 + noise.noise_vector(p * 4.3) * k * .13
    for l, (nu, nv) in enumerate(((56, 44), (28, 22), (14, 11), (8, 6))):
        def outer(u, v):       # kemerli kaya kütlesi: u yay, v derinlik
            a = pi * (1 - u); R = 4.6 + .5 * sin(v * pi); y = -3.7 + 7.4 * v; e = 1 if 0 < v < 1 else .74
            return rough((R * cos(a) * 1.05 * e, y, -.6 + (R * .98 * sin(a) + .6) * e), .75)
        def inner(u, v):
            a = pi * u; y = -3.7 + (7.4 if not cave else 6.6) * v; k = 1 if not cave else 1 - .75 * max(0, v - .72) / .28
            return rough((2.5 * cos(a) * k, y, -.35 + 3.55 * sin(a) * k), .34)
        skin(outer, nu, nv, l); skin(inner, nu, nv, l)
        for v in (0, 1):
            if v == 1 and cave:
                def lid(u, w, o=outer): p, q = o(u, 1), V((0, 3.6, .8)); return p.lerp(q, w)
                skin(lid, nu, 4, l); continue
            def rim(u, w, v=v): p, q = outer(u, v), inner(1 - u, v); r_ = p.lerp(q, w); return r_ + V((0, (-1 if v == 0 else 1) * .35 * sin(pi * w), 0))
            skin((lambda u, w, r=rim: r(1 - u, w)) if v == 0 else rim, nu, 5, l)
    return nm, b


SHELLS = [house, farm, flats, market, chapel, archive, station, mill, depot, hangar, barn, pump, power, ruin]
