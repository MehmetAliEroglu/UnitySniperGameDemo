"""blender -b --python stage.py -- <Check.cs çıktı klasörü> <görüntü.jpg> <kamera> <before|after> [px] [örnek]
Tools/Stage/Check.cs gerçek harita kodunu çalıştırıp o kameranın çizeceği parça listesini yazar; burada aynı liste Cycles ile çizilir.
Işık, sis ve gökyüzü oyundaki değerlere yakındır ama Blender'ındır; Unity görüntüsü ayrıca doğrulanmalıdır. Uzak ağaç kartlarının yerine LOD2 kullanılır."""
import sys, json, math, random
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
from mathutils import Matrix, Vector
import shade
from shade import *
A = sys.argv[sys.argv.index("--") + 1:]; D, out, shot, new = Path(A[0]), A[1], A[2], A[3] == "after"; px, spp = int(A[4]) if len(A) > 4 else 1400, int(A[5]) if len(A) > 5 else 40
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene; shade.FROST = .62; view = json.loads((D / f"{shot}.json").read_text()); c = view["cam"]; swap = lambda p: Vector((p[0], p[2], p[1])); pos, to = swap(c["p"]), swap(c["q"]); random.seed(5)
lin = lambda c: tuple(((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in c)
M = lambda m: Matrix(((m[0], m[6], m[3], m[9]), (m[2], m[8], m[5], m[11]), (m[1], m[7], m[4], m[10]), (0, 0, 0, 1)))


def put(name, me, m): o = bpy.data.objects.new(name, me); scene.collection.objects.link(o); o.matrix_world = M(m); return o


if new:
    land = json.loads((D / "land.json").read_text()); X, Z, H, K = land["x"], land["z"], land["h"], land["mask"]; nx = len(X)
    T = G("Terrain"); geo = T.N.new("ShaderNodeNewGeometry"); P = geo.outputs["Position"]; up = T.N.new("ShaderNodeSeparateXYZ"); T.L(geo.outputs["Normal"], up.inputs[0]); mask = T.split(T.attr("Mask")[0]); ice_ = T.attr("Ice")[0]; macro, grain, speck = T.noise(P, .038), T.noise(P, .31), T.noise(P, 1.9)
    def soil(k, box=False): uv = T.scale(P, 1 / LAYERS[k][0]); return T.tex(DEST / "Skin" / f"{k}_C.jpg", uv, box=box)[0], T.split(T.tex(DEST / "Skin" / f"{k}_N.jpg", uv, True, box)[0])[2]
    def lay(a, b, f): d = T.math("SUBTRACT", b[1], a[1]); e = T.math("MULTIPLY", f, T.math("SUBTRACT", 1, f)); k = T.ramp(T.math("ADD", f, T.math("MULTIPLY", T.math("MULTIPLY", d, e), 3.2)), .12, .88); return T.mix(a[0], b[0], k), T.math("ADD", T.math("MULTIPLY", a[1], T.math("SUBTRACT", 1, k)), T.math("MULTIPLY", b[1], k))
    q = lay(soil("DryGrass"), soil("PineLitter"), T.ramp(mask[1], .35, .6)); q = lay(q, soil("Gravel"), T.ramp(mask[2], .5, .9)); rock = soil("RockFace", True); big = T.tex(DEST / "Skin" / "RockFace_C.jpg", T.scale(P, .125 / LAYERS["RockFace"][0]), box=True)[0]; rock = (T.mix(T.mix(rock[0], big, .5), (.72, .76, .84, 1), 1, "MULTIPLY"), rock[1])
    q = lay(q, rock, T.ramp(T.math("SUBTRACT", 1, up.outputs[2]), .10, .30)); e = T.math("ADD", mask[0], T.math("MULTIPLY", T.math("SUBTRACT", grain, .5), .1)); q = lay(q, soil("Gravel"), T.ramp(e, .36, .47)); q = lay(q, soil("DirtRoad"), T.ramp(e, .45, .55)); col = T.mix(q[0], (.9, .9, .9, 1), 1, "MULTIPLY")
    # Terrain.shader ile aynı kar ve buz ifadeleri
    ice = T.ramp(T.math("ADD", ice_, T.math("MULTIPLY", T.math("SUBTRACT", grain, .5), .12)), .45, .62); snow = T.math("ADD", T.math("SUBTRACT", .62 * 1.3, T.math("MULTIPLY", T.math("GREATER_THAN", mask[0], .4), T.math("MULTIPLY", mask[0], .5))), T.math("MULTIPLY", T.math("SUBTRACT", q[1], .5), .25)); snow = T.math("MULTIPLY", snow, T.ramp(up.outputs[2], .55, .9))
    snow = T.math("MULTIPLY", snow, T.math("SUBTRACT", 1, T.math("MULTIPLY", ice, T.math("MULTIPLY", T.math("SUBTRACT", 1, T.ramp(T.math("ADD", T.math("MULTIPLY", macro, .6), T.math("MULTIPLY", grain, .4)), .50, .66)), .9)))); k = T.ramp(snow, .25, .6)
    web = T.math("ABSOLUTE", T.math("SUBTRACT", T.noise(P, .23, 1), .5)); crack = T.math("SUBTRACT", 1, T.ramp(web, .002, .012)); deep = T.mix((.16, .27, .32, 1), (.38, .52, .58, 1), T.math("ADD", T.math("MULTIPLY", macro, .7), T.math("MULTIPLY", grain, .4), True)); col = T.mix(col, T.mix(deep, (.8, .88, .92, 1), T.math("MULTIPLY", crack, .8)), ice); S = soil("Snow"); col = T.mix(col, S[0], k)
    T.L(col, T.b.inputs["Base Color"]); bare = T.math("MULTIPLY", ice, T.math("SUBTRACT", 1, k)); T.L(T.math("SUBTRACT", .82, T.math("MULTIPLY", bare, .72)), T.b.inputs["Roughness"]); bp = T.N.new("ShaderNodeBump"); bp.inputs["Distance"].default_value = .035; T.L(T.mix(q[1], S[1], k), bp.inputs["Height"]); T.L(T.math("SUBTRACT", 1, T.math("MULTIPLY", bare, .95)), bp.inputs["Strength"]); T.L(bp.outputs[0], T.b.inputs["Normal"])
    v = [(X[i % nx], Z[i // nx], h) for i, h in enumerate(H)]; f = []
    for j in range(len(Z) - 1):
        for i in range(nx - 1): a = i + j * nx; f += [(a, a + 1, a + nx), (a + 1, a + nx + 1, a + nx)]
    o = surface("Land", v, f, T.m, Mask=[(*K[i:i + 3], 1) for i in range(0, len(K), 4)], Ice=[(K[i + 3],) * 3 + (1,) for i in range(0, len(K), 4)]); o.data.polygons.foreach_set("use_smooth", [True] * len(f))
    items = {}
    for k_, l in view["items"].items(): k_ = k_.replace("_L3", "_L2") if k_.startswith("Fir") else k_; items.setdefault(k_, []).extend(l)
    lib = {}
    for g in ("Alpine", "Street", "Floor", "Grove"):
        with bpy.data.libraries.load(str(SRC / (g + ".blend"))) as (a, b): b.objects = [n for n in a.objects if n in items and n != "Pane_L0"]
        for o in b.objects:
            lib[o.name] = me = o.data; me.materials.clear(); d = me.uv_layers["Layer"].data; ids = [int(d[p.loop_start].uv[0] * 64) for p in me.polygons]; use = sorted(set(ids))
            for i in use: me.materials.append(layer(i))
            me.polygons.foreach_set("material_index", [use.index(i) for i in ids])
    gl = G("Glass"); gl.b.inputs["Base Color"].default_value = (.5, .58, .6, 1); gl.b.inputs["Roughness"].default_value = .03; gl.b.inputs["Alpha"].default_value = .22; pane = bpy.data.meshes.new("Pane"); pane.from_pydata([(x, 0, z) for x, z in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5))], [], [(0, 1, 2, 3)]); pane.materials.append(gl.m)
    for k_, l in items.items():
        for m in l:
            put(k_, pane if k_ == "Pane_L0" else lib[k_], m)
            if k_.startswith("In"): light("POINT", swap(m[9:12]) + Vector((0, 0, 2.1)), 95, (1, .62, .30), .12)
else:
    j = json.loads((D / "before.json").read_text()); cache = {}
    def flat(c, glow): q = G("M"); q.b.inputs["Base Color"].default_value = (*lin(c), 1); q.b.inputs["Roughness"].default_value = .8; q.b.inputs["Emission Color"].default_value = (*lin(c), 1); q.b.inputs["Emission Strength"].default_value = 3 if glow else 0; return q.m
    for it in j["items"]:
        s = j["shapes"][it["m"]]; key = (it["m"], tuple(it["tint"] or it["c"]), it["glow"])
        if key not in cache:
            me = bpy.data.meshes.new(it["m"]); t = s["triangles"]; vs = s["v"]; me.from_pydata([(vs[i], vs[i + 2], vs[i + 1]) for i in range(0, len(vs), 3)], [], [(t[i], t[i + 2], t[i + 1]) for i in range(0, len(t), 3)])
            if s["c"] and not it["tint"] and "/box" not in it["m"]:
                cs = [tuple(x) for x in s["c"]]; use = sorted(set(cs)); [me.materials.append(flat(x, False)) for x in use]; me.polygons.foreach_set("material_index", [use.index(x) for x in cs])
            else: me.materials.append(flat((.62, .45, .30) if "/box" in it["m"] else key[1], it["glow"]))
            me.polygons.foreach_set("use_smooth", [it["m"] == "Sphere"] * len(me.polygons)); cache[key] = me
        put(it["m"], cache[key], it["w"])
light("POINT", (0, 139, 1.0), 320, (1, .55, .25), .2)
el, az = (24, 150) if new else (22, 150); a = radians(az); e = radians(el); down = Vector((sin(a) * cos(e), cos(a) * cos(e), -sin(e))); sun = light("SUN", (0, 0, 0), 2.6 if new else 2.2, lin((1, .93, .84)) if new else lin((.85, .9, 1)), .03); sun.rotation_euler = down.to_track_quat("-Z", "Y").to_euler()
fog = lin((.76, .81, .88) if new else (.80, .84, .90)); W_ = bpy.data.worlds.new("Sky"); scene.world = W_; W_.use_nodes = True; bg = W_.node_tree.nodes["Background"]; bg.inputs[1].default_value = 1.0
class S_(G):
    def __init__(o): o.N = W_.node_tree.nodes; o.L = W_.node_tree.links.new
w = S_(); tc = w.N.new("ShaderNodeTexCoord").outputs["Generated"]; sp = w.N.new("ShaderNodeSeparateXYZ"); w.L(tc, sp.inputs[0]); cloud = w.mix(tuple(x * .78 for x in fog) + (1,), tuple(x * 1.12 for x in fog) + (1,), w.ramp(w.noise(tc, 3.2, 5), .35, .7)); w.L(w.mix((*fog, 1), cloud, w.ramp(sp.outputs[2], .02, .35)) if new else w.mix((*fog, 1), (*lin((.62, .70, .80)), 1), w.ramp(sp.outputs[2], .0, .6)), bg.inputs[0])
flake = G("Flake"); flake.b.inputs["Base Color"].default_value = (.9, .93, 1, 1); flake.b.inputs["Emission Color"].default_value = (.9, .93, 1, 1); flake.b.inputs["Emission Strength"].default_value = .35; aim = (to - pos).normalized(); side = aim.cross(Vector((0, 0, 1))).normalized(); fv, ff = [], []; zoom = math.tan(radians(c["fov"] / 2))
if shot not in ("ev", "kus"):
    for _ in range(420): d = 3 + 26 * random.random(); p = pos + aim * d + side * (random.random() - .5) * d * 3.6 * zoom + side.cross(aim) * (random.random() - .5) * d * 2.1 * zoom; r_ = random.uniform(.006, .014) * (1 if zoom > .3 else .35); i = len(fv); fv += [p + side * r_ * cos(u * tau / 6) + side.cross(aim) * r_ * sin(u * tau / 6) for u in range(6)]; ff.append(tuple(range(i, i + 6)))
    surface("Flakes", fv, ff, flake.m)
cam = bpy.data.cameras.new("C"); o = bpy.data.objects.new("C", cam); scene.collection.objects.link(o); scene.camera = o; o.location = pos; o.rotation_euler = (to - pos).to_track_quat("-Z", "Y").to_euler(); cam.sensor_fit = "VERTICAL"; cam.angle = radians(c["fov"]); cam.clip_end = 4000; cam.clip_start = .05
# FogMode.ExponentialSquared
scene.view_layers[0].use_pass_z = True; scene.use_nodes = True; N = scene.node_tree.nodes; L = scene.node_tree.links.new; N.clear(); rl = N.new("CompositorNodeRLayers")
def cm(op, a, b): k = N.new("CompositorNodeMath"); k.operation = op; [L(v, k.inputs[i]) if hasattr(v, "links") else setattr(k.inputs[i], "default_value", v) for i, v in enumerate((a, b))]; return k.outputs[0]
z = rl.outputs["Depth"]; k = cm("MULTIPLY", cm("MINIMUM", z, 3000), .0042 if new else .0055); f = cm("MULTIPLY", cm("SUBTRACT", 1, cm("EXPONENT", cm("MULTIPLY", cm("MULTIPLY", k, k), -1), 0)), cm("LESS_THAN", z, 2500)); mx = N.new("CompositorNodeMixRGB"); L(f, mx.inputs[0]); L(rl.outputs[0], mx.inputs[1]); mx.inputs[2].default_value = (*fog, 1); res = mx.outputs[0]
if shot == "durbun":
    for a, b in ((.555, .555), (.0008, .555), (.555, .0008)):
        k = N.new("CompositorNodeEllipseMask"); k.mask_width = a; k.mask_height = b; m = N.new("CompositorNodeMixRGB"); L(k.outputs[0], m.inputs[0]); m.inputs[1].default_value = m.inputs[2].default_value = (.004, .005, .006, 1); L(res, m.inputs[2 if a == b else 1]); res = m.outputs[0]
fin = N.new("CompositorNodeComposite"); L(res, fin.inputs[0]); scene.render.engine = "CYCLES"; C = scene.cycles; C.samples = spp; C.use_denoising = False; C.use_fast_gi = shot != "ev"; C.fast_gi_method = "ADD"; W_.light_settings.ao_factor = .12; W_.light_settings.distance = 1.6; C.max_bounces = 4 if shot != "ev" else 6; C.transparent_max_bounces = 24; C.sample_clamp_indirect = 2.5; C.sample_clamp_direct = 12
scene.view_settings.view_transform = "AgX"; scene.view_settings.look = "AgX - Medium High Contrast"; scene.view_settings.exposure = .9 if shot == "ev" else .55; scene.render.resolution_x = px; scene.render.resolution_y = int(px * .5625); scene.render.filepath = out; scene.render.image_settings.file_format = "JPEG"; scene.render.image_settings.quality = 92
bpy.ops.render.render(write_still=True); print("[SAHNE]", shot, A[3], len(scene.objects))
