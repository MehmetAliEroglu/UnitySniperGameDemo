"""blender -b --python dump.py -- <çıktı.json> : Check.cs için model adları, sınırlar ve çarpışma üçgenleri (Unity eksenlerinde)"""
import bpy, json, re, sys
from pathlib import Path
from mathutils import Matrix
P = Path(__file__).resolve().parents[2]; A = P / "ArtSource/LivingWorld"; out = {}
def pack(o, full, m, conv):
    me = o.data; v = [conv(m @ p.co) for p in me.vertices]
    if not full: lo, hi = [min(p[i] for p in v) for i in range(3)], [max(p[i] for p in v) for i in range(3)]; return dict(v=[round(q, 4) for q in lo + hi], t=[])
    me.calc_loop_triangles(); return dict(v=[round(c, 4) for p in v for c in p], t=[i for t in me.loop_triangles for i in t.vertices])
for g in ("Alpine", "Street", "Floor", "Grove"):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(A / (g + ".blend"))) as (a, b): b.objects = [n for n in a.objects if "_L" in n]
    for o in b.objects: out[f"Living/{g}/{o.name}"] = pack(o, o.name.endswith("_LC"), Matrix(), lambda p: (p.x, p.z, p.y))
def ascii_fbx(path):
    s = path.read_text(errors="replace"); arr = lambda k, c=float: [[c(x) for x in m.split(",") if x.strip()] for m in re.findall(k + r": \*\d+ \{\s*a: ([^}]*)\}", s)]; V, F, M = arr("Vertices"), arr("PolygonVertexIndex", int), arr("Materials", int); assert len(V) == len(F) == 1, path
    v = V[0]; q = [c for i in range(0, len(v), 3) for c in (-v[i], v[i + 1], v[i + 2])]; t, c, face = [], [], []; col = [[float(x) for x in m] for m in re.findall(r'Material: \d+.*?"DiffuseColor", "Color", "", "A",([\d.]+),([\d.]+),([\d.]+)', s, re.S)]; k = 0
    for i in F[0]:
        face.append(i if i >= 0 else -i - 1)
        if i < 0:
            mat = col[M[0][k if len(M[0]) > 1 else 0]] if M and col else [.8] * 3; k += 1
            for j in range(1, len(face) - 1): t += [face[0], face[j + 1], face[j]]; c.append(mat)
            face = []
    return dict(v=q, t=t, c=c)
for d, names in (("Nature", ["tree_pineTallA", "tree_pineTallB", "tree_pineTallC", "tree_pineTallD", "tree_pineRoundA", "tree_pineRoundC", "campfire_logs", "log_stack"] + ["rock_large" + c for c in "ABCDEF"] + ["stone_large" + c for c in "ABC"]), ("Survival", ["box", "box-large"])):
    for n in names:
        f_ = P / "Assets/Resources/Models" / d / (n + ".fbx")
        if f_.read_bytes()[:1] == b";": out[f"Models/{d}/{n}"] = ascii_fbx(f_); continue
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=str(P / "Assets/Resources/Models" / d / (n + ".fbx")))
        v, t = [], []; col = []
        for o in bpy.data.objects:
            if o.type != "MESH": continue
            q = pack(o, True, o.matrix_world, lambda p: (-p.x, p.z, -p.y)); k = len(v) // 3; v += q["v"]; t += [i + k for i in q["t"]]
            for f in o.data.loop_triangles: m = o.data.materials[f.material_index] if o.data.materials else None; b = m and m.node_tree and m.node_tree.nodes.get("Principled BSDF"); col.append([round(c, 3) for c in (b.inputs[0].default_value[:3] if b else (.8, .8, .8))])
        out[f"Models/{d}/{n}"] = dict(v=v, t=t, c=col)
json.dump(out, open(sys.argv[-1], "w")); print("DUMP", len(out))
