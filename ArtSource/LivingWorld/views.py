"""blender -b --python views.py -- <çıktı klasörü> <sahne> [px] [örnek]
C#'ın ürettiği Reference.json yerleşimini gerçek mesh, doku ve arazi katmanlarıyla Cycles'ta çizer. Her sahne ayrı süreç.
Işık, gökyüzü ve pus Blender'ındır; oyundaki görüntü Unity'de ayrıca doğrulanmalıdır."""
import sys, json, math, random
from mathutils import Vector
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
A = sys.argv[sys.argv.index("--") + 1:]; out, shot = Path(A[0]), A[1]; px, spp = int(A[2]) if len(A) > 2 else 1400, int(A[3]) if len(A) > 3 else 48
w = json.loads((SRC / "Reference.json").read_text()); n = w["n"]; s = n + 1; cell = w["size"] / n; H = w["height"]; plans = json.loads((SRC / "Plans.json").read_text()); random.seed(93); names = list(LAYERS)


def height(x, y):
    u, v = (x + w["size"] / 2) / cell, (y + w["size"] / 2) / cell; u = min(max(u, 0), n - .001); v = min(max(v, 0), n - .001); i = int(u) + s * int(v); a, b = u % 1, v % 1
    return .01 * (H[i] * (1 - a - b) + H[i + 1] * a + H[i + s] * b if a + b < 1 else H[i + 1] * (1 - b) + H[i + s] * (1 - a) + H[i + s + 1] * (a + b - 1))


g = lambda x, y, h: (x, y, height(x, y) + h)
drops = [f for f in w["falls"] if f[4]]; lane = w["lane"]
VIEWS = {   # konum, hedef, lens, kip
    "01-map": ((0, -611, 789), (0, 0, 36), 33, "day"), "02-woods": (g(-211, 202, 1.74), g(-227, 234, 2.9), 28, "day"), "03-town": (g(-316, 56, 3.0), g(-309, 100, 4.0), 25, "day"),
    "04-river": (g(-60, -84, 4.2), g(-36, -52, .4), 34, "day"), "05-valley": ((262, -309, 142), (-80, 90, 29), 38, "day"), "06-room": None, "07-rain": (g(-279, 331, 2.6), g(-270, 354, 4.2), 27, "rain"),
    "08-dusk": ((-97, -123, 29), (-24, 2, 18), 40, "dusk"), "09-night": (g(-278, 332, 2.3), g(-268, 354, 4.2), 25, "night"), "10-scope": ((-204, 252, 94), (-250, 354, 24), 151, "scope"),
    "11-falls": None}
homes = [i for i in w["items"] if i[0] in plans]
if shot == "06-room": h = next(i for i in homes if i[0] == "Archive"); view = ((h[1] + 2.9, h[2] - 2.6, h[3] + 1.75), (h[1] - 2.2, h[2] + 1.0, h[3] + 1.05), 19, "room")
elif shot == "11-falls":     # çağlayanın tümünü gören, önünde ağaç ve sırt olmayan en iyi nokta
    d = math.copysign(1, drops[0][2] - drops[0][0]); xm, zm = (drops[0][0] + drops[-1][2]) / 2, (drops[0][1] + drops[-1][3]) / 2; best = None
    trees = [i for i in w["items"] if i[0].startswith(("Tree", "Shrub")) and abs(i[1] - xm) < 60 and abs(i[2] - lane) < 60]
    for k in range(400):
        an, m, up = random.uniform(-1.1, 1.1), random.uniform(11, 26), random.uniform(1.7, 4.5); c = (xm + d * m * cos(an), lane + m * sin(an)); e = height(*c) + up; bad = 6 * sum(i[0][0] == "T" and math.hypot(i[1] - c[0], i[2] - c[1]) < 6 for i in trees) + abs(m - 15) * .04 + up * .12
        for f in drops:
            t = ((f[0] + f[2]) / 2, lane, (f[1] + f[3]) / 2)
            for j in range(1, 20):
                u = j / 20; x, y, z = c[0] + (t[0] - c[0]) * u, c[1] + (t[1] - c[1]) * u, e + (t[2] - e) * u
                if height(x, y) > z + .1 and u < .93: bad += .5
            for i in trees:
                u = ((i[1] - c[0]) * (t[0] - c[0]) + (i[2] - c[1]) * (t[1] - c[1])) / ((t[0] - c[0]) ** 2 + (t[1] - c[1]) ** 2)
                if -.05 < u < 1 and math.hypot(c[0] + (t[0] - c[0]) * u - i[1], c[1] + (t[1] - c[1]) * u - i[2]) < (4.6 if i[0][0] == "T" else 1.0): bad += 1
        if best is None or bad < best[0]: best = (bad, c, e)
    print("[VIEW] çağlayan noktası", best); view = ((*best[1], best[2]), (xm, lane, zm - .4), 27, "day")
