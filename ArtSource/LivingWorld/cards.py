"""blender -b --python cards.py -- [Alpine] : 15 ağaç x 8 yön uzak kart atlası. Card_C.png (renk+alfa), Card_N.jpg (ağaç uzayında normal)"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
import flora, numpy as np
from PIL import Image
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; names = list(LAYERS); mats = {}; mode = None; ice = "Alpine" in sys.argv; src, key, tail, col0, sz = ("Alpine", "Fir", "Frost", 10, 2048) if ice else ("Grove", "Tree", "Card", 0, 4096)
if ice: import alpine
with bpy.data.libraries.load(str(SRC / (src + ".blend"))) as (a, b): b.objects = [n for n in a.objects if n.startswith(key) and n.endswith("_L0")]


def make(i, normal):
    m = bpy.data.materials.new(f"{i}{normal}"); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links.new; N.remove(N["Principled BSDF"]); em = N.new("ShaderNodeEmission"); tex = N.new("ShaderNodeTexImage"); tex.image = bpy.data.images.load(str(DEST / "Leaf_C.png" if i >= 40 else DEST / "Skin" / f"{names[i]}_C.jpg"), check_existing=True); uv = N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap"; L(uv.outputs[0], tex.inputs[0])
    if normal:
        g = N.new("ShaderNodeNewGeometry"); t = N.new("ShaderNodeVectorTransform"); t.vector_type = "NORMAL"; t.convert_from = "WORLD"; t.convert_to = "OBJECT"; L(g.outputs["Normal"], t.inputs[0]); q = N.new("ShaderNodeVectorMath"); q.operation = "MULTIPLY_ADD"; q.inputs[1].default_value = q.inputs[2].default_value = (.5, .5, .5); L(t.outputs[0], q.inputs[0]); L(q.outputs[0], em.inputs[0])
    else:
        v = N.new("ShaderNodeVertexColor"); v.layer_name = "Tint"; g = N.new("ShaderNodeGamma"); g.inputs[1].default_value = 1.5 if i >= 40 else 2.2; L(v.outputs[0], g.inputs[0]); c = g.outputs[0]
        for o in (tex.outputs[0], v.outputs[1]): x = N.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1; L(c, x.inputs[6]); L(o, x.inputs[7]); c = x.outputs[2]
        L(c, em.inputs[0])
    s = em.outputs[0]
    if i >= 40: z = N.new("ShaderNodeBsdfTransparent"); k = N.new("ShaderNodeMixShader"); r = N.new("ShaderNodeMath"); r.operation = "GREATER_THAN"; r.inputs[1].default_value = .35; L(tex.outputs[1], r.inputs[0]); L(r.outputs[0], k.inputs[0]); L(z.outputs[0], k.inputs[1]); L(s, k.inputs[2]); s = k.outputs[0]
    L(s, N["Material Output"].inputs[0]); return m


use = {}
for o in b.objects:
    me = o.data; d = me.uv_layers["Layer"].data; ids = [int(d[p.loop_start].uv[0] * 64) for p in me.polygons]; use[o.name] = sorted(set(ids)); me.polygons.foreach_set("material_index", [use[o.name].index(i) for i in ids]); t = int(o.name[len(key):-3]); H = alpine.FIR[t][0] if ice else flora.height(t); t += col0; k = 1 / (1.1 * H)
    for v in range(8): c = o.copy(); sc.collection.objects.link(c); c.scale = (k,) * 3; c.location = (t + .5, 0, v + .04 / 1.1); c.rotation_euler = (0, 0, -pi / 2 - v * pi / 4)
cam = bpy.data.cameras.new("C"); o = bpy.data.objects.new("C", cam); sc.collection.objects.link(o); sc.camera = o; cam.type = "ORTHO"; cam.ortho_scale = 16; o.location = (8, -20, 4); o.rotation_euler = (pi / 2, 0, 0)
sc.render.engine = "CYCLES"; sc.cycles.samples = 10; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 0; sc.cycles.transparent_max_bounces = 64; sc.render.film_transparent = True; sc.view_settings.view_transform = "Raw"; sc.render.resolution_x = sz; sc.render.resolution_y = sz // 2; sc.render.image_settings.file_format = "OPEN_EXR"; sc.render.image_settings.color_depth = "16"; sc.render.image_settings.color_mode = "RGBA"
R = []
for nrm in (False, True):
    for ob in b.objects:
        ob.data.materials.clear()
        for i in use[ob.name]:
            if (i, nrm) not in mats: mats[i, nrm] = make(i, nrm)
            ob.data.materials.append(mats[i, nrm])
    f = f"/tmp/{tail}{int(nrm)}.exr"; sc.render.filepath = f; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(f, check_existing=False); im.colorspace_settings.name = "Non-Color"; p = np.empty(sz * sz * 2, np.float32); im.pixels.foreach_get(p); R.append(p.reshape(sz // 2, sz, 4)[::-1])
from scipy import ndimage as nd
A = R[0][..., 3]; un = [q[..., :3] / np.maximum(q[..., 3:], 1e-3) for q in R]; ix = nd.distance_transform_edt(A < .3, return_distances=False, return_indices=True); C, Nn = (q[ix[0], ix[1]] for q in un)
srgb = np.where(C <= .0031308, C * 12.92, 1.055 * np.clip(C, 1e-6, 1) ** (1 / 2.4) - .055)
Image.fromarray(np.dstack([np.clip(srgb, 0, 1) * 255, np.clip(A, 0, 1) * 255]).astype(np.uint8)).save(DEST / f"{tail}_C.png", optimize=True); Image.fromarray((np.clip(Nn, 0, 1) * 255).astype(np.uint8)).save(DEST / f"{tail}_N.jpg", quality=92)
bg = Image.new("RGB", (sz, sz // 2), (120, 140, 165)); q = Image.open(DEST / f"{tail}_C.png"); bg.paste(q, mask=q.split()[3]); bg.resize((1500, 750)).save(f"/tmp/{tail}.jpg"); print("[CARD] tamam", float((A > .5).mean()))
