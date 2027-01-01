"""Görev hareketleri: araç tamiri, gözetim, işaret, dürbün, oturma, sohbet. Kestrel iskeleti, yüz -Y, 30 fps, döngüsel.
blender -b --factory-startup --python tasks.py -- bake                       -> Assets/_Game/WorldKit/Resources/Kit/Tasks.fbx
blender -b --factory-startup --python tasks.py -- look <klasör> [ad ...]     -> her hareketten iki kare (Cycles)
Oyundaki 36 hareketlik Kuzgun.fbx'e dokunmaz; tüfek bu hareketlerde sırtta asılıdır."""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from motion import *
OUT = Path(__file__).resolve().parents[2] / 'Assets/_Game/WorldKit/Resources/Kit/Tasks.fbx'
TASKS = dict(RepairWheel=3.2, RepairEngine=4.0, RepairUnder=3.6, Supervise=6.0, Signal=2.0, Binoculars=6.4, SitRest=5.0, Talk=4.4)


def spec(name, t):
    """t 0..1. Dönen: kalça konumu, kalça/bel/gövde/baş dönüşleri, ayaklar {yan:(konum, eğim, yaw, diz yönü)}, eller {yan:(konum, dirsek yönü, el dönüşü, parmak 0..1)}"""
    a = t * tau; w, c = sin(a), cos(a); w2 = sin(2 * a); S = {'.L': 1, '.R': -1}
    stand = {k: (V((s * .15, .05 * s, .09)), 0, s * 9, V((s * .12, -1, 0))) for k, s in S.items()}
    grip = lambda s, yaw=0, pitch=0, roll=0: R(pitch, 0, yaw) @ R(0, 0, -s * 90) @ R(roll, s * 9, 0)
    if name == 'RepairWheel':       # sağ diz yerde, bijon sıkıyor
        k = a * 2; h = V((.012 * w, .03, .475 + .006 * w)); turn = .11
        feet = {'.L': (V((.19, -.37, .09)), 0, 6, V((.25, -1, .5))), '.R': (V((-.15, .46, .115)), -52, -4, V((-.10, -1, -.9)))}
        hands = {'.R': (V((-.10 + turn * cos(k), -.60, .56 + turn * sin(k))), V((-.9, .5, -.5)), grip(-1, 0, 0, 20), 1), '.L': (V((.20, -.57, .47 + .01 * w)), V((.9, .4, -.7)), grip(1, 0, -10, -30), .8)}
        return h, R(17, 0, 4), R(27 + 2 * cos(k), 2 * w, 5), R(34 + 3 * cos(k), 0, 3 + 5 * sin(k)), R(36, 0, 2), R(40 + 4 * c, 5 * w, 5 * w), feet, hands
    if name == 'RepairEngine':      # kamyonun ızgarası üstünden kaputa eğilmiş
        h = V((.02 * w, .08, .915)); feet = {k: (V((s * .17, .02 + .10 * s, .09)), 0, s * 8, V((s * .1, -1, 0))) for k, s in S.items()}
        hands = {'.R': (V((-.16 + .05 * sin(a * 3), -.66 + .035 * cos(a * 3), 1.37 + .03 * sin(a * 3))), V((-1, .3, -.1)), grip(-1, 10, 18, 20), .9), '.L': (V((.18, -.62 + .02 * w, 1.35 + .05 * max(0, w2))), V((1, .3, -.1)), grip(1, -8, 20, -10), .7)}
        return h, R(13, 0, 0), R(22 + 2 * w, 0, 2 * w2), R(29 + 2 * w, 0, 3 * w2), R(30, 0, 0), R(40 + 5 * w2, 4 * w, 9 * w), feet, hands
    if name == 'RepairUnder':       # sırtüstü aracın altında; ayaklar dışarıda (-Y)
        h = V((0, 0, .135)); feet = {'.L': (V((.17, -.47, .09)), 0, 6, V((.10, -.3, 1))), '.R': (V((-.16, -.80 - .01 * w, .115)), 18, -14, V((-.15, -.2, 1)))}
        k = a * 2; hands = {'.R': (V((-.10 + .06 * cos(k), .42, .60 + .05 * sin(k))), V((-1, .1, -.5)), R(-90) @ grip(-1, 0, 0, 20), 1), '.L': (V((.15, .48 + .02 * w, .585)), V((1, .1, -.5)), R(-90) @ grip(1, 0, 0, -10), .6)}
        return h, R(-88, 0, 0), R(-86, 0, 1.5 * w), R(-83, 0, 2 * w), R(-74, 0, 0), R(-62 + 4 * w, 3 * w2, 8 * w), feet, hands
    if name == 'Supervise':         # eller belde, işi izliyor; ara sıra çevreye bakar
        glance = smooth(min(1, max(0, (t - .55) * 7))) * smooth(min(1, max(0, (.90 - t) * 7))); h = V((.035 * w, 0, .922)); feet = {k: (V((s * .17, .02 * s, .09)), 0, s * 14, V((s * .2, -1, 0))) for k, s in S.items()}
        hands = {k: (h + V((s * .215, -.045, .085)), V((s * 1, .55, .0)), R(-10, 0, s * 20) @ R(0, 0, -s * 90) @ R(0, s * 62, 0), .55) for k, s in S.items()}
        return h, R(2, -3 * w, 0), R(5, 1.5 * w, 0), R(7 + w2, 1.5 * w, 4 * glance), R(8, 0, 14 * glance), R(20 - 20 * glance + 2 * w2, 0, 58 * glance + 3 * w), feet, hands
    if name == 'Signal':            # sağ kol havada sallıyor
        h = V((.012 * w, 0, .925)); k = a * 2
        hands = {'.R': (V((-.43 - .19 * sin(k), -.16, 1.72 + .05 * cos(2 * k))), V((-1, .2, -.5)), R(0, 0, 0) @ R(0, 90 - 22 * sin(k), 0), .05), '.L': (V((.30, -.10, .80 + .01 * w)), V((.7, .7, 0)), R(0, 0, 0) @ R(0, 80, 0), .45)}
        return h, R(1, 2 * sin(k), 0), R(2, 2 * sin(k), 0), R(3, 3 * sin(k), -4), R(0, 0, 0), R(-4, 2 * sin(k), 5 * w), stand, hands
    if name == 'Binoculars':        # ufku tarıyor
        y = 34 * sin(a) + 5 * w2; h = V((.010 * w, 0, .922)); turn = R(0, 0, y * .75); head = V((0, 0, 0))
        hands = {k: (V((0, 0, 1.545)) + turn @ V((s * .062, -.235, -.012)), V((s * .9, -.1, -1)), turn @ R(58, 0, 0) @ R(0, 0, -s * 90) @ R(s * 0, s * 35, 0), .62) for k, s in S.items()}
        return h, R(1, 0, y * .15), R(0, 0, y * .35), R(-2, 0, y * .62), R(2, 0, y * .7), R(3, 0, y * .75), stand, hands
    if name == 'SitRest':           # 45 cm'lik kasada oturmuş, dirsekler dizde
        h = V((0, .12, .50)); feet = {k: (V((s * .19, -.36 + .04 * s, .09)), 0, s * 10, V((s * .25, -1, .6))) for k, s in S.items()}
        hands = {k: (V((s * .055, -.47 + .01 * w, .545 + s * .018)), V((s * 1, -.1, -.45)), grip(s, s * -24, 20, -s * 20), .7) for k, s in S.items()}
        nod = smooth(min(1, max(0, (t - .5) * 8))) * smooth(min(1, max(0, (.85 - t) * 8)))
        return h, R(16, 0, 0), R(28 + w, 0, 0), R(37 + w, 0, 2 * w), R(28, 0, 0), R(20 - 12 * nod, 3 * w, 36 * nod + 3 * w2), feet, hands
    # Talk: konuşurken eliyle anlatıyor
    h = V((.025 * w, 0, .922)); g = max(0, sin(a * 2 + .6)); hands = {'.R': (V((-.26 - .06 * g, -.36 - .05 * g, 1.10 + .15 * g)), V((-.9, .5, -.8)), R(-15 - 25 * g, 0, -10) @ R(0, 0, 90) @ R(-70, 0, 0), .15), '.L': (h + V((.215, -.045, .085)), V((1, .55, 0)), R(-10, 0, 20) @ R(0, 0, -90) @ R(0, 62, 0), .55)}
    return h, R(2, -3 * w, 0), R(3, 2 * w, 3 * w2), R(4, 2 * w, 5 * w2), R(3, 0, 0), R(3 + 5 * g, 3 * w, 9 * w), stand, hands


