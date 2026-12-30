"""bl build.py <araç> [preview|bake|render] [görünümler] – model kurar, bake eder, FBX yazar, doğrulama render'ı alır."""
import sys, os, time, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy, numpy as np
from mathutils import Vector
import vb_mat as M, vb_build as B, display
from vb_geo import tri_count

ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
GAME = os.path.join(ROOT, "Assets/_Game/Vehicles/Resources/Drive")
WORK = os.environ.get("VB_WORK", "/tmp/claude-0/s/504286655874/scratchpad/vb")
PREV = os.environ.get("VB_PREVIEW", WORK)


def vehicle(name):
    V = B.Vehicle(name)
    if name in ("Ranger", "Titan", "Nomad"):
        import truck
        T = truck.Truck(getattr(truck, name.upper()))
        T.build(V)
        V.override = truck.COLORS[name]
        V.T = T
        V.gauge = (T.dial_max, T.rev_max)
        V.eye = V.empties["CabView"][0]
        V.scale_view = 1.0
        if name == "Ranger":        # stepne: teker geometrisinin kopyası
            V.clone("Spare", "WheelFR", pivot=tuple(V.spare), parent="Tailgate")
            V.nodes["Spare"]["rotz"] = -90
            V.nodes["Spare"]["scale"] = .96
            V.nodes["Spare"]["maxlod"] = 3
    elif name == "Props":
        import props
        props.props(V)
    else:
        import light
        getattr(light, name.lower())(V)
    return V


def world(night=False, strength=1.0):
    w = bpy.context.scene.world
    w.use_nodes = True
    k = M.NodeKit(w)
    if night:
        bg = k.n("ShaderNodeBackground", inputs={0: (.012, .017, .03, 1), 1: 1.0})
    else:
        co = k.n("ShaderNodeTexCoord")
        sep = k.n("ShaderNodeSeparateXYZ", inputs={0: co.outputs["Generated"]})
        r = k.n("ShaderNodeValToRGB", inputs={0: k.math("ADD", k.math("MULTIPLY", sep.outputs[2], .5), .5)})
        e = r.color_ramp.elements
        e[0].position, e[0].color = .0, (.10, .095, .085, 1)
        e[1].position, e[1].color = 1.0, (.32, .50, .85, 1)
        for p, c in ((.47, (.16, .15, .13, 1)), (.505, (.95, .93, .88, 1)), (.60, (.62, .74, .92, 1))):
            x = e.new(p); x.color = c
        bg = k.n("ShaderNodeBackground", inputs={0: r.outputs[0], 1: .85 * strength})
    o = k.n("ShaderNodeOutputWorld")
    k.t.links.new(bg.outputs[0], o.inputs[0])


def stage(terrain=False, night=False):
    mat = bpy.data.materials.new("GROUND"); mat.use_nodes = True
    k = M.NodeKit(mat)
    pos = k.n("ShaderNodeNewGeometry").outputs["Position"]
    n1 = k.n("ShaderNodeTexNoise", inputs={"Vector": pos, "Scale": .7, "Detail": 8.0}).outputs[0]
    n2 = k.n("ShaderNodeTexNoise", inputs={"Vector": pos, "Scale": 40.0, "Detail": 6.0}).outputs[0]
    if terrain:
        c = k.mix(k.smooth(n1, .42, .6), (.105, .078, .048, 1), (.055, .075, .025, 1))
        c = k.mix(k.math("MULTIPLY", n2, .6), c, (.16, .13, .09, 1))
    else:
        c = k.mix(n2, (.10, .10, .102, 1), (.17, .168, .165, 1))
    bn = k.n("ShaderNodeBump", inputs={"Strength": .5, "Distance": .03 if terrain else .004, "Height": n2})
    b = k.n("ShaderNodeBsdfPrincipled", inputs={"Base Color": c, "Roughness": .9 if terrain else .8, "Normal": bn.outputs[0]})
    k.t.links.new(b.outputs[0], k.n("ShaderNodeOutputMaterial").inputs[0])
    N, L = 90, 60
    V = []
    for j in range(N + 1):
        for i in range(N + 1):
            x, y = (i / N - .5) * L, (j / N - .5) * L
            z = 0
            if terrain:
                q = max(0, max(abs(x) - 1.6, abs(y) - 3) / 6)
                z = min(1, q) * (.35 * math.sin(x * .6 + 1) * math.cos(y * .45) + .25 * math.sin(x * 1.3 + y)) + .012 * max(0, abs(x) - 4) ** 1.7 * (1 if x * 1 > 0 else .4)
            V.append((x, y, z - .012))
    F = [(j * (N + 1) + i, j * (N + 1) + i + 1, (j + 1) * (N + 1) + i + 1, (j + 1) * (N + 1) + i) for j in range(N) for i in range(N)]
    me = bpy.data.meshes.new("ground"); me.from_pydata(V, [], F); me.materials.append(mat)
    me.polygons.foreach_set("use_smooth", [True] * len(F))
    B.link("GROUND", me)
    sun = bpy.data.lights.new("sun", "SUN")
    sun.energy, sun.angle, sun.color = (0.03, .1, (.6, .7, 1)) if night else (3.6, .06, (1, .95, .86))
    o = B.link("sun", sun); o.rotation_euler = (math.radians(48), 0, math.radians(215))


