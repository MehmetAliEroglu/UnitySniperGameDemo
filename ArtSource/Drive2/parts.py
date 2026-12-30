"""Araçların ortak parçaları: tekerlek, fren, koltuk, direksiyon, lambalar, süspansiyon."""
from vb_geo import *


def tire(R, W, rim_r, blocks=34, style="at", label="RIDGELINE  A/T"):
    """Dış yarıçap R, genişlik W; gerçek geometrili diş bloklarıyla arazi lastiği. Eksen X, dış yan +X."""
    h = W / 2
    tr = {"moto": .017, "ht": .009}.get(style, .016)       # diş derinliği
    Rc = R - tr
    # karkas kesiti (yarıçap, x)
    prof = [(rim_r - .004, -h * .72), (rim_r + .012, -h * .80), (rim_r + .03, -h * .90), (lerp(rim_r, R, .45), -h * 1.0),
            (lerp(rim_r, R, .72), -h * .99), (Rc - .022, -h * .93), (Rc - .006, -h * .80), (Rc, -h * .55), (Rc + .002, 0)]
    if style == "moto":
        prof = [(rim_r - .004, -h * .55), (rim_r + .012, -h * .7), (lerp(rim_r, R, .4), -h * .92), (lerp(rim_r, R, .7), -h * .98),
                (R - .056, -h * .84), (R - .037, -h * .60), (R - .026, -h * .3), (R - .023, 0)]
    prof = prof + [(r, -x) for r, x in reversed(prof[:-1])]
    out = [lathe(prof, "X", 56, "tire", 3, dens=.8)]

    def crown(x):
        k = abs(x) / h
        if style == "moto":
            return R - .062 * k ** 2.2 - .004
        return R - .010 * k ** 4

    def block(x0, x1, a0, a1, skew=0.0, depth=(tr if style != 'moto' else .022) + .004, pin=.0016, lod=0):
        """Açı aralığı (derece) ve x aralığında pahlı diş bloğu."""
        V = []
        for lev, ins in ((-depth, 0), (-.0025, 0), (0, .0028)):
            for x, a in ((x0, a0), (x1, a0), (x1, a1), (x0, a1)):
                xm, am = (x0 + x1) / 2, (a0 + a1) / 2
                xx = x + math.copysign(ins, xm - x)
                aa = a + math.copysign(ins / R * 57.3, am - a) + skew * (x - xm) / max(abs(x1 - x0), 1e-6)
                rr = crown(xx) + lev
                t = math.radians(aa)
                V.append((xx, rr * math.sin(t), rr * math.cos(t)))
        F = [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 9, 8), (5, 6, 10, 9), (6, 7, 11, 10), (7, 4, 8, 11), (8, 9, 10, 11)]
        p = Part(V, F, "tire", lod, .7, smooth=False)
        c = np.array(V).mean(0)
        # yön: üst yüz dışa baksın
        a, b, d = p.v[8], p.v[9], p.v[10]
        if np.cross(b - a, d - a) @ np.array([0, c[1], c[2]]) < 0:
            p.f = [q[::-1] for q in p.f]
        return p

    s = 360 / blocks
    for i in range(blocks):
        a = i * s
        if style in ("at", "ht"):
            out += [block(-h * .16, h * .16, a + s * .08, a + s * .60, s * .55),
                    block(h * .22, h * .56, a + s * .30, a + s * .92, -s * .5), block(-h * .56, -h * .22, a + s * .30 - s * .5, a + s * .92 - s * .5, -s * .5),
                    block(h * .62, h * .95, a, a + s * (.66 if i % 2 else .52), s * .12), block(-h * .95, -h * .62, a + s * .5, a + s * (1.16 if i % 2 else 1.02), s * .12)]
            # omuz tırnağı
            for sg in (1, -1):
                aa = math.radians(a + (s * .3 if sg > 0 else s * .8))
                out.append(rbox(.012, .030, .034, .003, 1, "tire", 0, dens=.5).move(sg * h * .965, 0, Rc - .032).rot("X", -math.degrees(aa)))
        elif style == "mt":
            z = i % 2
            out += [block(-h * .05, h * .48, a + s * .05, a + s * .55, s * .7), block(-h * .48, h * .05, a + s * .55, a + s * 1.05, -s * .7),
                    block(h * .54, h * (.98 if z else .90), a + s * .1, a + s * .72, s * .15), block(-h * (.90 if z else .98), -h * .54, a + s * .6, a + s * 1.22, -s * .15)]
            for sg in (1, -1):
                aa = math.radians(a + (s * .4 if sg > 0 else s * .9))
                out.append(rbox(.016, .036, .05 if z else .034, .004, 1, "tire", 0, dens=.5).move(sg * h * .97, 0, Rc - .036).rot("X", -math.degrees(aa)))
        elif style == "moto":
            if i % 2:
                out += [block(-h * .30, h * .30, a, a + s * .52)]
            else:
                out += [block(h * .10, h * .46, a, a + s * .52), block(-h * .46, -h * .10, a, a + s * .52)]
            out += [block(h * .56, h * .84, a + s * .1, a + s * .62, 0, .024), block(-h * .84, -h * .56, a + s * .1, a + s * .62, 0, .024)]
    # yanak halkaları ve yazı
    for sg in (1, -1):
        rr = lerp(rim_r, R, .30)
        out.append(lathe([(rr - .003, sg * h * .955), (rr, sg * h * 1.0), (rr + .003, sg * h * .975)], "X", 56, "tire", 0, dens=.3))
    if label:
        rr = lerp(rim_r, R, .56)
        for k in range(2):
            out += text_ring(label, rr, (R - rim_r) * .23, .004, 90 + 180 * k, len(label) * (R - rim_r) * .23 * .78 / rr * 57.3, "rubber_text", h * 1.0)
    return out