def task(rig, name, t):
    bones = rig.data.bones; world = {}
    def setb(k, q, p=None):
        b = bones[k]
        if p is None: u, m = world[b.parent.name]; p = m + u @ (b.head_local - b.parent.head_local)
        world[k] = (q, p)
    H, hips, belly, chest, neck, head, feet, hands = spec(name, t); setb('Hips', hips, H); setb('Abdomen', belly); setb('Torso', chest); setb('Neck', neck); setb('Head', head)
    for l, s in (('.L', 1), ('.R', -1)):
        reach = hands[l][0].z > world['Torso'][1].z + .32; setb('Shoulder' + l, chest @ (R(0, -s * 16) if reach else Quaternion()))
        foot, pitch, yaw, pole = feet[l]; p = H + hips @ (bones['UpperLeg' + l].head_local - bones['Hips'].head_local); joint, end = ik(p, foot, pole.normalized(), bones['UpperLeg' + l].length, bones['LowerLeg' + l].length)
        for k, v in (('UpperLeg', joint - p), ('LowerLeg', end - joint)): b = bones[k + l]; setb(k + l, (b.tail_local - b.head_local).rotation_difference(v))
        setb('Foot' + l, R(pitch, 0, yaw)); setb('Toe' + l, R(pitch * .25 if pitch < 0 else pitch, 0, yaw))
    # tüfek sırtta çapraz: namlu yukarı, kabza sağ kalçanın arkasında
    u, m = world['Torso']; setb('Grip', u @ R(0, 24) @ R(-90) @ R(0, 90), m + u @ V((-.10, .215, .02)))
    if name == 'RepairUnder': setb('Grip', R(0, 90, 12), V((-.62, .05, .045)))      # yanında yerde
    for l, s in (('.L', 1), ('.R', -1)):
        b = bones['UpperArm' + l]; u, m = world['Shoulder' + l]; shoulder = m + u @ (b.head_local - b.parent.head_local); wrist, pole, hand, curl = hands[l]; elbow, end = ik(shoulder, wrist, pole.normalized(), b.length, bones['LowerArm' + l].length)
        setb('UpperArm' + l, V((s, 0, 0)).rotation_difference(elbow - shoulder)); setb('LowerArm' + l, V((s, 0, 0)).rotation_difference(end - elbow)); setb('Fist' + l, hand)
        for k in ('Index', 'Middle', 'Ring', 'Little', 'Thumb'):
            for i in range(3): setb(k + str(i + 1) + l, hand @ R(0, s * ([10, 28, 52] if k == 'Thumb' else [30, 84, 122])[i] * max(.08, curl), 0))
    for p in rig.pose.bones:
        if p.name not in world: continue
        q, pt = world[p.name]; b = p.bone; base = b.matrix_local.to_quaternion()
        if b.parent: pq, pp = world[b.parent.name]; extra = pq.inverted() @ (pt - pp) - (b.head_local - b.parent.head_local)
        else: pq = Quaternion(); extra = pt - b.head_local
        quat = base.inverted() @ pq.inverted() @ q @ base
        if p.rotation_quaternion.dot(quat) < 0: quat.negate()
        p.rotation_quaternion = quat; p.location = base.inverted() @ extra if p.name in ('Grip', 'Hips') else (0, 0, 0)
    bpy.context.view_layer.update()