else: view = VIEWS[shot]
pos, to, lens, mode = Vector(view[0]), Vector(view[1]), view[2], view[3]; aim = (to - pos).normalized(); night, dusk, rain, room = (mode == k for k in ("night", "dusk", "rain", "room")); far = shot == "01-map"
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene; wet = .75 if rain else 0


class G:        # küçük düğüm yazım yardımcısı
    def __init__(o, name): o.m = bpy.data.materials.new(name); o.m.use_nodes = True; o.N = o.m.node_tree.nodes; o.L = o.m.node_tree.links.new; o.b = o.N["Principled BSDF"]
    def put(o, sock, v): o.L(v, sock) if hasattr(v, "links") else setattr(sock, "default_value", v)
    def math(o, op, a, b=0, c=False): k = o.N.new("ShaderNodeMath"); k.operation = op; k.use_clamp = c; o.put(k.inputs[0], a); o.put(k.inputs[1], b); return k.outputs[0]
    def mix(o, a, b, f, mode="MIX"): k = o.N.new("ShaderNodeMix"); k.data_type = "RGBA"; k.blend_type = mode; k.clamp_factor = True; o.put(k.inputs[0], f); o.put(k.inputs[6], a); o.put(k.inputs[7], b); return k.outputs[2]
    def ramp(o, v, lo, hi): k = o.N.new("ShaderNodeMapRange"); k.interpolation_type = "SMOOTHSTEP"; o.put(k.inputs[0], v); k.inputs[1].default_value = lo; k.inputs[2].default_value = hi; return k.outputs[0]
    def attr(o, name): k = o.N.new("ShaderNodeAttribute"); k.attribute_name = name; return k.outputs
    def split(o, c): k = o.N.new("ShaderNodeSeparateColor"); o.L(c, k.inputs[0]); return k.outputs
    def noise(o, vec, scale, detail=2): k = o.N.new("ShaderNodeTexNoise"); k.inputs["Scale"].default_value = scale; k.inputs["Detail"].default_value = detail; o.L(vec, k.inputs["Vector"]); return k.outputs[0]
    def tex(o, path, uv, data=False, box=False):
        k = o.N.new("ShaderNodeTexImage"); k.image = bpy.data.images.load(str(path), check_existing=True); o.L(uv, k.inputs[0])
        if data: k.image.colorspace_settings.name = "Non-Color"
        if box: k.projection = "BOX"; k.projection_blend = .25
        return k.outputs
    def scale(o, vec, f): k = o.N.new("ShaderNodeVectorMath"); k.operation = "SCALE"; o.L(vec, k.inputs[0]); k.inputs[3].default_value = f; return k.outputs[0]


mats = {}


