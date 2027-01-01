"""Hafif araçlar: Vortex ATV ve Falcon Enduro."""
from vb_geo import *
from parts import *


def hull(secs, mat, lod=3, n=20, dens=1.0, caps=True, axis="Y"):
    """Süperelips kesitlerden gövde: (konum, yarı genişlik, merkez z, yarı yükseklik, üs[, x])."""
    rings = []
    for s in secs:
        y, w, z, h, e = s[:5]
        x0 = s[5] if len(s) > 5 else 0
        r = []
        for i in range(n):
            a = 2 * math.pi * i / n
            c, q = math.cos(a), math.sin(a)
            r.append((x0 + w * math.copysign(abs(c) ** (2 / e), c), y, z + h * math.copysign(abs(q) ** (2 / e), q)))
        rings.append(r)
    return loft(rings, mat, caps, lod, dens)


def smooth_secs(secs, n=4):
    a = np.array([list(s) + [0] * (6 - len(s)) for s in secs], float)
    return [tuple(p) for p in spline(a, n)]


def fins(c, w, d, z0, z1, k, mat="alu", ax=0):
    out = [rbox(w * .8, d * .8, z1 - z0, .01, 1, mat, 2, (c[0], c[1], (z0 + z1) / 2), .6)]
    for i in range(k):
        z = z0 + (z1 - z0) * (i + .5) / k
        out.append(rbox(w, d, .0055, .002, 1, mat, 0, (c[0], c[1], z), .5))
    return out


def lever(p, sg, L=.17):
    a = np.array(p, float)
    pts = [a, a + [sg * .03, .035, 0], a + [sg * L * .6, .045, -.004], a + [sg * L, .030, -.006]]
    return [sweep(spline(pts, 4), circle(.0062, 8), "alu", lod=0), lathe([(.0001, .009), (.009, .006), (.0095, -.004), (.0001, -.009)], "X", 10, "alu", 0).move(*pts[-1])]


def bars(V, piv, half, rise, sweepb, dash, gauge_r=None, guards=True, display=None, tilt=-28, extra=(), tall=.05):
    """Gidon grubu: boru, elcikler, manetler, elcik korumaları, aynalar, gösterge. piv = dönme merkezi."""
    p = np.array(piv, float)
    b = []
    c = p + [0, .0, tall]
    pts = [c + [-half, -sweepb, rise], c + [-half + .13, -sweepb + .02, rise - .004], c + [-.12, .0, .010], c + [.12, .0, .010], c + [half - .13, -sweepb + .02, rise - .004], c + [half, -sweepb, rise]]
    b.append(tube(pts, .0125, "steel", 12, .05, lod=2))
    b.append(tube([c + [-.17, -.004, .030], c + [.17, -.004, .030]], .009, "alu", 10, lod=1))
    b.append(cushion(.17, .05, .045, .018, .004, "leather2", (), 0, (5, 3), lod=1).move(*(c + [0, -.006, .042])))
    for x in (-.045, .045):
        b.append(rbox(.028, .05, .05, .008, 2, "alu", 1, tuple(c + [x, 0, -.012])))
    for sg in (1, -1):
        e = c + [sg * half, -sweepb, rise]
        i = c + [sg * (half - .125), -sweepb + .019, rise - .004]
        b.append(tube([i, e], .0172, "rubber", 14, lod=1))
        for k in range(7):
            q = i + (e - i) * (k + .8) / 8
            b.append(lathe([(.0172, -.003), (.0186, -.0015), (.0186, .0015), (.0172, .003)], "X", 12, "rubber", 0).move(*q))
        b.append(lathe([(.0001, .010), (.017, .009), (.019, 0), (.017, -.004)], "X", 14, "alu", 1).scale(sg, 1, 1).move(*e))
        # kumanda kutusu, manet, hazne
        b += [rbox(.045, .045, .050, .010, 2, "plastic", 1, tuple(i - [sg * .030, 0, 0])), rbox(.012, .008, .012, .003, 1, "red" if sg > 0 else "accent", 0, tuple(i - [sg * .030, .024, -.008]))]
        b += lever(i + [sg * -.008, .018, -.004], sg)
        if sg > 0:
            b += [rbox(.05, .042, .030, .008, 2, "plastic", 1, tuple(i + [-.035, .035, .030])), rbox(.044, .036, .006, .002, 1, "alu", 0, tuple(i + [-.035, .035, .047]))]
        if guards:
            f = lambda u, v, sg=sg, e=e: (e[0] + sg * (.030 - (u + .115) * 1.0) + 0, e[1] + .085 - 2.2 * u * u + .05 * v, e[2] - .008 + v)
            b += panel(fillet([(-.13, -.045), (.13, -.030), (.115, .045), (-.10, .060)], .03), f, .005, .002, (), .035, 2, "paint", "paint", 2, flip=sg > 0)
            b.append(tube([e + [sg * .012, 0, 0], e + [sg * .040, .04, 0], e + [-sg * .05, .088, -.004], e + [-sg * .21, .055, -.01], i - [sg * .10, -.01, .0]], .007, "alu", 8, .03, lod=1))
        # hortum/kablo
        b.append(tube(spline([i + [-sg * .03, .02, -.01], i + [-sg * .08, .09, -.02], p + [sg * .05, .09, -.06], p + [sg * .04, .03, -.22]], 4), .0045, "hose", 6, lod=0))
    b += list(extra)
    return b