def bake_tasks():
    bpy.ops.wm.open_mainfile(filepath=str(D / 'Actions.blend')); rig = bpy.data.objects['Kestrel']; sc = bpy.context.scene; sc.render.fps = 30; sc.frame_start = 1
    for x in list(bpy.data.actions): bpy.data.actions.remove(x)
    for name, secs in TASKS.items():
        x = bpy.data.actions.new(name); x.use_fake_user = True; rig.animation_data_create(); rig.animation_data.action = x; n = round(secs * 30)
        for k in range(n + 1):
            task(rig, name, k / n)
            for p in rig.pose.bones:
                if p.name == 'Head_end': continue
                p.keyframe_insert(data_path='rotation_quaternion', frame=k + 1, group=p.name)
                if p.name in ('Grip', 'Hips'): p.keyframe_insert(data_path='location', frame=k + 1, group=p.name)
    rig.animation_data.action = None; pose(rig, 'T', 0); bpy.context.view_layer.objects.active = rig; rig.select_set(True); sc.frame_end = round(max(TASKS.values()) * 30) + 1; OUT.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(OUT), use_selection=True, object_types={'ARMATURE'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=.18)
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=str(OUT), use_anim=True); got = {x.name.split('|')[-1]: round(x.frame_range[1] - x.frame_range[0]) for x in bpy.data.actions}; print('GÖREV', got); assert all(got.get(k) == round(v * 30) for k, v in TASKS.items())


