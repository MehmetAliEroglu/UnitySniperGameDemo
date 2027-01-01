"""Kaynak (prosedürel) PBR materyaller. Atlas dokuları bunlardan Cycles ile bake edilir."""
import bpy

# renk (doğrusal RGB), pürüzlülük, metalik; dirt/wear: kir ve kenar aşınması; bump: (tür, ölçek, güç)
BASE = {
    "paint":      dict(c=(.03, .05, .025), r=.42, m=.25, dirt=.9, wear=.55, scratch=.5, bump=("flake", 900, .02)),
    "paint2":     dict(c=(.012, .013, .014), r=.38, m=.2, dirt=.8, wear=.5, scratch=.5),
    "inner":      dict(c=(.016, .016, .017), r=.75, m=0, dirt=.5, wear=0),
    "plastic":    dict(c=(.022, .022, .023), r=.62, m=0, dirt=.8, wear=.35, bump=("grain", 420, .25)),
    "softdash":   dict(c=(.042, .042, .045), r=.66, m=0, dirt=.12, wear=.1, bump=("leather", 330, .3)),
    "softlight":  dict(c=(.16, .14, .12), r=.72, m=0, dirt=.15, wear=.1, bump=("leather", 330, .3)),
    "gloss":      dict(c=(.008, .008, .009), r=.12, m=0, dirt=.12, wear=.1),
    "leather":    dict(c=(.045, .034, .026), r=.48, m=0, dirt=.15, wear=.35, bump=("leather", 260, .45)),
    "leather2":   dict(c=(.02, .02, .021), r=.5, m=0, dirt=.12, wear=.3, bump=("leather", 260, .45)),
    "stitch":     dict(c=(.42, .33, .18), r=.8, m=0, dirt=.1, wear=0),
    "fabric":     dict(c=(.05, .052, .05), r=.92, m=0, dirt=.15, wear=.1, bump=("weave", 300, .5)),
    "headliner":  dict(c=(.2, .195, .185), r=.95, m=0, dirt=.08, wear=0, bump=("weave", 500, .3)),
    "carpet":     dict(c=(.018, .018, .019), r=.98, m=0, dirt=.6, wear=0, bump=("grain", 260, .8)),
    "belt":       dict(c=(.03, .03, .032), r=.7, m=0, dirt=.1, wear=.1, bump=("weave", 420, .4)),
    "rubber":     dict(c=(.014, .014, .014), r=.8, m=0, dirt=.6, wear=0),
    "tire":       dict(c=(.02, .0195, .019), r=.88, m=0, dirt=1.0, wear=.1, bump=("grain", 200, .2)),
    "rubber_text": dict(c=(.19, .19, .185), r=.8, m=0, dirt=.6, wear=0),
    "metal":      dict(c=(.32, .32, .33), r=.38, m=1, dirt=.7, wear=.2, bump=("grain", 160, .08)),
    "steel":      dict(c=(.05, .05, .052), r=.55, m=.6, dirt=.9, wear=.4, bump=("grain", 160, .15)),
    "alu":        dict(c=(.55, .55, .56), r=.3, m=1, dirt=.4, wear=.1),
    "disc":       dict(c=(.45, .44, .43), r=.32, m=1, dirt=.35, wear=0),
    "chrome":     dict(c=(.75, .75, .76), r=.08, m=1, dirt=.25, wear=0),
    "satin":      dict(c=(.42, .42, .43), r=.3, m=1, dirt=.06, wear=0),
    "rim":        dict(c=(.035, .036, .038), r=.36, m=.7, dirt=.8, wear=.6),
    "rim2":       dict(c=(.42, .42, .43), r=.3, m=1, dirt=.6, wear=.3),
    "carbon":     dict(c=(.012, .012, .013), r=.25, m=.1, dirt=.2, wear=0, carbon=True),
    "accent":     dict(c=(.75, .22, .02), r=.4, m=.1, dirt=.5, wear=.4),
    "red":        dict(c=(.45, .02, .015), r=.4, m=.1, dirt=.5, wear=.3),
    "spring":     dict(c=(.55, .1, .02), r=.42, m=.1, dirt=.7, wear=.3),
    "shock":      dict(c=(.42, .36, .08), r=.4, m=.2, dirt=.7, wear=.3),
    "plate":      dict(c=(.62, .62, .58), r=.45, m=0, dirt=.6, wear=.2),
    "platetext":  dict(c=(.015, .015, .018), r=.5, m=0, dirt=.3, wear=.2),
    "jerry":      dict(c=(.05, .06, .03), r=.55, m=.1, dirt=.8, wear=.7),
    "wood":       dict(c=(.16, .09, .045), r=.4, m=0, dirt=.1, wear=.1, bump=("grain", 60, .1)),
    "reflector":  dict(c=(.8, .8, .82), r=.12, m=1, dirt=0, wear=0),
    "exhaust":    dict(c=(.22, .19, .16), r=.42, m=1, dirt=.8, wear=.2),
    "label":      dict(c=(.7, .7, .68), r=.6, m=0, dirt=.1, wear=0),
    "skidplate":  dict(c=(.3, .3, .31), r=.45, m=1, dirt=1.0, wear=.5),
    "glove":      dict(c=(.045, .047, .042), r=.8, m=0, dirt=.3, wear=.2, bump=("weave", 330, .5)),
    "sleeve":     dict(c=(.085, .088, .062), r=.92, m=0, dirt=.3, wear=.1, bump=("weave", 420, .5)),
    "shock2":     dict(c=(.06, .06, .065), r=.35, m=.5, dirt=.7, wear=.3),
    "liner":      dict(c=(.02, .02, .021), r=.78, m=0, dirt=.9, wear=.7, bump=("grain", 240, .7)),
    "blue":       dict(c=(.01, .03, .3), r=.45, m=0, dirt=.4, wear=.1),
    "case":       dict(c=(.05, .055, .05), r=.6, m=0, dirt=.6, wear=.6, bump=("grain", 420, .3)),
    "accenttrim": dict(c=(.3, .085, .015), r=.38, m=.6, dirt=.05, wear=0),
    "bone":       dict(c=(.3, .25, .19), r=.5, m=0, dirt=.12, wear=.25, bump=("leather", 260, .4)),
    "frame":      dict(c=(.05, .05, .052), r=.4, m=.3, dirt=.7, wear=.4),
    "hose":       dict(c=(.012, .012, .012), r=.55, m=0, dirt=.6, wear=0),
}
# Bake edilmeyen, Unity'de ayrı materyal olan özel yüzeyler -> son materyal adı
SPECIAL = {
    "glass": "VehGlass", "lens": "VehLens", "mirror": "VehMirror",
    "lamp_head": "VehLampHead", "lamp_tail": "VehLampTail", "lamp_rev": "VehLampReverse", "lamp_turn": "VehLampTurn",
    "display": "VehDisplay", "needle": "VehNeedle",
}