RES = tuple(int(x) for x in os.environ.get("VB_RES", "1280x800").split("x"))


def cabin_light(V):
    l = bpy.data.lights.new("fill", "AREA"); l.energy, l.size, l.color = 7, 1.0, (1, .96, .9)
    return B.link("fill", l, B.ex((0, V.eye[1] - .15, V.eye[2] + .19)))


def shot(name, cam, look, lens=40, res=RES, spp=64, exposure=0.0, hide=()):
    s = B.setup_render(spp)
    s.cycles.use_adaptive_sampling = True
    s.cycles.adaptive_threshold = .02
    s.cycles.max_bounces, s.cycles.transparent_max_bounces, s.cycles.sample_clamp_indirect = 6, 12, 4
    c = bpy.data.cameras.new("cam"); c.lens = lens; c.clip_start = .02
    o = B.link("cam", c, B.ex(cam))
    o.rotation_euler = (Vector(B.ex(look)) - Vector(B.ex(cam))).to_track_quat("-Z", "Y").to_euler()
    s.camera = o
    s.render.resolution_x, s.render.resolution_y = res
    s.view_settings.view_transform = "AgX"
    s.view_settings.look = "AgX - Medium High Contrast"
    s.view_settings.exposure = exposure
    s.render.image_settings.file_format = "JPEG"; s.render.image_settings.quality = 92
    p = os.path.join(PREV, name + ".jpg")
    s.render.filepath = p
    t = time.time()
    bpy.ops.render.render(write_still=True)
    B.LOG("render", name, round(time.time() - t, 1))
    bpy.data.objects.remove(o)


def aim_arms(V):
    """Render için: C#'taki gibi önkolu dirsek işaretine çevirir."""
    for q in "LR":
        if "Arm" + q in V.nodes:
            n = V.nodes["Arm" + q]
            d = Vector(B.ex(V.empties["Elbow" + q][0])) - Vector(B.ex(n["pivot"]))
            n["obj"].rotation_euler = d.to_track_quat("Z", "Y").to_euler()