def rim(r, W, spokes=6, dish=.03, mat="rim", hub=.066, bolts=6, lock=True, style="split"):
    """Jant: kanal gövdesi + pencereli yüz paneli + bijonlar + beadlock halkası. Dış yüz +X."""
    h = W / 2 * .78
    out = [lathe([(r - .002, -h), (r + .008, -h - .004), (r + .008, -h + .008), (r - .012, -h + .02), (r - .03, 0), (r - .012, h - .02), (r + .008, h - .008),
                  (r + .008, h + .004), (r - .006, h + .006), (r - .014, h - .004), (r - .034, h * .3), (r - .036, -h * .4), (r - .014, -h)], "X", 48, mat, 3, dens=.6)]
    face = h - .012

    def fn(u, v):
        d = math.hypot(u, v) / r
        x = face - dish * (1 - d ** 2) * 1.0 + .012 * math.exp(-((d - .28) / .16) ** 2)
        return (x, u, v)

    holes = []
    ro, ri = r * .86, r * .40
    for i in range(spokes):
        a = 360 / spokes * i
        half = 180 / spokes
        w0, w1 = half * (.62 if style != "slim" else .78), half * (.42 if style != "slim" else .6)
        pts = []
        for aa, rr in ((a - w0, ro), (a - w0 * .4, ro * 1.0), (a + w0 * .4, ro * 1.0), (a + w0, ro), (a + w1, ri), (a - w1, ri)):
            pts.append((rr * math.cos(math.radians(aa)), rr * math.sin(math.radians(aa)), .014))
        holes.append(fillet(pts, .014, 3))
        if style == "split":
            b = a + half
            rr = r * .66
            holes.append(fillet([(rr * math.cos(math.radians(b + s * w)) * k, rr * math.sin(math.radians(b + s * w)) * k, .006)
                                 for s, w, k in ((-1, 3.2, 1.14), (1, 3.2, 1.14), (1, 2.6, .82), (-1, 2.6, .82))], .006, 2))
    out += panel(circle(r - .008, 60), fn, .022, .004, holes, .05, 2, mat, None, 3, hole_r=.005)
    # arka yüz (jantın iç tarafı koyu)
    out.append(lathe([(.02, face - dish - .03), (r * .95, face - .05)], "X", 32, "steel", 1, dens=.2))
    # göbek kapağı
    out.append(lathe([(.0001, face - dish + .034), (hub * .5, face - dish + .034), (hub * .56, face - dish + .030), (hub * .62, face - dish + .010), (hub, face - dish + .006)], "X", 32, "gloss", 2, dens=.8))
    for i in range(bolts):
        a = 2 * math.pi * (i + .5) / bolts
        out.append(lathe([(.0001, .016), (.007, .016), (.0095, .012), (.0105, 0)], "X", 6, "chrome", 1, smooth=False, dens=.6).move(face - dish + .012, hub * 1.38 * math.cos(a), hub * 1.38 * math.sin(a)))
    if lock:
        out.append(lathe([(r - .016, h + .004), (r - .014, h + .014), (r + .006, h + .014), (r + .010, h + .006)], "X", 48, "steel", 1, dens=.5))
        for i in range(20):
            a = 2 * math.pi * i / 20
            out.append(bolt(.006, .005, "metal", "X", 6, 0, (h + .013, (r - .004) * math.cos(a), (r - .004) * math.sin(a))))
    out.append(lathe([(.0001, .03), (.004, .03), (.004, 0)], "X", 6, "rubber", 0, dens=.3).move(h - .01, 0, r - .035))
    return out


