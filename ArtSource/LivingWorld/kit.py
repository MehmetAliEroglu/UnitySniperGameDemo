"""Yapı ve eşya modelleme çekirdeği (Blender 4.3.2). X sağ, Y kuzey, Z yukarı, metre.
Her yüz: yüzey katmanı (layers.py), renk çarpanı ve metre ölçekli UV taşır. UV1 = katman numarası."""
import bpy, math, random, json, sys
from math import sin, cos, pi, tau, radians, tan, atan2, hypot
from mathutils import Vector as V, Matrix
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from layers import LAYERS, INDEX

SRC = Path(__file__).resolve().parent
DEST = SRC.parents[1] / "Assets/_Game/LivingWorld/Resources/Living"
T = dict(white=(1, 1, 1), cream=(1, .95, .84), ochre=(1, .80, .52), rose=(1, .78, .68), sage=(.80, .90, .74), sky=(.76, .86, .95), grey=(.72, .72, .72),
         dark=(.28, .28, .29), black=(.09, .09, .095), oak=(.86, .68, .50), walnut=(.52, .38, .28), pine=(1, .86, .66), ash=(.95, .90, .80), red=(.62, .16, .12), green=(.22, .36, .27),
         teal=(.20, .40, .42), navy=(.16, .22, .34), blue=(.27, .42, .60), yellow=(.90, .66, .16), orange=(.86, .42, .13), brass=(.90, .68, .34), steel=(.66, .68, .70), leather=(.42, .24, .15),
         linen=(.92, .88, .78), olive=(.40, .42, .27), rust=(.60, .34, .22), brown=(.45, .32, .23), mint=(.70, .86, .78))


def col(c):
    return T[c] if isinstance(c, str) else c


