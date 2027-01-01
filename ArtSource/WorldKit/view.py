"""blender -b --factory-startup --python view.py -- <Tools/WorldKit dışa aktarımı.json> <çıktı.jpg> <px> <örnek> <kamera json>
kamera: {"cam":[x,y,z],"to":[x,y,z],"lens":28,"sun":[yükseklik,açı,güç],"items":[[grup,ad,x,y,z|null,yaw(,ölçek)]...]}   z null ise arazi yüksekliği
Kurulan dünyanın Blender'daki görüntüsü: aynı arazi, yol ve ağ verisi. Işık Blender'ındır, Unity görüntüsü değildir."""
import sys, json
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "LivingWorld"))
from kit import *
from shade import *
A = sys.argv[sys.argv.index("--") + 1:]; D = json.loads(Path(A[0]).read_text()); sc = json.loads(A[4] if A[4][0] == "{" else Path(A[4]).read_text())
HOME = Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
n, size, H = D["n"], D["size"], D["H"]; cell = size / (n - 1)


def ground(x, y):
    u, v = (x + size / 2) / cell, (y + size / 2) / cell; i, j = max(0, min(n - 2, int(u))), max(0, min(n - 2, int(v))); u -= i; v -= j; k = i + j * n
    return H[k] + (H[k + 1] - H[k]) * u + (H[k + n] - H[k]) * v if u + v < 1 else H[k + n + 1] + (H[k + n] - H[k + n + 1]) * (1 - u) + (H[k + 1] - H[k + n + 1]) * (1 - v)


T = G("Terrain"); geo = T.N.new("ShaderNodeNewGeometry"); P = geo.outputs["Position"]; up = T.N.new("ShaderNodeSeparateXYZ"); T.L(geo.outputs["Normal"], up.inputs[0]); mask = T.split(T.attr("Mask")[0]); macro, grain = T.noise(P, .038), T.noise(P, .31)
def soil(k, box=False): uv = T.scale(P, 1 / LAYERS[k][0]); return T.tex(DEST / "Skin" / f"{k}_C.jpg", uv, box=box)[0], T.split(T.tex(DEST / "Skin" / f"{k}_N.jpg", uv, True, box)[0])[2]
def lay(a, b, f): d = T.math("SUBTRACT", b[1], a[1]); e = T.math("MULTIPLY", f, T.math("SUBTRACT", 1, f)); k = T.ramp(T.math("ADD", f, T.math("MULTIPLY", T.math("MULTIPLY", d, e), 3.2)), .12, .88); return T.mix(a[0], b[0], k), T.math("ADD", T.math("MULTIPLY", a[1], T.math("SUBTRACT", 1, k)), T.math("MULTIPLY", b[1], k))
q = lay(soil("Grass"), soil("DryGrass"), T.ramp(macro, .40, .62)); q = lay(q, soil("ForestFloor"), T.ramp(mask[1], .35, .6)); q = lay(q, soil("Mud"), T.ramp(mask[2], .5, .9))
rock = soil("RockFace", True); big = T.tex(DEST / "Skin" / "RockFace_C.jpg", T.scale(P, .125 / LAYERS["RockFace"][0]), box=True)[0]; q = lay(q, (T.mix(rock[0], big, .5), rock[1]), T.ramp(T.math("SUBTRACT", 1, up.outputs[2]), .10, .30))
e = T.math("ADD", mask[0], T.math("MULTIPLY", T.math("SUBTRACT", grain, .5), .1)); q = lay(q, soil("Gravel"), T.ramp(e, .26, .40)); q = lay(q, soil("DirtRoad"), T.ramp(e, .45, .58))
T.L(q[0], T.b.inputs["Base Color"]); T.b.inputs["Roughness"].default_value = .9; bp = T.N.new("ShaderNodeBump"); bp.inputs["Distance"].default_value = .05; T.L(q[1], bp.inputs["Height"]); T.L(bp.outputs[0], T.b.inputs["Normal"])
g = D["gt"]; f = [(g[i], g[i + 2], g[i + 1]) for i in range(0, len(g), 3)]; v = D["gv"]; c = D["gc"]
o = surface("Land", [tuple(v[i:i + 3]) for i in range(0, len(v), 3)], f, T.m, Mask=[(*c[i:i + 3], 1) for i in range(0, len(c), 3)]); o.data.polygons.foreach_set("use_smooth", [True] * len(f))
w = G("Water"); w.b.inputs["Base Color"].default_value = (.03, .06, .055, 1); w.b.inputs["Roughness"].default_value = .06; wp = w.N.new("ShaderNodeNewGeometry").outputs["Position"]; b = w.N.new("ShaderNodeBump"); b.inputs["Distance"].default_value = .03; w.L(w.noise(wp, 1.4, 3), b.inputs["Height"]); w.L(b.outputs[0], w.b.inputs["Normal"])
for l in D["lines"]:
    v = [tuple(l["v"][i:i + 3]) for i in range(0, len(l["v"]), 3)]; t = [(l["t"][i], l["t"][i + 2], l["t"][i + 1]) for i in range(0, len(l["t"]), 3)]; t = [x for x in t if len(set(x)) == 3]
    me = bpy.data.meshes.new(l["k"]); me.from_pydata(v, [], t); ids = [l["c"][x[0]] for x in t]
    if l["k"] == "water": me.materials.append(w.m)
    else:
        use = sorted(set(ids)); [me.materials.append(layer(i)) for i in use]; me.polygons.foreach_set("material_index", [use.index(i) for i in ids]); uv = me.uv_layers.new(name="UVMap"); me.uv_layers.new(name="Layer"); ca = me.color_attributes.new(name="Tint", type="FLOAT_COLOR", domain="POINT"); ca.data.foreach_set("color", [c for i in range(len(v)) for c in (*l["q"][i * 3:i * 3 + 3], 1)]); uv.data.foreach_set("uv", [c for p in me.loops for c in l["uv"][p.vertex_index * 2:p.vertex_index * 2 + 2]])
    me.update(); scene.collection.objects.link(bpy.data.objects.new(l["k"], me))