def brake(r=.155, x=0.0, cal="red", ang=200):
    """Havalandırmalı disk + kaliper (aks tarafında sabit)."""
    out = []
    holes = []
    for i in range(16):
        for k, rr in enumerate((.72, .86)):
            a = 2 * math.pi * (i + k * .5) / 16
            holes.append(circle(.0055, 6, rr * r * math.cos(a), rr * r * math.sin(a)))
    holes.append(circle(r * .5, 24))
    out += tag(panel(circle(r, 40), lambda u, v: (x + .006, u, v), .012, .001, holes, .06, 1, "disc", "disc", 0, dens=.6), lod=0)
    out.append(lathe([(r * .3, x + .035), (r * .52, x + .03), (r * .54, x + .006)], "X", 28, "steel", 0, dens=.5))
    c = rbox(.075, r * .95, .075, .016, 2, cal, 1).move(x, 0, r * .84)
    out += rot([c, rbox(.02, r * .7, .02, .004, 1, "steel", 0).move(x + .04, 0, r * .9)], "X", ang)
    return out


def coil_shock(p0, p1, r=.052, wire=.0075, turns=7, body="shock", spr="spring"):
    """Amortisör + helezon yay: alt bağlantı p0, üst bağlantı p1."""
    p0, p1 = np.array(p0, float), np.array(p1, float)
    L = np.linalg.norm(p1 - p0)
    z = [lathe([(.0001, 0), (.018, 0), (.02, .01), (.02, .05)], "Z", 12, "steel", 1, dens=.5),
         lathe([(.0001, .045), (.028, .045), (.03, .05), (.03, L * .52), (.026, L * .53), (.0001, L * .53)], "Z", 16, body, 2, dens=.6),
         lathe([(.012, L * .5), (.012, L)], "Z", 10, "chrome", 1, dens=.4),
         lathe([(.0001, L), (.05, L), (.056, L - .012), (.05, L - .022), (.014, L - .022)], "Z", 18, "steel", 1, dens=.5),
         lathe([(.03, L * .16), (.054, L * .16), (.056, L * .17), (.05, L * .19), (.03, L * .19)], "Z", 18, "steel", 1, dens=.5),
         spring(r, wire, L * .19, L - .022, turns, mat=spr)]
    d = (p1 - p0) / L
    q = Vector((0, 0, 1)).rotation_difference(Vector(d)).to_matrix()
    m = np.array(q)
    for p in z:
        p.v = p.v @ m.T + p0
    return z


