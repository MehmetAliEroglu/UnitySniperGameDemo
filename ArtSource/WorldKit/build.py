"""blender -b --factory-startup --python build.py            -> Assets/_Game/WorldKit/Resources/Kit/Front.fbx
Yerleştirme ölçüleri (LOD0 dış kutusu) Front.json'a yazılır; Kit prefabları düz zemin alanını oradan alır."""
import sys
from pathlib import Path
HOME = Path(__file__).resolve().parent; sys.path.insert(0, str(HOME))
from front import *
import kit
kit.DEST = HOME.parents[1] / "Assets/_Game/WorldKit/Resources/Kit"; kit.SRC = HOME; kit.DEST.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); mt = material(None); objs = []; size = {}
for k, f in FRONT.items():
    m = Mesh(); random.seed(k); f(m); P = [p for q in m.q if q[6] == 0 for p in q[0]]; size[k] = [round(g(p[i] for p in P), 2) for g in (min, max) for i in range(3)]; objs += m.objects(k, mt)
rep = kit.export("Front", objs)
for k in FRONT: print(f"  {k:12}", *(f"{rep[f'{k}_L{l}']:6}" for l in range(4)), "| çarpışma", rep[f"{k}_LC"], "| kutu", *size[k])
(HOME / "Front.json").write_text(json.dumps({k: dict(box=size[k], tris=[rep[f"{k}_L{l}"] for l in range(4)], hull=rep[f"{k}_LC"]) for k in FRONT}, indent=0))
bpy.ops.wm.save_as_mainfile(filepath=str(HOME / "Front.blend"), compress=True)
