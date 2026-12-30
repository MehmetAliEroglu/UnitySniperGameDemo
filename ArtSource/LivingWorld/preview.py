"""blender -b --python preview.py -- <çıktı.jpg> <px> <örnek> <sahne json>
sahne: {"cam":[x,y,z], "to":[..], "lens":28, "sun":[yükseklik,açı,güç], "ground":"Grass", "items":[[grup, ad, x,y,z,yaw(,ölçek)]...], "lamps":[[x,y,z,güç]], "skin":klasör}"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
out, px, spp, js = sys.argv[sys.argv.index("--") + 1:][:4]
sc = json.loads(js if js[0] == "{" else open(js).read()); skin = Path(sc.get("skin") or DEST / "Skin")
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
names = list(LAYERS); mats = {}


def flora(i):
    m = bpy.data.materials.new(f"Flora{i}"); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links.new; out = N["Material Output"]; N.remove(N["Principled BSDF"])
    t = N.new("ShaderNodeVertexColor"); t.layer_name = "Tint"; g = N.new("ShaderNodeGamma"); g.inputs[1].default_value = 1.5; L(t.outputs[0], g.inputs[0]); d = N.new("ShaderNodeBsdfDiffuse"); tr = N.new("ShaderNodeBsdfTranslucent"); mx = N.new("ShaderNodeMixShader"); mx.inputs[0].default_value = .35; col_ = g.outputs[0]
    a = N.new("ShaderNodeMix"); a.data_type = "RGBA"; a.blend_type = "MULTIPLY"; a.inputs[0].default_value = 1; L(col_, a.inputs[6]); L(t.outputs[1], a.inputs[7]); col_ = a.outputs[2]
    if i != 43:
        c = N.new("ShaderNodeTexImage"); c.image = bpy.data.images.load(str(DEST / "Leaf_C.png"), check_existing=True); uv = N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap"; L(uv.outputs[0], c.inputs[0]); q = N.new("ShaderNodeMix"); q.data_type = "RGBA"; q.blend_type = "MULTIPLY"; q.inputs[0].default_value = 1; L(col_, q.inputs[6]); L(c.outputs[0], q.inputs[7]); col_ = q.outputs[2]
    b = N.new("ShaderNodeBrightContrast"); L(col_, b.inputs[0]); b.inputs[1].default_value = .0; L(b.outputs[0], d.inputs[0]); L(b.outputs[0], tr.inputs[0]); L(d.outputs[0], mx.inputs[1]); L(tr.outputs[0], mx.inputs[2]); sh = mx.outputs[0]
    if i != 43:
        z = N.new("ShaderNodeBsdfTransparent"); k = N.new("ShaderNodeMixShader"); r = N.new("ShaderNodeMath"); r.operation = "GREATER_THAN"; r.inputs[1].default_value = .4; L(c.outputs[1], r.inputs[0]); L(r.outputs[0], k.inputs[0]); L(z.outputs[0], k.inputs[1]); L(sh, k.inputs[2]); sh = k.outputs[0]
    L(sh, out.inputs[0]); mats[i] = m; return m


def layer(i):
    if i in mats: return mats[i]
    if i >= 40: return flora(i)
    k = names[i]; tile, s1, s0, met = LAYERS[k]; m = bpy.data.materials.new(k); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links.new; b = N["Principled BSDF"]
    uv = N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap"; c = N.new("ShaderNodeTexImage"); c.image = bpy.data.images.load(str(skin / f"{k}_C.jpg")); n = N.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(str(skin / f"{k}_N.jpg")); n.image.colorspace_settings.name = "Non-Color"
    t = N.new("ShaderNodeVertexColor"); t.layer_name = "Tint"; g = N.new("ShaderNodeGamma"); g.inputs[1].default_value = 2.2; L(t.outputs[0], g.inputs[0]); mx = N.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1
    for q in (c, n): L(uv.outputs[0], q.inputs[0])
    L(c.outputs[0], mx.inputs[6]); L(g.outputs[0], mx.inputs[7]); a = N.new("ShaderNodeMix"); a.data_type = "RGBA"; a.blend_type = "MULTIPLY"; a.inputs[0].default_value = 1; L(mx.outputs[2], a.inputs[6]); L(t.outputs[1], a.inputs[7]); L(a.outputs[2], b.inputs["Base Color"])
    sp = N.new("ShaderNodeSeparateColor"); L(n.outputs[0], sp.inputs[0]); cb = N.new("ShaderNodeCombineColor"); L(sp.outputs[0], cb.inputs[0]); L(sp.outputs[1], cb.inputs[1]); cb.inputs[2].default_value = 1; nm = N.new("ShaderNodeNormalMap"); nm.uv_map = "UVMap"; nm.inputs[0].default_value = 1; L(cb.outputs[0], nm.inputs[1]); L(nm.outputs[0], b.inputs["Normal"])
    r = N.new("ShaderNodeMapRange"); r.inputs[3].default_value = 1 - s0 * .8; r.inputs[4].default_value = 1 - s1 * .8; L(sp.outputs[2], r.inputs[0]); L(r.outputs[0], b.inputs["Roughness"]); b.inputs["Metallic"].default_value = met; mats[i] = m; return m


lib = {}
for g in {i[0] for i in sc["items"]}:
    want = {i[1] for i in sc["items"] if i[0] == g}
    with bpy.data.libraries.load(str(SRC / (g + ".blend"))) as (a, b): b.objects = [n for n in a.objects if n in want]
    for o in b.objects:
        lib[g, o.name] = o; me = o.data; me.materials.clear()
        if g == "Wild":      # alfada gölge değil kemik ağırlığı var
            for k in me.color_attributes["Tint"].data: k.color_srgb = (*k.color_srgb[:3], 1)
        d = me.uv_layers["Layer"].data; ids = [int(d[p.loop_start].uv[0] * 64) for p in me.polygons]; use = sorted(set(ids))
        for i in use: me.materials.append(layer(i))
        me.polygons.foreach_set("material_index", [use.index(i) for i in ids])
for it in sc["items"]:
    o = lib[it[0], it[1]].copy(); scene.collection.objects.link(o); o.location = it[2:5]; o.rotation_euler = (0, 0, radians(it[5])); k = it[6] if len(it) > 6 else 1; o.scale = (k,) * 3
if sc.get("ground"):
    m = Mesh(); holes = [(it[2], it[3]) for it in sc["items"] if it[0] == "Village"]; n = 40
    for i in range(-n, n):
        for j in range(-n, n):
            x, y = i * 1.8, j * 1.8
            if any(abs(x + .9 - a) < 3.6 and abs(y + .9 - b) < 3.6 for a, b in holes): continue
            m.quad((x, y, 0), (x + 1.8, y, 0), (x + 1.8, y + 1.8, 0), (x, y + 1.8, 0), sc["ground"])
    o = build("Ground", m.q, layer(INDEX[sc["ground"]]))
gl = bpy.data.materials.new("Glass"); gl.use_nodes = True; b = gl.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (.7, .8, .82, 1); b.inputs["Roughness"].default_value = .03; b.inputs["Alpha"].default_value = .22
if sc.get("glass", True):
    P = json.loads((SRC / "Plans.json").read_text())
    for it in sc["items"]:
        nm, l = it[1].rsplit("_L", 1)
        if it[0] == "Village" and l in "01":
            for w in P[nm]["windows"]: bpy.ops.mesh.primitive_cube_add(size=1, location=(it[2] + w[0], it[3] + w[1], it[4] + w[2]), rotation=(0, 0, radians(w[3]))); o = bpy.context.object; o.scale = (w[4], .012, w[5]); o.data.materials.append(gl)
el, az, pw = sc.get("sun", [38, 215, 4.0]); s = bpy.data.lights.new("Sun", "SUN"); s.energy = pw; s.angle = .02; s.color = sc.get("suncol", (1, .93, .82)); o = bpy.data.objects.new("Sun", s); scene.collection.objects.link(o); o.rotation_euler = (radians(90 - el), 0, radians(az + 90))
for q in sc.get("lamps", []): a = bpy.data.lights.new("L", "POINT"); a.energy = q[3]; a.color = (1, .78, .52); a.shadow_soft_size = .12; o = bpy.data.objects.new("L", a); scene.collection.objects.link(o); o.location = q[:3]
w = bpy.data.worlds.new("W"); scene.world = w; w.use_nodes = True; N = w.node_tree.nodes; sk = N.new("ShaderNodeTexSky"); sk.sky_type = "HOSEK_WILKIE"; e = radians(max(el, 8)); a = radians(az); sk.sun_direction = (cos(a) * cos(e), sin(a) * cos(e), sin(e)); sk.turbidity = 3.5; w.node_tree.links.new(sk.outputs[0], N["Background"].inputs[0]); N["Background"].inputs[1].default_value = sc.get("sky", .9)
c = bpy.data.cameras.new("C"); o = bpy.data.objects.new("C", c); scene.collection.objects.link(o); scene.camera = o; o.location = sc["cam"]; o.rotation_euler = (V(sc["to"]) - V(sc["cam"])).to_track_quat("-Z", "Y").to_euler(); c.lens = sc.get("lens", 28); c.clip_start = .03
scene.render.engine = "CYCLES"; scene.cycles.samples = int(spp); scene.cycles.use_denoising = False; scene.cycles.max_bounces = 4; scene.cycles.transparent_max_bounces = 16; scene.cycles.sample_clamp_indirect = 3; scene.view_settings.view_transform = "AgX"; scene.view_settings.look = "AgX - Medium High Contrast"; scene.view_settings.exposure = sc.get("ev", 0)
scene.render.resolution_x = int(px); scene.render.resolution_y = int(int(px) * sc.get("aspect", .6)); scene.render.filepath = out; scene.render.image_settings.file_format = "JPEG"; scene.render.image_settings.quality = 92
bpy.ops.render.render(write_still=True)