class Mesh:
    """lo..hi: yüzün çizileceği LOD aralığı"""
    def __init__(self):
        self.q = []       # (noktalar, uv, katman, renk, ao, düz, lo, hi)
        self.solid = []   # çarpışma yüzleri
        self.items = []   # (ad, min, max): yerleşim denetimi
        self.M = Matrix()
        self.range = (0, 3)
        self.ao = 1.0
        self.rig = None      # p -> (ağırlık, faz): renk alfası ve UV1.y
        self.nrm = None      # p -> normal: yaprak kümelerinde küresel gölgeleme

    # ---------------------------------------------------------------- yüzler
    def face(self, pts, mat, tint="white", uv=None, smooth=False, lod=None, ao=None):
        P = [self.M @ V(p) for p in pts]
        if uv is None:
            n = V()
            for i in range(len(P)):
                n += P[i].cross(P[(i + 1) % len(P)])
            if n.length < 1e-10:
                return
            n.normalize()
            if abs(n.z) > .97:
                a, b = V((1, 0, 0)), V((0, 1, 0))
            else:
                a = V((0, 0, 1)).cross(n).normalized(); b = n.cross(a)
            uv = [(p.dot(a), p.dot(b)) for p in P]
        s = LAYERS[mat][0] if mat in LAYERS else 1
        self.q.append((P, [(u / s, v / s) for u, v in uv], INDEX[mat], col(tint), self.ao if ao is None else ao, smooth, *(lod or self.range), [self.rig(p) for p in P] if self.rig else None, [self.nrm(p) for p in P] if self.nrm else None))

    def quad(self, a, b, c, d, mat, tint="white", **k): self.face([a, b, c, d], mat, tint, **k)

    def box(self, c, s, mat, tint="white", rot=(0, 0, 0), bev=0, lod=None, ao=None, solid=False, skip="", item=None, along=None):
        """c merkez, s boyut. bev pah (yalnız LOD0). Doku, uzun eksene paralel akar (ahşap/metal için)."""
        x, y, z = (abs(q) / 2 for q in s)
        R = Matrix.Translation(V(c)) @ (Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X"))
        old = self.M; self.M = old @ R
        ax = along if along is not None else max(range(3), key=lambda i: s[i])
        off = random.random() * 3
        lo, hi = lod or self.range
        streak = mat in ("WoodBeam", "WoodFloor", "MetalPainted", "WoodPlank", "BarkBirch")

        def f(p, u, v, n):
            # u, v: yüzün iki ekseni. Damar ax eksenini izler.
            if streak and ax in (u, v):
                w = v if ax == u else u
                uvs = [(q[ax] + off, q[w] + off * .37 + .31 * n) for q in p]
            elif streak:
                uvs = [(q[u] + off, q[v] + off) for q in p]
            else:
                uvs = None
            self.face(p, mat, tint, uv=uvs, lod=(l0, l1), ao=ao)
        bevs = [(lo, lo, bev), (lo + 1, hi, 0)] if bev and lo == 0 and hi > 0 else [(lo, hi, bev if hi == 0 else 0)]
        for l0, l1, b in bevs:
            if l0 > l1:
                continue
            b = min(b, x * .9, y * .9, z * .9)
            X, Y, Z = x - b, y - b, z - b
            for k, (name, p, u, v) in enumerate((
                    ("+x", [(x, -Y, -Z), (x, Y, -Z), (x, Y, Z), (x, -Y, Z)], 1, 2), ("-x", [(-x, Y, -Z), (-x, -Y, -Z), (-x, -Y, Z), (-x, Y, Z)], 1, 2),
                    ("+y", [(X, y, -Z), (-X, y, -Z), (-X, y, Z), (X, y, Z)], 0, 2), ("-y", [(-X, -y, -Z), (X, -y, -Z), (X, -y, Z), (-X, -y, Z)], 0, 2),
                    ("+z", [(-X, -Y, z), (X, -Y, z), (X, Y, z), (-X, Y, z)], 0, 1), ("-z", [(-X, Y, -z), (X, Y, -z), (X, -Y, -z), (-X, -Y, -z)], 0, 1))):
                if name not in skip:
                    f(p, u, v, k)
            if b:
                for sx in (-1, 1):
                    for sy in (-1, 1):
                        p = [(sx * x, sy * Y, -Z), (sx * X, sy * y, -Z), (sx * X, sy * y, Z), (sx * x, sy * Y, Z)]
                        f(p if sx * sy > 0 else p[::-1], 0, 2, 7)
                        p = [(sx * x, sy * Y, Z), (sx * X, sy * y, Z), (sx * X, sy * Y, z)]; f(p if sx * sy > 0 else p[::-1], 0, 1, 8)
                        p = [(sx * x, sy * Y, -Z), (sx * X, sy * y, -Z), (sx * X, sy * Y, -z)]; f(p if sx * sy < 0 else p[::-1], 0, 1, 8)
                    for sz in (-1, 1):
                        p = [(sx * x, -Y, sz * Z), (sx * x, Y, sz * Z), (sx * X, Y, sz * z), (sx * X, -Y, sz * z)]
                        f(p if sx * sz > 0 else p[::-1], 1, 2, 9)
                        p = [(-X, sx * y, sz * Z), (X, sx * y, sz * Z), (X, sx * Y, sz * z), (-X, sx * Y, sz * z)]
                        f(p if sx * sz < 0 else p[::-1], 0, 2, 9)
        if solid:
            for p in self.corners(x, y, z):
                self.solid.append([self.M @ V(q) for q in p])
        if item:
            pts = [self.M @ V((i * x, j * y, k * z)) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]
            self.items.append((item, V(map(min, zip(*pts))), V(map(max, zip(*pts)))))
        self.M = old

    @staticmethod
    def corners(x, y, z):
        return [[(x, -y, -z), (x, y, -z), (x, y, z), (x, -y, z)], [(-x, y, -z), (-x, -y, -z), (-x, -y, z), (-x, y, z)], [(x, y, -z), (-x, y, -z), (-x, y, z), (x, y, z)],
                [(-x, -y, -z), (x, -y, -z), (x, -y, z), (-x, -y, z)], [(-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)], [(-x, y, -z), (x, y, -z), (x, -y, -z), (-x, -y, -z)]]

    def block(self, c, s, rot=0):
        """Yalnız çarpışma kutusu"""
        R = Matrix.Translation(V(c)) @ Matrix.Rotation(rot, 4, "Z")
        for p in self.corners(*(q / 2 for q in s)):
            self.solid.append([self.M @ R @ V(q) for q in p])

    def tube(self, pts, r, mat, tint="white", n=10, lod=None, caps=True, close=False, flat=False, vert=False):
        """Yol boyunca boru; r sayı ya da liste."""
        P = [V(p) for p in pts]; k = len(P); r = r if isinstance(r, (list, tuple)) else [r] * k
        lo, hi = lod or self.range
        ref = None; rings = []; L = [0]
        for i in range(k):
            if close: d = P[(i + 1) % k] - P[i - 1]
            else: d = P[min(i + 1, k - 1)] - P[max(i - 1, 0)]
            d = d.normalized() if d.length > 1e-9 else V((0, 0, 1))
            if ref is None: ref = d.orthogonal().normalized()
            ref = (ref - d * ref.dot(d)); ref = ref.normalized() if ref.length > 1e-6 else d.orthogonal().normalized()
            b = d.cross(ref); rings.append((P[i], ref.copy(), b))
            if i: L.append(L[-1] + (P[i] - P[i - 1]).length)
        for l in range(lo, hi + 1):
            m = max(3, round(n / (1, 1.6, 2.6, 3.4)[l]))
            R = [[p + (u * cos(tau * j / m) + w * sin(tau * j / m)) * r[i] for j in range(m)] for i, (p, u, w) in enumerate(rings)]
            for i in range(k if close else k - 1):
                ii = (i + 1) % k; l1 = L[ii] if ii else L[-1] + (P[0] - P[-1]).length
                for j in range(m):
                    jj = (j + 1) % m; c = tau * max(r[i], r[ii], .001)
                    ua, ub = c * j / m, c * (j + 1) / m
                    uv = [(ua, L[i]), (ub, L[i]), (ub, l1), (ua, l1)]
                    if not vert: uv = [(b, a) for a, b in uv]
                    self.face([R[i][j], R[i][jj], R[ii][jj], R[ii][j]], mat, tint, uv, not flat, (l, l))
            if caps and not close:
                self.face(R[0][::-1], mat, tint, lod=(l, l)); self.face(R[-1], mat, tint, lod=(l, l))

    def lathe(self, c, prof, mat, tint="white", n=16, lod=None, axis="Z", flat=False, item=None):
        """prof: (yarıçap, yükseklik)"""
        lo, hi = lod or self.range
        old = self.M
        self.M = old @ Matrix.Translation(V(c)) @ {"Z": Matrix(), "X": Matrix.Rotation(pi / 2, 4, "Y"), "Y": Matrix.Rotation(-pi / 2, 4, "X")}[axis]
        for l in range(lo, hi + 1):
            m = max(4, round(n / (1, 1.6, 2.4, 3.2)[l])); h = 0
            for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
                dh = hypot(r1 - r0, z1 - z0); rr = max(r0, r1)
                for j in range(m):
                    a, b = tau * j / m, tau * (j + 1) / m
                    p = [(r0 * cos(a), r0 * sin(a), z0), (r0 * cos(b), r0 * sin(b), z0), (r1 * cos(b), r1 * sin(b), z1), (r1 * cos(a), r1 * sin(a), z1)]
                    uv = [(rr * a, h), (rr * b, h), (rr * b, h + dh), (rr * a, h + dh)]
                    if r0 < 1e-5: p.pop(0); uv.pop(0)
                    elif r1 < 1e-5: p.pop(); uv.pop()
                    self.face(p, mat, tint, uv, not flat, (l, l))
                h += dh
        if item:
            r = max(p[0] for p in prof); pts = [self.M @ V((i * r, j * r, z)) for i in (-1, 1) for j in (-1, 1) for z in (prof[0][1], prof[-1][1])]
            self.items.append((item, V(map(min, zip(*pts))), V(map(max, zip(*pts)))))
        self.M = old

    def pillow(self, c, s, mat, tint="white", puff=.5, n=8, rot=(0, 0, 0), lod=None):
        """Yastık / minder: süperelips hacim"""
        x, y, z = (q / 2 for q in s); lo, hi = lod or self.range
        old = self.M; self.M = old @ Matrix.Translation(V(c)) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X")
        pw = lambda t, e: math.copysign(abs(t) ** e, t)
        for l in range(lo, hi + 1):
            nn = max(2, (n, n * 2 // 3, 3, 2)[l]); m = nn * 4; e = .28 + .25 * puff; ez = .55
            pt = lambda i, j: (x * pw(cos(-pi / 2 + pi * i / nn), ez) * pw(cos(tau * j / m), e), y * pw(cos(-pi / 2 + pi * i / nn), ez) * pw(sin(tau * j / m), e), z * pw(sin(-pi / 2 + pi * i / nn), .8))
            for i in range(nn):
                for j in range(m):
                    p = [pt(i, j), pt(i, j + 1), pt(i + 1, j + 1), pt(i + 1, j)]
                    if i == 0: p.pop(0)
                    elif i == nn - 1: p.pop()
                    self.face(p, mat, tint, None, True, (l, l))
        self.M = old

    # ---------------------------------------------------------------- duvar
    def wall(self, a, b, z0, z1, out, inn, holes=(), th=.22, tout="white", tin="cream", top=None, solid=True, lod=None, caps=True):
        """a->b yönünde duvar; dış yüz sağda (b-a'nın sağı). holes: (s0, s1, z0, z1). top: s -> üst kenar (üçgen kalkan)."""
        a, b = V((*a, 0)), V((*b, 0)); L = (b - a).length; t = (b - a) / L; n = V((t.y, -t.x, 0))
        P = lambda s, z, k: a + t * s + V((0, 0, z)) - n * k
        S = sorted({0, L, *[max(0, min(L, x)) for h in holes for x in h[:2]]}); Z = sorted({z0, z1, *[max(z0, min(z1, x)) for h in holes for x in h[2:]]})
        lo, hi = lod or self.range
        inside = lambda s, z: any(h[0] < s < h[1] and h[2] < z < h[3] for h in holes)
        for i in range(len(S) - 1):
            for j in range(len(Z) - 1):
                if inside((S[i] + S[i + 1]) / 2, (Z[j] + Z[j + 1]) / 2):
                    continue
                s0, s1, y0, y1 = S[i], S[i + 1], Z[j], Z[j + 1]
                self.face([P(s0, y0, 0), P(s1, y0, 0), P(s1, y1, 0), P(s0, y1, 0)], out, tout, lod=(lo, hi))
                if inn: self.face([P(s1, y0, th), P(s0, y0, th), P(s0, y1, th), P(s1, y1, th)], inn, tin, lod=(lo, min(hi, 2)))
                if solid: self.solid.append([P(s0, y0, 0), P(s1, y0, 0), P(s1, y1, 0), P(s0, y1, 0)]); self.solid.append([P(s1, y0, th), P(s0, y0, th), P(s0, y1, th), P(s1, y1, th)])
        if top:
            q = [(s, top(s)) for s in sorted({0, L, L / 2})]
            pts = [P(0, z1, 0), P(L, z1, 0)] + [P(s, z, 0) for s, z in reversed(q) if z > z1 + 1e-4]
            self.face(pts, out, tout, lod=(lo, hi)); self.solid.append(pts)
            pts = [p - n * th for p in reversed(pts)]
            if inn: self.face(pts, inn, tin, lod=(lo, min(hi, 2)))
            self.solid.append(pts)
        elif caps:
            self.face([P(0, z1, 0), P(L, z1, 0), P(L, z1, th), P(0, z1, th)], out, tout, lod=(lo, hi))
        for s0, s1, y0, y1 in holes:   # söve içleri
            m, tn = (inn or out), (tin if inn else tout); k = dict(lod=(lo, min(hi, 1)), ao=.8)
            self.face([P(s0, y0, 0), P(s1, y0, 0), P(s1, y0, th), P(s0, y0, th)], m, tn, **k); self.face([P(s1, y1, 0), P(s0, y1, 0), P(s0, y1, th), P(s1, y1, th)], m, tn, **k)
            self.face([P(s0, y1, 0), P(s0, y0, 0), P(s0, y0, th), P(s0, y1, th)], m, tn, **k); self.face([P(s1, y0, 0), P(s1, y1, 0), P(s1, y1, th), P(s1, y0, th)], m, tn, **k)
        return P

    # ---------------------------------------------------------------- çıktı
    def objects(self, name, mat, dec=None):
        out = []
        for l in range(4):
            fs = [q for q in self.q if q[6] <= l <= q[7]]
            if not fs:
                fs = [q for q in self.q if q[6] <= 2 <= q[7]] or self.q
            out.append(build(f"{name}_L{l}", fs, mat))
        s = self.solid or [q[0] for q in self.q if q[6] <= 2 <= q[7]]
        out.append(build(f"{name}_LC", [(p, [(0, 0)] * len(p), 0, (1, 1, 1), 1, False) for p in s], mat))
        return out


def build(nm, fs, mat):
    vs, idx, uv, uv1, colr, sm, faces, nr = {}, [], [], [], [], [], [], []; custom = any(len(f) > 9 and f[9] for f in fs)
    for f in fs:
        P, U, lay, c, ao, smooth = f[:6]
        ids = []
        for p in P:
            k = (round(p.x, 4), round(p.y, 4), round(p.z, 4))
            if k not in vs: vs[k] = len(vs)
            ids.append(vs[k])
        clean = [i for i in range(len(ids)) if ids[i] != ids[i - 1]]
        if len({ids[i] for i in clean}) < 3 or len({ids[i] for i in clean}) != len(clean): continue
        faces.append([ids[i] for i in clean]); sm.append(smooth)
        for i in clean:
            g = f[8][i] if len(f) > 8 and f[8] else (ao, .5)
            uv += U[i]; uv1 += ((lay + .5) / 64, g[1]); colr += (*c, g[0]); nr.append(f[9][i] if custom and f[9] else None)
    m = bpy.data.meshes.new(nm); m.from_pydata(list(vs), [], faces); 
    m.uv_layers.new(name="UVMap").data.foreach_set("uv", uv); m.uv_layers.new(name="Layer").data.foreach_set("uv", uv1)
    ca = m.color_attributes.new(name="Tint", type="FLOAT_COLOR", domain="CORNER"); ca.data.foreach_set("color", colr)
    m.polygons.foreach_set("use_smooth", sm)
    m.set_sharp_from_angle(angle=radians(50))
    if custom:
        base = [V(q.vector) for q in m.corner_normals]; m.normals_split_custom_set([tuple(n) if n else tuple(b) for n, b in zip(nr, base)])
    m.materials.append(mat); m.update()
    o = bpy.data.objects.new(nm, m); bpy.context.scene.collection.objects.link(o)
    return o


def material(skin):
    """Blender önizlemesi: her katman için ayrı malzeme yerine UV1'e göre seçim yapılmaz; render sırasında yüzler ayrılır."""
    m = bpy.data.materials.new("Living"); return m


def export(group, objs):
    for nm, p in (("North", (0, 1, 0)), ("Up", (0, 0, 1))):
        o = bpy.data.objects.new(nm, None); bpy.context.scene.collection.objects.link(o); o.location = p
    f = str(DEST / (group + ".fbx"))
    bpy.ops.export_scene.fbx(filepath=f, use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP", colors_type="LINEAR", mesh_smooth_type="OFF")
    rep = {}
    for o in objs:
        o.data.calc_loop_triangles(); rep[o.name] = len(o.data.loop_triangles)
    (SRC / (group + ".json")).write_text(json.dumps(rep, indent=1, sort_keys=True))
    print("[KIT]", group, len(objs), "mesh", sum(rep.values()), "üçgen", flush=True)
    return rep