def flora(i):
    q = G(f"Flora{i}"); N, L = q.N, q.L; out_ = N["Material Output"]; N.remove(q.b); at = q.attr("Tint"); c = N.new("ShaderNodeGamma"); L(at[0], c.inputs[0]); c.inputs[1].default_value = 1.5; col = q.mix(c.outputs[0], (1.35, 1.35, 1.35, 1), 1, "MULTIPLY"); alpha = None
    if i != 43: uv = N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap"; t = q.tex(DEST / "Leaf_C.png", uv.outputs[0]); col = q.mix(col, t[0], 1, "MULTIPLY"); alpha = q.math("GREATER_THAN", t[1], .42)
    d, tr, mx = N.new("ShaderNodeBsdfDiffuse"), N.new("ShaderNodeBsdfTranslucent"), N.new("ShaderNodeMixShader"); mx.inputs[0].default_value = .35; L(col, d.inputs[0]); L(col, tr.inputs[0]); L(d.outputs[0], mx.inputs[1]); L(tr.outputs[0], mx.inputs[2]); sh = mx.outputs[0]
    if alpha: z, k = N.new("ShaderNodeBsdfTransparent"), N.new("ShaderNodeMixShader"); L(alpha, k.inputs[0]); L(z.outputs[0], k.inputs[1]); L(sh, k.inputs[2]); sh = k.outputs[0]
    L(sh, out_.inputs[0]); return q.m


def layer(i):
    if i in mats: return mats[i]
    if i >= 40: mats[i] = flora(i); return mats[i]
    k = names[i]; tile, s1, s0, met = LAYERS[k]; q = G(k); uv = q.N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap"; c = q.tex(DEST / "Skin" / f"{k}_C.jpg", uv.outputs[0]); d = q.split(q.tex(DEST / "Skin" / f"{k}_N.jpg", uv.outputs[0], True)[0]); at = q.attr("Tint"); gm = q.N.new("ShaderNodeGamma"); q.L(at[0], gm.inputs[0]); gm.inputs[1].default_value = 2.2
    col = q.mix(c[0], gm.outputs[0], 1, "MULTIPLY"); col = q.mix(col, (.66, .66, .66, 1), wet * (1 - met), "MULTIPLY"); q.L(col, q.b.inputs["Base Color"]); cb = q.N.new("ShaderNodeCombineColor"); q.L(d[0], cb.inputs[0]); q.L(d[1], cb.inputs[1]); cb.inputs[2].default_value = 1; nm = q.N.new("ShaderNodeNormalMap"); nm.uv_map = "UVMap"; q.L(cb.outputs[0], nm.inputs[1]); q.L(nm.outputs[0], q.b.inputs["Normal"])
    r = q.N.new("ShaderNodeMapRange"); r.inputs[3].default_value = (1 - s0 * .8) * (1 - wet * .5); r.inputs[4].default_value = (1 - s1 * .8) * (1 - wet * .55); q.L(d[2], r.inputs[0]); q.L(r.outputs[0], q.b.inputs["Roughness"]); q.b.inputs["Metallic"].default_value = met; mats[i] = q.m; return q.m


def surface(name, v, f, m, **attrs):
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.materials.append(m)
    for k, c in attrs.items(): me.color_attributes.new(k, "FLOAT_COLOR", "POINT").data.foreach_set("color", [x for t in c for x in t])
    o = bpy.data.objects.new(name, me); scene.collection.objects.link(o); return o


# arazi: oyundaki Terrain.shader ile aynı katman sırası (biyom 1)
T = G("Terrain"); geo = T.N.new("ShaderNodeNewGeometry"); P = geo.outputs["Position"]; up = T.N.new("ShaderNodeSeparateXYZ"); T.L(geo.outputs["Normal"], up.inputs[0]); mask = T.split(T.attr("Mask")[0]); macro, grain = T.noise(P, .038), T.noise(P, .31)


def soil(k, box=False):
    uv = T.scale(P, 1 / LAYERS[k][0]); return T.tex(DEST / "Skin" / f"{k}_C.jpg", uv, box=box)[0], T.split(T.tex(DEST / "Skin" / f"{k}_N.jpg", uv, True, box)[0])[2]


