"""Araç nesne kaydı, UV/bake, LOD üretimi ve FBX dışa aktarma."""
import os, time
import bpy
import numpy as np
from vb_geo import Part, flat, mirror, tri_count
import vb_mat as M

LOD_RATIO = {1: .42, 2: .13, 3: .035}
LOG = lambda *a: print("[VB]", *a, flush=True)


class Vehicle:
    def __init__(self, name):
        self.name = name
        self.nodes = {}     # ad -> dict(parts, pivot, group, parent, src, isolate, maxlod)
        self.empties = {}   # ad -> (konum, ebeveyn)
        self.cols = []
        self.override = {}
        self.built = {}

    def add(self, name, parts, pivot=(0, 0, 0), group="ext", parent=None, isolate=False, maxlod=3):
        parts = [p for p in flat(parts) if len(p.f)]
        if name in self.nodes:
            self.nodes[name]["parts"] += parts
            return
        self.nodes[name] = dict(parts=parts, pivot=tuple(pivot), group=group, parent=parent, src=None, isolate=isolate, maxlod=maxlod)

    def clone(self, name, src, pivot=None, mir=False, parent=None):
        """Aynı atlas UV'sini paylaşan kopya. mir: X'te aynalanır (sağ -> sol)."""
        s = self.nodes[src]
        p = pivot or ((-s["pivot"][0], s["pivot"][1], s["pivot"][2]) if mir else s["pivot"])
        self.nodes[name] = dict(parts=None, pivot=tuple(p), group=s["group"], parent=parent, src=src, mir=mir, isolate=False, maxlod=s["maxlod"])

    def empty(self, name, pos, parent=None):
        self.empties[name] = (tuple(pos), parent)

    def col(self, center, size):
        self.cols.append((tuple(center), tuple(size)))


def ex(v):
    """Araç uzayı -> Blender dışa aktarma uzayı (Z etrafında 180°): Unity'de +Z ileri, +X sağ olur."""
    v = np.asarray(v, float)
    return v * np.array([-1, -1, 1.0])


def make_mesh(name, parts, pivot, mats, mir=False):
    V, F, mi, lod, dens, sm, uvs = [], [], [], [], [], [], []
    slots = []
    off = 0
    piv = np.array(pivot, float)
    for p in parts:
        v = p.v - piv
        V.append(ex(v))
        if p.mat not in slots:
            slots.append(p.mat)
        s = slots.index(p.mat)
        for q in p.f:
            F.append(tuple(i + off for i in q))
            mi.append(s); lod.append(p.lod); dens.append(p.dens); sm.append(p.smooth)
            uvs += [(-1, -1)] * len(q) if p.uv is None else [tuple(p.uv[i]) for i in q]
        off += len(v)
    me = bpy.data.meshes.new(name)
    me.from_pydata(np.concatenate(V).tolist(), [], F)
    for s in slots:
        me.materials.append(mats[s])
    me.polygons.foreach_set("material_index", mi)
    me.polygons.foreach_set("use_smooth", sm)
    a = me.attributes.new("lodmax", "INT", "FACE"); a.data.foreach_set("value", lod)
    a = me.attributes.new("dens", "FLOAT", "FACE"); a.data.foreach_set("value", dens)
    ul = me.uv_layers.new(name="UVMap")
    ul.data.foreach_set("uv", np.array(uvs, float).ravel())
    me.set_sharp_from_angle(angle=np.radians(36))
    me.update()
    return me


def link(name, data, loc=(0, 0, 0), parent=None):
    o = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    if parent:
        o.parent = parent
    return o


def only(o):
    for x in bpy.context.selected_objects:
        x.select_set(False)
    o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = o


def get_uv(me):
    a = np.empty(len(me.loops) * 2)
    me.uv_layers["UVMap"].data.foreach_get("uv", a)
    return a.reshape(-1, 2)