def views(V):
    if V.name == "Props":
        for k, x in (("Kit", 1.15), ("Can", -1.15)):
            V.nodes[k]["obj"].location = B.ex((x, -.5, 0)); V.nodes[k]["obj"].scale = (1.6,) * 3
        return {"persp": ((2.2, -3.6, 1.7), (0, -.1, .92), 45)}
    d = 1 if V.name in ("Ranger", "Titan", "Nomad") else .62
    e = np.array(V.eye)
    return {
        "persp": ((4.4 * d, 5.3 * d, 1.75 * d), (0, .15, .82 * d), 45),
        "front": ((0, 9 * d, 1.25 * d), (0, 0, .92 * d), 70),
        "rear": ((-3.9 * d, -5.6 * d, 1.9 * d), (0, -.2, .85 * d), 45),
        "back": ((0, -9 * d, 1.25 * d), (0, 0, .92 * d), 70),
        "side": ((10 * d, 0, 1.2 * d), (0, 0, .93 * d), 62),
        "top": ((3.2 * d, 2.2 * d, 5.2 * d), (0, -.1, .8 * d), 42),
        "wheel": ((2.5 * d, 2.7 * d, .75 * d), (.8 * d, 1.3 * d, .5 * d), 50),
        "nose": ((1.5 * d, 3.9 * d, 1.25 * d), (.25 * d, 1.9 * d, .85 * d), 45),
        "driver": (tuple(e), tuple(e + [0, 1, -.30]), 17),
        "driver2": (tuple(e), tuple(e + [.35, 1, -.55]), 24),
        "cluster": (tuple(e), tuple(e + [.12, 1, -.62]), 42),
        "interior": ((.62, -1.15, 1.52), (-.12, .45, 1.06), 19) if d == 1 else (tuple(e + [.5, -.4, .3]), (0, .4, .8), 24),
    }


def main():
    a = sys.argv[sys.argv.index("--") + 1:]
    name, mode = a[0], a[1] if len(a) > 1 else "preview"
    names = a[2].split(",") if len(a) > 2 else ["persp"]
    spp = int(a[3]) if len(a) > 3 else 40
    os.makedirs(WORK, exist_ok=True); os.makedirs(PREV, exist_ok=True)
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    V = vehicle(name)
    B.LOG("geometri", round(time.time() - t0, 1), "sn", len(V.nodes), "düğüm")
    if os.environ.get("VB_STAT"):
        for k, n in sorted(V.nodes.items(), key=lambda x: -tri_count(x[1]["parts"] or [])):
            if n["parts"] and tri_count(n["parts"]) > 2500:
                m = {}
                for p in n["parts"]:
                    m[(p.mat, p.lod)] = m.get((p.mat, p.lod), 0) + tri_count([p])
                print("[VB]", k, tri_count(n["parts"]), sorted(m.items(), key=lambda x: -x[1])[:7])
    if mode == "export":        # bake tekrarlanmadan, kaydedilmiş .blend'den FBX
        bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, name + ".blend"))
        for k, n in V.nodes.items():
            n["obj"] = bpy.data.objects.get("src_" + k) or bpy.data.objects[k]
            n["mesh"] = n["obj"].data
        B.export(V, os.path.join(GAME, name + ".fbx"))
        return
    B.build_lod0(V)
    tex = os.path.join(GAME, name)
    disp = os.path.join(WORK if mode == "preview" else GAME, name + "_Display.png")
    if name != "Props":
        display.make(disp, V.gauge[0], V.gauge[1], V.override.get("_accent", (255, 122, 32)), .86, name.upper())
    if mode == "preview":
        M.final_special(disp if os.path.exists(disp) else None)
    if mode == "bake":
        res = int(a[4]) if len(a) > 4 else 2048
        B.unwrap_bake(V, "ext", res, tex + "_Ext")
        B.unwrap_bake(V, "int", res, tex + "_Int", dirt=False) if False else B.unwrap_bake(V, "int", res, tex + "_Int")
        B.apply_final(V, GAME)
        B.export(V, tex + ".fbx")
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, name + ".blend"), compress=True)
    aim_arms(V)
    world(); stage()
    vs = views(V)
    for n in names:
        if n == "none":
            continue
        cam, look, lens = vs[n]
        inn = n in ("driver", "driver2", "interior", "cluster")
        M.final_special(disp if os.path.exists(disp) else None, False, (.88, .91, .9) if inn else (.42, .46, .45))
        fl = cabin_light(V) if inn else None
        shot(f"{name}_{n}", cam, look, lens, spp=spp, exposure=1.2 if inn else .35)
        if fl:
            bpy.data.objects.remove(fl)


if __name__ == "__main__":
    main()
