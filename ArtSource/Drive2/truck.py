"""Dört kapılı kamyonet/SUV ailesi: Ranger, Titan, Nomad gövde + şasi + kokpit üreticisi."""
from vb_geo import *
from parts import *

RANGER = dict(
    name="Ranger", hw=.935, sill=.62, belt=1.185, roof=1.885, tumble=.135, axF=1.39, axR=-1.39, R=.436, tw=.285, track=.80, rim=.222,
    arch=.525, archz=.47, fas=1.975, tail=-2.045, cowl=(.80, 1.235), head=(.40, 1.835), bp=-.225, cp=-.945, nose_drop=.045,
    dome=.022, floor=.60, driver=-.395, seat_y=-.12, rear_seat=-.98, dial_max=180, rev_max=7, letters="RANGER", kind="ranger",
    tire="at", blocks=36, flare=.062, plan=.42, plan0=1.55, corner=.035)


TITAN = dict(
    name="Titan", hw=.975, sill=.56, belt=1.145, roof=1.835, tumble=.20, axF=1.46, axR=-1.46, R=.414, tw=.275, track=.835, rim=.268,
    arch=.485, archz=.44, fas=2.215, tail=-2.375, cowl=(.92, 1.195), head=(.36, 1.785), bp=-.255, cp=-1.02, nose_drop=.095,
    dome=.014, floor=.545, driver=-.41, seat_y=-.13, rear_seat=-1.02, dial_max=200, rev_max=7, letters="TITAN", kind="titan",
    tire="ht", blocks=54, flare=.020, plan=.50, plan0=1.62, corner=.05, rake=.30, recline=17, seatm=("leather", "fabric"), deco="wood")
NOMAD = dict(
    name="Nomad", hw=.955, sill=.68, belt=1.225, roof=1.915, tumble=.15, axF=1.64, axR=-1.62, R=.468, tw=.315, track=.835, rim=.222,
    arch=.565, archz=.50, fas=2.265, tail=-2.60, cowl=(1.02, 1.285), head=(.56, 1.865), bp=-.055, cp=-.70, nose_drop=.040,
    dome=.012, floor=.66, driver=-.40, seat_y=.05, rear_seat=-.52, dial_max=180, rev_max=7, letters="NOMAD", kind="nomad",
    tire="mt", blocks=26, flare=.075, plan=.42, plan0=1.80, corner=.035, pickup=True, cabend=-.99, eyeh=1.0)