# Eldeki alet: (model, kemik, kemik başından uzaklık, yön); dinlenme pozunda, +Y'ye bakan model -Y'ye döner. KitTool.cs ile aynı sayılar.
TOOLS = dict(RepairWheel=('Wrench', 'Fist.R', (-.085, .08, -.032)), RepairEngine=('Wrench', 'Fist.R', (-.085, .08, -.032)), RepairUnder=('Wrench', 'Fist.R', (-.085, .08, -.032)), Binoculars=('Binocular', 'Head', (0, -.175, .075)))


def look(folder, names):
    bpy.ops.wm.open_mainfile(filepath=str(D / 'Rifleman.blend')); sc = bpy.context.scene; rig = bpy.data.objects['Kestrel']; rig.animation_data_clear()
    for o in sc.objects:
        if o.type == 'MESH' and '_D' in o.name and not o.name.endswith('_D0'): o.hide_render = True
    cam = bpy.data.cameras.new('K'); o = bpy.data.objects.new('K', cam); sc.collection.objects.link(o); sc.camera = o; cam.lens = float(sys.argv[-1]) if sys.argv[-1].isdigit() else 60; o.location = (-2.2, -3.0, 1.5); o.rotation_euler = (V((0, 0, .8)) - o.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 6; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 2; w = sc.world or bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = .9; l = bpy.data.lights.new('S', 'SUN'); l.energy = 3; q = bpy.data.objects.new('S', l); sc.collection.objects.link(q); q.rotation_euler = (.8, .2, .5)
    sc.render.resolution_x = 420; sc.render.resolution_y = 520; sc.render.resolution_percentage = 100; sc.render.image_settings.file_format = 'JPEG'
    bpy.ops.mesh.primitive_plane_add(size=6); tools = {}
    with bpy.data.libraries.load(str(D.parent / 'WorldKit/Front.blend')) as (src, dst): dst.objects = [x for x in src.objects if x in ('Wrench_L0', 'Binocular_L0')]
    for x in dst.objects: sc.collection.objects.link(x); tools[x.name[:-3]] = x; x.parent = None
    from mathutils import Matrix
    print('KEMİK', {k: [round(c, 3) for c in rig.data.bones[k].head_local] for k in ('Head', 'Fist.R')}, 'boy', round(rig.data.bones['Head_end'].head_local.z - rig.data.bones['Foot.L'].head_local.z, 3))
    for n in names or TASKS:
        for i, t in enumerate((.12, .62)):
            task(rig, n, t); tool = TOOLS.get(n)
            for k, x in tools.items():
                x.hide_render = not tool or tool[0] != k
                if tool and tool[0] == k: b = rig.pose.bones[tool[1]]; x.matrix_world = rig.matrix_world @ b.matrix @ b.bone.matrix_local.inverted() @ Matrix.Translation(b.bone.head_local + V(tool[2])) @ Matrix.Rotation(pi, 4, 'Z')
            low = min((rig.matrix_world @ b.head).z for b in rig.pose.bones if b.name.startswith(('Foot', 'Toe', 'LowerLeg', 'Hips'))); sc.render.filepath = f'{folder}/task_{n}_{i}.jpg'; bpy.ops.render.render(write_still=True); print('KARE', n, i, 'en alçak', round(low, 3))


if __name__ == '__main__':
    A_ = sys.argv[sys.argv.index('--') + 1:]
    if A_[0] == 'bake': bake_tasks()
    else: look(A_[1], A_[2:])