def steering_wheel(R=.185, spokes=3, tilt=0, mat="leather2", logo="R"):
    """Düzlemi XZ, sürücüye (-Y) bakar; merkez orijinde. Pivot döndürme ekseni Y (tilt dışarıda uygulanır)."""
    out = []
    path = [(R * math.sin(2 * math.pi * i / 64), 0, R * math.cos(2 * math.pi * i / 64)) for i in range(64)]
    prof = [(.0165 * math.cos(a), .0148 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 14, endpoint=False)]

    def ring_r(i):
        a = 2 * math.pi * i / 64
        grip = math.exp(-((abs(math.sin(a)) - .94) / .10) ** 2) * (1 if math.cos(a) > -.35 else .3)
        return 1 + .16 * grip
    rings = []
    for i in range(64):
        a = 2 * math.pi * i / 64
        n = np.array([math.sin(a), 0, math.cos(a)])
        c = np.array(path[i])
        flat_b = .012 * max(0, -math.cos(a) - .8) / .2          # altı hafif düz
        c = c - n * flat_b * -1 * 0 + np.array([0, 0, flat_b])
        k = ring_r(i)
        rings.append([c + n * p[0] * k + np.array([0, 1, 0]) * p[1] * k for p in prof])
    out.append(loft(rings, mat, False, 1, 1.6, closed=True))
    # dikiş (iç kenar)
    for i in range(0, 64, 1):
        a = 2 * math.pi * (i + .5) / 64
        out.append(stitch((0, -.008, R - .0135), "Y", .010).rot("Y", math.degrees(a)))
    # göbek / hava yastığı
    hub = fillet([(-.078, .042, .03), (.078, .042, .03), (.066, -.05, .034), (-.066, -.05, .034)], .03, 6)
    out += panel(hub, lambda u, v: (u, -.045 - .02 * (1 - (u / .09) ** 2) * (1 - (v / .07) ** 2), v), .05, .012, (), .02, 4, mat, "plastic", 1, dens=1.8, flip=False)
    out.append(facing(text(logo, .034, .005, "chrome", 1), "-Y").move(0, -.068, -.002))
    out.append(lathe([(.019, 0), (.021, .003), (.023, 0)], "Y", 28, "chrome", 1).rot("X", 180).move(0, -.0665, -.002))
    # kollar
    angs = {3: (90, 270, 180), 4: (78, 282, 150, 210)}[spokes]
    for a in angs:
        w = .032 if a != 180 else .05
        rr = [[(-w / 2, y0 - .008, z), (w / 2, y0 - .008, z), (w * .5, y0 + .008, z), (-w * .5, y0 + .008, z)] for y0, z in ((-.028, .045), (-.02, .09), (-.004, .14), (0, R - .006))]
        o = loft(rr, "satin" if a != 180 else "gloss", True, 1, 1.2)
        out.append(o.rot("Y", a))
        if a not in (180, 150, 210):      # tuş takımı
            for k in range(3):
                b = rbox(.020, .006, .016, .003, 2, "gloss", 0, dens=1.2).move((k - 1) * .0 , -.036 + .006 * k, .075 + k * .021)
                out.append(b.rot("Y", a))
    # kolon kovanı
    out.append(lathe([(.05, .02), (.046, -.03), (.036, -.036)], "Y", 24, "plastic", 1))
    return out