class Truck:
    def __init__(s, P):
        s.P = P
        s.__dict__.update(P)
        s.ext, s.int = [], []
        s.lift = 0

    # ---------------------------------------------------------------- yüzeyler
    def side(s, y, z):
        w = s.hw
        if z <= s.belt:
            k = (z - (s.belt - .16)) / .55
            x = w - .030 * k * k
            x += .007 * math.exp(-((z - (s.belt - .10)) / .02) ** 2)       # omuz çizgisi
            x -= .010 * math.exp(-((z - (s.sill + .20)) / .07) ** 2)       # kapı altı oyuğu
        else:
            k0 = (s.belt - (s.belt - .16)) / .55
            x = w - .030 * k0 * k0 - (z - s.belt) * s.tumble - .012 * sstep(z, s.belt, s.belt + .03)
        d = max(0, y - s.plan0)
        e = max(0, -y - abs(s.tail) + .55)
        return (x - s.plan * d * d - .16 * e * e, y, z)

    def hood(s, x, y):
        t = (y - s.cowl[0]) / (s.fas - s.cowl[0])
        z = s.cowl[1] - .004 - .028 * (x / .8) ** 2 - s.nose_drop * t * t - .02 * sstep(t, .9, 1.02)
        z += s.dome * (1 - sstep(abs(x), .30 + .06 * (1 - t), .37 + .06 * (1 - t))) * (1 - sstep(t, .80, .95))
        return (x, y, z)

    def roofs(s, x, y):
        m = (s.head[0] + s.rtail) / 2
        L = (s.head[0] - s.rtail) / 2
        return (x, y, s.roof - .030 * (x / .75) ** 2 - .022 * abs((y - m) / L) ** 3)

    def shield(s, x, t):
        a, b = s.cowl, s.head
        w = lerp(s.ww0, s.ww1, t)
        return (x, lerp(a[0], b[0], t) - .055 * (x / w) ** 2 + .012 * math.sin(math.pi * t), lerp(a[1], b[1], t) + .010 * math.sin(math.pi * t))

    def front(s, x, z):
        return (x, s.fas - .080 * (abs(x) / s.hw) ** 2.4 - .05 * max(0, (z - .95) / .3) ** 2 - .03 * max(0, (.95 - z) / .3) ** 2, z)

    def rear(s, x, z):
        y = s.tail + .055 * (abs(x) / s.hw) ** 2.6
        if z > s.belt:
            y += (z - s.belt) * s.rake
        return (x, y, z)

    def bridge(s, A, B, bulge, mat="paint", thick=.03, k=6, lod=3, dens=1.0, out=None):
        """İki uzay eğrisi arasında dışa kabarık, kalınlıklı köprü (direk, omuz, tavan rayı)."""
        rings = []
        for i, (a, b) in enumerate(zip(A, B)):
            a, b = np.array(a, float), np.array(b, float)
            m = (a + b) / 2
            o = np.array(out(m) if callable(out) else out, float)
            o /= np.linalg.norm(o)
            top = [a + (b - a) * t + o * bulge * (1 - abs(2 * t - 1) ** 2.4) for t in np.linspace(0, 1, k + 1)]
            bot = [p - o * thick for p in (b, m + o * bulge * .4, a)]
            rings.append(top + bot)
        return loft(rings, mat, True, lod, dens)

    # ---------------------------------------------------------------- gövde
    def build(s, V):
        P = s.P
        s.ww0, s.ww1 = s.hw - .125, s.hw - .215
        s.rake = P.get("rake", .06)
        s.pickup = P.get("pickup", False)
        s.rtail = P.get("cabend", s.tail + (s.roof - s.belt) * s.rake + .01)
        s.V = V
        s.shell(); s.doors(); s.glass(); s.front_end(); s.rear_end(); s.under(); s.trim(); s.wheels()
        s.cabin(); s.dash(); s.markers()

    def side_panel(s, pts, holes=(), mat="paint", step=.05, thick=.028, r=.0055, lod=3, sgn=1, **kw):
        out = panel(pts, s.side, thick, r, holes, step, 3, mat, "inner", lod, **kw)
        return out if sgn > 0 else mirror(out)

    def shell(s):
        V, b = s.V, []
        a, z0 = s.arch, s.archz
        top = s.belt - .022
        fy = s.fas - .078
        fr = [(s.cowl[0] - .07, s.sill + .0, .01)]
        fr += [p for p in arc(s.axF, z0, a, 164, 16, 22)]
        fr += [(fy, s.sill + .06, .01), (fy, top - .045, .03), (s.cowl[0] - .07, top, .012)]
        b += both(s.side_panel(fillet(fr, .012)))
        # omuz: kaput kenarı ile çamurluk arası
        ys = np.linspace(s.cowl[0] - .075, fy, 14)
        hx = s.ww0 + .005
        tp = lambda y: lerp(top, top - .045, sstep(y, s.cowl[0] - .07, fy))
        A = [np.array(s.hood(hx - .06 * sstep(y, fy - .5, fy) , y)) - [0, 0, .003] for y in ys]
        B = [np.array(s.side(y, tp(y) + .004)) for y in ys]
        s.hood_edge = [(p[0], p[1]) for p in A]
        b += both(s.bridge(A, B, .017, out=(.55, 0, .85)))
        # ön direk
        n = 12
        A = [np.array(s.shield(lerp(s.ww0, s.ww1, t) - .012, t)) for t in np.linspace(-.03, 1.02, n)]
        s.apil = lambda z: lerp(s.cowl[0] - .075, s.head[0] - .06, (z - s.belt) / (s.roof - .075 - s.belt))
        zt = s.roof - .078
        B = [np.array(s.side(s.apil(z), z)) for z in np.linspace(s.belt - .02, zt, n)]
        b += both(s.bridge(A, B, .020, "gloss" if s.kind == "titan" else "paint", .035, out=(.75, .6, .25)))
        # tavan rayı
        end = s.rtail
        ys = np.linspace(s.head[0] - .035, end, 16)
        rx = s.ww1 + .01
        A = [np.array(s.roofs(rx - .012, y)) for y in ys]
        B = [np.array(s.side(y, zt + .006)) for y in ys]
        b += both(s.bridge(A, B, .026, thick=.04, k=8, out=(.6, 0, .8)))
        # tavan
        hole = []
        if s.kind == "titan":
            hole = [rrect(.94, 1.05, .05, 4, 0, -.35)]
        ro = fillet([(-rx + .016, end, .03), (rx - .016, end, .03), (rx - .016, s.head[0] - .01, .03), (-rx + .016, s.head[0] - .01, .03)], .03)
        b += panel(ro, s.roofs, .03, .006, hole, .09, 2, "paint", "inner", 3)
        if hole:
            s.V.add("GlassRoof", panel(rrect(.925, 1.035, .045, 4, 0, -.35), lambda x, y: np.array(s.roofs(x, y)) - [0, 0, .004], .006, .002, (), .15, 1, "glass", None, 3))
        for g in (() if s.kind == "titan" else (-.42, -.14, .14, .42)):   # tavan nervürleri
            pth = [(g, y) for y in np.linspace(end + .16, s.head[0] - .16, 10)]
            b.append(bead(pth, s.roofs, [(-.024, -.002), (.024, -.002), (.014, .007), (-.014, .007)], "paint", lod=1))
        # ön cam üst kirişi
        b.append(s.bridge([s.roofs(x, s.head[0] - .012) for x in np.linspace(-rx + .02, rx - .02, 9)],
                          [s.shield(x, .975) for x in np.linspace(-rx + .02, rx - .02, 9)], .010, out=(0, .7, .7), lod=2))
        # eşik ve iç kapı kasası
        cs = s.cp
        b += both([rbox(.09, s.cowl[0] - cs + .2, .13, .02, 2, "inner", 2, (s.hw - .10, (s.cowl[0] + cs) / 2, s.sill + .035), .5)])
        for y in (s.bp, cs):      # orta direkler
            ring = lambda z, w: [(np.array(s.side(y, z)) + [dx, dy, 0]) for dx, dy in ((-.032, -w), (-.032, w), (-.10, w * .8), (-.10, -w * .8))]
            b += both(loft([ring(z, .055 - .02 * (z - s.sill) / 1.2) for z in np.linspace(s.sill, zt + .02, 9)], "inner", True, 2, .5))
        # ızgara altı karter bölmesi ve motor bölmesi kapatıcı
        b.append(rbox(1.42, 1.02, .36, .04, 2, "inner", 2, (0, 1.36, .92), .25))
        # çamurluk içi davlumbaz (yarım tünel)
        for ya in ((s.axF, s.axR)):
            rings = []
            for x in (.44, s.hw - .045):
                rings.append([(x, ya + (a + .015) * math.cos(t), z0 + (a + .015) * math.sin(t)) for t in np.linspace(math.radians(-8), math.radians(188), 18)])
            k = 18
            F = [(i, i + 1, k + i + 1, k + i) for i in range(k - 1)]
            p = Part(rings[0] + rings[1], F, "inner", 2, .4)
            q = Part(rings[0] + [(.44, ya, z0)], [(i + 1, i, k) for i in range(k - 1)], "inner", 1, .3)
            b += both([p, q])
        V.add("Body", b)
        # kaput
        n = len(s.hood_edge)
        e = [(x - .008, y) for x, y in s.hood_edge if y < fy + .001]
        pts = [(x, y, 0) for x, y in e] + [(e[-1][0] - .10, s.fas - .035, .06)]
        pts = pts + [(-x, y, r) for x, y, r in reversed(pts)]
        h = panel(fillet(pts, .02), s.hood, .035, .008, (), .045, 3, "paint", "inner", 3)
        if s.kind == "ranger":
            for sg in (1, -1):      # kaput havalandırması
                h += panel(fillet([(sg * .16, 1.36), (sg * .27, 1.36), (sg * .25, 1.60), (sg * .16, 1.60)], .02), lambda x, y: np.array(s.hood(x, y)) + [0, 0, .008], .012, .004, (), .04, 2, "plastic", None, 1)
                for i in range(5):
                    h.append(rbox(.085, .012, .008, .003, 1, "inner", 0).rot("X", 25).move(sg * .212, 1.395 + i * .042, s.hood(.2, 1.4 + i * .042)[2] + .010))
                h += [rbox(.030, .085, .012, .005, 2, "rubber", 1).move(sg * (hx - .055), 1.70, s.hood(hx - .055, 1.70)[2] + .007),
                      rbox(.05, .03, .02, .006, 2, "metal", 1).move(sg * (hx - .055), 1.755, s.hood(hx - .055, 1.74)[2] + .006)]
        if s.kind == "nomad":       # hava kepçesi
            r0 = [(-.25, 1.52), (.25, 1.52)]
            rings = []
            for y, hh, w in ((1.10, .004, .20), (1.25, .03, .24), (1.45, .058, .27), (1.56, .062, .28), (1.575, .055, .275)):
                zc = s.hood(0, y)[2]
                rings.append([(w * math.cos(t) * (1 if abs(math.cos(t)) < .8 else 1), y, zc - .01 + (hh + .01) * abs(math.sin(t)) ** .5) for t in np.linspace(0, math.pi, 13)])
            h += [loft(rings, "paint", True, 2), rbox(.47, .02, .036, .012, 2, "inner", 1, (0, 1.572, s.hood(0, 1.57)[2] + .026))]
        for x in (-.32, .32):       # cam suyu memeleri
            h.append(rbox(.03, .02, .010, .004, 1, "plastic", 0).move(x, s.cowl[0] + .13, s.hood(x, s.cowl[0] + .13)[2] + .004))
        V.add("Hood", h, pivot=(0, s.cowl[0] + .02, s.cowl[1] - .03))

    def doors(s):
        V = s.V
        zt = s.roof - .080
        sl = s.sill + .045
        y0 = s.cowl[0] - .082
        fd = [(y0, sl, .035), (y0, s.belt - .02, .02), (s.apil(zt) - .008, zt, .03), (s.bp + .004, zt, .02), (s.bp + .004, sl, .035)]
        zw0, zw1 = s.belt + .022, zt - .05
        fw = [(s.apil(zw0) - .070, zw0, .03), (s.apil(zw1) - .058, zw1, .03), (s.bp + .060, zw1, .025), (s.bp + .060, zw0, .025)]
        ca = math.asin(min(1, (s.arch + .02) / abs(s.axR - s.cp))) if abs(s.axR - s.cp) > s.arch + .02 else None
        rd = [(s.bp - .004, sl, .035), (s.bp - .004, zt, .02), (s.cp + .004, zt, .02)]
        # arka kapı alt kenarı davlumbazı izler
        A = [p for p in arc(s.axR, s.archz, s.arch + .012, 100, 10, 26) if p[0] > s.cp + .004 and p[1] > sl]
        if A:
            rd += [(s.cp + .004, A[0][1] + .01, .01)] + A
            rd += [(A[-1][0] + .01, sl, .01)]
        else:
            rd += [(s.cp + .004, sl, .03)]
        rw = [(s.bp - .056, zw0, .025), (s.bp - .056, zw1, .025), (s.cp + .060, zw1, .03), (s.cp + .060, zw0, .03)]
        s.fw, s.rw = fillet(fw, .03, 5), fillet(rw, .03, 5)
        for nm, pts, w, hinge, hy in (("Door", fd, s.fw, y0 + .012, s.bp + .11), ("DoorB", rd, s.rw, s.bp - .012, s.cp + .13)):
            d = s.side_panel(fillet(pts, .03), [w], thick=.05, r=.0055)
            # cam fitili
            d.append(bead(resample(w, .05), s.side, [(-.004, -.008), (.013, -.004), (.013, .004), (-.004, .0045)], "rubber", True, 1, .6))
            # kapı altı kaplaması
            lo = min(p[0] for p in pts); hi = max(p[0] for p in pts)
            lo2 = lo if nm == "Door" else (A[-1][0] + .02 if A else lo)
            cl = fillet([(lo2 + .012, sl + .012), (hi - .012, sl + .012), (hi - .012, sl + .115), (lo2 + .012 + (.03 if nm == "DoorB" else 0), sl + .115)], .02)
            if s.kind != "titan":
                d += panel(cl, lambda u, v: np.array(s.side(u, v)) + [.013, 0, 0], .02, .007, (), .09, 2, "plastic", None, 2)
            # kol: oyuk + tutamak + kilit
            zc = s.belt - .075
            d += panel(rrect(.20, .062, .028, 5, hy + .0, zc), lambda u, v: np.array(s.side(u, v)) + [.0015, 0, 0], .006, .003, (), .05, 2, "plastic" if s.kind != "titan" else "gloss", None, 1)
            hx = s.side(hy, zc)[0]
            pr = [(-.008, -.014), (.004, -.016), (.010, -.006), (.010, .006), (.004, .016), (-.008, .014)]
            pth = [(hx + .002, hy - .095, zc), (hx + .028, hy - .078, zc), (hx + .034, hy, zc), (hx + .028, hy + .078, zc), (hx + .002, hy + .095, zc)]
            d.append(sweep(spline(pth, 5), [(v, u) for u, v in pr][::-1], "plastic" if s.kind == "ranger" else ("paint" if s.kind == "nomad" else "satin"), up=(1, 0, 0), lod=1))
            d.append(lathe([(.0001, .004), (.009, .004), (.011, 0)], "X", 14, "chrome", 0).move(hx + .010, hy + (.118 if nm == "Door" else 10), zc) if nm == "Door" else None)
            if s.kind == "ranger":   # dış menteşeler
                for z in (sl + .17, s.belt - .10):
                    x = s.side(hinge, z)[0]
                    d += [rbox(.012, .085, .042, .005, 2, "paint", 1, (x + .006, hinge - .05, z)),
                          lathe([(.0001, -.03), (.010, -.03), (.012, -.026), (.012, .026), (.010, .03), (.0001, .03)], "Z", 12, "metal", 0).move(x + .010, hinge + .000, z)]
                    d += [bolt(.006, .004, "metal", "X", 6, 0, (x + .012, hinge - .07 + .032 * k, z)) for k in (0, 1)]
            pv = (s.side(hinge, 1.0)[0] - .02, hinge, 0)
            # cam
            g = panel(offset2(resample(ccw(w), .06), -.006), lambda u, v: np.array(s.side(u, v)) - [.012, 0, 0], .004, .001, (), .12, 1, "glass", None, 3)
            card = s.door_card(nm, pts, w, sl, hinge, hy)
            r, l = nm + "R", nm + "L"
            V.add(r, d, pivot=pv); V.clone(l, r, mir=True)
            V.add("Pane" + r[4:], g, pivot=pv, parent=r); V.clone("Pane" + l[4:], "Pane" + r[4:], mir=True, parent=l)
            V.add("Card" + r[4:], card, pivot=pv, group="int", parent=r, maxlod=1); V.clone("Card" + l[4:], "Card" + r[4:], mir=True, parent=l)
            V.nodes[r]["parts"] = flat([p for p in V.nodes[r]["parts"] if p is not None])

    def door_card(s, nm, pts, w, sl, hinge, hy):
        """İç kapı döşemesi: dolgulu orta alan, kolçak, cam düğmeleri, hoparlör, cep."""
        c = []
        inn = lambda d: (lambda u, v: np.array(s.side(u, v)) - [d(u, v) if callable(d) else d, 0, 0])
        P2 = offset2(resample(ccw(fillet(pts, .03)), .06), .022)
        P2 = np.array([(y, min(z, s.belt + .012)) for y, z in P2])
        keep = [P2[0]]
        for p in P2[1:]:
            if np.linalg.norm(p - keep[-1]) > .004:
                keep.append(p)
        P2 = np.array(keep)
        lo, hi = P2.min(0), P2.max(0)
        prof = lambda u, v: .066 + .022 * math.exp(-((v - (s.belt - .10)) / .09) ** 2) + .03 * sstep(v, sl + .30, sl + .06)if False else .066 + .022 * math.exp(-((v - (s.belt - .10)) / .09) ** 2)
        c += panel(P2, inn(prof), .02, .008, (), .06, 2, "softdash", None, 1, flip=True)
        # pencere çerçevesi iç kaplaması
        c.append(bead(resample(w, .06), inn(.052), [(-.004, .012), (.040, .010), (.040, -.004), (-.004, -.006)], "plastic", True, 1, .6, flip=True))
        cy, wy = (lo[0] + hi[0]) / 2 + (0 if nm == "Door" else .05), hi[0] - lo[0]
        ins = fillet([(cy - wy * .36, s.belt - .20), (cy + wy * .36, s.belt - .20), (cy + wy * .38, s.belt - .055), (cy - wy * .38, s.belt - .055)], .03)
        c += panel(ins, inn(lambda u, v: prof(u, v) + .010), .012, .008, (), .05, 3, s.P.get("trimleather", "leather"), None, 1, flip=True, dish=.004)
        c.append(bead(offset2(resample(ccw(ins), .03), .012), inn(lambda u, v: prof(u, v) + .0145), [(-.001, 0), (.001, 0), (.001, .001), (-.001, .001)], "stitch", True, 0, .4, flip=True))
        x0 = s.side(cy, s.belt - .25)[0]
        # kolçak
        a = cushion(.085, wy * .62, .055, .022, .006, s.P.get("trimleather", "leather"), (), 0, (3, 6), (x0 - .135, cy - .02, s.belt - .235), 1)
        c.append(a)
        c.append(rbox(.05, wy * .56, .05, .015, 2, "softdash", 1, (x0 - .09, cy - .02, s.belt - .262)))
        c.append(rbox(.055, .17, .006, .002, 1, "gloss", 1, (x0 - .135, cy + wy * .22, s.belt - .205)))
        for i in range(2 if nm == "Door" else 1):
            for j in (0, 1):
                c.append(rbox(.017, .030, .008, .003, 1, "plastic", 0, (x0 - .147 + .024 * j, cy + wy * .22 - .04 + i * .055, s.belt - .200)))
        # açma kolu
        hx = x0 - .088
        c.append(rbox(.012, .13, .05, .008, 2, "inner", 1, (hx, cy + wy * .26, s.belt - .13)))
        c.append(rbox(.010, .10, .020, .005, 2, "satin", 1, (hx - .008, cy + wy * .26, s.belt - .128)))
        # hoparlör ızgarası
        sp = (cy + wy * .22, sl + .16)
        x1 = s.side(*sp)[0] - .068
        c.append(lathe([(.082, 0), (.084, .008), (.076, .011), (.074, .006)], "X", 32, "satin", 0).rot("Z", 180).move(x1, *sp))
        c.append(lathe([(.0001, .010), (.05, .008), (.075, .004)], "X", 32, "plastic", 1).rot("Z", 180).move(x1, *sp))
        for i in range(-4, 5):
            hgt = 2 * math.sqrt(.07 ** 2 - (i * .015) ** 2)
            c.append(rbox(.004, .003, hgt, .001, 1, "inner", 0, (x1 - .009, sp[0] + i * .015, sp[1])))
        # harita cebi
        py = cy - wy * .08
        if nm == "Door":
            c += panel(rrect(wy * .46, .13, .03, 4, py - .06, sl + .10), inn(.105), .03, .008, (), .06, 2, "softdash", None, 1, flip=True)
        return c

    def glass(s):
        V = s.V
        o = []
        n = 9
        for t in np.linspace(.012, .985, 2):
            pass
        pts = [(-s.ww0 + .012, .02, .05), (s.ww0 - .012, .02, .05), (s.ww1 - .012, .985, .06), (-s.ww1 + .012, .985, .06)]
        # t ölçeği metre değil: köşe yarıçapı için uzunluğu normalleştir
        L = math.dist(s.cowl, s.head)
        fn = lambda x, v: s.shield(x, v / L)
        pts = fillet([(x, t * L, r) for x, t, r in pts], .05, 5)
        g = panel(pts, fn, .006, .001, (), .14, 1, "glass", None, 3, flip=True)
        V.add("GlassF", g)
        b = [bead(resample(pts, .06), fn, [(-.012, -.010), (.004, -.010), (.016, .002), (.004, .006), (-.012, .003)], "gloss", True, 2, .6, flip=True)]
        # cam altı ızgarası (cowl)
        xs = np.linspace(-s.ww0, s.ww0, 13)
        b.append(s.bridge([np.array(s.hood(x, s.cowl[0] + .035)) - [0, 0, .010] for x in xs], [np.array(s.shield(x, .004)) + [0, .004, -.004] for x in xs], .003, "plastic", out=(0, .2, 1), lod=2))
        for x in np.linspace(-.6, .6, 9):
            b.append(rbox(.09, .006, .004, .001, 1, "inner", 0, (x, s.cowl[0] + .012, s.cowl[1] - .001)))
        V.add("Body", b)
        # silecekler
        nrm = np.array([0, s.head[1] - s.cowl[1], s.cowl[0] - s.head[0]]); nrm /= np.linalg.norm(nrm)
        for nm, x, L2 in (("WiperL", -.10, .52), ("WiperR", .52, .50)):
            p0 = np.array(s.shield(x, -.01)) + nrm * .010
            tip = np.array(s.shield(x - L2 * .93, .10)) + nrm * .020
            mid = p0 + (tip - p0) * .55 + nrm * .012
            w = [lathe([(.0001, .022), (.012, .022), (.015, .014), (.016, 0)], "Z", 14, "plastic", 1).rot("X", -math.degrees(math.atan2(nrm[1], nrm[2]))).move(*p0),
                 sweep([p0 + nrm * .014, mid, tip], [(-.007, -.003), (.007, -.003), (.005, .003), (-.005, .003)], "plastic", up=nrm, lod=1, scale=lambda t: 1.25 - .6 * t)]
            c = tip
            bl = []
            for k in np.linspace(-1, 1, 9):
                xx = c[0] + k * L2 * .5
                q = np.array(s.shield(xx, .10 - .025 * k))
                bl.append(q + nrm * .010)
            w += [sweep(bl, [(-.004, -.002), (.004, -.002), (.003, .005), (-.003, .005)], "plastic", up=nrm, lod=1),
                  sweep([p - nrm * .007 for p in bl], [(-.0015, -.003), (.0015, -.003), (.0015, .006), (-.0015, .006)], "rubber", up=nrm, lod=0),
                  rbox(.05, .014, .010, .003, 1, "plastic", 0, tuple(tip + nrm * .004))]
            V.add(nm, w, pivot=tuple(p0), maxlod=1)
            V.empty(nm + "_Axis", tuple(p0 + nrm * .1), nm)

    # ---------------------------------------------------------------- ön
    def headlamp_round(s, x, z, r):
        """Yuvarlak LED far: gövde, reflektör, mercek, halka gündüz farı."""
        y = s.front(x, z)[1]
        ho = [lathe([(r * 1.13, -.02), (r * 1.13, .010), (r * 1.09, .020), (r * 1.02, .020), (r * .99, .006), (r * .96, -.03), (r * .84, -.07), (.0001, -.085)], "Y", 40, "gloss", 2).move(x, y, z)]
        ho.append(lathe([(.0001, -.055), (r * .40, -.050), (r * .62, -.015), (r * .64, -.012), (r * .60, -.03)], "Y", 32, "reflector", 1).move(x, y, z))
        for i in range(12):
            a = 2 * math.pi * i / 12
            ho.append(rbox(.004, .02, r * .22, .001, 1, "satin", 0, (0, -.026, r * .76)).rot("Y", math.degrees(a)).move(x, y, z))
        head = [lathe([(.0001, -.004), (r * .16, -.007), (r * .30, -.018), (r * .38, -.036)], "Y", 28, "lamp_head", 3, close=False).move(x, y, z)]
        drl = [lathe([(r * .84, -.012), (r * .86, .001), (r * .93, .001), (r * .95, -.012)], "Y", 44, "lamp_head", 2, close=True).move(x, y, z)]
        lens = [lathe([(.0001, .024), (r * .55, .021), (r * .9, .013), (r * 1.0, .005)], "Y", 36, "lens", 1).move(x, y, z)]
        return ho, head, drl, lens

    def headlamp_box(s, x, z, w, h, cells=2, r=.014, depth=.05):
        y = s.front(x, z)[1]
        sg = 1 if x > 0 else -1
        f = lambda d: (lambda u, v: np.array(s.front(u, v)) + [0, d, 0])
        out = rrect(w, h, r, 4, x, z)
        ho = panel(rrect(w + .022, h + .022, r + .008, 4, x, z), f(.007), .05, .005, [out], .05, 2, "gloss", None, 2, flip=True)
        ho.append(rbox(w, .012, h, .004, 1, "gloss", 1, (x, s.front(x, z)[1] - depth, z)))
        head, drl = [], []
        cw = (w - .02) / cells
        for i in range(cells):
            cx = x - w / 2 + .01 + cw * (i + .5)
            yy = s.front(cx, z)[1]
            ho += [lathe([(min(cw, h) * .30, -.036), (min(cw, h) * .43, -.012), (min(cw, h) * .46, -.012), (min(cw, h) * .46, -.04)], "Y", 24, "reflector", 1).move(cx, yy, z)]
            head.append(lathe([(.0001, -.016), (min(cw, h) * .17, -.020), (min(cw, h) * .31, -.036)], "Y", 20, "lamp_head", 3).move(cx, yy, z))
        for zz in ((z - h / 2 + .008), (z + h / 2 - .008)):
            pth = [np.array(s.front(u, zz)) + [0, -.012, 0] for u in np.linspace(x - w / 2 + .012, x + w / 2 - .012, 9)]
            drl.append(sweep(pth, rrect(.012, .007, .002, 1), "lamp_head", lod=2))
        lens = panel(out, f(.001), .003, .001, (), .06, 1, "lens", None, 1, flip=True)
        return ho, head, drl, lens

    def front_end(s):
        V, b = s.V, []
        f = lambda d: (lambda u, v: np.array(s.front(u, v)) + [0, d, 0])
        ztop = s.hood(0, s.fas)[2] - .012
        zb = .80
        ex_ = s.side(s.fas - .078, 1.0)[0] - .012
        holes, ho, head, drl, lens, turn = [], [], [], [], [], []
        O = fillet([(-ex_, zb, .03), (ex_, zb, .03), (ex_, ztop - .055, .05), (ex_ - .10, ztop, .05), (-ex_ + .10, ztop, .05), (-ex_, ztop - .055, .05)], .03)
        zc = (zb + ztop) / 2
        if s.kind == "ranger":
            hx, r = .665, .112
            holes = [circle(r * 1.1, 32, sg * hx, zc) for sg in (1, -1)]
            gr = fillet([(-.50, zc - .115, .03), (.50, zc - .115, .03), (.50, zc + .115, .03), (-.50, zc + .115, .03)], .03)
            holes.append(gr)
            b += panel(O, s.front, .04, .009, holes, .05, 3, "paint", None, 3, flip=True)
            for sg in (1, -1):
                a = s.headlamp_round(sg * hx, zc, r)
                ho += a[0]; head += a[1]; drl += a[2]; lens += a[3]
                # sinyal: farın yanında dikey
                t = rrect(.030, .13, .008, 3, sg * (ex_ - .038), zc)
                turn += panel(t, f(.006), .012, .003, (), .04, 2, "lamp_turn", None, 2, flip=True)
            # ızgara: çerçeve, yatay bar, düşey dilimler
            b += panel(offset2(ccw(gr), -.002), f(-.03), .01, .002, (), .08, 1, "inner", None, 2, flip=True)
            b.append(bead(resample(gr, .05), s.front, [(-.012, -.03), (.010, -.03), (.010, .008), (.003, .012), (-.012, .006)], "gloss", True, 2, flip=True))
            for i in range(13):
                x = -.45 + i * .075
                if abs(x) > .47:
                    continue
                b += panel(rrect(.020, .215, .008, 2, x, zc), f(-.004), .022, .004, (), .06, 2, "plastic", None, 1, flip=True)
            b += panel(rrect(.99, .074, .012, 3, 0, zc), f(.006), .02, .004, (), .06, 2, "gloss", None, 2, flip=True)
            for i, ch in enumerate(s.letters):
                x = (len(s.letters) / 2 - .5 - i) * .135
                b.append(facing(text(ch, .066, .008, "satin", 1), "+Y").move(x, s.front(x, zc)[1] + .009, zc))
        elif s.kind == "titan":
            hx, w, h = .66, .36, .082
            zl = ztop - .125
            for sg in (1, -1):
                holes.append(rrect(w, h, .012, 3, sg * hx, zl))
                a = s.headlamp_box(sg * hx, zl, w - .02, h - .018, 3)
                ho += a[0]; head += a[1]; drl += a[2]; lens += a[3]
                # dikey gündüz farı
                pth = [np.array(s.front(sg * (.80 - .02 * k), zl - .06 - .035 * k)) + [0, .004, 0] for k in np.linspace(0, 4, 9)]
                drl.append(sweep(pth, rrect(.012, .014, .003, 1), "lamp_head", lod=2))
                pth2 = [p + np.array([-sg * .022, .001, 0]) for p in pth]
                turn.append(sweep(pth2, rrect(.010, .012, .003, 1), "lamp_turn", lod=1))
            gr = fillet([(-.33, zb + .035, .03), (.33, zb + .035, .03), (.455, zl - .03, .03), (.455, zl + .055, .03), (-.455, zl + .055, .03), (-.455, zl - .03, .03)], .03)
            holes.append(gr)
            b += panel(O, s.front, .04, .012, holes, .05, 3, "paint", None, 3, flip=True)
            b += panel(offset2(ccw(gr), -.002), f(-.035), .01, .002, (), .08, 1, "inner", None, 2, flip=True)
            b.append(bead(resample(gr, .05), s.front, [(-.016, -.03), (.008, -.03), (.010, .006), (.002, .014), (-.016, .006)], "satin", True, 2, flip=True))
            gp = offset2(resample(ccw(gr), .05), .012)
            for j in range(9):         # elmas desenli ızgara
                z = zb + .055 + j * .038
                xs = [x for x in np.arange(-.42, .43, .07) + (.035 if j % 2 else 0)]
                pts = np.array([(x, z) for x in xs])
                for x in np.array(xs)[inside(pts, gp)]:
                    b.append(sweep([np.array(s.front(x + dx, z + dz)) + [0, -.012, 0] for dx, dz in ((-.034, 0), (0, .018), (.034, 0), (0, -.018))],
                                   rrect(.007, .014, .002, 1), "gloss" if j % 2 else "satin", up=(0, 1, 0), closed=True, lod=1, dens=.5))
            b.append(s.emblem(0, zl + .005, .05))
        else:
            hx, w, h = .67, .27, .15
            for sg in (1, -1):
                holes.append(rrect(w, h, .02, 3, sg * hx, zc + .03))
                a = s.headlamp_box(sg * hx, zc + .03, w - .02, h - .018, 2, .018)
                ho += a[0]; head += a[1]; drl += a[2]; lens += a[3]
                turn += panel(rrect(w - .01, .034, .010, 3, sg * hx, zc - .085), f(.006), .014, .003, (), .05, 2, "lamp_turn", None, 2, flip=True)
            gr = fillet([(-.51, zb + .03, .03), (.51, zb + .03, .03), (.51, ztop - .05, .03), (-.51, ztop - .05, .03)], .03)
            holes.append(gr)
            b += panel(O, s.front, .04, .010, holes, .05, 3, "paint", None, 3, flip=True)
            b += panel(offset2(ccw(gr), -.002), f(-.035), .01, .002, (), .08, 1, "inner", None, 2, flip=True)
            b.append(bead(resample(gr, .05), s.front, [(-.014, -.03), (.010, -.03), (.010, .010), (.002, .016), (-.014, .008)], "plastic", True, 2, flip=True))
            for z in np.linspace(zb + .075, ztop - .095, 4):
                b += panel(rrect(1.0, .034, .010, 3, 0, z), f(.0), .03, .006, (), .07, 2, "plastic", None, 1, flip=True)
            b += panel(rrect(.56, .085, .02, 4, 0, zc + .02), f(.018), .035, .006, (), .06, 2, "gloss", None, 2, flip=True)
            for i, ch in enumerate(s.letters):
                x = (len(s.letters) / 2 - .5 - i) * .095
                b.append(facing(text(ch, .066, .006, "satin", 1), "+Y").move(x, s.front(x, zc)[1] + .021, zc + .02))
        V.add("Body", b + ho)
        V.add("LampHead", head)
        V.add("LampDay", drl)
        V.add("LampLens", lens, maxlod=1)
        V.add("LampTurnF", turn)
        s.bumper_front()

    def emblem(s, x, z, r, d="+Y", y=None):
        """Özgün dağ/ufuk amblemi."""
        y = (s.front(x, z)[1] + .012) if y is None else y
        p = [facing(q, "+Y") for q in panel(fillet([(-r, -r * .55), (r, -r * .55), (r * .62, r * .55), (-r * .62, r * .55)], r * .18, 3), lambda u, v: (u, v, 0), .008, .002, (), .03, 2, "satin", None, 1)]
        p += [facing(q, "+Y").move(0, .0015, 0) for q in panel(np.array([(-r * .62, -r * .36), (-r * .1, r * .36), (r * .08, r * .08), (r * .2, r * .2), (r * .62, -r * .36)]), lambda u, v: (u, v, 0), .004, .0006, (), .03, 1, "gloss", None, 0)]
        q = tag(p)
        if d == "-Y":
            for a in q:
                a.rot("Z", 180)
        o = [a.move(x, y, z) for a in q]
        return o[0] if len(o) == 1 else _merge(o)

    def bumper_front(s):
        V, b, fog, lens = s.V, [], [], []
        W = s.hw - .005
        z0, z1 = (.50, .775) if s.kind != "titan" else (.40, .79)
        yb = lambda x: s.fas + (.17 if s.kind != "titan" else .085) - .17 * (abs(x) / W) ** 2.6
        fn = lambda d=0: (lambda x, z: (x, yb(x) + d - .10 * max(0, (.60 - z) / .15) ** 1.5 * .5 - .03 * max(0, (z - .70) / .08) ** 2, z))
        if s.kind == "titan":
            lowg = fillet([(-.52, .455), (.52, .455), (.44, .575), (-.44, .575)], .02)
            side_h = [fillet([(sg * .60, .47), (sg * .80, .50), (sg * .82, .66), (sg * .68, .62)], .02) for sg in (1, -1)]
            O = fillet([(-W, z0 + .09, .05), (-W + .15, z0, .05), (W - .15, z0, .05), (W, z0 + .09, .05), (W, z1, .02), (-W, z1, .02)], .04)
            b += panel(O, fn(), .10, .014, [lowg] + side_h, .055, 3, "paint", None, 3, flip=True)
            b += panel(offset2(ccw(lowg), -.002), fn(-.04), .01, .002, (), .1, 1, "inner", None, 1, flip=True)
            for z in np.linspace(.475, .555, 4):
                b += panel(rrect(.90 + (.475 - z) * 0, .008, .002, 1, 0, z), fn(-.012), .02, .002, (), .08, 1, "plastic", None, 0, flip=True)
            for h in side_h:
                b += panel(offset2(ccw(h), -.002), fn(-.04), .01, .002, (), .1, 1, "gloss", None, 1, flip=True)
                c = h.mean(0)
                fog.append(lathe([(.0001, 0), (.024, -.003), (.032, -.012)], "Y", 20, "lamp_head", 2).move(c[0], yb(c[0]) - .018, c[1]))
                b.append(lathe([(.034, -.02), (.038, .002), (.042, .002), (.042, -.02)], "Y", 24, "satin", 1).move(c[0], yb(c[0]) - .012, c[1]))
            lip = fillet([(-W + .10, z0 - .005), (W - .10, z0 - .005), (W - .16, z0 + .045), (-W + .16, z0 + .045)], .02)
            b += panel(lip, fn(.012), .10, .008, (), .07, 2, "satin", None, 2, flip=True)
        else:
            win = fillet([(-.30, .575), (.30, .575), (.30, .705), (-.30, .705)], .02)
            fogs = [rrect(.17, .085, .02, 4, sg * .60, .645) for sg in (1, -1)]
            O = fillet([(-W, z0 + .13, .03), (-W + .24, z0, .05), (W - .24, z0, .05), (W, z0 + .13, .03), (W, z1 - .02, .02), (W - .12, z1, .03), (-W + .12, z1, .03), (-W, z1 - .02, .02)], .04)
            b += panel(O, fn(), .15, .012, [win] + fogs, .055, 3, "steel" if s.kind == "ranger" else "plastic", None, 3, flip=True, hole_thick=.05)
            # üst platform ve uç kapaklar
            xs = np.linspace(-W + .02, W - .02, 15)
            b.append(s.bridge([(x, yb(x) - .045, z1 - .004) for x in xs], [(x, s.front(x, .8)[1] - .03, z1 - .004) for x in xs], .006, "steel" if s.kind == "ranger" else "plastic", out=(0, 0, 1), lod=2))
            b.append(rbox(1.5, .05, .22, .01, 1, "inner", 1, (0, s.fas + .0, .65), .3))
            for sg, h in zip((1, -1), fogs):
                b += panel(rrect(.155, .070, .012, 3, sg * .60, .645), fn(-.03), .02, .004, (), .05, 1, "gloss", None, 1, flip=True)
                for k in (-1, 0, 1):
                    fog.append(lathe([(.0001, 0), (.014, -.002), (.019, -.010)], "Y", 16, "lamp_head", 2).move(sg * .60 + k * .046, yb(.60) - .016, .645))
                    b.append(lathe([(.019, -.012), (.022, .001), (.0235, 0), (.0235, -.012)], "Y", 18, "reflector", 0).move(sg * .60 + k * .046, yb(.60) - .014, .645))
                # çeki kancaları
                pth = [(sg * .40, yb(.4) - .03, .555), (sg * .40, yb(.4) + .045, .555), (sg * .40, yb(.4) + .075, .59), (sg * .40, yb(.4) + .045, .625), (sg * .40, yb(.4) - .03, .625)]
                b.append(tube(pth, .013, "red" if s.kind == "ranger" else "accent", 10, .03, lod=1))
                b.append(rbox(.045, .012, .12, .006, 1, "metal", 1, (sg * .40, yb(.4) + .003, .59)))
                b += [bolt(.008, .006, "metal", "Y", 6, 0, (sg * .40 + a, yb(.4) + .008, .59 + c)) for a in (-.013, .013) for c in (-.05, .05)]
            # vinç
            if s.kind == "ranger":
                y = yb(0) - .085
                b += [lathe([(.0001, -.17), (.05, -.17), (.05, -.155), (.036, -.15), (.036, .15), (.05, .155), (.05, .17), (.0001, .17)], "X", 24, "steel", 1).move(0, y, .64),
                      spring(.040, .0055, -.145, .145, 22, 14, "metal", k=5, lod=0).rot("Y", 90).move(0, y, .64),
                      rbox(.10, .11, .115, .015, 2, "plastic", 1, (.235, y, .642)), rbox(.09, .11, .115, .015, 2, "plastic", 1, (-.23, y, .642))]
                b += [rbox(.24, .014, .06, .006, 1, "metal", 1, (0, yb(0) + .002, .625)), rbox(.16, .020, .024, .008, 2, "inner", 1, (0, yb(0) + .003, .625))]
                b += [tube([(.05, yb(0) + .01, .62), (.02, yb(0) + .03, .60), (.0, yb(0) + .032, .585)], .004, "metal", 6, lod=0),
                      tube([(0, yb(0) + .03, .588), (.022, yb(0) + .034, .565), (0, yb(0) + .036, .54), (-.02, yb(0) + .034, .556)], .0075, "red", 8, .015, lod=0)]
            # boğa barı
            Yb = yb(.3) - .02
            pth = [(-.42, Yb - .02, z1 - .02), (-.42, Yb + .03, z1 + .07), (-.36, Yb + .03, z1 + .15), (.36, Yb + .03, z1 + .15), (.42, Yb + .03, z1 + .07), (.42, Yb - .02, z1 - .02)]
            b.append(tube(pth, .023, "steel", 14, .10, 6, lod=2))
            if s.kind == "nomad":
                b += [tube([(-.42, Yb + .03, z1 + .07), (.42, Yb + .03, z1 + .07)], .016, "steel", 12, lod=1)]
            for sg in (1, -1):
                b.append(rbox(.05, .09, .012, .004, 1, "steel", 0, (sg * .42, Yb - .02, z1 + .003)))
        # kızak levhası
        k0 = [(x, y) for x, y in ((-.42, s.fas + .10), (.42, s.fas + .10), (.34, 1.42), (-.34, 1.42))]
        sk = lambda x, y: (x, y, .355 + .15 * sstep(y, 1.55, s.fas + .12) + 0 * x)
        b += panel(fillet(k0, .03), sk, .006, .002, [rrect(.18, .03, .012, 2, x, y) for x in (-.13, .13) for y in (1.55, 1.70)], .07, 1, "skidplate", None, 1, flip=True)
        # plaka
        yp = yb(0) + (.012 if s.kind != "ranger" else .012)
        zp = {"ranger": .738, "nomad": .64, "titan": .665}[s.kind]
        V.add("BumperF", b)
        V.add("LampFog", fog, maxlod=2)
        s.plate("PlateF", (0, yp - (.0 if s.kind != "ranger" else .006), zp), "+Y")

    def plate(s, nm, c, d):
        txt = {"ranger": "06 RNG 145", "titan": "34 TTN 165", "nomad": "42 NMD 155"}[s.kind]
        p = [facing(q, d) for q in panel(rrect(.44, .098, .010, 3), lambda u, v: (u, v, 0), .004, .001, (), .1, 1, "plate", None, 1)]
        p.append(facing(text(txt, .066, .002, "platetext", 1, spacing=.94), d).move(0, .0008 if d == "+Y" else -.0008, 0))
        p.append(facing(rbox(.03, .092, .001, .0004, 1, "blue", 0, (-.198, 0, .0006)), d))
        p += [facing(bolt(.005, .003, "metal", "Z", 6, 0, (x, .040, 0)), d) for x in (-.13, .13)]
        s.V.add("Body" if nm == "PlateF" and False else nm, [q.move(*c) for q in p], maxlod=1)

    # ---------------------------------------------------------------- arka
    def tail_lamp(s, x, z, w, h, style):
        f = lambda d: (lambda u, v: np.array(s.rear(u, v)) - [0, d, 0])
        ho = panel(rrect(w, h, .014, 3, x, z), f(.012), .03, .005, [rrect(w - .018, h - .018, .009, 3, x, z)], .05, 2, "gloss", None, 2)
        ho.append(rbox(w - .012, .006, h - .012, .002, 1, "inner", 1, (x, s.rear(x, z)[1] + .008, z)))
        tail, rev, turn = [], [], []
        q = lambda cx, cz, ww, hh, m, d=.004: panel(rrect(ww, hh, .005, 2, cx, cz), f(d), .010, .003, (), .04, 2, m, None, 2)
        if style == "ranger":
            tail += panel(rrect(w - .03, h * .42, .012, 3, x, z + h * .245), f(.006), .012, .003, [rrect(w - .062, h * .42 - .032, .008, 3, x, z + h * .245)], .04, 2, "lamp_tail", None, 2)
            tail += q(x, z + h * .245, w - .075, h * .42 - .045, "lamp_tail", .002)
            turn += q(x, z - h * .09, w - .03, h * .17, "lamp_turn")
            rev += q(x, z - h * .32, w - .03, h * .20, "lamp_rev")
        elif style == "titan":
            for k in range(5):
                tail += q(x, z + h * .40 - k * h * .115, w - .03, h * .075, "lamp_tail")
            turn += q(x, z - h * .20, w - .03, h * .10, "lamp_turn")
            rev += q(x, z - h * .37, w - .03, h * .14, "lamp_rev")
        else:
            for k in (0, 1):
                tail += q(x, z + h * (.33 - .27 * k), w - .03, h * .22, "lamp_tail")
            turn += q(x, z - h * .19, w - .03, h * .16, "lamp_turn")
            rev += q(x, z - h * .37, w - .03, h * .16, "lamp_rev")
        lens = panel(rrect(w - .016, h - .016, .009, 3, x, z), f(.013), .003, .001, (), .06, 1, "lens", None, 1)
        return ho, tail, rev, turn, lens

    def rear_end(s):
        V, b = s.V, []
        z0, zt = .74, s.roof - .080
        a = s.arch
        ex_ = s.side(s.tail + .055, 1.0)[0]
        sills = s.sill + .03
        end = s.tail + .052
        if s.pickup:
            s.bed(); return
        # arka çamurluk/yan panel
        q = [(s.cp - .004, zt, .02)]
        A = [p for p in arc(s.axR, s.archz, a, 164, 16, 24)]
        lead = [p for p in A if p[0] < s.cp - .004]
        lead_in = [p for p in A if p[0] >= s.cp - .004]
        zc = lead[0][1] if lead else 1
        q += [(s.cp - .004, zc + .008, .008)] + lead
        # arc 164->16: soldan (arka) sağa? açıları y ekseninde: 16° = ileri taraf
        q = [(s.cp - .004, zt, .02), (end + (zt - s.belt) * s.rake, zt, .03), (end, s.belt, .02), (end, sills, .02)]
        back = sorted([p for p in A], key=lambda p: p[0])
        back = [p for p in back if p[0] < s.cp - .012]
        q += [(back[0][0] - .004, sills, .01)] + back + [(s.cp - .004, back[-1][1] + .006, .008)]
        zw0, zw1 = s.belt + .022, zt - .05
        ya, yb = s.cp - .065, end + .085
        w = fillet([(ya, zw0, .03), (yb, zw0, .04), (yb + (zw1 - zw0) * s.rake + (.0 if s.kind == "ranger" else .10), zw1, .04), (ya, zw1, .03)], .03, 5)
        b += both(s.side_panel(fillet(q, .012), [w]))
        gw = panel(offset2(resample(ccw(w), .06), -.006), lambda u, v: np.array(s.side(u, v)) - [.010, 0, 0], .004, .001, (), .12, 1, "glass", None, 3)
        b += both([bead(resample(w, .05), s.side, [(-.004, -.008), (.013, -.004), (.013, .004), (-.004, .0045)], "rubber", True, 1, .6)])
        V.add("GlassS", both(gw))
        # arka yüz çerçevesi + bagaj kapağı
        xo = ex_ - .014
        xi = lambda z: s.side(end, z)[0] - .014
        zf = zt + .012
        gate = fillet([(-xo + .165, z0 + .01, .03), (xo - .165, z0 + .01, .03), (xo - .165, s.belt - .0, .02), (xi(zf) - .055, zf - .035, .05), (-xi(zf) + .055, zf - .035, .05), (-xo + .165, s.belt, .02)], .03)
        if s.kind == "titan":
            gate = fillet([(-xo + .04, z0 + .01, .03), (xo - .04, z0 + .01, .03), (xo - .04, .90, .02), (xo - .16, .92, .03), (xo - .165, s.belt - .02, .03), (xi(zf) - .055, zf - .035, .05),
                           (-xi(zf) + .055, zf - .035, .05), (-xo + .165, s.belt - .02, .03), (-xo + .16, .92, .03), (-xo + .04, .90, .02)], .03)
        fr = fillet([(-xo, z0 - .02, .03), (xo, z0 - .02, .03), (xo, s.belt, .02), (xi(zf), zf, .05), (-xi(zf), zf, .05), (-xo, s.belt, .02)], .03)
        lamps = {"ranger": (.115, .30, .955), "titan": (.13, .37, .945)}[s.kind]
        lw, lh, lz = lamps
        lx = xo - .075
        b += panel(fr, s.rear, .03, .008, [offset2(ccw(gate), -.006)] + [rrect(lw - .004, lh - .004, .012, 3, sg * lx, lz) for sg in (1, -1)], .07, 2, "paint", "inner", 3)
        # arka üst köşe: tavan ile birleşim (spoyler)
        xs = np.linspace(-xi(zf) + .02, xi(zf) - .02, 11)
        b.append(s.bridge([s.roofs(x * .94, s.rtail) for x in xs], [s.rear(x, zf - .004) for x in xs], .012, out=(0, -.5, .9), lod=2))
        ho, tail, rev, turn, lens = [], [], [], [], []
        for sg in (1, -1):
            r = s.tail_lamp(sg * lx, lz, lw, lh, s.kind)
            for l, p in zip((ho, tail, rev, turn, lens), r):
                l += p
        V.add("Body", b + ho)
        zg0, zg1 = s.belt + .035, zf - .085
        gw = fillet([(-xo + .235, zg0, .04), (xo - .235, zg0, .04), (xi(zg1) - .115, zg1, .05), (-xi(zg1) + .115, zg1, .05)], .04)
        g = panel(gate, s.rear, .045, .007, [gw], .055, 3, "paint", None, 3)
        g.append(bead(resample(gw, .05), s.rear, [(-.004, -.008), (.014, -.004), (.014, .004), (-.004, .005)], "gloss", True, 1, .6))
        g += panel(offset2(resample(ccw(gate), .07), .02), lambda x, z: np.array(s.rear(x, z)) + [0, .05, 0], .004, .001, [offset2(ccw(gw), -.012)], .1, 1, "softdash", None, 1, flip=True)
        yy = lambda x, z: s.rear(x, z)[1]
        if s.kind == "ranger":
            # stepne taşıyıcısı
            c = (.06, yy(0, .98) - .17, 1.02)
            g += [rbox(.26, .10, .26, .02, 2, "steel", 1, (c[0], yy(0, 1) - .045, c[2])), rbox(.62, .025, .06, .01, 2, "steel", 1, (-.20, yy(.2, 1) - .02, .93)), rbox(.62, .025, .06, .01, 2, "steel", 1, (-.20, yy(.2, 1) - .02, 1.10))]
            s.spare = c
            g += [rbox(.04, .03, .09, .008, 2, "metal", 1, (-xo + .20, yy(.6, .9) - .012, z)) for z in (.84, 1.13)]
            hx = xo - .235
            g += [rbox(.10, .014, .045, .008, 2, "plastic", 1, (hx, yy(hx, 1.1) - .006, 1.12)), rbox(.085, .016, .018, .006, 2, "satin", 0, (hx, yy(hx, 1.1) - .018, 1.125))]
            g.append(facing(text("4X4", .055, .006, "satin", 1), "-Y").move(hx - .01, yy(hx, .86) - .004, .835))
        else:
            g += panel(rrect(1.0, .035, .010, 3, 0, 1.05), lambda x, z: np.array(s.rear(x, z)) - [0, .012, 0], .02, .005, (), .08, 2, "satin", None, 2)
            for i, ch in enumerate("TITAN"):
                x = (i - 2) * .11
                g.append(facing(text(ch, .055, .005, "satin", 1), "-Y").move(x, yy(x, 1.12) - .004, 1.122))
            g += panel(rrect(.54, .135, .02, 3, 0, .93), lambda x, z: np.array(s.rear(x, z)) - [0, .002, 0], .006, .003, (), .08, 2, "plastic", None, 1)
            sp = [(-xi(zf) + .08, zf + .0), (xi(zf) - .08, zf)]
            xs = np.linspace(-xi(zf) + .06, xi(zf) - .06, 11)
            b2 = s.bridge([np.array(s.roofs(x * .95, s.rtail)) + [0, .02, .004] for x in xs], [np.array(s.roofs(x * .95, s.rtail)) + [0, -.13, -.022] for x in xs], .010, thick=.022, out=(0, -.1, 1), lod=2)
            V.add("Body", [b2])
            s.V.add("LampStopH", [rbox(.32, .010, .014, .003, 1, "lamp_tail", 2, (0, s.roofs(0, s.rtail)[1] - .128, s.roofs(0, s.rtail)[2] - .036))])
        pg = (0, s.tail, 0)
        V.add("Tailgate", g, pivot=(-xo + .165 if s.kind == "ranger" else 0, s.tail if s.kind == "ranger" else s.rtail, 0 if s.kind == "ranger" else zf - .03))
        V.add("GlassR", panel(offset2(resample(ccw(gw), .06), -.006), lambda x, z: np.array(s.rear(x, z)) + [0, .008, 0], .004, .001, (), .12, 1, "glass", None, 3), pivot=V.nodes["Tailgate"]["pivot"], parent="Tailgate")
        V.add("LampTail", tail); V.add("LampRev", rev); V.add("LampTurnR", turn); V.add("LampLensR", lens, maxlod=1)
        # arka silecek
        p0 = np.array(s.rear(-.02, zg0 - .022)) - [0, .008, 0]
        w = [lathe([(.0001, .02), (.014, .02), (.016, 0)], "Y", 14, "plastic", 1).rot("X", 180).move(*p0),
             tube([p0 - [0, .015, 0], np.array(s.rear(.20, zg0 + .02)) - [0, .02, 0], np.array(s.rear(.36, zg0 + .035)) - [0, .014, 0]], .006, "plastic", 8, .05, lod=1),
             sweep([np.array(s.rear(x, zg0 + .034 + .004 * (x - .2))) - [0, .006, 0] for x in np.linspace(.08, .46, 7)], rrect(.010, .012, .003, 1), "rubber", up=(0, -1, 0), lod=1)]
        V.add("WiperB", w, pivot=tuple(p0), parent="Tailgate", maxlod=1)
        V.empty("WiperB_Axis", tuple(p0 - [0, .1, 0]), "WiperB")
        s.rear_bumper(xo)
        s.plate("PlateR", (0, yy(0, .93) - .012, .925) if s.kind == "titan" else (-.0, s.tail - .165, .70), "-Y")

    def rear_bumper(s, xo):
        b = []
        W = s.hw - .01
        yb = lambda x: s.tail - .13 + .14 * (abs(x) / W) ** 2.8
        z0, z1 = .50, .735
        fn = lambda d=0: (lambda x, z: (x, yb(x) - d + .05 * max(0, (.60 - z) / .15) ** 1.5 + .02 * max(0, (z - .69) / .05) ** 2, z))
        m = {"ranger": "steel", "titan": "paint", "nomad": "chrome" if False else "plastic"}[s.kind]
        O = fillet([(-W, z0 + .10, .03), (-W + .2, z0, .05), (W - .2, z0, .05), (W, z0 + .10, .03), (W, z1, .02), (-W, z1, .02)], .04)
        holes = [rrect(.12, .045, .012, 3, sg * .66, .64) for sg in (1, -1)]
        b += panel(O, fn(), .13, .012, holes, .06, 3, m, None, 3, hole_thick=.03)
        xs = np.linspace(-W + .02, W - .02, 13)
        b.append(s.bridge([(x, s.rear(x, .75)[1] + .03, z1 - .003) for x in xs], [(x, yb(x) + .03, z1 - .003) for x in xs], .004, "plastic", out=(0, 0, 1), lod=2))
        for x in np.linspace(-.6, .6, 13):
            b.append(rbox(.07, .05, .004, .0015, 1, "rubber", 0, (x, s.tail - .04, z1 + .004)))
        rf = []
        for sg, h in zip((1, -1), holes):
            rf += panel(offset2(ccw(h), .001), fn(-.006), .008, .002, (), .05, 1, "lamp_tail", None, 1)
        # çeki demiri
        b += [rbox(.07, .20, .07, .006, 1, "steel", 1, (0, s.tail - .07, .47)), rbox(.055, .14, .02, .005, 1, "metal", 1, (0, s.tail - .21, .47)),
              lathe([(.0001, .075), (.014, .072), (.025, .05), (.022, .032), (.012, .022), (.012, 0)], "Z", 18, "chrome", 1).move(0, s.tail - .245, .48)]
        if s.kind == "titan":      # difüzör ve çift egzoz
            b += panel(fillet([(-.62, z0 - .01), (.62, z0 - .01), (.56, .60), (-.56, .60)], .03), fn(.008), .02, .006, (), .07, 2, "plastic", None, 2)
            for sg in (1, -1):
                b += panel(rrect(.17, .072, .03, 5, sg * .48, .545), fn(.03), .08, .006, [rrect(.145, .048, .022, 5, sg * .48, .545)], .04, 2, "chrome", None, 1)
                b.append(rbox(.14, .004, .045, .002, 1, "inner", 1, (sg * .48, yb(.48) + .05, .545)))
        else:
            sg = 1
            b += [tube([(.52, s.tail + .55, .50), (.56, s.tail + .20, .50), (.60, s.tail - .06, .485), (.60, s.tail - .115, .475)], .032, "exhaust", 16, .08, lod=2),
                  lathe([(.024, .0), (.032, .0), (.036, .012), (.036, .09), (.028, .09), (.026, .02)], "Y", 24, "chrome", 1).move(.60, s.tail - .19, .472)]
            for sg in (1, -1):
                b.append(tube([(sg * .34, s.tail - .10, .52), (sg * .34, s.tail - .185, .52), (sg * .34, s.tail - .185, .60), (sg * .34, s.tail - .10, .60)], .012, "red" if s.kind == "ranger" else "accent", 10, .035, lod=1))
        s.V.add("BumperR", b)
        s.V.add("LampTail", rf)

    # ---------------------------------------------------------------- kamyonet kasası
    def bed(s):
        V, b = s.V, []
        cab = s.rtail
        zt = s.roof - .080
        a = s.arch
        end = s.tail + .05
        # kabin arka köşesi: C direği + arka duvar
        q = fillet([(s.cp - .004, zt, .02), (s.cp - .004, s.sill + .03, .01), (cab, s.sill + .03, .01), (cab, zt, .05)], .012)
        b += both(s.side_panel(q))
        wall = lambda x, z: (x, cab - .004 + .05 * (abs(x) / s.hw) ** 4 + (z - 1.2) * .04, z)
        xi = lambda z: s.side(cab, z)[0] - .012
        W = fillet([(-xi(.8), .66, .02), (xi(.8), .66, .02), (xi(s.belt), s.belt, .02), (xi(zt), zt + .012, .06), (-xi(zt), zt + .012, .06), (-xi(s.belt), s.belt, .02)], .03)
        gw = fillet([(-.62, s.belt + .045), (.62, s.belt + .045), (.57, zt - .06), (-.57, zt - .06)], .05)
        b += panel(W, wall, .035, .012, [gw], .07, 3, "paint", "inner", 3)
        b.append(bead(resample(gw, .05), wall, [(-.004, -.008), (.014, -.004), (.014, .004), (-.004, .005)], "rubber", True, 1, .6))
        V.add("GlassR", panel(offset2(resample(ccw(gw), .06), -.006), lambda x, z: np.array(wall(x, z)) + [0, .008, 0], .004, .001, (), .12, 1, "glass", None, 3))
        xs = np.linspace(-xi(zt) + .02, xi(zt) - .02, 11)
        b.append(s.bridge([s.roofs(x * .94, cab) for x in xs], [wall(x, zt + .008) for x in xs], .010, out=(0, -.5, .9), lod=2))
        V.add("LampStopH", [rbox(.30, .010, .018, .004, 1, "lamp_tail", 2, (0, cab - .035, zt + .025))])
        # kasa yan panelleri
        y0 = cab - .022
        top = s.belt + .015
        s.bedtop = top
        A = sorted(arc(s.axR, s.archz, a, 164, 16, 24), key=lambda p: p[0])
        q = [(y0, top, .015), (end, top - .0, .03), (end, s.sill + .06, .02), (A[0][0] - .004, s.sill + .03, .01)] + A + [(A[-1][0] + .004, s.sill + .03, .01), (y0, s.sill + .03, .015)]
        b += both(s.side_panel(fillet(q, .012)))
        # içi
        wi, fz = .745, .765
        ys = (y0 - .02, end + .0)
        inner = []
        for sg in (1, -1):
            inner.append(rbox(.03, ys[0] - ys[1], top - fz, .008, 2, "liner", 2, (sg * (wi + .015), (ys[0] + ys[1]) / 2, (top + fz) / 2)))
            # küpeşte
            rail = [(np.array(s.side(y, top)) + [-.10, 0, .012]) * [sg, 1, 1] for y in np.linspace(ys[0], ys[1] + .01, 9)]
            inner.append(sweep(rail, fillet([(-.10, -.014), (.105, -.014), (.105, .008), (.085, .016), (-.085, .016), (-.10, .008)], .006, 2), "plastic", lod=2))
            # tekerlek yuvası
            wh = [(s.axR + (a + .03) * math.cos(t), max(fz, s.archz + (a + .03) * math.sin(t))) for t in np.linspace(math.radians(20), math.radians(160), 16)]
            rings = [[(sg * x, y, z) for y, z in wh] + [(sg * x, wh[-1][0], fz - .02), (sg * x, wh[0][0], fz - .02)] for x in (.53, .56, wi + .01)]
            r0 = [(sg * .53, s.axR + (y - s.axR) * .97, fz + (z - fz) * .93) for _, y, z in rings[0]]
            inner.append(loft([r0] + rings[1:], "liner", True, 2))
            for y in np.linspace(ys[0] - .18, ys[1] + .16, 4):    # bağlama halkaları
                inner += [rbox(.008, .06, .035, .003, 1, "steel", 0, (sg * (wi - .003), y, top - .07)),
                          tube([(sg * (wi - .008), y - .018, top - .075), (sg * (wi - .035), y - .018, top - .10), (sg * (wi - .035), y + .018, top - .10), (sg * (wi - .008), y + .018, top - .075)], .0045, "metal", 8, .012, lod=0)]
        inner.append(rbox(wi * 2 + .02, ys[0] - ys[1], .03, .005, 1, "liner", 2, (0, (ys[0] + ys[1]) / 2, fz - .015)))
        for i in range(13):
            x = -.48 + i * .08
            inner.append(rbox(.036, ys[0] - ys[1] - .06, .012, .004, 1, "liner", 1, (x, (ys[0] + ys[1]) / 2, fz + .004)))
        inner.append(rbox(wi * 2 + .02, .03, top - fz + .02, .006, 1, "liner", 2, (0, ys[0] + .005, (top + fz) / 2)))
        for i in range(8):
            inner.append(rbox(.05, .01, top - fz - .08, .004, 1, "liner", 0, (-.63 + i * .18, ys[0] - .014, (top + fz) / 2)))
        # spor bar + çalışma lambaları
        yb = ys[0] - .20
        for dy, zz in ((0, .30), (-.0, .30)):
            pass
        bar = [(-.80, yb - .42, top + .02), (-.76, yb - .04, top + .36), (-.66, yb, top + .50), (.66, yb, top + .50), (.76, yb - .04, top + .36), (.80, yb - .42, top + .02)]
        b.append(tube(bar, .030, "steel", 16, .12, 6, lod=2))
        for sg in (1, -1):
            b += [tube([(sg * .80, yb + .10, top + .02), (sg * .735, yb - .01, top + .40)], .024, "steel", 12, lod=2),
                  rbox(.10, .12, .012, .004, 1, "steel", 1, (sg * .80, yb - .43, top + .022)), rbox(.10, .10, .012, .004, 1, "steel", 1, (sg * .80, yb + .11, top + .022))]
            b.append(sweep([(sg * .765, yb - .06, top + .33), (sg * .78, yb - .20, top + .22), (sg * .795, yb - .36, top + .07)], [(-.004, -.05), (.004, -.05), (.004, .05), (-.004, .05)], "steel", lod=1, up=(0, 0, 1)))
        b.append(tube([(-.70, yb - .01, top + .30), (.70, yb - .01, top + .30)], .018, "steel", 12, lod=1))
        fog = []
        for x in (-.42, -.14, .14, .42):
            b += [lathe([(.0001, -.055), (.045, -.05), (.066, -.02), (.070, .01), (.066, .016), (.060, .010)], "Y", 24, "plastic", 1).move(x, yb + .02, top + .60), rbox(.02, .03, .06, .004, 1, "steel", 0, (x, yb, top + .545))]
            fog.append(lathe([(.0001, .010), (.04, .006), (.058, -.002)], "Y", 24, "lamp_head", 1).move(x, yb + .02, top + .60))
        V.add("LampFog", fog)
        # yük: alet sandığı, yedek teker, bidon (mücadele/arazi donanımı)
        ty = ys[0] - .16
        inner += [rbox(1.02, .27, .30, .02, 3, "skidplate", 2, (0, ty, fz + .16)), rbox(1.04, .29, .05, .015, 2, "skidplate", 2, (0, ty, fz + .325))]
        inner += [rbox(.07, .012, .05, .005, 1, "chrome", 0, (x, ty - .145, fz + .28)) for x in (-.32, .32)]
        for i in range(5):
            inner.append(rbox(.16, .22, .003, .001, 1, "metal", 0, (-.4 + i * .2, ty, fz + .352)))
        V.add("Bed", inner)
        # kapak
        xo = s.side(end, 1.0)[0] - .012
        gate = fillet([(-xo + .145, .735, .02), (xo - .145, .735, .02), (xo - .145, top + .006, .025), (-xo + .145, top + .006, .025)], .02)
        fr = fillet([(-xo, .70, .03), (xo, .70, .03), (xo, top + .006, .03), (-xo, top + .006, .03)], .03)
        lw, lh, lz = .125, .32, .965
        lx = xo - .068
        # yan stoplar için arka köşe panelleri
        bb = []
        for sg in (1, -1):
            c = fillet([(sg * (xo - .138), .70, .01), (sg * xo, .70, .02), (sg * xo, top + .006, .03), (sg * (xo - .138), top + .006, .01)], .02)
            bb += panel(c, s.rear, .06, .008, [rrect(lw - .02, lh - .004, .012, 3, sg * lx, lz)], .05, 2, "paint", "inner", 3)
        ho, tail, rev, turn, lens = [], [], [], [], []
        for sg in (1, -1):
            r = s.tail_lamp(sg * lx, lz, lw - .012, lh, "nomad")
            for l, p in zip((ho, tail, rev, turn, lens), r):
                l += p
        V.add("Body", b + bb + ho)
        emb = fillet([(-.52, .82, .03), (.52, .82, .03), (.52, 1.06, .03), (-.52, 1.06, .03)], .03)
        gs = lambda x, z: np.array(s.rear(x, z)) + [0, .012 * float(sstep(min(.54 - abs(x), z - .80, 1.08 - z), 0, .03)), 0]
        g = panel(gate, gs, .05, .008, (), .035, 3, "paint", "liner", 3)
        for i, ch in enumerate("NOMAD"):
            x = (i - 2) * .185
            g.append(facing(text(ch, .125, .010, "paint2", 1), "-Y").move(x, s.rear(x, .94)[1] + .008, .94))
        g += panel(rrect(.24, .06, .02, 4, 0, top - .06), lambda x, z: np.array(s.rear(x, z)) - [0, .003, 0], .01, .003, (), .05, 2, "plastic", None, 1)
        g.append(rbox(.17, .014, .022, .006, 2, "inner", 0, (0, s.tail - .004, top - .067)))
        V.add("Tailgate", g, pivot=(0, s.tail + .03, .745))
        V.add("LampTail", tail); V.add("LampRev", rev); V.add("LampTurnR", turn); V.add("LampLensR", lens, maxlod=1)
        s.rear_bumper(xo)
        s.plate("PlateR", (0, s.tail - .142, .635), "-Y")

    # ---------------------------------------------------------------- alt takım
    def under(s):
        V, u = s.V, []
        L0, L1 = s.fas + .05, s.tail - .02
        for sg in (1, -1):      # şasi kirişleri
            pth = [(sg * .40, L0, .56), (sg * .40, s.axF + .25, .60), (sg * .42, s.axF - .55, .50), (sg * .43, s.axR + .60, .50), (sg * .42, s.axR + .15, .62), (sg * .42, L1, .56)]
            u.append(sweep(bend_path(pth, .25, 5), rrect(.075, .125, .010, 2), "steel", lod=2, dens=.4))
        for y in np.linspace(L1 + .15, L0 - .12, 6):
            u.append(rbox(.80, .07, .07, .01, 1, "steel", 1, (0, y, .54), .3))
        # güç aktarma: şanzıman, transfer kutusu, şaft
        u += [rbox(.34, .66, .28, .06, 3, "alu", 1, (0, .62, .50), .4, (.8, .9)), rbox(.40, .30, .26, .05, 3, "alu", 1, (.05, .12, .47), .4),
              tube([(.0, -.05, .47), (.0, s.axR + .18, .47)], .036, "steel", 14, lod=1, dens=.4), tube([(.18, .25, .44), (.18, s.axF - .16, .46)], .028, "steel", 12, lod=1, dens=.4)]
        u += [rbox(.42, .78, .22, .06, 3, "inner", 1, (-.55 if False else .18, -.62, .52), .3),
              tube([(-.25, .80, .48), (-.27, .30, .43), (-.27, -.25, .43)], .030, "exhaust", 12, .1, lod=1, dens=.5),
              loft([[(x * k - .27, y, z * k + .43) for x, z in circle(.1, 20, ry=.07)] for y, k in ((-.25, .45), (-.30, .95), (-.33, 1), (-.75, 1), (-.78, .95), (-.83, .45))], "exhaust", True, 1, .5),
              tube([(-.27, -.8, .43), (-.27, s.axR + .30, .48), (.0, s.axR + .24, .60) if False else (-.27, s.axR + .1, .66), (-.27, s.axR - .25, .60), (.30, s.tail + .45, .52), (.52, s.tail + .50, .50)], .028, "exhaust", 12, .1, lod=1, dens=.5)]
        V.add("Chassis", u, maxlod=2)
        # akslar: canlı aks + diferansiyel kovanı, amortisörler (süspansiyonla hareket eden parçalar)
        for nm, ya, off in (("AxleF", s.axF, .18), ("AxleR", s.axR, 0)):
            z = s.R
            a = [tube([(-s.track + .14, ya, z), (s.track - .14, ya, z)], .042, "steel", 16, lod=2, dens=.5),
                 lathe([(.0001, -.15), (.05, -.15), (.10, -.10), (.125, -.03), (.125, .03), (.10, .08), (.055, .11), (.045, .17), (.0001, .17)], "Y", 24, "steel", 2, dens=.5).move(off, ya, z)]
            for i in range(10):
                t = 2 * math.pi * i / 10
                a.append(bolt(.008, .01, "metal", "Y", 6, 0, (off + .112 * math.cos(t), ya + (.03 if ya > 0 else -.05), z + .112 * math.sin(t))))
            for sg in (1, -1):
                a += [lathe([(.0001, -.05), (.07, -.05), (.075, .03), (.05, .05), (.0001, .05)], "X", 20, "steel", 1).move(sg * (s.track - .14), ya, z),
                      rbox(.07, .10, .05, .01, 1, "steel", 1, (sg * .52, ya, z + .055), .4),
                      sweep([(sg * .47, ya, z - .02), (sg * .43, ya - .75 if ya > 0 else ya + .75, .50)], rrect(.05, .07, .012, 2), "steel", lod=1, dens=.4)]
                a.append(rbox(.014, .10, .20, .006, 1, "steel", 1, (sg * (s.track - .17), ya - .10 * np.sign(ya), z), .5))
            V.add(nm, a, pivot=(0, ya, z), maxlod=2)
            # gergi çubuğu (rot) – ön
        for nm, sg, ya in (("StrutFR", 1, s.axF), ("StrutBR", 1, s.axR)):
            k = -1 if ya > 0 else 1
            p = coil_shock((.52, ya + .0, s.R + .07), (.50, ya + .02 * k, .93), .058, .0078, 7, "shock", "spring")
            p += coil_shock((.60, ya + .12 * k, s.R - .02), (.56, ya + .16 * k, .95), .030, .0001, 1, "shock2", "inner")[:4]
            p += [tube([(.62, ya + .11 * k, s.R + .06), (.60, ya + .20 * k, .80)], .004, "hose", 6, lod=0)]
            V.add(nm, p, pivot=(.52, ya, s.R + .07), maxlod=1)
            V.clone(nm[:-1] + "L", nm, mir=True)

    # ---------------------------------------------------------------- donanım
    def trim(s):
        V, b = s.V, []
        # çamurluk genişletme (davlumbaz)
        fw = s.flare
        for ya in (s.axF, s.axR):
            pth = [(p[0], p[1]) for p in arc(ya, s.archz, s.arch - .004, -4 if ya > 0 else 184, 184 if ya > 0 else -4, 30)]
            pth = pth if ya > 0 else pth[::-1]
            pr = [(-.012, -.045), (-.014, fw * .8), (-.004, fw), (.020, fw * .96), (.050, fw * .55), (.074, .004), (.074, -.006)]
            if s.kind == "titan":
                pr = [(-.010, -.045), (-.012, fw * .7), (-.004, fw), (.014, fw * .94), (.040, fw * .30), (.050, .002), (.050, -.006)]
            m = "plastic" if s.kind != "titan" else "gloss"
            ln = 1 if pth[0][0] > pth[-1][0] else -1
            pr2 = [(-x, o) for x, o in pr] if ln > 0 else pr
            b += both([bead(pth, s.side, pr2, m, lod=3)])
            if s.kind != "titan":
                for i in range(3, 28, 4):
                    p = pth[i]
                    d = np.array(p) - [ya, s.archz]; d /= np.linalg.norm(d)
                    q = np.array(p) + d * .045
                    x = s.side(*q)[0]
                    b += both([bolt(.0085, .006, "metal", "X", 10, 0, (x + fw * .56, q[0], q[1]))])
        # eşik/basamak
        ya, yb = s.axF - s.arch - .03, s.axR + s.arch + .03
        if s.kind == "titan":
            pth = [(s.hw + .035, y, s.sill - .10) for y in np.linspace(ya, yb, 6)]
            b += both([sweep(pth, rrect(.16, .045, .014, 3), "satin", lod=2), sweep([(p[0] + .0, p[1], p[2] + .024) for p in pth], rrect(.12, .006, .002, 1), "rubber", lod=1),
                       sweep([(s.hw - .02, y, s.sill - .005) for y in np.linspace(ya + .05, yb - .05, 6)], rrect(.05, .10, .015, 2), "gloss", lod=2)])
        else:
            x = s.hw + .045
            b += both([tube([(s.hw - .15, ya - .03, s.sill - .10), (x, ya - .12, s.sill - .10), (x, yb + .12, s.sill - .10), (s.hw - .15, yb + .03, s.sill - .10)], .030, "steel", 14, .10, 6, lod=2),
                       rbox(.10, (ya - yb) * .62, .008, .003, 1, "steel", 1, (s.hw - .02, (ya + yb) / 2, s.sill - .10))]
                      + [rbox(.055, .16, .012, .004, 1, "rubber", 1, (x, y, s.sill - .071)) for y in np.linspace(ya - .32, yb + .32, 3)]
                      + [rbox(.30, .035, .035, .006, 1, "steel", 1, (s.hw - .19, y, s.sill - .10), .4) for y in np.linspace(ya - .2, yb + .2, 3)])
        # paçalık
        for y in (s.axF - s.arch - .015, s.axR - s.arch - .015):
            b += both([rbox(.27, .012, .24, .006, 1, "rubber", 1, (s.hw - .10, y, .47)), rbox(.20, .004, .05, .001, 1, "steel", 0, (s.hw - .10, y - .008, .50))])
        # yazılar, amblem
        fx = (s.cowl[0] - .07 + s.axF - s.arch) / 2 + .0
        zt = s.belt - .135
        nm = {"ranger": "RANGER", "titan": "TITAN V8", "nomad": "NOMAD"}[s.kind]
        yt = s.cowl[0] + .18
        t = facing(text(nm, .040, .005, "satin", 1, spacing=1.05), "+X").move(s.side(yt, zt)[0] + .002, yt, zt)
        b += [t, facing(text(nm, .040, .005, "satin", 1, spacing=1.05), "-X").move(-s.side(yt, zt)[0] - .002, yt, zt)]
        # yan hava çıkışı
        if s.kind != "ranger":
            yv = s.cowl[0] + .16
            b += both(panel(rrect(.24, .034, .012, 3, yv, zt - .055), lambda u, v: np.array(s.side(u, v)) + [.004, 0, 0], .010, .004, (), .05, 2, "satin" if s.kind == "titan" else "plastic", None, 1))
        # yakıt kapağı
        zf = s.belt - .10
        yf = s.axR - .0 if s.kind != "nomad" else s.axR + .0
        c = circle(.078, 28, yf - .30, zf) if s.kind != "titan" else rrect(.15, .15, .03, 4, yf - .30, zf)
        b += panel(c, lambda u, v: np.array(s.side(u, v)) + [.004, 0, 0], .012, .004, (), .05, 2, "plastic" if s.kind == "ranger" else "paint", None, 1)
        if s.kind == "ranger":
            b += [bolt(.005, .004, "metal", "X", 6, 0, (s.side(yf - .3, zf)[0] + .004, yf - .30 + .062 * math.cos(t), zf + .062 * math.sin(t))) for t in np.linspace(0, 2 * math.pi, 8, endpoint=False)]
        # aynalar
        ym, zm = s.apil(s.belt + .05) - .10, s.belt + .085
        xm = s.side(ym, s.belt)[0]
        big = 1.0 if s.kind != "nomad" else 1.12
        hous = cushion(.215 * big, .165 * big, .10, .045, .02, "paint" if s.kind != "ranger" else "plastic", (), 0, (8, 7), lod=2)
        hous.rot("X", 90).rot("Z", 0)
        mir = [hous.move(xm + .15, ym + .02, zm + .045),
               sweep(spline([(xm - .02, ym, s.belt + .005), (xm + .03, ym + .005, s.belt + .02), (xm + .085, ym + .012, s.belt + .055)], 4), rrect(.075, .032, .012, 2), "plastic", up=(0, 0, 1), lod=2)]
        mir += [rbox(.19 * big, .012, .135 * big, .02, 3, "inner", 1, (xm + .15, ym - .045, zm + .045))]
        gl = [facing(panel(rrect(.180 * big, .125 * big, .028, 5), lambda u, v: (u, v, .0), .003, .001, (), .06, 1, "mirror", None, 1)[0], "-Y").rot("Z", 0).move(xm + .15, ym - .0525, zm + .045)]
        tl = [rbox(.075, .012, .012, .004, 1, "lamp_turn", 1, (xm + .20, ym + .068, zm + .025))]
        piv = s.V.nodes["DoorR"]["pivot"]
        V.add("SideMirrorR", mir + gl + tl, pivot=piv, parent="DoorR", maxlod=2); V.clone("SideMirrorL", "SideMirrorR", mir=True, parent="DoorL")
        if s.kind == "ranger":
            b += s.snorkel() + s.roof_rack()
        elif s.kind == "titan":
            for sg in (1, -1):
                pth = [(sg * (s.ww1 - .04), y, s.roofs(s.ww1 - .04, y)[2] + z) for y, z in ((s.head[0] - .15, .0), (s.head[0] - .24, .045), (-.8, .05), (s.rtail + .28, .045), (s.rtail + .19, 0))]
                b.append(sweep(bend_path(pth, .10, 5), rrect(.032, .020, .008, 3), "satin", lod=2))
        # anten
        ay = s.rtail + .16
        if s.kind == "titan" or s.pickup:
            r = [[(x * k, ay + y * k2 - (1 - k) * .05, s.roofs(0, ay)[2] + h - .002) for x, y in circle(.030, 14, ry=.075)] for h, k, k2 in ((0, 1, 1), (.02, .75, .9), (.045, .35, .55), (.055, .1, .25))]
            b.append(loft(r, "gloss", True, 1))
        else:
            p0 = np.array(s.side(1.10, s.belt - .02)) + [-.03, 0, .025]
            b += [lathe([(.0001, .03), (.010, .03), (.016, 0)], "Z", 12, "rubber", 1).move(*(p0 * [-1, 1, 1])), tube([p0 * [-1, 1, 1] + [0, 0, .02], p0 * [-1, 1, 1] + [0, -.10, .62]], .0025, "steel", 6, lod=0)]
        V.add("Body", b)

    def snorkel(s):
        b = []
        y0 = s.cowl[0] + .33
        z = s.belt - .10
        x = s.side(y0, z)[0]
        pr = rrect(.070, .095, .024, 4)
        up = [np.array(s.side(s.apil(zz) + .035, zz)) + [.030, .0, 0] for zz in np.linspace(s.belt + .02, s.roof - .06, 6)]
        pth = [(x - .015, y0 + .10, z), (x + .032, y0 + .02, z), (x + .040, s.cowl[0] + .10, z + .02), (up[0][0] + .008, up[0][1] + .05, s.belt - .03)] + [tuple(p) for p in up]
        top = up[-1]
        b.append(sweep(spline(pth, 5), pr, "plastic", up=(1, 0, 0), lod=2))
        hd = [top + np.array(d) for d in ((0, 0, 0), (0, .0, .05), (0, .02, .10), (0, .06, .135), (0, .10, .145))]
        b.append(sweep(spline(hd, 4), pr, "plastic", up=(1, 0, 0), lod=2, scale=lambda t: 1 + .35 * sstep(t, .1, .8)))
        e = hd[-1]
        b.append(rbox(.09, .012, .085, .012, 2, "inner", 1, (e[0], e[1] + .004, e[2])))
        b += [rbox(.085, .006, .006, .002, 1, "plastic", 0, (e[0], e[1] + .010, e[2] - .03 + .02 * i)) for i in range(4)]
        for p in (up[1], up[4]):
            b.append(rbox(.05, .030, .05, .006, 1, "steel", 0, (p[0] - .015, p[1] - .01, p[2])))
        return b

    def roof_rack(s):
        b, fog = [], []
        W = s.ww1 + .03
        y0, y1 = s.head[0] - .16, s.rtail + .16
        z = s.roof + .075
        for sg in (1, -1):
            b.append(tube([(sg * W, y0, z + .05), (sg * W, y1, z + .05)], .015, "steel", 10, lod=2))
            b.append(sweep([(sg * W, y0, z), (sg * W, y1, z)], rrect(.028, .034, .006, 2), "steel", lod=2))
            for y in np.linspace(y0 - .03, y1 + .03, 5):
                b += [rbox(.022, .05, .05, .005, 1, "steel", 1, (sg * W, y, z + .028)), rbox(.05, .07, .105, .012, 2, "steel", 1, (sg * (W - .012), y, z - .045))]
        b.append(tube([(-W, y0, z + .05), (-W + .05, y0 + .10, z + .05), (W - .05, y0 + .10, z + .05), (W, y0, z + .05)], .015, "steel", 10, .07, lod=2))
        b.append(tube([(-W, y1, z + .05), (-W + .04, y1 - .05, z + .05), (W - .04, y1 - .05, z + .05), (W, y1, z + .05)], .015, "steel", 10, .05, lod=2))
        for y in np.linspace(y0 - .02, y1 + .02, 11):
            b.append(rbox(2 * W, .055, .016, .005, 1, "steel", 2, (0, y, z)))
        # LED bar
        yl, zl = y0 + .13, z + .045
        b += [rbox(1.06, .055, .068, .012, 2, "plastic", 1, (0, yl, zl))] + [rbox(1.02, .012, .004, .001, 1, "alu", 0, (0, yl - .034, zl - .025 + .012 * i)) for i in range(5)]
        for i in range(12):
            x = -.46 + i * .0836
            b.append(lathe([(.017, -.008), (.028, .004), (.030, .004), (.030, -.006)], "Y", 14, "reflector", 0).move(x, yl + .026, zl))
            fog.append(lathe([(.0001, .0), (.012, -.002), (.017, -.006)], "Y", 12, "lamp_head", 1).move(x, yl + .027, zl))
        s.V.add("LampFog", fog)
        s.V.add("LampLens", [rbox(1.03, .004, .058, .002, 1, "lens", 0, (0, yl + .031, zl))])
        for sg in (1, -1):
            b.append(rbox(.02, .05, .08, .004, 1, "steel", 0, (sg * .545, yl, zl - .015)))
        # bidonlar, kutu, kürek
        for k in range(2):
            c = (-.50, y1 + .20 + k * .19, z + .20)
            b += [rbox(.33, .155, .37, .035, 3, "jerry", 1, c), tube([(c[0] - .10, c[1], c[2] + .18), (c[0] - .09, c[1], c[2] + .215), (c[0] + .05, c[1], c[2] + .215), (c[0] + .06, c[1], c[2] + .18)], .010, "jerry", 8, .02, lod=0),
                  lathe([(.0001, .03), (.024, .03), (.026, 0)], "Z", 14, "steel", 0).move(c[0] + .12, c[1], c[2] + .185)]
            for sg in (1, -1):
                f = panel(np.array([(-.10, -.13), (.10, -.13), (.10, .11), (-.10, .11)]), lambda u, v: (c[0] + u, c[1] + sg * .079, c[2] + v), .004, .002, [fillet([(-.085, -.10), (0, -.02), (.085, -.10), (.02, .0), (.085, .09), (0, .02), (-.085, .09), (-.02, 0)], .004, 1)], .06, 1, "jerry", None, 0, flip=sg > 0)
                b += f
            b.append(rbox(.345, .165, .012, .003, 1, "belt", 0, (c[0], c[1], c[2] + .02)))
        c = (.20, y1 + .30, z + .155)
        b += [rbox(.82, .46, .25, .04, 3, "case", 1, c), rbox(.84, .48, .06, .025, 2, "case", 1, (c[0], c[1], c[2] + .13))]
        for i in range(5):
            b.append(rbox(.05, .44, .02, .006, 1, "case", 0, (c[0] - .30 + .15 * i, c[1], c[2] + .163)))
        for x in (-.25, .25):
            b += [rbox(.05, .02, .08, .006, 1, "steel", 0, (c[0] + x, c[1] - .24, c[2] + .10)), rbox(.036, .50, .006, .001, 1, "belt", 0, (c[0] + x * .6, c[1], c[2] + .178))]
        # kürek (sağ ray)
        x = W + .035
        b += [tube([(x, y0 - .10, z + .055), (x, y0 - 1.02, z + .055)], .014, "wood", 10, lod=1)]
        bl = lambda u, v: (x + .012 + .5 * v * v * 0 - .9 * (v) ** 2, u, z + .055 + v)
        b += panel(fillet([(y0 - 1.0, -.045), (y0 - 1.0, .045), (y0 - 1.08, .09), (y0 - 1.24, .08), (y0 - 1.31, 0), (y0 - 1.24, -.08), (y0 - 1.08, -.09)], .02), bl, .004, .001, (), .04, 1, "metal", "metal", 1)
        b += [rbox(.045, .03, .05, .006, 1, "rubber", 0, (W + .018, y, z + .055)) for y in (y0 - .25, y0 - .85)]
        return b

    # ---------------------------------------------------------------- tekerlekler
    def wheels(s):
        V = s.V
        lab = {"ranger": "RIDGELINE A/T", "titan": "GRANTOUR H/T", "nomad": "MUDKING M/T"}[s.kind]
        w = tire(s.R, s.tw, s.rim, s.blocks, s.P["tire"], lab)
        if s.kind == "titan":
            w += rim(s.rim, s.tw, 10, .035, "rim2", .070, 5, False, "slim")
        elif s.kind == "nomad":
            w += rim(s.rim, s.tw, 8, .055, "rim", .070, 6, True, "slot")
        else:
            w += rim(s.rim, s.tw, 6, .030, "rim", .066, 6, True, "split")
        disc = brake(s.rim * .80, -.030, "red" if s.kind != "nomad" else "steel", 90)
        V.add("WheelFR", w, isolate=True)
        for n in w:
            pass
        piv = lambda x, y: (x, y, s.R)
        V.nodes["WheelFR"]["parts"] = move(w, s.track, s.axF, s.R)
        V.nodes["WheelFR"]["pivot"] = piv(s.track, s.axF)
        V.clone("WheelFL", "WheelFR", mir=True)
        V.clone("WheelBR", "WheelFR", pivot=piv(s.track, s.axR)); V.clone("WheelBL", "WheelFR", pivot=piv(-s.track, s.axR), mir=True)
        rotor, cal = [disc[0], disc[1]], disc[2:]
        V.nodes["WheelFR"]["parts"] += move(rotor, s.track, s.axF, s.R)
        V.add("CaliperFR", move(cal, s.track, s.axF, s.R), pivot=piv(s.track, s.axF), maxlod=0)
        V.clone("CaliperFL", "CaliperFR", mir=True); V.clone("CaliperBR", "CaliperFR", pivot=piv(s.track, s.axR)); V.clone("CaliperBL", "CaliperFR", pivot=piv(-s.track, s.axR), mir=True)
        if s.kind == "ranger":
            V.spare = s.spare

    # ---------------------------------------------------------------- iç mekân
    def cabin(s):
        V, c = s.V, []
        P = s.P
        lea, ins = P.get("seatm", ("leather", "fabric"))
        fz = s.floor
        back = s.cp - .55 if not s.pickup else s.rtail + .05
        end = s.tail + .10 if not s.pickup else back
        wi = s.hw - .10
        # zemin + tünel + paspas
        fl = lambda x, y: (x, y, fz + .10 * sstep(y, .62, .84) + .10 * math.exp(-(x / .15) ** 4) * sstep(y, -1.3, -.6))
        c += panel(fillet([(-wi, back), (wi, back), (wi, .86), (-wi, .86)], .03), fl, .02, .004, (), .07, 1, "carpet", None, 1, dens=.5)
        for sg in (1, -1):
            m = fillet([(sg * .20, -.02), (sg * .62, -.02), (sg * .66, .55), (sg * .20, .55)], .05)
            c += panel(m, lambda x, y: np.array(fl(x, y)) + [0, 0, .014], .012, .005, (), .07, 2, "rubber", None, 1)
            c += [rbox(.36, .008, .005, .002, 1, "rubber", 0, (sg * .42, .03 + .055 * i, fz + .016)) for i in range(9)]
            c += panel(fillet([(sg * .18, -.75), (sg * .64, -.75), (sg * .64, -.42), (sg * .18, -.42)], .05), lambda x, y: np.array(fl(x, y)) + [0, 0, .014], .012, .005, (), .09, 2, "rubber", None, 0)
            # eşik kaplaması
            c.append(rbox(.09, .82 - s.cp + .1, .02, .006, 1, "satin" if s.kind == "titan" else "plastic", 1, (sg * (s.hw - .12), (.70 + s.cp) / 2, s.sill + .11)))
        # ön göğüs duvarı
        c.append(rbox(2 * wi, .04, .62, .02, 1, "carpet", 1, (0, .87, .92), .4))
        # koltuklar
        sm = dict(w=.53, mat=lea, ins=ins, recline=P.get("recline", 15), carbon=False)
        st = move(seat(**sm), s.driver, s.seat_y, fz + .02)
        c += st + move(seat(**sm), -s.driver, s.seat_y, fz + .02)
        # arka sıra
        ry = s.rear_seat
        W2 = 1.30
        for x, w in ((-.435, .42), (0, .40), (.435, .42)):
            c.append(cushion(w, .50, .16, .05, .016, ins, (-.3, .3), .006, (5, 5), (x, ry + .02, fz + .30), 1))
            b = cushion(w, .58, .13, .05, .014, ins, (-.3, .2), .006, (5, 5), (0, 0, 0), 1)
            b.rot("X", 90).rot("X", 17).move(x, ry - .285, fz + .62)
            c.append(b)
            h = cushion(.25, .14, .09, .035, .01, lea, (), 0, (4, 3), lod=1).rot("X", 90).rot("X", 15).move(x, ry - .385, fz + .97)
            c.append(h)
        c.append(rbox(W2, .46, .20, .03, 2, "plastic", 1, (0, ry + .02, fz + .13), .5))
        # bagaj bölmesi
        if not s.pickup:
            yb = ry - .40
            c += panel(fillet([(-.62, end), (.62, end), (.62, yb), (-.62, yb)], .02), lambda x, y: (x, y, .80), .03, .006, (), .1, 1, "carpet", None, 1, dens=.5)
            for sg in (1, -1):
                c.append(rbox(.16, yb - end + .15, .42, .04, 2, "softdash", 1, (sg * (s.hw - .19), (yb + end) / 2 + .03, .97), .5))
        # kemerler
        for sg in (1, -1):
            px = s.side(s.bp, s.roof - .25)[0] - .115
            d = -s.driver * sg
            c.append(belt_strap([(sg * px, s.bp + .0, s.roof - .27), (sg * (px - .06), s.bp - .02, s.roof - .33), (sg * (abs(d) + .20), s.bp - .075, 1.30), (sg * (abs(d) + .24), s.bp - .03, .95), (sg * (abs(d) + .26), s.bp + .02, .72)], .046))
            c += [rbox(.05, .035, .075, .010, 2, "plastic", 1, (sg * px, s.bp + .0, s.roof - .25)), rbox(.03, .012, .05, .003, 1, "chrome", 0, (sg * (px - .05), s.bp - .015, s.roof - .32))]
            c += buckle((sg * (abs(d) - .285), s.seat_y - .15, fz + .33), 12)
            # B direği kaplaması
            col = [np.array(s.side(s.bp, z)) - [.115, 0, 0] for z in np.linspace(s.sill + .1, s.roof - .10, 7)]
            c.append(sweep([p * [sg, 1, 1] for p in col], rrect(.10, .035, .012, 2), P.get("pillar", "softlight"), up=(0, 1, 0), lod=1))
            # A direği iç kaplaması + tutamak
            col = [np.array(s.shield(lerp(s.ww0, s.ww1, t) - .055, t)) - [0, .035, .01] for t in np.linspace(0, .96, 6)]
            c.append(sweep([p * [sg, 1, 1] for p in col], rrect(.075, .05, .016, 2), P.get("pillar", "softlight"), up=(0, 1, 0), lod=1))
            a, b = (np.array(s.shield(lerp(s.ww0, s.ww1, t) - .085, t)) - [0, .075, .02] for t in (.30, .72))
            c.append(tube([(a + [.02, .03, 0]) * [sg, 1, 1], a * [sg, 1, 1], b * [sg, 1, 1], (b + [.02, .03, 0]) * [sg, 1, 1]], .012, "softdash", 10, .02, lod=0))
            # güneşlik
            v = cushion(.40, .17, .022, .010, .003, "headliner", (), 0, (4, 3), lod=1).rot("X", 14).move(sg * .38, s.head[0] - .13, s.roof - .085)
            c.append(v)
            for y in (s.bp + .30, s.cp + .32):       # tavan tutamakları
                x = s.ww1 - .03
                c.append(tube([(sg * x, y + .10, s.roof - .10), (sg * (x - .035), y + .085, s.roof - .125), (sg * (x - .035), y - .085, s.roof - .125), (sg * x, y - .10, s.roof - .10)], .010, "softlight", 10, .02, lod=0))
        # tavan döşemesi ve lamba
        sun = [rrect(.90, 1.0, .05, 4, 0, -.35)] if s.kind == "titan" else ()
        c += panel(fillet([(-s.ww1 - .02, s.rtail + .06), (s.ww1 + .02, s.rtail + .06), (s.ww1 + .02, s.head[0] - .05), (-s.ww1 - .02, s.head[0] - .05)], .06), lambda x, y: np.array(s.roofs(x, y)) - [0, 0, .050 + .02 * (x / .7) ** 4],
                   .01, .003, sun, .11, 1, "headliner", None, 1, flip=True, dens=.6)
        lz = s.roof - .066
        c += [rbox(.16, .20, .028, .012, 2, "softlight", 1, (0, s.head[0] - .19, lz)), rbox(.045, .06, .006, .002, 1, "label", 0, (-.045, s.head[0] - .20, lz - .015)), rbox(.045, .06, .006, .002, 1, "label", 0, (.045, s.head[0] - .20, lz - .015))]
        V.add("Cabin", c, group="int", maxlod=2)
        # iç ayna
        mc = np.array((0, s.head[0] + .035, s.roof - .19))
        m = [cushion(.26, .078, .036, .018, .004, "gloss", (), 0, (8, 4), lod=1).rot("X", 90).move(*mc)]
        m.append(tube([mc + [0, .01, .02], mc + [0, .045, .055], mc + [0, .055, .085]], .010, "plastic", 10, .02, lod=1))
        V.add("InnerMirror", m, pivot=tuple(mc), group="int", maxlod=1)
        gl = facing(panel(rrect(.238, .058, .020, 5), lambda u, v: (u, v, 0), .002, .0006, (), .06, 1, "mirror", None, 1)[0], "-Y").move(mc[0], mc[1] - .0250, mc[2])
        c0 = gl.v - mc
        gl.uv = np.stack([.5 - c0[:, 0] / .238, .5 + c0[:, 2] / .058], 1)
        V.add("Mirror", [gl], pivot=tuple(mc), group="int", maxlod=0)
        # orta konsol
        k = []
        prof = [(.62, .86), (.50, .90), (.34, .86), (.24, .81), (-.05, .80), (-.12, .90), (-.42, .90), (-.46, .62), (.62, .62)]
        k += [_extrude_x(prof, -.125, .125, "softdash", .014)]
        for sg in (1, -1):
            k += [_extrude_x([(.50, .895), (.34, .855), (.24, .805), (-.05, .795), (-.06, .74), (.50, .76)], sg * .1265 - .004, sg * .1265 + .004, "satin" if s.kind == "titan" else "accenttrim", .002)]
        top_y = lambda y: float(np.interp(y, [-.05, .24, .34, .50], [.80, .81, .86, .90]))
        k += panel(rrect(.205, .30, .02, 4, 0, .10), lambda x, y: (x, y, top_y(y) + .003), .006, .003, (), .06, 2, P.get("deco", "gloss"), None, 1)
        # kolçak
        k.append(cushion(.235, .33, .055, .024, .008, lea, (0,), .004, (4, 5), (0, -.27, .915), 1))
        k.append(rbox(.05, .012, .02, .004, 1, "satin", 0, (0, -.10, .905)))
        # bardaklıklar
        for y in (.0,):
            for x in (-.052, .052):
                k += [lathe([(.036, .002), (.041, .006), (.044, .002), (.044, -.001)], "Z", 28, "satin", 1).move(x, y + .0, .806), lathe([(.0001, 0), (.036, .0005)], "Z", 24, "inner", 0).move(x, y, .8075)]
        # sürüş modu düğmesi
        k += [q.rot("X", 90 + 0).move(.0, .27, .825) for q in knob(.030, .024, "satin")] if False else []
        k += [lathe([(.0001, .030), (.026, .030), (.030, .026), (.032, 0)], "Z", 32, "satin", 1).move(.058, .175, .812), lathe([(.040, .001), (.041, .005), (.036, .005), (.036, .001)], "Z", 32, "gloss", 0).move(.058, .175, .812)]
        for i in range(4):
            k.append(rbox(.030, .016, .008, .003, 1, "gloss", 0, (-.066 + .044 * i, .435, .893)).rot("X", 0))
        V.add("Console", k, group="int", maxlod=1)
        # vites kolu (hareketli)
        sp = (-.045, .165, .815)
        boot = lathe([(.044, 0), (.042, .012), (.034, .030), (.030, .036), (.022, .058), (.012, .070)], "Z", 24, "leather2", 1)
        g = [boot, lathe([(.050, -.002), (.052, .004), (.045, .006)], "Z", 28, "satin", 1), tube([(0, 0, .05), (0, -.008, .135)], .0075, "chrome", 12, lod=1)]
        kn = cushion(.054, .062, .058, .024, .004, "leather2", (), 0, (7, 7), lod=1).move(0, -.010, .155)
        g += [kn, rbox(.034, .036, .004, .0015, 1, "satin", 0, (0, -.010, .1865)), rbox(.012, .012, .02, .003, 1, "satin", 0, (-.030, -.010, .160))]
        V.add("Shifter", move(g, *sp), pivot=sp, group="int", maxlod=1)
        # el freni
        hp = (.075, .015, .80)
        h = [tube([(0, 0, .02), (0, -.02 + .10, .05), (0, .19, .085)], .011, "plastic", 12, .05, lod=1), tube([(0, .075, .052), (0, .19, .087)], .0165, "leather2", 14, lod=1),
             lathe([(.0001, .02), (.007, .018), (.008, 0)], "Y", 12, "chrome", 0).rot("X", 17).move(0, .195, .089), rbox(.04, .06, .03, .008, 1, "plastic", 1, (0, .0, .012))]
        h = [q.rot("Z", 180) for q in h]
        V.add("Handbrake", move(h, *hp), pivot=hp, group="int", maxlod=1)

    def dash(s):
        V, d = s.V, []
        P = s.P
        top = s.cowl[1] - .015
        lea = P.get("trimleather", "leather")
        dx = s.driver
        wi = s.hw - .105
        # ana gövde: x boyunca loft; sürücü ve yolcu tarafında hafif içe kavis
        def prof(x):
            c = .035 * math.cos(x / wi * math.pi) if False else .022 * (1 - (x / wi) ** 2)
            f = .43 - c
            return [(.83, top - .02), (.66, top + .000), (f + .10, top - .004), (f + .035, top - .022), (f + .010, top - .060), (f + .015, top - .105), (f + .045, top - .15), (f + .05, top - .27), (f + .10, top - .36), (.72, top - .40), (.83, top - .40)]
        rings = [[(x, y, z) for y, z in fillet([(a, b, .03) for a, b in prof(x)], .03, 3)] for x in np.linspace(-wi, wi, 23)]
        d.append(loft(rings, "softdash", True, 2))
        fy = lambda x: .43 - .022 * (1 - (x / wi) ** 2)
        # yumuşak orta kuşak ve dekor şeridi
        band = lambda off, a: (lambda x, z: (x, fy(x) + .012 + a * ((top - .085 - z)) - off, z))
        for x0, x1 in ((.15, wi - .015), (-wi + .015, dx - .235)):
            if x1 - x0 > .05:
                d += panel(fillet([(x0, top - .125), (x1, top - .125), (x1, top - .066), (x0, top - .066)], .010), band(.008, .0), .012, .005, (), .06, 3, P.get("deco", "carbon"), None, 1)
        # dikiş hattı
        for off in (.0, ):
            pth = [(x, fy(x) + .055, top - .0075) for x in np.linspace(-wi + .02, wi - .02, 90)]
            d += [stitch(p) for p in pth]
        # gösterge evi
        cl = np.array((dx, .535, top + .002))
        tilt = -20
        hood = []
        for y, k in ((.40, 1.0), (.47, 1.02), (.60, .96), (.70, .82)):
            ring = []
            for t in np.linspace(0, math.pi, 17):
                w, h = .210 * k, .172 * (k if y > .5 else 1) - (.0 if y < .6 else .05)
                ring.append((dx + w * math.copysign(abs(math.cos(t)) ** .55, math.cos(t)), y + .035 * abs(math.cos(t)) ** 3, top - .022 + h * math.sin(t) ** .6))
            hood.append(ring)
        inr = []
        for y, k in ((.40, .93), (.47, .92), (.545, .90)):
            ring = []
            for t in np.linspace(0, math.pi, 17):
                w, h = .210 * k, .172 * k - .003
                ring.append((dx + w * math.copysign(abs(math.cos(t)) ** .55, math.cos(t)), y + .035 * abs(math.cos(t)) ** 3, top - .022 + h * math.sin(t) ** .6))
            inr.append(ring)
        allr = inr[::-1] + hood
        k = len(allr[0])
        F = [(i * k + a, i * k + a + 1, (i + 1) * k + a + 1, (i + 1) * k + a) for i in range(len(allr) - 1) for a in range(k - 1)]
        H = Part(np.concatenate([np.array(r) for r in allr]), F, "softdash", 2)
        n = np.cross(H.v[F[-8][1]] - H.v[F[-8][0]], H.v[F[-8][2]] - H.v[F[-8][0]])
        if n[2] < 0:
            H.f = [q[::-1] for q in H.f]
        d.append(H)
        # gösterge plakası
        c = np.array((dx, .487, top + .058))
        ax = np.array((0, -math.cos(math.radians(tilt)), -math.sin(math.radians(tilt))))
        upv = np.array((0, -math.sin(math.radians(tilt)), math.cos(math.radians(tilt))))
        W = lambda x, z, o=0.0: tuple(c + np.array((x, 0, 0)) + upv * z + ax * o)
        d += [rbox(.378, .02, .150, .012, 2, "gloss", 1).rot("X", tilt).move(*W(0, -.002, -.014))]
        disp = []
        gauges = (("Speed", -.090, .0, .066, (0, .5, .5, 1)), ("RPM", .090, .0, .066, (.5, .5, 1, 1)), ("Fuel", .0, .036, .028, (.5, .125, .75, .375)), ("Temp", .0, -.036, .028, (.75, .125, 1, .375)))
        for nm, x, z, r, rect in gauges:
            disp.append(disc_uv(W(x, z, .0015), r, rect, tilt=tilt))
            ring = lathe([(r * .99, .001), (r * 1.0, .012), (r * 1.05, .015), (r * 1.09, .010), (r * 1.10, 0)], "Y", 44, "satin", 1).rot("X", 180).rot("X", tilt).move(*W(x, z))
            d.append(ring)
            L = r * .84
            nd = Part([(-.0022, 0, -L * .18), (.0022, 0, -L * .18), (.0007, 0, L), (-.0007, 0, L), (0, -.0022, -L * .1), (0, -.0012, L * .95)], [(0, 1, 4), (1, 2, 5, 4), (2, 3, 5), (3, 0, 4, 5)], "needle", 0, smooth=False)
            cap = lathe([(.0001, .006), (r * .12, .005), (r * .14, 0)], "Y", 18, "gloss", 0).rot("X", 180)
            pv = W(x, z, .0045)
            V.add(nm, [q.rot("X", tilt).move(*pv) for q in (nd, cap)], pivot=pv, group="int", maxlod=0)
            V.empty(nm + "_Axis", tuple(np.array(pv) + ax * .1), nm)
        V.empty("Cluster", W(0, .0, .004)); V.empty("Cluster_Axis", W(0, .0, .104)); V.empty("Cluster_Up", tuple(np.array(W(0, .0, .004)) + upv * .1))
        # orta konsol paneli: ekran + havalandırma + klima
        tz = top - .015
        th = -12
        cen = np.array((0, .400, tz))
        sw, sh = (.265, .150) if s.kind != "titan" else (.32, .175)
        scr = [q.rot("X", th).move(0, .398, tz + .018) for q in (rbox(sw + .022, .026, sh + .020, .009, 3, "gloss", 1), rbox(sw + .030, .012, sh + .028, .010, 3, "satin", 1, (0, .008, 0)))]
        d += scr
        nv = quad_uv((0, 0, 0), sw, sh, (0, .25, .5, .5)).move(0, -.0136, 0).rot("X", th).move(0, .398, tz + .018)
        V.add("Nav", [nv], group="int", pivot=(0, .398, tz + .018), maxlod=1)
        d.append(rbox(.26, .10, .30, .02, 2, "softdash", 1, (0, .475, top - .23)))
        for x in (-.074, .074):
            d += [q.rot("X", -6).move(x, .415, top - .150) for q in vent(.135, .060)]
        for x in (dx - .29 if abs(dx) + .29 < wi - .04 else -(wi - .085), wi - .085):
            d += [q.rot("X", -4).move(x, fy(x) - .006, top - .095) for q in vent(.120, .070)]
        # klima paneli
        cz = top - .232
        d += [rbox(.27, .03, .082, .008, 2, "gloss", 1).rot("X", -8).move(0, .417, cz)]
        disp.append(quad_uv((0, 0, 0), .096, .040, (.5, .375, 1, .5)).rot("X", -8).move(0, .4010, cz + .012))
        for x in (-.094, .094):
            d += [q.rot("X", -8).move(x, .402, cz + .002) for q in knob(.025, .022, "satin")]
        for i in range(5):
            d.append(rbox(.015, .008, .012, .002, 1, "plastic", 0).rot("X", -8).move(-.038 + .019 * i, .399, cz - .024))
        # dörtlü, start düğmesi ve kontak
        d.append(rbox(.030, .010, .014, .003, 1, "red", 0, (0, .408, top - .186)))
        ip = (dx + .255 if s.kind != "ranger" else dx + .245, .425, top - .165)
        d += [lathe([(.022, 0), (.0225, .006), (.017, .008), (.016, .003)], "Y", 28, "satin", 1).rot("X", 180).move(*ip)]
        V.add("Ignition", [lathe([(.0001, .007), (.013, .007), (.0155, .004), (.0155, 0)], "Y", 24, "red", 1).rot("X", 180).move(*ip), rbox(.003, .004, .012, .001, 1, "label", 0, (ip[0], ip[1] - .008, ip[2]))], pivot=ip, group="int", maxlod=0)
        # torpido gözü
        gx = .52
        gz = top - .245
        gf = lambda x, z: (x, fy(x) + .055 - .02 * ((z - gz) / .08) - .012, z)
        d += panel(fillet([(gx - .235, gz - .085), (gx + .235, gz - .085), (gx + .245, gz + .080), (gx - .245, gz + .080)], .02), gf, .03, .008, (), .06, 3, "softdash", None, 1)
        d += [rbox(.09, .012, .024, .006, 2, "satin", 0, (gx, fy(gx) + .035, gz + .048)), lathe([(.0001, .003), (.006, .003), (.007, 0)], "Y", 12, "chrome", 0).rot("X", 180).move(gx + .075, fy(gx) + .037, gz + .048)]
        # yolcu tutamağı
        d.append(tube([(.34, fy(.34) + .02, top - .095), (.34, fy(.34) - .035, top - .097), (.66, fy(.66) - .035, top - .097), (.66, fy(.66) + .02, top - .095)], .014, lea, 12, .03, lod=1))
        d.append(facing(text(s.letters, .022, .002, "satin", 0, spacing=1.3), "-Y").move(.50, fy(.5) - .009 + .012 - .003, top - .096))
        # diz dolgusu + far anahtarı
        d += panel(fillet([(dx - .24, gz - .06), (dx + .22, gz - .06), (dx + .22, gz + .09), (dx - .24, gz + .09)], .03), gf, .03, .010, (), .06, 3, "softdash", None, 1)
        d += [q.move(dx - .215, fy(dx) + .012, top - .185) for q in knob(.019, .016, "satin")]
        # kolon + kumanda kolları
        sc = np.array((dx, .325, top - .160))
        sa = np.array((0, -math.cos(math.radians(24)), math.sin(math.radians(24))))
        d.append(tube([sc - sa * .035, sc - sa * .20], .048, "plastic", 20, lod=1))
        for sg in (1, -1):
            a = sc - sa * .065
            d += [tube([a + [sg * .04, 0, 0], a + [sg * .11, 0, .012], a + [sg * .165, -.012, .022]], .007, "plastic", 10, .03, lod=1), tube([a + [sg * .125, -.003, .014], a + [sg * .168, -.0125, .0225]], .0105, "gloss", 12, lod=0)]
        # ön hoparlör ve ön cam menfezi
        for sg in (1, -1):
            d.append(lathe([(.0001, .004), (.038, .003), (.042, 0)], "Z", 24, "plastic", 0).move(sg * (wi - .12), .70, top + .002))
        for x in np.linspace(-.55, .55, 23):
            d.append(rbox(.036, .012, .003, .001, 1, "inner", 0, (x, .775, top - .0065)))
        V.add("Dash", d, group="int", maxlod=1)
        V.add("Gauges", disp, group="int", maxlod=1)
        # direksiyon
        w = steering_wheel(.186, 3 if s.kind != "titan" else 4, 0, "leather2", s.letters[0])
        V.add("Steering", [q.rot("X", -24).move(*sc) for q in w], pivot=tuple(sc), group="int", maxlod=1)
        V.empty("Steering_Axis", tuple(sc + sa * .1), "Steering")
        s.steer = sc
        R24 = -24
        for sg, nm in ((-1, "GripL"), (1, "GripR")):
            h, arm, wr = hand(sg)
            c0 = np.array((sg * .186, 0, 0))
            tr = lambda q: [p.copy().rot("Z", 0).move(*c0).rot("X", R24).move(*sc) for p in q]
            pv = Part([c0, c0 + wr], []).rot("X", R24).move(*sc).v
            V.add(nm, tr(h), pivot=tuple(pv[0]), parent="Steering", group="int", maxlod=0)
            V.add(nm.replace("Grip", "Arm"), move(arm, *pv[1]), pivot=tuple(pv[1]), parent=nm, group="int", maxlod=0)
        V.empty("ElbowL", (dx - .30, s.seat_y + .02, s.floor + .52)); V.empty("ElbowR", (dx + .30, s.seat_y + .02, s.floor + .52))
        # pedallar
        for nm, x, w, h in (("PedalGas", dx + .135, .046, .105), ("PedalBrake", dx + .02, .072, .055)):
            pv = (x, .72, s.floor + .33)
            V.add(nm, move(pedal(w, h, .19), *pv), pivot=pv, group="int", maxlod=0)
        d2 = [rbox(.075, .012, .20, .005, 2, "rubber", 1).rot("X", -35).move(dx - .16, .70, s.floor + .13)]
        V.add("Dash", d2)

    def markers(s):
        V = s.V
        dx = s.driver
        eye = (dx, s.seat_y - .115, s.floor + s.P.get("eyeh", .965))
        V.empty("CabView", eye)
        V.empty("Seat", (dx, s.seat_y - .02, s.floor + .335))
        V.empty("NoseView", (0, s.fas - .45, s.hood(0, s.fas - .45)[2] + .16))
        V.empty("EnterL", (-s.hw - .55, .15, 0))
        V.empty("FootL", (dx - .06, .60, s.floor + .06)); V.empty("FootR", (dx + .10, .62, s.floor + .08))
        zh = (.80 + s.hood(0, s.fas)[2]) / 2
        V.empty("BeamL", (-.665, s.fas + .02, zh)); V.empty("BeamR", (.665, s.fas + .02, zh))
        V.empty("ExhaustTip", ((.60 if s.kind != "titan" else .48), s.tail - .20, .472 if s.kind != "titan" else .545))
        V.empty("Engine", (0, 1.4, 1.02))
        # çarpışma kutuları
        L, Z = s.fas + .13, s.tail - .10
        V.col((0, (L + Z) / 2, .80), (2 * s.hw - .06, L - Z, .42))
        V.col((0, (s.cowl[0] + s.fas) / 2, 1.09), (1.66, s.fas - s.cowl[0], .20))
        e = s.rtail if s.pickup else s.tail + .06
        V.col((0, (s.cowl[0] - .1 + e) / 2, 1.24), (1.76, s.cowl[0] - .1 - e, .46))
        V.col((0, (s.head[0] + e) / 2, 1.66), (1.52, s.head[0] - e, .40))
        if s.pickup:
            for sg in (1, -1):
                V.col((sg * .83, (s.rtail + s.tail) / 2, 1.08), (.14, s.rtail - s.tail, .24))
            V.col((0, s.tail + .05, 1.08), (1.6, .08, .24))


