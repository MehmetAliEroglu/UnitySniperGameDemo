"""Cycles sahnelerinin ortak malzeme düğümleri (views.py ve stage.py)"""
from kit import *
WET, FROST, CARDS = 0, 0, "Card"      # ıslaklık, _LWAir.y karşılığı kar, uzak ağaç atlası
names = list(LAYERS)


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
    def facing(o): g = o.N.new("ShaderNodeNewGeometry"); k = o.N.new("ShaderNodeSeparateXYZ"); o.L(g.outputs["Normal"], k.inputs[0]); return o.math("MAXIMUM", k.outputs[2], 0)
    def scale(o, vec, f): k = o.N.new("ShaderNodeVectorMath"); k.operation = "SCALE"; o.L(vec, k.inputs[0]); k.inputs[3].default_value = f; return k.outputs[0]


mats = {}


def flora(i):
    q = G(f"Flora{i}"); N, L = q.N, q.L; out_ = N["Material Output"]; N.remove(q.b); at = q.attr("Tint"); c = N.new("ShaderNodeGamma"); L(at[0], c.inputs[0]); c.inputs[1].default_value = 1.5; col = q.mix(c.outputs[0], (1.35, 1.35, 1.35, 1), 1, "MULTIPLY"); alpha = None
    if i != 43: uv = N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap"; t = q.tex(DEST / "Leaf_C.png", uv.outputs[0]); col = q.mix(col, t[0], 1, "MULTIPLY"); alpha = q.math("GREATER_THAN", t[1], .42)
    if FROST: col = q.mix(col, (.80, .85, .92, 1), q.math("MULTIPLY", q.facing(), FROST * .55))
    d, tr, mx = N.new("ShaderNodeBsdfDiffuse"), N.new("ShaderNodeBsdfTranslucent"), N.new("ShaderNodeMixShader"); mx.inputs[0].default_value = .35; L(col, d.inputs[0]); L(col, tr.inputs[0]); L(d.outputs[0], mx.inputs[1]); L(tr.outputs[0], mx.inputs[2]); sh = mx.outputs[0]
    if alpha: z, k = N.new("ShaderNodeBsdfTransparent"), N.new("ShaderNodeMixShader"); L(alpha, k.inputs[0]); L(z.outputs[0], k.inputs[1]); L(sh, k.inputs[2]); sh = k.outputs[0]
    L(sh, out_.inputs[0]); return q.m


def layer(i):
    if i in mats: return mats[i]
    if i >= 40: mats[i] = flora(i); return mats[i]
    k = names[i]; tile, s1, s0, met = LAYERS[k]; q = G(k); uv = q.N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap"; c = q.tex(DEST / "Skin" / f"{k}_C.jpg", uv.outputs[0]); d = q.split(q.tex(DEST / "Skin" / f"{k}_N.jpg", uv.outputs[0], True)[0]); at = q.attr("Tint"); gm = q.N.new("ShaderNodeGamma"); q.L(at[0], gm.inputs[0]); gm.inputs[1].default_value = 2.2
    col = q.mix(c[0], gm.outputs[0], 1, "MULTIPLY"); col = q.mix(col, (.66, .66, .66, 1), WET * (1 - met), "MULTIPLY")
    if FROST and k != "Snow":
        side = q.N.new("ShaderNodeSeparateXYZ"); lv = q.N.new("ShaderNodeUVMap"); lv.uv_map = "Layer"; q.L(lv.outputs[0], side.inputs[0]); out_ = q.math("LESS_THAN", side.outputs[1], .8); col = q.mix(col, (.84, .88, .94, 1), q.math("MULTIPLY", out_, q.ramp(q.math("ADD", q.facing(), q.math("MULTIPLY", d[2], .15)), 1.05 - FROST * .6, 1.25 - FROST * .45)))
    q.L(col, q.b.inputs["Base Color"]); cb = q.N.new("ShaderNodeCombineColor"); q.L(d[0], cb.inputs[0]); q.L(d[1], cb.inputs[1]); cb.inputs[2].default_value = 1; nm = q.N.new("ShaderNodeNormalMap"); nm.uv_map = "UVMap"; q.L(cb.outputs[0], nm.inputs[1]); q.L(nm.outputs[0], q.b.inputs["Normal"])
    r = q.N.new("ShaderNodeMapRange"); r.inputs[3].default_value = (1 - s0 * .8) * (1 - WET * .5); r.inputs[4].default_value = (1 - s1 * .8) * (1 - WET * .55); q.L(d[2], r.inputs[0]); q.L(r.outputs[0], q.b.inputs["Roughness"]); q.b.inputs["Metallic"].default_value = met; mats[i] = q.m; return q.m


def surface(name, v, f, m, **attrs):
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.materials.append(m)
    for k, c in attrs.items(): me.color_attributes.new(k, "FLOAT_COLOR", "POINT").data.foreach_set("color", [x for t in c for x in t])
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def light(kind, p, power, col, r):
    a = bpy.data.lights.new(kind, kind); a.energy = power; a.color = col; o = bpy.data.objects.new(kind, a); bpy.context.scene.collection.objects.link(o); o.location = p
    if kind == "SUN": a.angle = r
    else: a.shadow_soft_size = r
    return o