items = list(sc.get("items", [])); known = {}
for p in [HOME / "Front.blend", HOME.parent / "LivingWorld/Alpine.blend"]:
    if p.exists():
        with bpy.data.libraries.load(str(p)) as (a, b): known[p] = set(a.objects)
def find(nm): return next((p for p, s in known.items() if nm in s), None)
for m in D.get("mod", []):
    nm = m[0] + "_L0"
    if find(nm): items.append([find(nm), nm, *m[1:4], -m[4]])
items = [[(HOME if i[0] in ("Front",) else SRC) / (i[0] + ".blend") if isinstance(i[0], str) else i[0], *i[1:]] for i in items]; lib = {}
for g in {i[0] for i in items}:
    want = {i[1] for i in items if i[0] == g}
    with bpy.data.libraries.load(str(g)) as (a, b): b.objects = [x for x in a.objects if x in want]
    for o in b.objects:
        lib[g, o.name.split(".")[0]] = o; me = o.data; me.materials.clear(); d = me.uv_layers["Layer"].data; ids = [int(d[p.loop_start].uv[0] * 64) for p in me.polygons]; use = sorted(set(ids)); [me.materials.append(layer(i)) for i in use]; me.polygons.foreach_set("material_index", [use.index(i) for i in ids])
for i in items:
    if (i[0], i[1]) not in lib: print("YOK", i[1]); continue
    o = lib[i[0], i[1]].copy(); scene.collection.objects.link(o); o.location = (i[2], i[3], ground(i[2], i[3]) + (i[7] if len(i) > 7 else 0) if i[4] is None else i[4]); o.rotation_euler = (0, 0, radians(i[5])); k = i[6] if len(i) > 6 else 1; o.scale = (k,) * 3
el, az, pw = sc.get("sun", [34, 215, 3.6]); s = light("SUN", (0, 0, 0), pw, (1, .92, .80), .012); s.rotation_euler = (radians(90 - el), 0, radians(az + 90))
W = bpy.data.worlds.new("W"); scene.world = W; W.use_nodes = True; N = W.node_tree.nodes; sk = N.new("ShaderNodeTexSky"); sk.sky_type = "HOSEK_WILKIE"; e = radians(max(el, 8)); a = radians(az); sk.sun_direction = (cos(a) * cos(e), sin(a) * cos(e), sin(e)); sk.turbidity = 3.2; W.node_tree.links.new(sk.outputs[0], N["Background"].inputs[0]); N["Background"].inputs[1].default_value = .8
cam, to = list(sc["cam"]), list(sc["to"])
for p in (cam, to):
    if len(p) > 3: p[2] = ground(p[0], p[1]) + p[3]
c = bpy.data.cameras.new("C"); o = bpy.data.objects.new("C", c); scene.collection.objects.link(o); scene.camera = o; o.location = cam[:3]; o.rotation_euler = (V(to[:3]) - V(cam[:3])).to_track_quat("-Z", "Y").to_euler(); c.lens = sc.get("lens", 28); c.clip_end = 4000; c.clip_start = .05
scene.view_layers[0].use_pass_z = True; scene.use_nodes = True; N = scene.node_tree.nodes; L = scene.node_tree.links.new; N.clear(); rl = N.new("CompositorNodeRLayers"); k = N.new("CompositorNodeMapRange"); k.inputs[1].default_value = 150; k.inputs[2].default_value = 1500; k.inputs[3].default_value = 0; k.inputs[4].default_value = .35; k.use_clamp = True; L(rl.outputs["Depth"], k.inputs[0]); mx = N.new("CompositorNodeMixRGB"); L(k.outputs[0], mx.inputs[0]); L(rl.outputs[0], mx.inputs[1]); mx.inputs[2].default_value = (.52, .62, .74, 1); L(mx.outputs[0], N.new("CompositorNodeComposite").inputs[0])
scene.render.engine = "CYCLES"; C = scene.cycles; C.samples = int(A[3]); C.use_denoising = False; C.max_bounces = 3; C.transparent_max_bounces = 12; C.sample_clamp_indirect = 3
scene.view_settings.view_transform = "AgX"; scene.view_settings.look = "AgX - Medium High Contrast"; scene.view_settings.exposure = sc.get("ev", .2); scene.render.resolution_x = int(A[2]); scene.render.resolution_y = int(int(A[2]) * sc.get("aspect", .5625)); scene.render.filepath = A[1]; scene.render.image_settings.file_format = "JPEG"; scene.render.image_settings.quality = 90
bpy.ops.render.render(write_still=True)
