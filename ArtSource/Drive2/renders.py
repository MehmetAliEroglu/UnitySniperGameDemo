"""blender -b --python renders.py -- <Araç> <still|anim> [adlar]: bake edilmiş .blend üzerinden doğrulama render'ları ve kısa hareket önizlemeleri."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build as K
from build import *
from mathutils import Matrix, Quaternion
OUT = os.path.join(HERE, "Renders"); K.PREV = OUT; os.makedirs(OUT, exist_ok=True)
a = sys.argv[sys.argv.index("--") + 1:]; name, mode = a[0], a[1]; pick = a[2].split(",") if len(a) > 2 else None
bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, name + ".blend"))
for o in list(bpy.data.objects):
    if not o.name.startswith("src_"): bpy.data.objects.remove(o)
O = {o.name[4:]: o for o in bpy.data.objects}; rest = {k: o.location.copy() for k, o in O.items()}
K.B = B; V = K.vehicle.__globals__["B"].Vehicle(name)      # yalnız kamera konumları için boş kayıt
car = name in ("Ranger", "Titan", "Nomad"); d = 1 if car else .62
disp = os.path.join(GAME, name + "_Display.png")
P = np.array([v.co[:] for v in O["Steering"].data.vertices]); w_, ax = np.linalg.eigh(np.cov((P - P.mean(0)).T)); axis = Vector(ax[:, 0]) * (1 if ax[2, 0] > 0 else -1)
if not car: axis = Vector((0, .42, .91)).normalized()
wheels = [k for k in O if k.startswith("Wheel")]; front = [k for k in wheels if k[5] == "F"]
R0 = {k: rest[k].z for k in wheels}
GEO = __import__("json").load(open(os.path.join(HERE, "eyes.json")))
def elbow(q):       # oyundaki Elbow işaretlerinin yeri (truck.py, light.py)
    sg = -1 if q == "L" else 1; e = GEO[name]
    return Vector(B.ex({"Vortex": (sg * .42, -.12, 1.05), "Falcon": (sg * .40, .0, 1.12)}.get(name) or (e[0] + sg * .30, e[1] + .02, e[2] - .50)))
eye = {"Ranger": (-.40, .11, 1.58)}.get(name)


def pose(steer=0, door=0, roll=0, lift=None, nod=0):
    """steer: ön teker açısı (derece), door: kapı açısı, roll: teker dönüşü, lift: teker başına süspansiyon hareketi"""
    for k, o in O.items(): o.location = rest[k].copy(); o.rotation_mode = "QUATERNION"; o.rotation_quaternion = (1, 0, 0, 0)
    for k in wheels:
        z = (lift or {}).get(k, 0); q = Quaternion((1, 0, 0), math.radians(roll))
        if k in front and car or k == "WheelFR" and not car and name == "Falcon" or k in front: q = Quaternion((0, 0, 1), math.radians(steer)) @ q
        O[k].rotation_quaternion = q; O[k].location.z += z; c = "Caliper" + k[5:]
        if c in O: O[c].location.z += z; O[c].rotation_quaternion = Quaternion((0, 0, 1), math.radians(steer if k in front else 0))
    for e, (l, r) in {"AxleF": ("WheelFL", "WheelFR"), "AxleR": ("WheelBL", "WheelBR")}.items():
        if e in O and l in O and lift: zl, zr = lift.get(l, 0), lift.get(r, 0); O[e].location.z += (zl + zr) / 2; O[e].rotation_quaternion = Quaternion((0, 1, 0), -math.atan2(zl - zr, 2 * abs(rest[l].x)))
    s = Quaternion(axis, math.radians(steer * (3.2 if car else 1))); O["Steering"].rotation_quaternion = s
    w = steer * 3.2; h = Quaternion(axis, math.radians(46 * math.tanh(w / 46))) if car else s      # DriveRig.Controls: simit elin içinde kayar
    for q in "LR":
        for k in ("Grip" + q, "Arm" + q):
            if k in O: O[k].location = rest["Steering"] + h @ (rest[k] - rest["Steering"])
        if "Grip" + q in O: O["Grip" + q].rotation_quaternion = h
        if "Arm" + q in O:      # DriveRig.Hands ile aynı: önkol dirseğe döner ve oraya kadar uzar
            t = elbow(q) - O["Arm" + q].location; O["Arm" + q].rotation_quaternion = t.to_track_quat("Z", "Y"); O["Arm" + q].scale = (1, 1, t.length / .31)
    if not car:
        for k in O:
            if k in ("LampHead", "LampLens", "LampDay", "LampTurnF", "Gauges", "Speed", "RPM", "Fuel", "Temp"): O[k].location = rest["Steering"] + s @ (rest[k] - rest["Steering"]); O[k].rotation_quaternion = s
    for k in ("DoorL", "CardL", "PaneL", "SideMirrorL"):
        if k in O: O[k].rotation_quaternion = Quaternion((0, 0, 1), math.radians(-door))      # Blender +Z dönüşü sol kapıda içeri bakar; Unity +Y dışarı


def lamps():
    M.final_special(disp, True, (.42, .46, .45)); bb = [O["LampHead"].matrix_world @ v.co for v in O["LampHead"].data.vertices]; mid = [sum((p for p in bb if (p.x > 0) == s), Vector()) / max(1, sum((p.x > 0) == s for p in bb)) for s in ((True, False) if car else (True,))]
    if not car: mid = [sum(bb, Vector()) / len(bb)]
    for p in mid:
        l = bpy.data.lights.new("spot", "SPOT"); l.energy = 2600; l.spot_size = math.radians(58); l.spot_blend = .8; l.color = (1, .95, .86); l.shadow_soft_size = .03; o = B.link("spot", l); o.location = p + Vector((0, -.16, 0)); o.rotation_euler = Vector((0, -1, -.10)).to_track_quat("-Z", "Y").to_euler()


def clear(*n):
    for o in list(bpy.data.objects):
        if o.name.split(".")[0] in n: bpy.data.objects.remove(o)


Vv = K.vehicle.__globals__
import json
geo = json.load(open(os.path.join(HERE, "eyes.json")))
V.eye = geo[name]; views_ = views(V)
_e = V.eye; _g = (rest["GripL"] + rest["GripR"]) / 2; _z, _y = -_g.y - _e[1], _e[2] - _g.z      # DriveRig.Frame ile aynı sürücü kamerası
_t = math.tan(math.radians(46)); _b = min(.05 if car else .16, max(0, _y / _t - _z)); _d = min(.11, max(0, _y - (_z + _b) * _t)) if car else 0; _p = math.radians(min(17, max(4, math.degrees(math.atan2(_y - _d, _z + _b)) - 32)))
views_["driver"] = ((_e[0], _e[1] - _b, _e[2] - _d), (_e[0], _e[1] - _b + 1, _e[2] - _d - math.tan(_p)), 15.5)
if name == "Nomad": views_["interior"] = ((.60, -.60, 1.60), (-.12, 1.0, 1.10), 17)      # kısa kabin: kamera arka camın önünde


def hands(on):      # eller oyunda da yalnız sürücü kamerasında görünür
    for k, o in O.items():
        if k[:-1] in ("Grip", "Arm"): o.hide_render = not on

if mode == "still":
    todo = pick or ["persp", "front", "back", "side", "interior", "driver", "night", "terrain"]
    for n in todo:
        clear("GROUND", "sun", "spot"); pose(steer=-14 if n in ("persp", "terrain") else 0); inn = n in ("interior", "driver"); hands(n == "driver")
        world(n == "night"); stage(n in ("terrain", "night"), n == "night"); M.final_special(disp, False, (.88, .91, .9) if inn else (.42, .46, .45)); fl = None
        if n == "night": bpy.data.objects["sun"].data.energy = 1.6; lamps(); cam, look, lens = ((5.4 * d, 6.6 * d, 1.9 * d), (-.3, 2.4 * d, .6 * d), 32)
        elif n == "terrain": cam, look, lens = ((4.9 * d, 5.0 * d, 1.15 * d), (0, .1, .85 * d), 36); pose(-16)
        else: cam, look, lens = views_[n]
        if inn: fl = K.cabin_light(V)
        K.shot(f"{name}_{n}", cam, look, lens, res=(1120, 700), spp=22, exposure=1.2 if inn else 1.7 if n == "night" else .35)
        if fl: bpy.data.objects.remove(fl)
elif mode == "enter":        # kapıyı aç, koltuğa geç, kapıyı kapat: renders.py <Araç> enter <kare,...|hepsi> -> kare dizisi
    FPS, T = 20, 4.4; W_, H_ = 854, 480; seq = os.path.join(WORK, "enter_" + name); os.makedirs(seq, exist_ok=True); world(); stage(True); s = B.setup_render(int(os.environ.get("SPP", 14))); s.render.use_persistent_data = True
    s.cycles.use_adaptive_sampling = True; s.cycles.adaptive_threshold = .04; s.cycles.max_bounces, s.cycles.transparent_max_bounces, s.cycles.sample_clamp_indirect = 4, 8, 3; s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"
    s.render.resolution_x, s.render.resolution_y = W_, H_; s.render.image_settings.file_format = "JPEG"; s.render.image_settings.quality = 95; M.final_special(disp, False, (.6, .64, .65)); K.cabin_light(V)
    c = bpy.data.cameras.new("cam"); c.clip_start = .02; o = B.link("cam", c); s.camera = o; e = Vector(V.eye); st = lambda t, a, b: (lambda u: u * u * (3 - 2 * u))(min(1, max(0, (t - a) / (b - a))))
    P = [Vector((-3.1, -1.55, 1.66)), Vector((-1.9, -.15, 1.62)), Vector((-1.0, .52, e.z - .06)), e]
    for f in range(int(T * FPS)):
        if pick and pick[0] != "hepsi" and str(f) not in pick: continue
        if not pick and (f / FPS < .45 or f / FPS > 3.75): continue      # duran baş ve son kareler ffmpeg'de uzatılır
        t = f / FPS; pose(door=70 * (st(t, .45, 1.25) - st(t, 2.75, 3.2))); u = st(t, 1.15, 2.75); v = 1 - u; hands(t > 3.25)
        q = P[0] * v ** 3 + P[1] * 3 * v * v * u + P[2] * 3 * v * u * u + P[3] * u ** 3
        a, b, g = (Vector((-.72 + .25 * u, .18 + .5 * u, 1.08 + .30 * u)) - q).normalized(), Vector((-.90, .48, -.14)).normalized(), Vector((0, 1, -.30)).normalized(); k = st(t, 1.7, 2.7); l = st(t, 3.0, 3.7); look = (a * (1 - k) + b * k).normalized(); m = Vector((-.55, .8, -.2)); look = (look * (1 - l) ** 2 + m * 2 * l * (1 - l) + g * l * l).normalized()
        o.location = B.ex(q); o.rotation_euler = (Vector(B.ex(q + look)) - Vector(B.ex(q))).to_track_quat("-Z", "Y").to_euler(); c.lens = 27 - 9 * u; s.view_settings.exposure = .85 + .55 * st(t, 1.3, 2.3); s.render.filepath = os.path.join(seq, f"{f:03d}.jpg"); bpy.ops.render.render(write_still=True)
    print("[VB] enter", name, flush=True)
else:
    from PIL import Image
    world(); stage(); C = {"wheel": ((2.7 * d, 3.6 * d, .8 * d), (.7 * d, 1.2 * d, .5 * d), 45), "steering": views_["cluster" if car else "driver"], "suspension": ((3.0 * d, 3.9 * d, .55 * d), (.2 * d, 1.1 * d, .55 * d), 40), "door": ((-4.6, 2.6, 1.9), (-.6, .1, .95), 38)}
    for n in pick or ["wheel", "steering", "suspension"] + (["door"] if car else []):
        F = []; N = 14
        for i in range(N):
            t = math.sin(2 * math.pi * i / N); u = .5 - .5 * math.cos(2 * math.pi * i / N)
            if n == "wheel": pose(roll=-(72 if car else 60) * i / N * (5 if not car else 5) / 5)
            elif n == "steering": pose(steer=26 * t)
            elif n == "suspension": pose(lift={k: d * .10 * math.sin(2 * math.pi * i / N + (0 if k[5] == "F" else 1.2) + (0 if k[6] == "L" else 1.5)) for k in wheels}) if len(wheels) > 2 else pose(steer=0, lift={"WheelFR": .06 * t, "WheelBR": .06 * math.cos(2 * math.pi * i / N)})
            else: pose(door=(72 * u))
            inn = n == "steering"; hands(inn); M.final_special(disp, False, (.88, .91, .9) if inn else (.42, .46, .45)); fl = K.cabin_light(V) if inn else None; cam, look, lens = C[n]; K.shot("_f", cam, look, lens, res=(480, 300), spp=8, exposure=1.2 if inn else .35)
            if fl: bpy.data.objects.remove(fl)
            F.append(Image.open(os.path.join(OUT, "_f.jpg")).convert("RGB").quantize(160))
        F[0].save(os.path.join(OUT, f"{name}_{n}.gif"), save_all=True, append_images=F[1:], duration=80, loop=0); os.remove(os.path.join(OUT, "_f.jpg")); print("[VB] anim", name, n, flush=True)