def seat(w=.52, mat="leather", ins="fabric", head=True, bolster=.045, recline=14, carbon=False, base=True):
    """Ön koltuk; minder üstü z≈.33 (koltuk tabanı 0), oturma merkezi orijin."""
    out = [cushion(w * .62, .50, .13, .045, .018, ins, (-.35, .15, .6), .006, (6, 6), (0, .02, .26), 1)]
    for s in (1, -1):       # yan destekler
        out.append(cushion(w * .19, .52, .17, .05, .01, mat, (), .0, (3, 6), (s * w * .395, .02, .265), 1).rot("Y", s * -10, (s * w * .395, 0, .26)))
    out.append(cushion(w * .60, .12, .13, .05, .01, mat, (), 0, (5, 3), (0, .275, .25), 1))
    back = [cushion(w * .58, .50, .11, .045, .015, ins, (-.5, 0, .5), .006, (6, 6), (0, 0, 0), 1)]
    for s in (1, -1):
        back.append(cushion(w * .19, .56, .15, .05, .01, mat, (), 0, (3, 6), (s * w * .385, -.005, .02), 1).rot("Y", s * -14, (s * w * .385, 0, 0)))
    back.append(cushion(w * .66, .14, .10, .045, .01, mat, (), 0, (5, 3), (0, .30, -.005), 1))
    shell = fillet([(-w * .46, -.32, .06), (w * .46, -.32, .06), (w * .42, .36, .10), (-w * .42, .36, .10)], .06, 5)
    back += panel(shell, lambda u, v: (u, v, -.075 - .02 * (1 - (u / .3) ** 2)), .03, .012, (), .08, 3, "carbon" if carbon else "plastic", None, 1, flip=True)
    if head:
        back.append(cushion(.25, .17, .10, .04, .012, mat, (0,), .005, (4, 4), (0, .49, .012), 1))
        for s in (1, -1):
            back.append(tube([(s * .055, .36, -.01), (s * .055, .45, 0)], .006, "chrome", 8, lod=0))
    # sırt: XY düzleminden dik konuma
    back = rot(rot(back, "X", 90), "X", recline)
    out += move(back, 0, -.235, .60)
    if base:
        for s in (1, -1):
            out.append(rbox(.035, .52, .03, .005, 1, "steel", 1, (s * w * .33, .0, .02), .4))
            out.append(rbox(.03, .30, .16, .01, 1, "plastic", 1, (s * w * .47, -.03, .17), .6))
        out.append(rbox(w * .7, .40, .06, .015, 1, "plastic", 1, (0, 0, .13), .4))
        out.append(lathe([(.0001, .012), (.026, .012), (.03, 0)], "X", 20, "plastic", 0).move(w * .485, -.17, .20))
    return out


def belt_strap(points, w=.047, mat="belt", lod=1):
    """Yassı emniyet kemeri şeridi."""
    return sweep(spline(points, 8), [(-w / 2, -.0009), (w / 2, -.0009), (w / 2, .0009), (-w / 2, .0009)], mat, lod=lod, dens=.8)


def buckle(at, rx=0):
    return move(rot([rbox(.034, .022, .06, .005, 2, "plastic", 1), rbox(.022, .018, .010, .002, 1, "red", 0).move(0, 0, .03)], "X", rx), *at)


def vent(w=.13, h=.07, louvers=5, mat="plastic", frame="satin"):
    """Havalandırma ızgarası: -Y'ye bakar, merkez orijin."""
    out = panel(rrect(w, h, .012, 3), lambda u, v: (u, 0, v), .028, .003, [rrect(w - .012, h - .012, .008, 3)], .05, 2, frame, None, 1, dens=1.2)
    for i in range(louvers):
        z = (i + .5) / louvers * (h - .014) - (h - .014) / 2
        out.append(rbox(w - .012, .018, .0022, .0008, 1, mat, 1).rot("X", 18).move(0, .014, z))
    for x in (-w * .18, w * .18):
        out.append(rbox(.002, .012, h - .014, .0006, 1, mat, 0, (x, .022, 0)))
    out.append(rbox(.012, .008, .010, .002, 1, frame, 0, (0, .002, 0)))
    out.append(rbox(w - .008, .003, h - .008, .001, 1, "inner", 1, (0, .034, 0), .3))
    return out


def knob(r=.02, d=.02, mat="satin", mark=True):
    out = [lathe([(.0001, d), (r * .82, d), (r * .9, d * .92), (r, d * .1), (r * 1.08, 0)], "Y", 28, mat, 1).rot("X", 180)]
    if mark:
        out.append(rbox(.0018, .002, r * .6, .0004, 1, "red", 0, (0, -d - .0004, r * .5)))
    return out