def lay(a, b, f):   # yükseklik karışımı
    d = T.math("SUBTRACT", b[1], a[1]); e = T.math("MULTIPLY", f, T.math("SUBTRACT", 1, f)); k = T.ramp(T.math("ADD", f, T.math("MULTIPLY", T.math("MULTIPLY", d, e), 3.2)), .12, .88); return T.mix(a[0], b[0], k), T.math("ADD", T.math("MULTIPLY", a[1], T.math("SUBTRACT", 1, k)), T.math("MULTIPLY", b[1], k))


L_ = list(LAYERS); q = soil(L_[1]); vary = T.math("ADD", T.math("MULTIPLY", T.math("SUBTRACT", macro, .5), .34), T.math("MULTIPLY", T.math("SUBTRACT", grain, .5), .3))
q = lay(q, soil(L_[2]), T.ramp(T.math("ADD", mask[1], vary), .30, .62)); q = lay(q, soil(L_[4]), T.math("MULTIPLY", T.ramp(T.math("ADD", T.math("MULTIPLY", macro, .5), T.math("MULTIPLY", grain, .5)), .53, .66), .8)); q = lay(q, soil(L_[6]), T.ramp(mask[2], .3, .8))
def cliff():      # Terrain.shader: uzakta ikinci ölçek ve eğik tabakalar
    r = soil(L_[14], True); big = T.tex(DEST / "Skin" / f"{L_[14]}_C.jpg", T.scale(P, .125 / LAYERS[L_[14]][0]), box=True)[0]; away = T.ramp(T.N.new("ShaderNodeCameraData").outputs["View Distance"], 45, 190); c = T.mix(r[0], big, T.math("MULTIPLY", away, .72))
    fold = T.N.new("ShaderNodeCombineXYZ"); T.L(T.math("ADD", T.math("MULTIPLY", T.noise(P, .045), 16), T.math("MULTIPLY", T.noise(P, .13), 4)), fold.inputs[2]); bent = T.N.new("ShaderNodeVectorMath"); T.L(P, bent.inputs[0]); T.L(fold.outputs[0], bent.inputs[1]); k = T.N.new("ShaderNodeVectorMath"); k.operation = "MULTIPLY"; T.L(bent.outputs[0], k.inputs[0]); k.inputs[1].default_value = (.012, .017, .21); return T.mix(c, T.mix((.62, .62, .62, 1), (1.18, 1.16, 1.12, 1), T.ramp(T.noise(k.outputs[0], 1.6, 3), .3, .7)), T.math("ADD", .2, T.math("MULTIPLY", T.ramp(T.noise(P, .02), .4, .62), .8)), "MULTIPLY"), r[1]