def _merge(ps):
    v, f, o = [], [], 0
    # tek materyal değilse ayrı bırakılmalı; amblem için satin baskın
    for p in ps:
        v.append(p.v); f += [tuple(i + o for i in q) for q in p.f]; o += len(p.v)
    return Part(np.concatenate(v), f, ps[0].mat, ps[0].lod, 1.5)


def _extrude_x(prof, x0, x1, mat, r=.01, lod=1):
    """(y, z) profilini x boyunca kenarları yuvarlatılmış katı olarak uzatır."""
    p = resample(ccw(fillet([(a, b, .02) for a, b in prof], .02, 3)), .08)
    rings = []
    for x, ins in ((x0, r), (x0 + r * .3, r * .3), (x0 + r, 0), (x1 - r, 0), (x1 - r * .3, r * .3), (x1, r)):
        q = offset2(p, ins)
        rings.append([(x, y, z) for y, z in q])
    return loft(rings, mat, True, lod)


COLORS = {
    "Ranger": dict(paint=dict(c=(.022, .042, .020), r=.52, m=.15), accent=dict(c=(.75, .22, .02)), leather=dict(c=(.17, .088, .042)), softlight=dict(c=(.13, .125, .115)), _accent=(255, 128, 38)),
    "Titan": dict(paint=dict(c=(.058, .062, .068), r=.26, m=.55, scratch=.25), leather=dict(c=(.17, .085, .042)), fabric=dict(c=(.17, .085, .042), r=.5, bump=("leather", 260, .45)), softlight=dict(c=(.34, .31, .27)), _accent=(120, 205, 255)),
    "Nomad": dict(paint=dict(c=(.42, .30, .165), r=.44, m=.1), leather=dict(c=(.05, .046, .042)), softlight=dict(c=(.15, .13, .11)), accenttrim=dict(c=(.42, .30, .165), m=.1), _accent=(255, 186, 74)),
}