class NodeKit:
    def __init__(self, mat):
        self.t = mat.node_tree
        self.t.nodes.clear()

    def n(self, kind, **props):
        node = self.t.nodes.new(kind)
        inputs = props.pop("inputs", {})
        for k, v in props.items():
            setattr(node, k, v)
        for k, v in inputs.items():
            self.set(node.inputs[k], v)
        return node

    def set(self, sock, v):
        if isinstance(v, bpy.types.NodeSocket):
            self.t.links.new(v, sock)
        else:
            sock.default_value = v

    def math(self, op, a, b=0.0, c=None, clamp=False):
        m = self.n("ShaderNodeMath", operation=op, use_clamp=clamp)
        self.set(m.inputs[0], a)
        self.set(m.inputs[1], b)
        if c is not None:
            self.set(m.inputs[2], c)
        return m.outputs[0]

    def mix(self, f, a, b):
        m = self.n("ShaderNodeMix", data_type="RGBA")
        self.set(m.inputs[0], f)
        self.set(m.inputs[6], a)
        self.set(m.inputs[7], b)
        return m.outputs[2]

    def mixf(self, f, a, b):
        m = self.n("ShaderNodeMix", data_type="FLOAT")
        self.set(m.inputs[0], f)
        self.set(m.inputs[2], a)
        self.set(m.inputs[3], b)
        return m.outputs[0]

    def smooth(self, x, lo, hi):
        m = self.n("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
        for i, v in enumerate((x, lo, hi, 0.0, 1.0)):
            self.set(m.inputs[i], v)
        return m.outputs[0]


def rgba(c, k=1.0):
    return (c[0] * k, c[1] * k, c[2] * k, 1.0)


def make_source(name, override=None, dirt_scale=1.0, dirt_color=(.21, .165, .115), interior=False):
    """Prosedürel materyal kurar; bake için renk ve maske soketlerini mat['...'] düğüm adlarıyla bırakır."""
    spec = dict(BASE[name])
    spec.update(override or {})
    mat = bpy.data.materials.new("SRC_" + name)
    mat.use_nodes = True
    k = NodeKit(mat)
    geo = k.n("ShaderNodeNewGeometry")
    pos = geo.outputs["Position"]
    sep = k.n("ShaderNodeSeparateXYZ", inputs={0: pos})

    def noise(scale, detail=3.0, rough=.55, dist=0.0):
        t = k.n("ShaderNodeTexNoise", inputs={"Vector": pos, "Scale": scale, "Detail": detail, "Roughness": rough, "Distortion": dist})
        return t.outputs[0]

    base = rgba(spec["c"])
    var = noise(2.3, 4)
    fine = noise(38, 3)
    f = k.math("ADD", k.math("MULTIPLY", k.math("SUBTRACT", var, .5), .5), k.math("MULTIPLY", k.math("SUBTRACT", fine, .5), .35))
    col = k.mix(k.math("ADD", .5, f, clamp=True), rgba(spec["c"], .78), rgba(spec["c"], 1.22))
    rough = k.math("ADD", spec["r"], k.math("MULTIPLY", f, .22))
    metal = spec["m"]

    if spec.get("carbon"):
        # 2x2 dimi dokuma: çapraz dalgalar
        a = k.math("MULTIPLY", k.math("ADD", sep.outputs[0], sep.outputs[2]), 260)
        b = k.math("MULTIPLY", k.math("ADD", sep.outputs[1], k.math("MULTIPLY", sep.outputs[2], -1)), 260)
        w = k.math("SINE", k.math("ADD", a, k.math("MULTIPLY", k.math("SIGN", k.math("SINE", b)), 1.57)))
        col = k.mix(k.smooth(w, -.3, .3), rgba((.006, .006, .007)), rgba((.045, .046, .05)))

    # Kenar aşınması: pahlı normal ile gerçek normalin farkı
    if spec.get("wear", 0) > 0:
        bev = k.n("ShaderNodeBevel", samples=6, inputs={"Radius": .007})
        dot = k.n("ShaderNodeVectorMath", operation="DOT_PRODUCT")
        k.set(dot.inputs[0], bev.outputs[0])
        k.set(dot.inputs[1], geo.outputs["Normal"])
        edge = k.smooth(k.math("SUBTRACT", 1.0, dot.outputs["Value"]), .015, .12)
        wear = k.math("MULTIPLY", k.math("MULTIPLY", edge, k.smooth(noise(26, 5, .7), .46, .66)), spec["wear"])
        lighter = (min(1, spec["c"][0] * 2.2 + .06), min(1, spec["c"][1] * 2.2 + .06), min(1, spec["c"][2] * 2.2 + .06))
        col = k.mix(wear, col, rgba(lighter))
        rough = k.mixf(wear, rough, .5)

    # İnce çizikler
    if spec.get("scratch"):
        mp = k.n("ShaderNodeMapping", inputs={"Vector": pos})
        mp.inputs["Scale"].default_value = (2.0, 2.0, 70.0)
        mp.inputs["Rotation"].default_value = (.35, .12, .5)
        t = k.n("ShaderNodeTexNoise", inputs={"Vector": mp.outputs[0], "Scale": 6.0, "Detail": 2.0})
        s = k.math("MULTIPLY", k.smooth(t.outputs[0], .70, .76), k.smooth(noise(3.1, 2), .5, .68))
        s = k.math("MULTIPLY", s, spec["scratch"])
        col = k.mix(s, col, rgba(tuple(c * 1.7 + .03 for c in spec["c"])))
        rough = k.math("ADD", rough, k.math("MULTIPLY", s, .12))

    ao = k.n("ShaderNodeAmbientOcclusion", samples=8, inputs={"Distance": .22 if interior else .5})
    aov = ao.outputs["AO"]

    d = spec.get("dirt", 0) * dirt_scale
    if d > 0:
        cav = k.math("SUBTRACT", 1.0, k.smooth(aov, .25, .85))
        if interior:
            mask = k.math("MULTIPLY", cav, k.smooth(noise(9, 5, .65), .35, .75))
        else:
            low = k.math("SUBTRACT", 1.0, k.smooth(sep.outputs[2], .25, 1.15))
            nrm = k.n("ShaderNodeSeparateXYZ", inputs={0: geo.outputs["Normal"]})
            up = k.math("MULTIPLY", k.smooth(nrm.outputs[2], .5, 1.0), .16)
            splat = k.smooth(noise(7, 8, .72, .4), .38, .72)
            speck = k.math("MULTIPLY", k.smooth(noise(60, 4, .7), .6, .72), low)
            mask = k.math("ADD", k.math("MULTIPLY", k.math("MULTIPLY", low, low), splat), k.math("MULTIPLY", cav, .35))
            mask = k.math("ADD", k.math("ADD", mask, k.math("MULTIPLY", up, splat)), k.math("MULTIPLY", speck, .35))
        mask = k.math("MULTIPLY", mask, d * .85, clamp=True)
        col = k.mix(mask, col, k.mix(noise(14, 4), rgba(dirt_color, .75), rgba(dirt_color, 1.15)))
        rough = k.mixf(mask, rough, .9)
        metal = k.mixf(mask, metal, 0.0)

    rough = k.math("MINIMUM", k.math("MAXIMUM", rough, .04), 1.0)

    # Mikro kabartı
    normal = None
    b = spec.get("bump")
    if b:
        kind, scale, strength = b
        if kind == "leather":
            v = k.n("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE", inputs={"Vector": pos, "Scale": scale * .7})
            h = k.math("ADD", k.smooth(v.outputs[0], 0, .25), k.math("MULTIPLY", noise(scale * 2, 2), .4))
        elif kind == "weave":
            sx = k.math("SINE", k.math("MULTIPLY", k.math("ADD", sep.outputs[0], sep.outputs[2]), scale * 3))
            sy = k.math("SINE", k.math("MULTIPLY", k.math("ADD", sep.outputs[1], sep.outputs[2]), scale * 3))
            h = k.math("MULTIPLY", sx, sy)
        else:
            h = noise(scale, 3, .6)
        bn = k.n("ShaderNodeBump", inputs={"Strength": strength, "Distance": .0012, "Height": h})
        normal = bn.outputs[0]

    bsdf = k.n("ShaderNodeBsdfPrincipled", name="BSDF")
    k.set(bsdf.inputs["Base Color"], col)
    k.set(bsdf.inputs["Roughness"], rough)
    k.set(bsdf.inputs["Metallic"], metal)
    if normal is not None:
        k.set(bsdf.inputs["Normal"], normal)

    ecol = k.n("ShaderNodeEmission", name="E_COLOR", inputs={"Color": col})
    comb = k.n("ShaderNodeCombineColor", inputs={0: metal, 1: aov, 2: rough})
    k.n("ShaderNodeEmission", name="E_MASK", inputs={"Color": comb.outputs[0]})
    out = k.n("ShaderNodeOutputMaterial", name="OUT")
    k.t.links.new(bsdf.outputs[0], out.inputs[0])
    img = k.n("ShaderNodeTexImage", name="BAKE")
    k.t.nodes.active = img
    mat["src"] = name
    return mat


def set_pass(mat, mode, image):
    t = mat.node_tree
    img = t.nodes["BAKE"]
    img.image = image
    t.nodes.active = img
    src = {"color": "E_COLOR", "mask": "E_MASK", "normal": "BSDF"}[mode]
    t.links.new(t.nodes[src].outputs[0], t.nodes["OUT"].inputs[0])


# ------------------------------------------------------------------ Son (oyun) materyalleri – önizleme karşılıkları
def final_atlas(name, tex, detail=False):
    """Bake edilmiş atlasla Unity'deki URP/Lit görünümünün Blender karşılığı."""
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    k = NodeKit(mat)
    uv = k.n("ShaderNodeUVMap", uv_map="UVMap").outputs[0]

    def img(path, noncolor):
        im = bpy.data.images.load(path, check_existing=True)
        if noncolor:
            im.colorspace_settings.name = "Non-Color"
        return k.n("ShaderNodeTexImage", image=im, inputs={"Vector": uv})

    c = img(tex + "_BaseColor.jpg", False)
    m = img(tex + "_Mask.png", True)
    m.image.alpha_mode = "CHANNEL_PACKED"
    n = img(tex + "_Normal.jpg", True)
    sep = k.n("ShaderNodeSeparateColor", inputs={0: m.outputs[0]})
    ao = k.mix(.6, (1, 1, 1, 1), sep.outputs[1])
    mul = k.n("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    k.set(mul.inputs[0], 1.0)
    k.set(mul.inputs[6], c.outputs[0])
    k.set(mul.inputs[7], ao)
    nm = k.n("ShaderNodeNormalMap", inputs={"Color": n.outputs[0], "Strength": 1.0})
    b = k.n("ShaderNodeBsdfPrincipled")
    k.set(b.inputs["Base Color"], mul.outputs[2])
    k.set(b.inputs["Metallic"], sep.outputs[0])
    k.set(b.inputs["Roughness"], k.math("SUBTRACT", 1.0, m.outputs[1]))
    k.set(b.inputs["Normal"], nm.outputs[0])
    out = k.n("ShaderNodeOutputMaterial")
    k.t.links.new(b.outputs[0], out.inputs[0])
    return mat


def final_special(display_tex=None, lights=False, tint=(.42, .46, .45)):
    """Cam, lamba, ayna ve gösterge materyalleri."""
    def simple(name, color, rough, metal=0.0, trans=0.0, emit=None, strength=0.0, alpha=1.0, tex=None):
        mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.use_nodes = True
        k = NodeKit(mat)
        b = k.n("ShaderNodeBsdfPrincipled", inputs={"Base Color": rgba(color), "Roughness": rough, "Metallic": metal})
        b.inputs["Transmission Weight"].default_value = trans
        b.inputs["Alpha"].default_value = alpha
        b.inputs["IOR"].default_value = 1.45 if trans else 1.5
        if emit:
            b.inputs["Emission Color"].default_value = rgba(emit)
            b.inputs["Emission Strength"].default_value = strength
        if tex:
            im = bpy.data.images.load(tex, check_existing=True)
            t = k.n("ShaderNodeTexImage", image=im, inputs={"Vector": k.n("ShaderNodeUVMap", uv_map="UVMap").outputs[0]})
            k.set(b.inputs["Base Color"], t.outputs[0])
            k.set(b.inputs["Emission Color"], t.outputs[0])
        out = k.n("ShaderNodeOutputMaterial")
        k.t.links.new(b.outputs[0], out.inputs[0])
        return mat

    def glass(name, tint, fac):
        mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.use_nodes = True
        k = NodeKit(mat)
        tr = k.n("ShaderNodeBsdfTransparent", inputs={"Color": rgba(tint)})
        gl = k.n("ShaderNodeBsdfGlossy", inputs={"Roughness": .02, "Color": (1, 1, 1, 1)})
        fr = k.n("ShaderNodeFresnel", inputs={"IOR": k.mixf(k.n("ShaderNodeNewGeometry").outputs["Backfacing"], 1.5, 1 / 1.5)})
        mx = k.n("ShaderNodeMixShader", inputs={0: k.math("MINIMUM", k.math("ADD", fr.outputs[0], fac), 1.0)})
        k.t.links.new(tr.outputs[0], mx.inputs[1])
        k.t.links.new(gl.outputs[0], mx.inputs[2])
        out = k.n("ShaderNodeOutputMaterial")
        k.t.links.new(mx.outputs[0], out.inputs[0])
        return mat

    L = 1.0 if lights else 0.0
    glass("VehGlass", tint, .02)
    glass("VehLens", (.92, .94, .95), .0)
    simple("VehMirror", (.85, .87, .88), .02, 1.0)
    simple("VehLampHead", (.85, .87, .9), .12, 0, emit=(1, .95, .86), strength=40 * L + .05)
    simple("VehLampTail", (.35, .008, .006), .18, 0, emit=(1, .02, .01), strength=7 * L + .05)
    simple("VehLampReverse", (.7, .7, .7), .15, 0, emit=(1, 1, 1), strength=.02)
    simple("VehLampTurn", (.7, .22, .01), .18, 0, emit=(1, .35, .02), strength=.04)
    simple("VehNeedle", (.8, .06, .02), .4, 0, emit=(1, .1, .03), strength=1.2)
    simple("VehDisplay", (0, 0, 0), .2, 0, emit=(1, 1, 1), strength=1.1, tex=display_tex)