def spoke_rim(R, w, hub_w=.05, spokes=32, mat="rim"):
    h = w / 2
    b = [lathe([(R - .004, -h), (R + .010, -h), (R + .010, -h + .006), (R - .006, -h + .012), (R - .018, 0), (R - .006, h - .012), (R + .010, h - .006), (R + .010, h), (R - .004, h), (R - .022, h * .4), (R - .022, -h * .4)], "X", 48, mat, 3, close=True, dens=.7)]
    b.append(lathe([(.0001, hub_w), (.012, hub_w), (.016, hub_w * .92), (.034, hub_w * .8), (.034, hub_w * .7), (.022, hub_w * .55), (.022, -hub_w * .55), (.034, -hub_w * .7), (.034, -hub_w * .8), (.016, -hub_w * .92), (.012, -hub_w), (.0001, -hub_w)], "X", 24, "alu", 2))
    for i in range(spokes):
        a0 = 2 * math.pi * i / spokes
        sg = 1 if i % 2 else -1
        a1 = a0 + (1 if (i // 2) % 2 else -1) * .42
        p0 = np.array((sg * hub_w * .74, .030 * math.sin(a1), .030 * math.cos(a1)))
        p1 = np.array((sg * .006, (R - .018) * math.sin(a0), (R - .018) * math.cos(a0)))
        b.append(tube([p0, p1], .0019, "chrome", 5, lod=1, dens=.3, caps=False))
        b.append(tube([p1 + (p0 - p1) * .0, p1 + (p0 - p1) * .06], .0032, "alu", 5, lod=0, dens=.3))
    return b


def moto_disc(r, x=0):
    out = panel(circle(r, 48), lambda u, v: (x, u, v), .004, .0006, [circle(r * .72, 36)] + [circle(.0045, 6, r * .86 * math.cos(a), r * .86 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 18, endpoint=False)], .05, 1, "disc", "disc", 1, dens=.7)
    for i in range(6):
        a = 60 * i
        out.append(rbox(.004, r * .5, .014, .001, 1, "alu", 1, (x - .002, r * .5, 0)).rot("X", a))
    return out


def lamp_unit(c, w, h, f=1):
    """Dikdörtgen LED far: çerçeve, reflektör, mercek."""
    c = np.array(c, float)
    ho = [rbox(w + .016, .05, h + .016, .010, 2, "gloss", 2, tuple(c - [0, .020 * f, 0]))]
    ho += [rbox(w, .004, h, .002, 1, "reflector", 1, tuple(c + [0, .006 * f, 0]))]
    head = [lathe([(.0001, .010), (h * .24, .007), (h * .34, 0)], "Y", 18, "lamp_head", 3).move(*(c + [x, .008, 0])) for x in ((-w * .24, w * .24) if w > h * 1.4 else (0,))]
    drl = [rbox(w * .92, .006, .006, .002, 1, "lamp_head", 2, tuple(c + [0, .010, s * h * .42])) for s in (1, -1)]
    lens = [rbox(w, .004, h, .0015, 1, "lens", 1, tuple(c + [0, .022, 0]))]
    return ho, head, drl, lens


def cluster(V, c, tilt, vmax_rect=(0, .5, .5, 1), r=.040, two=True):
    c = np.array(c, float)
    t = math.radians(tilt)
    ax = np.array((0, -math.cos(t), -math.sin(t))); up = np.array((0, -math.sin(t), math.cos(t)))
    W = lambda x, z, o=0.0: tuple(c + [x, 0, 0] + up * z + ax * o)
    b = [rbox(.215, .035, .108, .022, 3, "plastic", 2).rot("X", tilt).move(*W(0, 0, -.018)), rbox(.198, .010, .092, .016, 3, "gloss", 1).rot("X", tilt).move(*W(0, 0, -.001))]
    disp = []
    for nm, x, z, rr, rect in (("Speed", -.049, 0, r, (0, .5, .5, 1)), ("RPM", .049, 0, r, (.5, .5, 1, 1)), ("Fuel", 0, .026, .017, (.5, .125, .75, .375))):
        disp.append(disc_uv(W(x, z, .0055), rr, rect, tilt=tilt, n=32))
        b.append(lathe([(rr * .99, .004), (rr * 1.02, .009), (rr * 1.08, .007), (rr * 1.09, 0)], "Y", 32, "satin", 1).rot("X", 180).rot("X", tilt).move(*W(x, z)))
        L = rr * .84
        nd = Part([(-.0014, 0, -L * .18), (.0014, 0, -L * .18), (.0005, 0, L), (-.0005, 0, L), (0, -.0015, -L * .1), (0, -.001, L * .95)], [(0, 1, 4), (1, 2, 5, 4), (2, 3, 5), (3, 0, 4, 5)], "needle", 0, smooth=False)
        cap = lathe([(.0001, .004), (rr * .12, .003), (rr * .14, 0)], "Y", 14, "gloss", 0).rot("X", 180)
        pv = W(x, z, .0075)
        V.add(nm, [q.rot("X", tilt).move(*pv) for q in (nd, cap)], pivot=pv, group="int", parent="Steering", maxlod=0)
        V.empty(nm + "_Axis", tuple(np.array(pv) + ax * .1), nm)
    pc = W(0, -.030, .0075)
    V.empty("Cluster", pc, "Steering"); V.empty("Cluster_Axis", tuple(np.array(pc) + ax * .1), "Steering"); V.empty("Cluster_Up", tuple(np.array(pc) + up * .1), "Steering")
    V.add("Gauges", disp, group="int", parent="Steering", pivot=V.nodes["Steering"]["pivot"], maxlod=1)
    return b


def riders_hands(V, piv, half, sweepb, rise, tall, elbow):
    for sg, nm in ((-1, "GripL"), (1, "GripR")):
        h, arm, wr = hand(sg, .027)
        c0 = np.array(piv) + [sg * (half - .062), -sweepb + .010, rise + tall - .002]
        # gidonda boru X boyunca: elin Z ekseni X'e, X ekseni yukarı/öne
        m = np.array([[0, 0, 1.0], [0, 1, 0], [1, 0, 0]])
        T = lambda q, sg=sg: (q * [sg, 1, 1]) @ m.T
        def tr(p):
            p = p.copy()
            v = T(p.v)
            p.v = v
            if np.linalg.det(m) * sg < 0:
                p.f = [tuple(reversed(f)) for f in p.f]
            return p.rot("X", 38).move(*c0)
        w = Part([T(np.array([wr]))[0]], []).rot("X", 38).move(*c0).v[0]
        V.add(nm, [tr(p) for p in h], pivot=tuple(c0), parent="Steering", group="int", maxlod=0)
        V.add(nm.replace("Grip", "Arm"), move(arm, *w), pivot=tuple(w), parent=nm, group="int", maxlod=0)
        V.empty("Elbow" + nm[-1], (sg * elbow[0], elbow[1], elbow[2]))


# =================================================================== Vortex ATV
def vortex(V):
    V.gauge = (120, 9)
    V.override = dict(paint=dict(c=(.42, .025, .015), r=.34, m=.05), accent=dict(c=(.02, .02, .021)), rim=dict(c=(.03, .03, .032)), spring=dict(c=(.75, .55, .02)), _accent=(255, 70, 40))
    aF, aR, R, tx = .655, -.615, .327, .455
    b, fr = [], []
    # ---- şasi
    for sg in (1, -1):
        fr += [tube([(sg * .14, .80, .47), (sg * .17, .45, .33), (sg * .17, -.35, .33), (sg * .13, -.62, .52)], .019, "steel", 12, .10, lod=2),
               tube([(sg * .11, .82, .62), (sg * .13, .42, .74), (sg * .13, -.10, .68), (sg * .14, -.82, .70)], .017, "steel", 12, .12, lod=2),
               tube([(sg * .14, .80, .47), (sg * .11, .82, .62)], .017, "steel", 10, lod=2), tube([(sg * .17, .30, .33), (sg * .13, .32, .73)], .016, "steel", 10, lod=2),
               tube([(sg * .17, -.32, .33), (sg * .135, -.30, .69)], .016, "steel", 10, lod=2), tube([(sg * .13, -.62, .52), (sg * .14, -.80, .70)], .015, "steel", 10, lod=1)]
    fr += [tube([(-.17, y, .33), (.17, y, .33)], .016, "steel", 10, lod=1) for y in (.42, .05, -.32)]
    fr += panel(fillet([(-.15, .78), (.15, .78), (.17, .40), (.17, -.35), (-.17, -.35), (-.17, .40)], .03), lambda x, y: (x, y, .30 + .16 * sstep(y, .45, .8)), .005, .002, [rrect(.12, .03, .012, 2, 0, y) for y in (.25, .10, -.05, -.20)], .07, 1, "skidplate", None, 1, flip=True)
    # ---- motor
    fr += [rbox(.24, .34, .20, .05, 3, "alu", 2, (0, -.02, .43)), lathe([(.0001, .05), (.075, .05), (.092, .036), (.095, 0)], "X", 28, "alu", 1).move(.12, -.06, .43), lathe([(.0001, .05), (.085, .05), (.10, .03), (.103, 0)], "X", 28, "steel", 1).scale(-1, 1, 1).move(-.12, .0, .43)]
    fr += [bolt(.006, .005, "metal", "X", 6, 0, (.158, -.06 + .083 * math.cos(a), .43 + .083 * math.sin(a))) for a in np.linspace(0, 2 * math.pi, 8, endpoint=False)]
    fr += fins((0, .02), .17, .17, .53, .665, 9) + [rbox(.15, .15, .045, .015, 2, "steel", 1, (0, .02, .69))]
    ex_ = [(.05, .11, .62), (.10, .20, .56), (.155, .12, .47), (.165, -.18, .47), (.17, -.36, .56), (.17, -.50, .62)]
    fr += [tube(ex_, .019, "exhaust", 12, .05, lod=1), hull([(-.48, .035, .625, .035, 2, .17), (-.50, .052, .63, .056, 2.3, .17), (-.80, .052, .655, .056, 2.3, .17), (-.82, .040, .657, .042, 2, .17)], "steel", 2, 18),
           lathe([(.018, 0), (.026, 0), (.026, .035), (.020, .035)], "Y", 18, "chrome", 1).rot("X", 180).move(.17, -.82, .657), rbox(.012, .20, .06, .005, 1, "satin", 0, (.224, -.64, .645))]
    fr += [cushion(.05, .20, .10, .02, .004, "plastic", (), 0, (3, 4), lod=1).move(-.15, -.22, .58)]
    # radyatör ve fan
    fr += [rbox(.30, .035, .20, .008, 1, "steel", 1, (0, .60, .58))] + [rbox(.28, .038, .003, .001, 1, "alu", 0, (0, .60, .50 + .012 * i)) for i in range(14)]
    V.add("Chassis", fr, maxlod=2)
    # ---- süspansiyon: üst/alt salıncaklar (aks düğümleri) + amortisör
    for nm, ya, s in (("ArmsF", aF, 1), ("ArmsR", aR, -1)):
        for sg, q in ((1, "R"),):
            a = []
            for z0, z1 in ((.36, .30), (.52, .41)):
                a += [tube([(.13, ya - .12, z0), (tx - .115, ya, z1)], .013, "steel", 10, lod=1), tube([(.13, ya + .12, z0), (tx - .115, ya, z1)], .013, "steel", 10, lod=1), lathe([(.0001, -.015), (.018, -.012), (.018, .012), (.0001, .015)], "Z", 12, "metal", 0).move(tx - .115, ya, z1)]
            a += [rbox(.05, .07, .16, .015, 2, "alu", 1, (tx - .10, ya, .345)), tube([(.10, ya, .36), (tx - .10, ya, .327)], .016, "steel", 10, lod=1)]
            a += [lathe([(.022, -.03), (.034, -.022), (.022, -.014), (.032, -.006), (.022, .002), (.03, .01), (.02, .018)], "X", 14, "rubber", 0).move(.17, ya, .354)]
            V.add(nm + q, a, pivot=(.13, ya, .40), maxlod=1); V.clone(nm + "L", nm + "R", mir=True)
    for nm, ya, d in (("StrutFR", aF, -.05), ("StrutBR", aR, .05)):
        V.add(nm, coil_shock((.27, ya + d, .37), (.155, ya + d * 1.4, .72), .036, .0062, 8, "shock2", "spring"), pivot=(.27, ya + d, .37), maxlod=1)
        V.clone(nm[:-1] + "L", nm, mir=True)
    # ---- gövde plastikleri
    def fender(ya, front):
        s = 1 if front else -1
        def fn(u, v):          # u: x (0.17..0.62), v: çevre açısı (derece)
            a = math.radians(v)
            rr = R + .115 + .02 * math.sin(a) - .03 * sstep(u, .40, .62) ** 2
            return (u, ya + s * rr * 1.04 * math.cos(a), .335 + rr * math.sin(a) + .02)
        k = .0078
        g = lambda u, w: fn(u, w / k)
        P = fillet([(.15, 28 * k, .03), (.60, 34 * k, .07), (.625, 80 * k, .05), (.60, 140 * k, .06), (.42, 158 * k, .05), (.15, 150 * k, .03)], .04)
        out = panel(P, g, .006, .004, [rrect(.05, .02, .008, 2, .47, w * k) for w in (62, 72, 82)] if front else (), .045, 3, "paint", "plastic", 3, flip=front)
        rim_ = [(x, w) for x, w in resample(ccw(P), .04) if x > .40]
        rim_.sort(key=lambda q: q[1])
        out.append(bead([(x + .002, w) for x, w in rim_], g, [(-.012, -.006), (.030, -.012), (.034, .002), (.012, .012), (-.010, .008)], "plastic", lod=2, flip=front))
        out += [bolt(.007, .005, "metal", "Z", 6, 0, tuple(np.array(fn(x, 96)) + [0, 0, .003])) for x in (.24, .36, .52)]
        return out
    b += both(fender(aF, True)) + both(fender(aR, False))
    # burun
    nose = smooth_secs([(.60, .150, .800, .075, 3), (.75, .165, .780, .085, 3.2), (.90, .150, .735, .085, 3.4), (.985, .115, .690, .070, 3.4)], 4)
    b.append(hull(nose, "paint", 3, 28))
    b += [rbox(.22, .02, .085, .012, 2, "plastic", 2, (0, .985, .695))] + [rbox(.19, .012, .007, .002, 1, "gloss", 0, (0, .998, .668 + .014 * i)) for i in range(5)]
    f1 = lambda x, z: (x, .955 + .02 * z, z)
    tank = smooth_secs([(.62, .13, .80, .07, 3), (.45, .155, .83, .085, 2.8), (.25, .15, .845, .09, 2.6), (.08, .115, .83, .075, 2.6), (.00, .09, .80, .05, 2.6)], 4)
    b.append(hull(tank, "paint", 3, 28))
    b += [lathe([(.0001, .022), (.030, .022), (.036, .016), (.037, 0)], "Z", 20, "plastic", 1).move(0, .26, .925), rbox(.05, .010, .010, .003, 1, "plastic", 0, (0, .26, .950))]
    for sg in (1, -1):      # yan kapaklar + yazı
        side = lambda u, v, sg=sg: (sg * (.170 + .02 * math.sin(u * 5 + 1) - .25 * max(0, v - .78)), u, v)
        b += panel(fillet([(.45, .62), (.52, .78), (.10, .84), (-.02, .74), (.06, .60)], .03), side, .006, .003, [fillet([(.36, .66), (.40, .74), (.24, .76), (.22, .68)], .015)], .04, 2, "accent", "inner", 2, flip=sg < 0)
        b.append(facing(text("VORTEX", .034, .003, "satin", 1, spacing=1.05), "+X" if sg > 0 else "-X").move(sg * .190, .14, .70))
    # sele
    seat_ = smooth_secs([(.12, .085, .835, .035, 3), (.02, .115, .845, .050, 3), (-.18, .150, .855, .055, 3.2), (-.40, .160, .875, .060, 3.4), (-.56, .145, .905, .058, 3.4), (-.64, .11, .915, .040, 3)], 4)
    b.append(hull(seat_, "leather2", 2, 26))
    for y in (-.10, -.24, -.38):
        b.append(sweep([(.155 * math.cos(t) * (.9 if y > -.2 else 1), y, .858 + (.058) * math.sin(t) ** .7) for t in np.linspace(.25, math.pi - .25, 12)], circle(.0022, 5), "stitch", lod=0))
    b.append(hull(smooth_secs([(-.50, .15, .79, .06, 3), (-.75, .17, .80, .055, 3.2), (-.92, .14, .80, .04, 3)], 4), "plastic", 2, 22))
    # ayaklıklar
    for sg in (1, -1):
        ff = lambda u, v, sg=sg: (sg * u, v, .345 + .12 * sstep(v, .22, .36) + .05 * sstep(-v, .28, .40))
        b += panel(fillet([(.19, -.36), (.44, -.36), (.47, .0), (.44, .34), (.19, .34)], .04), ff, .012, .004, [rrect(.16, .022, .008, 2, .32, y) for y in np.linspace(-.24, .16, 8)], .05, 1, "plastic", "plastic", 2, flip=sg < 0)
        b += [rbox(.13, .035, .022, .005, 1, "alu", 1, (sg * .33, -.03, .365))] + [rbox(.006, .030, .010, .002, 1, "alu", 0, (sg * (.28 + .02 * i), -.03, .380)) for i in range(6)]
        b.append(tube([(sg * .19, -.36, .345), (sg * .47, -.34, .36), (sg * .49, 0, .35), (sg * .47, .32, .40), (sg * .19, .34, .42)], .013, "steel", 10, .06, lod=1))
    # taşıyıcılar
    for y0, y1, z, w in ((.93, .52, .925, .36), (-.42, -1.0, .960, .38)):
        yy = sorted((y0, y1))
        b.append(tube([(-w, yy[0], z), (-w, yy[1], z), (w, yy[1], z), (w, yy[0], z), (-w, yy[0], z)], .012, "steel", 10, .05, lod=2))
        for x in np.linspace(-w * .75, w * .75, 6):
            if y0 < 0 and abs(x) < .16:
                b.append(tube([(x, yy[0], z), (x, -.68, z)], .008, "steel", 8, lod=1)); continue
            b.append(tube([(x, yy[0], z), (x, yy[1], z)], .008, "steel", 8, lod=1))
        for sg in (1, -1):
            b += [tube([(sg * w * .55, y, z), (sg * .16, y, z - .13)], .010, "steel", 8, lod=1) for y in (yy[0] + .08, yy[1] - .08)]
    # ön koruma ve vinç
    b += [tube([(-.17, .90, .46), (-.20, 1.05, .52), (-.21, 1.06, .74), (-.12, 1.02, .84), (.12, 1.02, .84), (.21, 1.06, .74), (.20, 1.05, .52), (.17, .90, .46)], .016, "steel", 12, .07, lod=2),
          tube([(-.205, 1.055, .60), (.205, 1.055, .60)], .014, "steel", 10, lod=2), rbox(.17, .07, .07, .012, 2, "plastic", 1, (0, 1.0, .53)), lathe([(.0001, -.05), (.026, -.05), (.026, .05), (.0001, .05)], "X", 16, "metal", 1).move(0, 1.03, .53), tube([(0, 1.06, .53), (.015, 1.085, .51), (0, 1.09, .49), (-.014, 1.08, .50)], .005, "red", 7, .01, lod=0)]
    # lambalar
    ho, he, dr, le = [], [], [], []
    for sg in (1, -1):
        r = lamp_unit((sg * .215, .945, .765), .115, .060)
        for l, p in zip((ho, he, dr, le), r):
            l += rot(p, "Z", -sg * 12, (sg * .215, .945, .765))
    b += ho
    V.add("LampHead", he); V.add("LampDay", dr); V.add("LampLens", le, maxlod=1)
    V.add("LampTail", [rbox(.10, .014, .035, .006, 2, "lamp_tail", 2, (sg * .20, -.985, .835)) for sg in (1, -1)] + [rbox(.16, .012, .020, .004, 1, "lamp_tail", 2, (0, -.945, .805))])
    V.add("LampRev", [rbox(.05, .012, .026, .004, 1, "lamp_rev", 1, (.0, -.94, .775))])
    b += [rbox(.12, .03, .05, .01, 2, "gloss", 1, (sg * .20, -.968, .835)) for sg in (1, -1)]
    # plaka
    b += [facing(q, "-Y").move(0, -1.0, .70) for q in panel(rrect(.24, .15, .012, 3), lambda u, v: (u, v, 0), .003, .001, (), .1, 1, "plate", None, 1)] + [facing(text("48 VTX", .052, .002, "platetext", 1), "-Y").move(0, -1.001, .725), facing(text("110", .052, .002, "platetext", 1), "-Y").move(0, -1.001, .672), rbox(.10, .10, .008, .003, 1, "plastic", 1, (0, -.95, .765))]
    V.add("Body", b)
    # ---- gidon
    piv = (0, .40, .90)
    V.nodes["Steering"] = dict(parts=[], pivot=piv, group="ext", parent=None, src=None, isolate=False, maxlod=2)
    st = bars(V, piv, .385, .055, .085, None, tall=.10)
    st += [tube([(0, .52, .60), (0, .405, .99)], .016, "steel", 12, lod=1), rbox(.12, .06, .035, .01, 2, "alu", 1, (0, .40, .985))]
    st += cluster(V, (0, .455, 1.085), -42)
    V.add("Steering", st, pivot=piv)
    V.empty("Steering_Axis", (0, .40 - .1 * .283, .90 + .1 * .959), "Steering")
    riders_hands(V, piv, .385, .085, .055, .10, (.42, -.12, 1.05))
    # ---- tekerlek
    w = tire(R, .235, .150, 22, "mt", "MUDCLAW") + rim(.150, .21, 5, .02, "rim", .042, 4, True, "split")
    V.add("WheelFR", move(w, tx, aF, R), pivot=(tx, aF, R), isolate=True)
    V.clone("WheelFL", "WheelFR", mir=True); V.clone("WheelBR", "WheelFR", pivot=(tx, aR, R)); V.clone("WheelBL", "WheelFR", pivot=(-tx, aR, R), mir=True)
    # ---- işaretçiler
    V.eye = (0, -.13, 1.50)
    V.empty("CabView", V.eye); V.empty("Seat", (0, -.20, .915)); V.empty("NoseView", (0, .70, 1.16)); V.empty("EnterL", (-.95, -.1, 0))
    V.empty("FootL", (-.33, .02, .40)); V.empty("FootR", (.33, .02, .40)); V.empty("BeamL", (0, .98, .765)); V.empty("ExhaustTip", (.17, -.87, .657)); V.empty("Engine", (0, .2, .78))
    V.col((0, -.02, .60), (.62, 1.72, .50)); V.col((0, -.25, .87), (.34, .70, .14))


# =================================================================== Falcon Enduro
def falcon(V):
    V.gauge = (200, 11)
    V.override = dict(paint=dict(c=(.015, .11, .42), r=.32, m=.02), accent=dict(c=(.72, .72, .70), r=.4), rim=dict(c=(.02, .02, .021)), frame=dict(c=(.62, .30, .02)), spring=dict(c=(.75, .75, .72)), leather2=dict(c=(.02, .024, .032)), _accent=(70, 170, 255))
    aF, aR, R = .745, -.715, .345
    b, fr = [], []
    # yönlendirme ekseni: 26.5° yatık
    rk = math.radians(26.5)
    ax = np.array((0, -math.sin(rk), math.cos(rk)))
    ftr = np.array((0, math.cos(rk), math.sin(rk)))            # eksene dik, ileri
    axle = np.array((0, aF, R))
    off = .055                                                # çatal ofseti
    head = axle + ax * .565 - ftr * off                       # gidon boynu merkezi
    # ---- şasi (ikiz kiriş)
    for sg in (1, -1):
        s = lambda x, y, z: (sg * x, y, z)
        fr += [sweep(spline([s(.030, head[1] - .01, head[2] - .02), s(.095, .22, .80), s(.125, .0, .66), s(.115, -.16, .50), s(.095, -.17, .36)], 5), rrect(.030, .062, .010, 2), "frame", lod=2),
               tube([s(.028, head[1] + .02, head[2] - .09), s(.085, .38, .52), s(.10, .27, .315), s(.10, -.10, .30), s(.095, -.17, .37)], .015, "frame", 12, .10, lod=2),
               tube([s(.075, .03, .76), s(.080, -.35, .815), s(.055, -.72, .875)], .012, "frame", 10, .15, lod=1), tube([s(.11, -.13, .53), s(.075, -.50, .825)], .012, "frame", 10, lod=1),
               rbox(.020, .09, .11, .012, 2, "alu", 1, s(.110, -.15, .42))]
    fr.append(tube([head - ax * .085, head + ax * .085], .030, "frame", 18, lod=2))
    # ---- motor
    fr += [hull([(-.12, .070, .42, .085, 3), (-.06, .105, .42, .115, 3), (.12, .105, .41, .105, 3), (.22, .080, .40, .080, 3)], "alu", 2, 22),
           lathe([(.0001, .040), (.070, .040), (.086, .028), (.090, 0)], "X", 28, "satin", 1).move(.090, .02, .41), lathe([(.0001, .034), (.058, .034), (.072, .022), (.075, 0)], "X", 26, "satin", 1).scale(-1, 1, 1).move(-.090, .07, .40),
           lathe([(.0001, .026), (.040, .026), (.046, .018), (.048, 0)], "X", 22, "alu", 1).move(.092, .145, .395)]
    fr += [bolt(.0055, .004, "metal", "X", 6, 0, (.118, .02 + .078 * math.cos(a), .41 + .078 * math.sin(a))) for a in np.linspace(0, 2 * math.pi, 9, endpoint=False)]
    fr += [p.rot("X", -12, (0, .16, .50)) for p in fins((0, .165), .125, .145, .50, .625, 8) + [rbox(.125, .14, .065, .018, 2, "alu", 1, (0, .165, .660)), rbox(.09, .11, .025, .01, 2, "paint2", 1, (0, .165, .70)), rbox(.015, .03, .04, .004, 1, "red", 0, (.05, .165, .705))]]
    fr += [tube([(0, .10, .63), (0, .02, .66), (0, -.06, .67)], .026, "rubber", 14, .03, lod=1), rbox(.10, .10, .10, .02, 2, "plastic", 1, (0, -.13, .69))]
    # egzoz
    hd = [(.015, .245, .615), (.035, .345, .56), (.075, .355, .42), (.115, .26, .335), (.125, .05, .315), (.132, -.13, .40), (.130, -.28, .585), (.128, -.36, .64)]
    fr += [tube(spline(hd, 5), .0195, "exhaust", 14, lod=1), hull(smooth_secs([(-.35, .022, .640, .022, 2, .128), (-.40, .046, .660, .056, 2.6, .130), (-.60, .050, .735, .062, 2.8, .130), (-.80, .046, .81, .056, 2.8, .124), (-.83, .034, .82, .040, 2.4, .122)], 3), "satin", 2, 20),
           lathe([(.013, 0), (.022, 0), (.022, .03), (.017, .03)], "Y", 18, "steel", 1).rot("X", 180 + 18).move(.122, -.825, .82), rbox(.008, .13, .05, .004, 1, "paint2", 0).rot("X", -20).move(.181, -.60, .735)]
    fr += [rbox(.012, .20, .10, .005, 1, "plastic", 1).rot("X", -52).move(.152, -.20, .50)]
    # radyatörler
    for sg in (1, -1):
        r = [rbox(.10, .030, .235, .008, 1, "steel", 1)] + [rbox(.094, .034, .0025, .0008, 1, "alu", 0, (0, 0, -.10 + .0145 * i)) for i in range(15)]
        fr += [p.rot("X", 12).move(sg * .105, .355, .665) for p in r]
    # zincir, ön dişli, ayaklıklar, vites/fren pedalı, yan ayak
    ch = []
    for z0, z1 in ((.425, R + .078), (.350, R - .078)):
        ch.append(sweep([(-.075, -.10, z0), (-.075, aR, z1)], rrect(.012, .014, .002, 1), "steel", lod=1))
    fr += [lathe([(.0001, .008), (.036, .008), (.040, 0), (.0001, -.008)], "X", 14, "steel", 1, smooth=False).move(-.075, -.10, .388)]
    for sg in (1, -1):
        fr += [rbox(.085, .045, .012, .003, 1, "alu", 1, (sg * .165, -.135, .345)), tube([(sg * .10, -.15, .36), (sg * .13, -.135, .345)], .012, "steel", 8, lod=1)] + [rbox(.004, .042, .010, .001, 1, "alu", 0, (sg * (.130 + .014 * i), -.135, .354)) for i in range(6)]
    fr += [tube([(-.115, .035, .37), (-.135, .10, .385), (-.140, .15, .385), (-.175, .155, .385)], .006, "alu", 8, .02, lod=1), tube([(.120, -.12, .33), (.135, .02, .335), (.140, .08, .345), (.180, .085, .345)], .007, "alu", 8, .02, lod=1),
           tube([(-.11, -.13, .33), (-.16, -.30, .335), (-.17, -.36, .34)], .010, "steel", 8, .03, lod=1)]
    # karter koruması
    fr += panel(fillet([(-.10, .34), (.10, .34), (.12, .22), (.12, -.12), (-.12, -.12), (-.12, .22)], .03), lambda x, y: (x, y, .285 + .19 * sstep(y, .20, .37) + .8 * max(0, abs(x) - .09) ** 1.2), .004, .0015, [rrect(.05, .02, .008, 2, x, y) for x in (-.045, .045) for y in (-.04, .04, .12)], .045, 1, "skidplate", None, 1, flip=True)
    V.add("Chassis", fr, maxlod=2)
    # ---- salıncak (arka)
    sp = (0, -.145, .40)
    sw = []
    for sg in (1, -1):
        sw.append(sweep([(sg * .085, -.13, .40), (sg * .098, -.40, .385), (sg * .092, aR - .045, R)], rrect(.026, .062, .010, 2), "satin", lod=2, scale=lambda t: (1, 1.12 - .35 * t)))
        sw += [rbox(.012, .06, .045, .006, 1, "alu", 1, (sg * .108, aR, R)), lathe([(.0001, .008), (.014, .008), (.016, 0)], "X", 6, "chrome", 0, smooth=False).scale(sg, 1, 1).move(sg * .113, aR, R)]
    sw += [rbox(.17, .05, .055, .012, 2, "satin", 1, (0, -.205, .40)), rbox(.035, .16, .012, .004, 1, "plastic", 1, (-.075, -.45, .445))] + ch
    sw += [rbox(.03, .06, .07, .01, 2, "steel", 1, (.075, aR + .10, R + .045)), tube(spline([(.08, aR + .10, R + .05), (.105, -.40, .42), (.10, -.18, .42)], 4), .004, "hose", 6, lod=0)]
    V.add("Swing", sw, pivot=sp, maxlod=2)
    V.add("StrutBR", coil_shock((0, -.235, .44), (0, -.115, .74), .036, .0070, 7, "shock2", "spring"), pivot=(0, -.235, .44), maxlod=1)
    # ---- plastikler
    T = smooth_secs([(.36, .075, .865, .060, 2.6), (.27, .130, .860, .085, 2.8), (.12, .135, .865, .090, 2.6), (-.02, .100, .850, .070, 2.6), (-.10, .070, .835, .045, 2.6)], 4)
    b.append(hull(T, "paint2", 3, 26))
    b += [lathe([(.0001, .022), (.028, .022), (.034, .015), (.035, 0)], "Z", 20, "alu", 1).move(0, .17, .945)]
    for sg in (1, -1):
        sh = lambda u, v, sg=sg: (sg * (.100 + .085 * math.exp(-((u - .34) / .16) ** 2) * (1 - .6 * abs(v - .76) / .2) + .012 * math.sin(v * 14)), u, v)
        P = fillet([(-.02, .845), (.10, .755), (.22, .60), (.33, .565), (.46, .73), (.445, .845), (.30, .905), (.12, .905)], .035)
        b += panel(P, sh, .005, .003, [fillet([(.24, .67), (.32, .635), (.36, .72), (.28, .755)], .018)], .032, 3, "paint", "plastic", 3, flip=sg < 0)
        Q = fillet([(.02, .815), (.12, .765), (.21, .665), (.25, .70), (.17, .80), (.05, .855)], .015)
        b += panel(Q, lambda u, v, sh=sh, sg=sg: np.array(sh(u, v)) + [sg * .003, 0, 0], .003, .001, (), .03, 1, "accent", None, 1, flip=sg < 0)
        b.append(facing(text("FALCON", .034, .0025, "satin", 1, spacing=1.02), "+X" if sg > 0 else "-X").rot("X", sg * 0).move(sg * (abs(sh(.26, .80)[0]) + .004), .245, .805))
        # yan panel / numara levhası
        sd = lambda u, v, sg=sg: (sg * (.112 + .035 * math.sin((u + .75) * 4) - .10 * max(0, v - .80) - .06 * max(0, -.55 - u)), u, v)
        b += panel(fillet([(-.10, .64), (-.03, .82), (-.42, .865), (-.62, .865), (-.48, .72), (-.25, .655)], .03), sd, .005, .003, (), .035, 3, "accent", "plastic", 3, flip=sg < 0)
        b.append(facing(text("17", .11, .002, "paint2", 1), "+X" if sg > 0 else "-X").move(sg * (abs(sd(-.30, .75)[0]) + .003), -.31, .762))
    seat_ = smooth_secs([(.10, .055, .895, .030, 2.6), (.00, .080, .895, .045, 2.8), (-.20, .115, .895, .050, 3), (-.42, .125, .905, .048, 3.2), (-.60, .100, .925, .040, 3), (-.68, .075, .935, .025, 2.6)], 4)
    b.append(hull(seat_, "leather2", 2, 24))
    for y in np.arange(-.44, -.05, .055):
        b.append(sweep([(.118 * math.cos(t), y, .898 + .052 * math.sin(t) ** .8) for t in np.linspace(.35, math.pi - .35, 9)], circle(.0025, 4), "belt", lod=0))
    # arka çamurluk + stop + plaka
    g = lambda u, v: (u, v, .905 + .10 * (-v - .55) * 1.0 - .9 * max(0, -v - .80) ** 1.7 - 1.6 * u * u)
    b += panel(fillet([(-.11, -.50), (.11, -.50), (.085, -.86), (.055, -1.02), (-.055, -1.02), (-.085, -.86)], .03), g, .006, .003, (), .04, 3, "paint", "plastic", 3)
    b += [rbox(.10, .05, .030, .010, 2, "plastic", 1, (0, -.955, .888)), sweep([(0, -.93, .885), (0, -1.00, .80), (0, -1.03, .70)], rrect(.10, .010, .004, 1), "plastic", up=(0, -1, 0), lod=1)]
    b += [facing(q, "-Y").rot("X", 18).move(0, -1.035, .735) for q in panel(rrect(.20, .13, .010, 3), lambda u, v: (u, v, 0), .003, .001, (), .08, 1, "plate", None, 1) + [text("35 FLC", .045, .002, "platetext", 1).move(0, .024, 0), text("175", .045, .002, "platetext", 1).move(0, -.028, 0)]]
    V.add("LampTail", [rbox(.085, .012, .024, .005, 2, "lamp_tail", 2, (0, -.985, .890))])
    tn = []
    for sg in (1, -1):
        b.append(tube([(0, -.94, .87), (sg * .115, -.95, .87)], .006, "plastic", 8, lod=1))
        tn.append(rbox(.055, .022, .020, .008, 2, "lamp_turn", 1, (sg * .135, -.95, .87)))
    V.add("LampTurnR", tn, maxlod=1)
    V.add("Body", b)
    # ---- gidon/çatal grubu
    piv = tuple(head)
    V.nodes["Steering"] = dict(parts=[], pivot=piv, group="ext", parent=None, src=None, isolate=False, maxlod=2)
    st = []
    top = head + ax * .10
    for d in (-.10, .10):
        c = head + ax * d
        st += [rbox(.235, .085, .030, .012, 2, "alu", 1).rot("X", math.degrees(rk) * 1).move(*(c + ftr * off * .7))]
    for sg in (1, -1):       # çatal üst boruları
        p0, p1 = axle + ax * .36 + [sg * .092, 0, 0], axle + ax * .725 + [sg * .092, 0, 0]
        st += [tube([p0, p1], .0265, "shock", 16, lod=2), lathe([(.0001, .014), (.012, .013), (.024, .008), (.026, 0)], "Z", 16, "red", 0).rot("X", math.degrees(rk)).move(*p1)]
    bp = top + ftr * .012
    st += bars(V, tuple(bp), .395, .070, .070, None, tall=.055)
    # ön çamurluk
    wf = lambda u, v: (u, aF + v, R + .425 - 1.05 * (v - .04) ** 2 * (1 if v > .04 else .62) - 2.2 * u * u)
    st += panel(fillet([(-.055, -.26), (.055, -.26), (.082, .0), (.075, .28), (.030, .44), (-.030, .44), (-.075, .28), (-.082, .0)], .03), wf, .005, .003, (), .035, 3, "paint", "plastic", 3)
    # far maskesi
    fc = np.array((0, head[1] + .150, head[2] + .035))
    mf = lambda u, v: (u, fc[1] - 4.2 * u * u - .55 * max(0, v - .02) - .25 * max(0, -v - .03), fc[2] + v)
    M_ = fillet([(-.055, -.125), (.055, -.125), (.105, .02), (.085, .115), (.045, .165), (-.045, .165), (-.085, .115), (-.105, .02)], .03)
    lh = rrect(.125, .075, .018, 4, 0, -.030)
    st += panel(M_, mf, .006, .004, [lh], .03, 3, "paint", "plastic", 3, flip=True)
    ho, he, dr, le = lamp_unit((0, fc[1] - .012, fc[2] - .030), .118, .068)
    st += ho + [facing(text("F", .055, .003, "accent", 1), "+Y").move(0, fc[1] - .045, fc[2] + .10)]
    for l, nm in ((he, "LampHead"), (dr, "LampDay"), (le, "LampLens")):
        V.add(nm, l, pivot=piv, parent="Steering", maxlod=1 if nm == "LampLens" else 3)
    tn = []
    for sg in (1, -1):
        st.append(tube([(sg * .08, fc[1] - .06, fc[2] - .02), (sg * .155, fc[1] - .07, fc[2] - .02)], .006, "plastic", 8, lod=1))
        tn.append(rbox(.055, .022, .020, .008, 2, "lamp_turn", 1, (sg * .172, fc[1] - .07, fc[2] - .02)))
        # aynalar
        a = np.array((sg * .27, bp[1] - .035, bp[2] + .115))
        st.append(tube([a, a + [sg * .02, .01, .09], a + [sg * .075, .0, .155]], .0055, "steel", 8, .03, lod=1))
        st.append(cushion(.115, .070, .026, .024, .003, "plastic", (), 0, (5, 4), lod=1).rot("X", 90).move(*(a + [sg * .095, .004, .175])))
        st.append(facing(panel(rrect(.102, .058, .024, 4), lambda u, v: (u, v, 0), .002, .0006, (), .05, 1, "mirror", None, 0)[0], "-Y").move(*(a + [sg * .095, -.0175, .175])))
    V.add("LampTurnF", tn, pivot=piv, parent="Steering", maxlod=1)
    st += cluster(V, (0, bp[1] + .070, bp[2] + .165), -48)
    V.add("Steering", st, pivot=piv)
    V.empty("Steering_Axis", tuple(head + ax * .1), "Steering")
    # çatal alt ayakları (süspansiyonla kayar)
    lo = []
    for sg in (1, -1):
        p0, p1 = axle + [sg * .092, 0, 0], axle + ax * .42 + [sg * .092, 0, 0]
        lo += [tube([axle + ax * .02 + [sg * .092, 0, 0], p1], .0205, "chrome", 16, lod=2), tube([p0 - ax * .035, p0 + ax * .11], .027, "alu", 14, lod=2),
               loft([[p + [sg * .0, 0, 0] + np.array((.034 * math.cos(t), 0, 0)) + ftr * .030 * math.sin(t) for t in np.linspace(-.6, math.pi + .6, 12)] for p in (p0 + ax * .07, p0 + ax * .36)], "accent", True, 2)]
    lo += [lathe([(.0001, -.125), (.012, -.125), (.012, .125), (.0001, .125)], "X", 12, "steel", 1).move(*axle), rbox(.035, .055, .085, .012, 2, "steel", 1, (-.068, aF - .105, R + .10)),
           tube(spline([(-.075, aF - .10, R + .14), (-.115, aF - .16, R + .30), tuple(head + ax * .05 + [-.10, .06, 0])], 4), .004, "hose", 6, lod=0)]
    V.add("StrutFR", lo, pivot=tuple(axle), parent="Steering", maxlod=2)
    # ---- tekerlekler
    wf_ = tire(R, .088, .262, 46, "moto", "TRAILHAWK") + spoke_rim(.258, .050, .052, 36) + moto_disc(.135, -.062)
    wr_ = tire(R, .128, .222, 42, "moto", "TRAILHAWK") + spoke_rim(.218, .068, .058, 36) + moto_disc(.115, .070)
    n = 48
    pts = np.array([((.088 if i % 2 else .080) * math.cos(2 * math.pi * i / (2 * n)), (.088 if i % 2 else .080) * math.sin(2 * math.pi * i / (2 * n))) for i in range(2 * n)])
    wr_ += panel(pts, lambda u, v: (-.075, u, v), .005, .0005, [circle(.048, 24)] + [circle(.010, 8, .064 * math.cos(a), .064 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 8, endpoint=False)], .05, 1, "steel", "steel", 1, dens=.7)
    V.add("WheelFR", move(wf_, *axle), pivot=tuple(axle), isolate=True)
    V.add("WheelBR", move(wr_, 0, aR, R), pivot=(0, aR, R), isolate=True)
    riders_hands(V, tuple(bp), .395, .070, .070, .055, (.40, .0, 1.12))
    V.eye = (0, -.04, 1.60)
    V.empty("CabView", V.eye); V.empty("Seat", (0, -.22, .955)); V.empty("NoseView", (0, .62, 1.22)); V.empty("EnterL", (-.85, -.1, 0))
    V.empty("FootL", (-.165, -.12, .39)); V.empty("FootR", (.165, -.12, .39)); V.empty("BeamL", (0, fc[1] + .03, fc[2] - .03)); V.empty("ExhaustTip", (.122, -.86, .83)); V.empty("Engine", (0, .22, .62))
    V.col((0, -.02, .64), (.30, 1.30, .52)); V.col((0, -.25, .90), (.22, .80, .10))