def pedal(w=.055, h=.075, arm=.17, mat="alu"):
    """Pedal: üstten menteşeli (orijin = menteşe), aşağı sarkar, -Y'ye bakar."""
    out = [rbox(w, .010, h, .004, 2, mat, 1, (0, -.03, -arm - h * .4)).rot("X", -14, (0, -.03, -arm - h * .4))]
    for i in range(4):
        out.append(rbox(w * .8, .005, .007, .002, 1, "rubber", 0, (0, -.0375 - (i - 1.5) * .0035, -arm - h * .4 + (i - 1.5) * h * .2)))
    out.append(tube([(0, .02, 0), (0, .012, -arm * .5), (0, -.022, -arm)], .008, "steel", 8, .06, lod=1))
    return out


def stitch(p, along="X", L=.011):
    """12 üçgenlik dikiş ilmeği."""
    d = dict(X=(L, .002, .002), Z=(.002, .002, L), Y=(.002, L, .002))[along]
    x, y, z = (q / 2 for q in d)
    V = [(a * x, b * y, c * z) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]
    return Part(V, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], "stitch", 0, .3, False).move(*p)


def hand(sg=1, r=.030):
    """Direksiyonu/gidonu kavrayan taktik eldiven. Yerel: Z = çember teğeti, X = dışarı, -Y = sürücü. Döner: (el, önkol, bilek)."""
    out = []
    for k in range(4):
        z = -.034 + .0225 * k
        L = (.86, 1.0, 1.04, .92)[k]
        path = [((r + .002) * math.cos(a), (r + .002) * math.sin(a), z + .004 * math.sin(a)) for a in np.linspace(-.3, 3.5 * L, 11)]
        out.append(sweep(path, circle(.0108, 8), "glove", lod=1, scale=lambda t: 1.06 - .22 * t ** 2))
        a = .85
        out.append(rbox(.010, .022, .018, .004, 2, "plastic", 0, (r + .012, 0, 0)).rot("Z", math.degrees(a)).move(0, 0, z))
    th = [(r + .004, -.022, .030), (r - .008, -.032, .046), (.004, -.031, .056), (-.018, -.024, .060)]
    out.append(sweep(spline(th, 4), circle(.0122, 8), "glove", lod=1, scale=lambda t: 1.15 - .3 * t))
    wr = np.array((r + .060, -.098, -.052))
    rings = []
    for t in np.linspace(0, 1, 8):
        c = np.array((r + .004, -.004, .0)) * (1 - t) + wr * t + np.array((.012 * math.sin(math.pi * t), 0, 0))
        hw = lerp(.045, .031, sstep(t, 0, 1)); ht = lerp(.017, .027, sstep(t, .1, 1))
        n = np.array((.85, .52, 0)); n /= np.linalg.norm(n)
        rings.append([c + np.array((0, 0, 1)) * hw * math.cos(q) * (1 + .0) + n * ht * math.sin(q) for q in np.linspace(0, 2 * math.pi, 16, endpoint=False)])
    out.append(loft(rings, "glove", True, 1))
    bk = np.array((r + .030, -.024, -.012))
    out.append(rbox(.010, .055, .058, .008, 3, "plastic", 0).rot("Z", 28).move(*(bk + [.016, .006, 0])))
    out.append(rbox(.006, .020, .062, .003, 1, "belt", 0).rot("Z", 28).move(*(wr + [.010, .022, .008])))
    # önkol: +Z yönünde uzar, bilekten dirseğe (C# yönlendirir)
    arm = [lathe([(.0001, -.01), (.030, -.008), (.034, .0), (.036, .02), (.0355, .035), (.040, .05), (.043, .10), (.047, .18), (.050, .26), (.046, .31), (.0001, .33)], "Z", 18, "sleeve", 1)]
    arm += [lathe([(.0355, .018), (.0385, .022), (.0385, .030), (.0355, .034)], "Z", 18, "plastic", 0)]
    if sg < 0:
        out = [p.scale(-1, 1, 1) for p in out]; wr = wr * [-1, 1, 1]
    return out, arm, wr
