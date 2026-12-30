"""blender -b --factory-startup --python build.py -- <Village|Rooms|Street|Wild|Grove|Floor|Alpine> [önizleme klasörü ad ...]"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
args = sys.argv[sys.argv.index("--") + 1:]
group = args[0]
bpy.ops.wm.read_factory_settings(use_empty=True)
mat = material(None); objs = []


def indoor(b):
    """İç yüzeyleri UV1.y = 1 ile işaretler: gölgelendirici oralarda gök ışığını kısar."""
    for i, q in enumerate(b.q):
        P = q[0]; c = sum(P, V()) / len(P); n = (P[1] - P[0]).cross(P[2] - P[0]); ins = abs(c.x) < 3.80 and abs(c.y) < 3.44 and (c.z < b.h - .02 or (n.z < 0 and b.roof == "gable")); b.q[i] = (*q[:8], [(q[4], 1 if ins else .5)] * len(P), None)


if group == "Village":
    import village
    for f in village.SHELLS:
        b = f(); indoor(b); objs += b.objects(b.name, mat)
    for c in (False, True):
        n, b = village.rock(c); objs += b.objects(n, mat)
    (SRC / "Plans.json").write_text(json.dumps(village.PLANS, indent=0))
elif group == "Rooms":
    import furnish
    bad = 0
    for k, m, b in furnish.rooms(): m.q = [(*q[:8], [(q[4], 1)] * len(q[0]), None) for q in m.q]; objs += m.objects(k, mat); bad += len(b)
    assert not bad, "yerleşim sorunu"
elif group in ("Street", "Wild"):
    import street
    for k, f in (street.STREET if group == "Street" else street.WILD).items(): m = Mesh(); random.seed(k); f(m); objs += m.objects(k, mat)
elif group in ("Grove", "Floor"):
    import flora
    for k, m in getattr(flora, group.lower())(): objs += [o for o in m.objects(k, mat) if not o.name.endswith("_LC")]
elif group == "Alpine":
    import alpine
    for k, m in alpine.alpine(): objs += m.objects(k, mat)
    (SRC / "Alpine.plans.json").write_text(json.dumps(alpine.ALPINE, indent=0))
rep = export(group, objs)
for n in sorted({k.rsplit("_", 1)[0] for k in rep}): print(f"  {n:10}", *(rep[f"{n}_L{l}"] for l in range(4)), "| çarpışma", rep.get(f"{n}_LC", "-"))
bpy.ops.wm.save_as_mainfile(filepath=str(SRC / (group + ".blend")), compress=True)