def setup_render(samples=16):
    s = bpy.context.scene
    s.render.engine = "CYCLES"
    s.cycles.device = "CPU"
    s.cycles.samples = samples
    s.cycles.use_denoising = False
    s.cycles.use_adaptive_sampling = False
    s.render.threads_mode = "AUTO"
    return s


def build_lod0(V, dirt=1.0):
    """LOD0 nesnelerini kaynak materyallerle sahneye kurar."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if not bpy.context.scene.world:
        bpy.context.scene.world = bpy.data.worlds.new("W")
    used = {}
    for n in V.nodes.values():
        for p in n["parts"] or []:
            used.setdefault((p.mat, n["group"]), 1)
    mats = {"ext": {}, "int": {}}
    for (m, g) in used:
        if m in M.SPECIAL:
            nm = M.SPECIAL[m]
            mt = bpy.data.materials.get(nm) or bpy.data.materials.new(nm)
            mats["ext"][m] = mats["int"][m] = mt
        else:
            mats[g][m] = M.make_source(m, V.override.get(m), dirt, interior=(g == "int"))
    for name, n in V.nodes.items():
        if n["src"]:
            continue
        n["mesh"] = make_mesh(name, n["parts"], n["pivot"], mats[n["group"]])
    for name, n in V.nodes.items():
        if n["src"]:
            s = V.nodes[n["src"]]
            me = s["mesh"].copy()
            me.name = name
            if n.get("mir"):
                mirror_mesh(me)
            xf(n, me)
            n["mesh"] = me
        n["obj"] = link(name, n["mesh"], ex(n["pivot"]))
    total = sum(sum(len(p.vertices) - 2 for p in n["mesh"].polygons) for n in V.nodes.values())
    LOG(V.name, "LOD0 üçgen:", total)
    return total


def xf(n, me):
    """Klona özgü döndürme/ölçek (stepne)."""
    if n.get("rotz") or n.get("scale"):
        from mathutils import Matrix
        me.transform(Matrix.Rotation(np.radians(n.get("rotz", 0)), 4, "Z") @ Matrix.Scale(n.get("scale", 1), 4))
        me.update()


def mirror_mesh(me):
    from mathutils import Matrix
    me.transform(Matrix.Diagonal((-1, 1, 1, 1)))
    me.flip_normals()
    me.update()


def unwrap_bake(V, group, res, out, samples=(12, 32, 8), margin=.0022):
    """Benzersiz nesneleri tek atlas'a açar, bake eder ve UV'leri nesnelere geri yazar."""
    t0 = time.time()
    names = [k for k, n in V.nodes.items() if n["group"] == group and not n["src"]]
    if not names:
        return
    # Birleşik mesh (özel materyalli yüzler hariç tutulmaz ama UV'leri korunur)
    objs = []
    for i, k in enumerate(names):
        n = V.nodes[k]
        o = link("tmp", n["mesh"].copy(), n["obj"].location.copy())
        o.location.x += 0.0
        if n["isolate"]:
            o.location.x += 12.0 + 3.0 * i
        objs.append(o)
    for x in bpy.context.selected_objects:
        x.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    counts = [len(V.nodes[k]["mesh"].loops) for k in names]
    if len(objs) > 1:
        bpy.ops.object.join()
    J = bpy.context.view_layer.objects.active
    J.name = "BAKE_" + group
    me = J.data
    special = [i for i, m in enumerate(me.materials) if not m.name.startswith("SRC_")]
    mi = np.empty(len(me.polygons), int); me.polygons.foreach_get("material_index", mi)
    keep = ~np.isin(mi, special)
    saved = get_uv(me)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="DESELECT")
    bpy.ops.object.mode_set(mode="OBJECT")
    me.polygons.foreach_set("select", keep)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.select_all(action="SELECT") if False else None
    bpy.ops.uv.smart_project(angle_limit=np.radians(62), island_margin=0, area_weight=0.0, correct_aspect=False, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    LOG(group, "smart_project", round(time.time() - t0, 1))
    dens = np.empty(len(me.polygons), np.float32); me.attributes["dens"].data.foreach_get("value", dens)
    lt = np.empty(len(me.polygons), int); me.polygons.foreach_get("loop_total", lt)
    ld = np.repeat(dens, lt)[:, None]
    uv = get_uv(me) * ld
    uv[np.repeat(~keep, lt)] = (50, 50)
    me.uv_layers["UVMap"].data.foreach_set("uv", uv.ravel())
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, rotate_method="AXIS_ALIGNED", scale=True, margin_method="ADD", margin=margin / 2, shape_method="CONVEX")
    bpy.ops.object.mode_set(mode="OBJECT")
    uv = get_uv(me)
    lk = np.repeat(keep, lt)
    a = uv[lk]
    LOG(group, "pack", round(time.time() - t0, 1), "aralık", a.min(0).round(3), a.max(0).round(3))
    uv[~lk] = saved[~lk]
    me.uv_layers["UVMap"].data.foreach_set("uv", np.where(lk[:, None], uv, -5).ravel())

    # Bake sırasında orijinaller gizli, aynalı/klonlar gölgeleyici olarak görünür
    hid = []
    for k in names:
        V.nodes[k]["obj"].hide_render = True
        hid.append(V.nodes[k]["obj"])
    for n in V.nodes.values():   # cam vb. AO üretmesin
        if n["obj"].name.startswith("Glass"):
            n["obj"].hide_render = True; hid.append(n["obj"])
    s = setup_render()
    s.render.bake.margin = max(3, res // 340)
    s.render.bake.use_clear = True
    only(J)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    src = [m for m in me.materials if m.name.startswith("SRC_")]
    for m in me.materials:
        if not m.name.startswith("SRC_"):
            m.use_nodes = True
            if "BAKE" not in m.node_tree.nodes:
                m.node_tree.nodes.new("ShaderNodeTexImage").name = "BAKE"
    arr = {}
    dummy = bpy.data.images.new("dummy", 4, 4)
    for mode, sp in zip(("color", "mask", "normal"), samples):
        t = time.time()
        im = bpy.data.images.new("B_" + mode, res, res, alpha=False, float_buffer=False, is_data=(mode != "color"))
        for m in src:
            M.set_pass(m, mode, im)
        for m in me.materials:
            if m not in src:
                m.node_tree.nodes["BAKE"].image = dummy
                m.node_tree.nodes.active = m.node_tree.nodes["BAKE"]
        s.cycles.samples = sp
        bpy.ops.object.bake(type="NORMAL" if mode == "normal" else "EMIT")
        px = np.empty(res * res * 4, np.float32); im.pixels.foreach_get(px)
        arr[mode] = px.reshape(res, res, 4)[::-1].copy()
        LOG(group, "bake", mode, round(time.time() - t, 1), "sn")
        bpy.data.images.remove(im)
    save_maps(arr, out)
    for m in src:
        M.set_pass(m, "normal", None)
    for o in hid:
        o.hide_render = False
    # UV'leri geri dağıt
    off = 0
    uvj = np.where(lk[:, None], uv, saved)
    for k, c in zip(names, counts):
        V.nodes[k]["mesh"].uv_layers["UVMap"].data.foreach_set("uv", uvj[off:off + c].ravel())
        off += c
    for n in V.nodes.values():
        if n["src"] in names:
            buf = np.empty(len(n["mesh"].loops) * 2)
            V.nodes[n["src"]]["mesh"].uv_layers["UVMap"].data.foreach_get("uv", buf)
            if n.get("mir"):
                buf = flip_loops(V.nodes[n["src"]]["mesh"], n["mesh"], buf.reshape(-1, 2)).ravel()
            n["mesh"].uv_layers["UVMap"].data.foreach_set("uv", buf)
    bpy.data.objects.remove(J)
    LOG(group, "toplam", round(time.time() - t0, 1), "sn")


def flip_loops(a, b, uv):
    """flip_normals döngü sırasını değiştirir: köşe indeksine göre UV eşle."""
    ls = np.empty(len(a.polygons), int); a.polygons.foreach_get("loop_start", ls)
    lt = np.empty(len(a.polygons), int); a.polygons.foreach_get("loop_total", lt)
    va = np.empty(len(a.loops), int); a.loops.foreach_get("vertex_index", va)
    vb = np.empty(len(b.loops), int); b.loops.foreach_get("vertex_index", vb)
    out = np.empty_like(uv)
    for s, n in zip(ls, lt):
        m = {va[i]: uv[i] for i in range(s, s + n)}
        for i in range(s, s + n):
            out[i] = m[vb[i]]
    return out


def save_maps(arr, out):
    from PIL import Image
    u8 = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    Image.fromarray(u8(arr["color"][..., :3])).save(out + "_BaseColor.jpg", quality=92, subsampling=0)
    Image.fromarray(u8(arr["normal"][..., :3])).save(out + "_Normal.jpg", quality=94, subsampling=0)
    m = arr["mask"]
    # R metalik, G ortam örtme (AO), B boş, A pürüzsüzlük – URP/Lit MetallicGlossMap + OcclusionMap
    pk = np.stack([m[..., 0], m[..., 1] ** .9, np.zeros_like(m[..., 0]), 1 - m[..., 2]], -1)
    im = Image.fromarray(u8(pk), "RGBA")
    im = im.resize((im.width // 2, im.height // 2), Image.BOX)
    im.save(out + "_Mask.png", optimize=True)


def apply_final(V, texdir, lights=False):
    """Kaynak materyalleri atlas materyalleriyle değiştirir (tek slot)."""
    base = os.path.join(texdir, V.name)
    fin = {}
    for g in ("ext", "int"):
        p = f"{base}_{g.capitalize()}"
        if os.path.exists(p + "_BaseColor.jpg"):
            fin[g] = M.final_atlas("Veh" + g.capitalize(), p)
    disp = f"{base}_Display.png"
    M.final_special(disp if os.path.exists(disp) else None, lights)
    for n in V.nodes.values():
        me = n["mesh"]
        names = [m.name for m in me.materials]
        final = []
        remap = []
        for nm in names:
            t = "Veh" + n["group"].capitalize() if nm.startswith("SRC_") else nm
            if t not in final:
                final.append(t)
            remap.append(final.index(t))
        mi = np.empty(len(me.polygons), int); me.polygons.foreach_get("material_index", mi)
        me.materials.clear()
        for t in final:
            me.materials.append(fin.get(t[3:].lower()) if t in ("VehExt", "VehInt") else bpy.data.materials[t])
        me.polygons.foreach_set("material_index", np.array(remap)[mi])


def make_lod(src, L, ratio, name):
    import bmesh
    me = src.copy()
    me.name = name
    bm = bmesh.new(); bm.from_mesh(me)
    lay = bm.faces.layers.int["lodmax"]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[lay] < L], context="FACES")
    if len(bm.faces) == 0:
        bm.free(); bpy.data.meshes.remove(me)
        return None
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0008 * L)
    bm.to_mesh(me); bm.free()
    o = link("tmpdec", me)
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    m = o.modifiers.new("d", "DECIMATE")
    m.decimate_type = "COLLAPSE"
    m.ratio = min(1.0, max(ratio, 24 / max(tris, 1)))
    dg = bpy.context.evaluated_depsgraph_get()
    r = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    r.name = name
    bpy.data.objects.remove(o)
    if len(r.polygons) == 0:
        return None
    r.set_sharp_from_angle(angle=np.radians(42))
    return r


def write_fbx(path):
    """Seçili nesneleri Y-yukarı FBX olarak yazar.

    bake_space_transform iç içe boş nesnelerde ekseni bozduğu için dönüşüm veride uygulanır:
    (x, y, z) -> (x, z, -y). Böylece her düğümün dönüşü birim kalır ve Unity ek düzeltme yapmaz.
    """
    from io_scene_fbx import export_fbx_bin
    from mathutils import Matrix
    G = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
    done = set()
    for o in bpy.context.selected_objects:
        o.location = G @ o.location
        if o.type == "MESH" and o.data.name not in done:
            done.add(o.data.name)
            c = o.data.copy()
            c["src"] = o.data.name
            c.transform(G); c.update()
            old = o.data
            for q in bpy.context.selected_objects:
                if q.type == "MESH" and q.data == old:
                    q.data = c
            done.add(c.name)
    bpy.context.view_layer.update()

    class Op:
        def report(self, kind, msg):
            print("[VB] FBX", kind, msg)
    export_fbx_bin.save(Op(), bpy.context, filepath=path, use_selection=True, global_matrix=Matrix.Identity(4), axis_up="Y", axis_forward="-Z",
                        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", global_scale=1.0, bake_space_transform=False,
                        object_types={"MESH", "EMPTY"}, use_mesh_modifiers=False, mesh_smooth_type="OFF", use_tspace=False,
                        add_leaf_bones=False, bake_anim=False, path_mode="STRIP", use_custom_props=False, colors_type="NONE")


def export(V, path):
    """Pivot boşlukları + _LODn mesh'leri + işaretçiler + çarpışma kutuları ile FBX yazar."""
    root = bpy.data.objects.new(V.name, None)
    bpy.context.scene.collection.objects.link(root)
    piv, made, stats = {}, [root], {}
    cache = {}
    order = list(V.nodes)
    for k in order:
        n = V.nodes[k]
        e = bpy.data.objects.new(k + "_P" if False else k, None)
        n["obj"].name = "src_" + k
        e.name = k
        bpy.context.scene.collection.objects.link(e)
        piv[k] = e
        made.append(e)
    for k in order:
        n = V.nodes[k]
        par = n["parent"]
        pp = np.array(V.nodes[par]["pivot"]) if par else np.zeros(3)
        piv[k].parent = piv[par] if par else root
        piv[k].location = ex(np.array(n["pivot"]) - pp)
        for L in range(0, n["maxlod"] + 1):
            if L == 0:
                me = n["mesh"]
            else:
                key = (n["src"] or k, L)
                if key not in cache:
                    cache[key] = make_lod(V.nodes[key[0]]["mesh"], L, LOD_RATIO[L], f"{key[0]}_LOD{L}")
                me = cache[key]
                if me is not None and n["src"] and n.get("mir"):
                    me = me.copy(); mirror_mesh(me)
                if me is not None and (n.get("rotz") or n.get("scale")):
                    me = me.copy(); xf(n, me)
            if me is None:
                continue
            o = link(f"{k}_LOD{L}", me, parent=piv[k])
            made.append(o)
            stats[L] = stats.get(L, 0) + sum(len(p.vertices) - 2 for p in me.polygons)
    for k, (pos, par) in V.empties.items():
        e = bpy.data.objects.new(k, None); e.empty_display_size = .05
        bpy.context.scene.collection.objects.link(e)
        pp = np.array(V.nodes[par]["pivot"]) if par else np.zeros(3)
        e.parent = piv[par] if par else root
        e.location = ex(np.array(pos) - pp)
        made.append(e)
    cm = bpy.data.materials.get("VehExt")
    for i, (c, s) in enumerate(V.cols):
        h = np.array(s) / 2
        vs = [(x * h[0], y * h[1], z * h[2]) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
        me = bpy.data.meshes.new(f"COL_{i}")
        me.from_pydata(vs, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
        if cm:
            me.materials.append(cm)
        made.append(link(f"COL_{i}", me, ex(c), root))
    for x in bpy.context.selected_objects:
        x.select_set(False)
    for o in made:
        o.select_set(True)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    write_fbx(path)
    LOG(V.name, "FBX", round(os.path.getsize(path) / 1e6, 2), "MB, LOD üçgenleri:", stats)
    for o in made:
        if o.type != "MESH" or o.name.startswith("COL_"):
            pass
    for o in made:
        bpy.data.objects.remove(o)
    return stats