q = lay(q, cliff(), T.ramp(T.math("SUBTRACT", 1, up.outputs[2]), .10, .30)); e = T.math("ADD", mask[0], T.math("MULTIPLY", T.math("SUBTRACT", grain, .5), .1)); q = lay(q, soil(L_[6]), T.ramp(e, .36, .47)); q = lay(q, soil(L_[12]), T.ramp(e, .45, .55)); q = lay(q, soil(L_[11]), T.ramp(e, .70, .80))
flat = T.ramp(up.outputs[2], .97, .995); pool = T.math("MULTIPLY", T.ramp(T.math("ADD", grain, T.math("SUBTRACT", .5, T.math("MULTIPLY", q[1], .5))), .60, .68), T.math("MULTIPLY", flat, wet), True) if rain else 0
col = T.mix(q[0], T.mix((.8, .8, .8, 1), (1.12, 1.12, 1.12, 1), macro), 1, "MULTIPLY"); col = T.mix(col, (.55, .55, .55, 1), wet, "MULTIPLY"); T.L(col, T.b.inputs["Base Color"]); bp = T.N.new("ShaderNodeBump"); bp.inputs["Distance"].default_value = .05; T.L(q[1], bp.inputs["Height"]); T.L(bp.outputs[0], T.b.inputs["Normal"])
if rain: bp.inputs["Strength"].default_value = 1; T.L(T.math("SUBTRACT", 1, pool), bp.inputs["Strength"]); T.L(T.math("SUBTRACT", .55, T.math("MULTIPLY", pool, .52)), T.b.inputs["Roughness"])
else: T.b.inputs["Roughness"].default_value = .86
half = w["size"] / 2; v = [(i % s * cell - half, i // s * cell - half, H[i] * .01 - (.0 if not w["water"][i] else 0)) for i in range(s * s)]; cel = {}
for h in homes:
    if plans[h[0]]["cellar"]: cel[round((h[1] + half) / cell), round((h[2] + half) / cell)] = 1
extra, faces = [], []
for j in range(n):
    for i in range(n):
        a, b, c, d = j * s + i, j * s + i + 1, j * s + s + i, j * s + s + i + 1; hit = next(((x, y) for x in (0, 1) for y in (0, 1) if (i + x, j + y) in cel), None)
        if not hit: faces += [(a, b, c), (b, d, c)]; continue
        x, y = hit; K = [a, b, c, d]; o, p, r, u = K[x + 2 * y], K[1 - x + 2 * y], K[1 - x + 2 * (1 - y)], K[x + 2 * (1 - y)]; sx, sy = 1 - 2 * x, 1 - 2 * y; e = len(v) + len(extra); extra += [((v[o][0] + sx * 3.6, v[o][1], v[o][2]), o), ((v[o][0] + sx * 3.6, v[o][1] + sy * 3.2, v[o][2]), o), ((v[o][0], v[o][1] + sy * 3.2, v[o][2]), o)]
        for t in ((e, p, r), (e, r, e + 1), (e + 1, r, u), (e + 1, u, e + 2)): faces.append(t if sx * sy > 0 else t[::-1])
road = lambda i: (0, .54, .75, 1)[w["road"][i]]; M = [(road(i), w["cover"][i] / 255, 1.0 if w["water"][i] else 0, 1) for i in range(s * s)]
surface("Land", v + [k[0] for k in extra], faces, T.m, Mask=M + [M[k[1]] for k in extra])

# su: sığda berrak, derinde koyu
W = G("Water"); wp = W.N.new("ShaderNodeNewGeometry").outputs["Position"]; bp = W.N.new("ShaderNodeBump"); bp.inputs["Distance"].default_value = .05; bp.inputs["Strength"].default_value = .5; W.L(W.noise(wp, 1.6, 4), bp.inputs["Height"]); W.L(bp.outputs[0], W.b.inputs["Normal"]); W.b.inputs["Base Color"].default_value = (.012, .04, .034, 1); W.b.inputs["Roughness"].default_value = .06; W.b.inputs["Alpha"].default_value = .80
wv, wf, idx = [], [], {}
for j in range(n):
    for i in range(n):
        k = [j * s + i, j * s + i + 1, j * s + s + i + 1, j * s + s + i]
        if any(w["water"][x] for x in k):
            for x in k:
                if x not in idx: idx[x] = len(wv); wv.append((v[x][0], v[x][1], x // s * .06))
            wf.append([idx[x] for x in k])
if wv: surface("River", wv, wf, W.m)
F = G("Foam"); fu = F.attr("Tint")[0]; F.b.inputs["Base Color"].default_value = (.82, .88, .9, 1); F.b.inputs["Roughness"].default_value = .25; sp = F.split(fu); mp = F.N.new("ShaderNodeCombineXYZ"); F.L(F.math("MULTIPLY", sp[0], 9), mp.inputs[0]); F.L(F.math("MULTIPLY", sp[1], 1.3), mp.inputs[1]); st = F.noise(mp.outputs[0], 2.2, 4); F.L(F.math("MULTIPLY", F.ramp(F.math("ADD", st, F.math("MULTIPLY", sp[2], .22)), .42, .72), .92), F.b.inputs["Alpha"])
for k, f in enumerate(w["falls"]):
    d = math.copysign(1, f[2] - f[0]); rows = 14 if f[4] else 1; fv, ft, ff = [], [], []
    for r in range(rows + 1):
        dr = (f[1] - f[3]) * r / rows; x = f[0] + d * .745 * math.sqrt(dr) if f[4] else (f[0] - (d * .8 if k and w["falls"][k - 1][4] and not r else 0) if not r else f[2]); y = f[1] - dr
        for j in range(11): fv.append((x + (.1 * math.sin(j * 1.7) * min(1, dr) if f[4] else 0), lane + (j / 5 - 1) * 1.5 * (1 + .12 * r / rows if f[4] else 1), y)); ft.append((j / 10, dr if f[4] else x % 7, 1 if f[4] else .55, 1))
        if r: ff += [((r - 1) * 11 + j, (r - 1) * 11 + j + 1, r * 11 + j + 1, r * 11 + j) for j in range(10)]
    surface("Fall", fv, ff, F.m, Tint=ft)

# yerleşim
items = [i[:6] for i in w["items"]]
if not far and not room:       # LivingRegion.Thicken karşılığı (yalnız görsel)
    for k, x, y, h, a, t in [i for i in items if i[0].startswith("Grass") or i[0] in ("Litter", "Twig", "Moss")]:
        if (x - pos.x) ** 2 + (y - pos.y) ** 2 > 52 ** 2: continue
        for j in range(9 if k[0] == "G" else 3):
            an, d = random.random() * 6.28, cell * (.06 + random.random() * .36); u, q = x + cos(an) * d, y + sin(an) * d; c = round((u + half) / cell) + s * round((q + half) / cell)
            if 0 <= c < s * s and not w["water"][c] and not w["road"][c] and not any(abs(u - b[1]) < 5 and abs(q - b[2]) < 5 for b in homes): items.append([f"Grass{random.randrange(15)}" if k[0] == "G" and j % 3 == 2 else k, u, q, height(u, q) - .03, random.random() * 360, t * (.7 + random.random() * .5)])
group = {}
for k in ("Village", "Grove", "Floor", "Rooms", "Street"): group.update({m: k for m in json.loads((SRC / f"{k}.json").read_text())}) if isinstance(json.loads((SRC / f"{k}.json").read_text()), dict) else None
SMALL = ("Grass", "Shrub", "Flower", "Cap", "Moss", "Ivy", "Litter", "Log", "Stump", "Twig", "Pebble"); ROOMS = ("G", "U", "Attic", "Cellar", "Bunker"); draw = []; glass = []
lampsN = 0; fov = .60 if lens < 40 else .75 if lens < 66 else .965
for k, x, y, h, a, t in items:
    p = Vector((x, y, h)); d = (p - pos).length; r = k in ROOMS[2:] or k[0] in "GU" and k[1].isupper()
    if room and d > 22: continue
    if d > 26 and not far and (p - pos).normalized().dot(aim) < fov: continue
    if k.startswith(SMALL) and d > (75 if lens < 100 else 160) * (0 if far else 1): continue
    if r and d > (55 if lens < 100 else 170): continue
    e = d / (4 if lens > 100 else 1); l = 0 if e < 34 else 1 if e < 110 else 2
    draw.append((k, p, a, t, 0 if r and l < 2 else l))
    if k in plans:
        if plans[k]["door"] is True and l < 2 and not room: draw.append(("Door", p + Vector((-.94, -3.51, .14)), 0, 1, l))
        if l < 2: glass += [(p + Vector(q[:3]), q[3], q[4], q[5], q[8]) for q in plans[k]["windows"]]
        if (night or dusk) and d < 110 and k not in ("Ruin", "Barn"):
            for q in range(plans[k]["floors"]):
                if random.random() < .7: draw.append(("*", p + Vector((0, -.4, 2.3 + 3.1 * q)), 60 if night else 90, (1, .62, .28), .15))
    if k == "Lamp" and night and d < 90: draw.append(("*", p + Vector((0, -.75, 4.2)), 260, (1, .62, .3), .12))
need = {f"{k}_L{l}" for k, _, _, _, l in draw if k != "*"}; lib = {}
for f in ("Village", "Grove", "Floor", "Rooms", "Street"):
    with bpy.data.libraries.load(str(SRC / (f + ".blend"))) as (a, b): b.objects = [m for m in a.objects if m in need]
    for o in b.objects:
        lib[o.name] = o; me = o.data; me.materials.clear(); d = me.uv_layers["Layer"].data; ids = [int(d[p.loop_start].uv[0] * 64) for p in me.polygons]; use = sorted(set(ids))
        for i in use: me.materials.append(layer(i))
        me.polygons.foreach_set("material_index", [use.index(i) for i in ids])


def light(kind, p, power, col, r):
    a = bpy.data.lights.new(kind, kind); a.energy = power; a.color = col; o = bpy.data.objects.new(kind, a); scene.collection.objects.link(o); o.location = p
    if kind == "SUN": a.angle = r
    else: a.shadow_soft_size = r
    return o


for k, p, a, t, l in draw:
    if k == "*": light("POINT", p, a, t, l); continue
    o = lib[f"{k}_L{l}"].copy(); scene.collection.objects.link(o); o.location = p; o.rotation_euler = (0, 0, -radians(a)); o.scale = (t,) * 3
gl = G("Glass"); gl.b.inputs["Base Color"].default_value = (.5, .58, .6, 1); gl.b.inputs["Roughness"].default_value = .03; gl.b.inputs["Alpha"].default_value = .22; cube = bpy.data.meshes.new("Pane"); cube.from_pydata([(x, 0, z) for x, z in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5))], [], [(0, 1, 2, 3)]); cube.materials.append(gl.m)
for p, yaw, a, b, home in glass: o = bpy.data.objects.new("Pane", cube); scene.collection.objects.link(o); o.location = p; o.rotation_euler = (0, 0, radians(yaw)); o.scale = (a, 1, b)
el, az, pw, sc = {"night": (38, 150, .10, (.5, .66, 1)), "dusk": (13, 150, 8, (1, .52, .25)), "rain": (55, 230, .35, (.85, .92, 1))}.get(mode, (36, {"05-valley": 200, "11-falls": 300 if w["falls"][0][2] > w["falls"][0][0] else 240}.get(shot, 236), 5, (1, .90, .76)))
if room: light("AREA", pos + Vector((-2.4, 1.6, 1.0)), 60, (1, .82, .6), 1.4)
light("SUN", (0, 0, 0), pw, sc, .012 if not rain else .4).rotation_euler = (radians(90 - el), 0, radians(az + 90)); W_ = bpy.data.worlds.new("Sky"); scene.world = W_; W_.use_nodes = True; bg = W_.node_tree.nodes["Background"]
if mode in ("day", "scope", "room", "dusk"):
    sk = W_.node_tree.nodes.new("ShaderNodeTexSky"); sk.sky_type = "HOSEK_WILKIE"; e = radians(max(el, 6)); a = radians(az); sk.sun_direction = (cos(a) * cos(e), sin(a) * cos(e), sin(e)); sk.turbidity = 4 if not dusk else 6; W_.node_tree.links.new(sk.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = 1.7 if not dusk else 2.2
else: bg.inputs[0].default_value = (.07, .12, .24, 1) if night else (.50, .57, .64, 1); bg.inputs[1].default_value = .5 if night else 1.3
if rain:
    rm = G("Rain"); rm.b.inputs["Base Color"].default_value = (.8, .85, .9, 1); rm.b.inputs["Alpha"].default_value = .28; rm.b.inputs["Emission Color"].default_value = (.7, .78, .85, 1); rm.b.inputs["Emission Strength"].default_value = .45; rm.b.inputs["Specular IOR Level"].default_value = 0; rv, rf = [], []; side = aim.cross(Vector((0, 0, 1))).normalized()
    for _ in range(5200): d = 1.5 + random.random() ** .6 * 22; p = pos + aim * d + side * (random.random() - .5) * d * 1.5 + Vector((0, 0, (random.random() - .4) * d)); i = len(rv); rv += [p, p + side * .0035, p + side * .02 + Vector((0, 0, .34))]; rf.append((i, i + 1, i + 2))
    surface("Rain", rv, rf, rm.m)
cam = bpy.data.cameras.new("C"); o = bpy.data.objects.new("C", cam); scene.collection.objects.link(o); scene.camera = o; o.location = pos; o.rotation_euler = (to - pos).to_track_quat("-Z", "Y").to_euler(); cam.lens = lens; cam.clip_end = 4000; cam.clip_start = .05
scene.view_layers[0].use_pass_z = True; scene.use_nodes = True; N = scene.node_tree.nodes; L = scene.node_tree.links.new; N.clear(); rl = N.new("CompositorNodeRLayers"); fin = N.new("CompositorNodeComposite"); fd = N.new("CompositorNodeMapRange"); fd.use_clamp = True; L(rl.outputs["Depth"], fd.inputs[0]); fd.inputs[1].default_value = 900 if far else 20; fd.inputs[2].default_value = 2600 if far else 240 if rain else 420 if night else 1100; fd.inputs[4].default_value = 0 if room else .72 if night else .93 if rain else .34 if dusk else .30
mx = N.new("CompositorNodeMixRGB"); L(fd.outputs[0], mx.inputs[0]); L(rl.outputs[0], mx.inputs[1]); mx.inputs[2].default_value = (.008, .016, .04, 1) if night else (.70, .36, .20, 1) if dusk else (.40, .46, .52, 1) if rain else (.52, .62, .74, 1); res = mx.outputs[0]
if mode == "scope":
    for a, b in ((.577, .577), (.0008, .577), (.577, .0008)):
        k = N.new("CompositorNodeEllipseMask"); k.mask_width = a; k.mask_height = b; m = N.new("CompositorNodeMixRGB"); L(k.outputs[0], m.inputs[0]); m.inputs[1].default_value = m.inputs[2].default_value = (.004, .005, .006, 1); L(res, m.inputs[2 if a == b else 1]); res = m.outputs[0]
L(res, fin.inputs[0]); scene.render.engine = "CYCLES"; C = scene.cycles; C.samples = spp; C.use_denoising = False; C.use_fast_gi = not room; C.fast_gi_method = "ADD"; W_.light_settings.ao_factor = .025 if night else .16 if rain else .30; W_.light_settings.distance = 1.6; C.max_bounces = 4 if not room else 6; C.transparent_max_bounces = 64 if rain else 24; C.sample_clamp_indirect = 2.5; C.sample_clamp_direct = 12
scene.view_settings.view_transform = "AgX"; scene.view_settings.look = "AgX - Medium High Contrast"; scene.view_settings.exposure = 1.6 if night else .8 if rain else 1.3 if room else .95 if dusk or shot in ("02-woods", "11-falls") else .45
scene.render.resolution_x = px; scene.render.resolution_y = int(px * .5625); scene.render.filepath = str(out / f"{shot}.jpg"); scene.render.image_settings.file_format = "JPEG"; scene.render.image_settings.quality = 92; print("[VIEW]", shot, len(draw), "örnek", flush=True)
bpy.ops.render.render(write_still=True)
