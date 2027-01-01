"""blender -b --python windows.py: her oda modülünü kullanılabildiği her binada pencere boşluklarıyla karşılaştırır."""
import sys, json
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import *
P = json.loads((SRC / "Plans.json").read_text())
USE = {"House": [("GLounge GFarm", 0), ("Attic", 1)], "Farm": [("GFarm GLounge", 0), ("UBedrooms UBath", 1)], "Flats": [("GLounge", 0), ("UBedrooms UBath", 1), ("UBath UBedrooms", 2)], "Market": [("GShop", 0), ("UStore UBedrooms", 1)], "Chapel": [("GNave", 0)], "Archive": [("GOffice", 0), ("UOffice", 1)], "Station": [("GOffice", 0), ("UOffice UStore", 1)], "Mill": [("GWork", 0), ("UStore UOffice", 1)], "Power": [("GPower", 0), ("UOffice UStore", 1)], "Depot": [("GWork GBarracks", 0)], "Hangar": [("GWork GBarracks", 0)], "Barn": [("GWork", 0)], "Pump": [("GShop", 0)]}
with bpy.data.libraries.load(str(SRC / "Rooms.blend")) as (a, b): b.objects = [n for n in a.objects if n.endswith("_L0")]
R = {o.name[:-3]: [[v.co.copy() for v in (o.data.vertices[i] for i in p.vertices)] for p in o.data.polygons] for o in b.objects}; seen = {}
for h, l in USE.items():
    for names, st in l:
        for k in names.split():
            for x, y, z, yaw, w, hh, ix, iy, home in P[h]["windows"]:
                z0 = z - .14 - 3.1 * st
                if not .2 < z0 < 2.95: continue
                side = abs(x) > 3.7; area = 0
                for p in R[k]:
                    c = sum(p, V()) / len(p); deep = 3.73 - abs(c.x) if side else 3.37 - abs(c.y)
                    if (c.x * x if side else c.y * y) <= 0 or deep > .55: continue
                    u = c.y - y if side else c.x - x
                    if abs(u) < w / 2 - .06 and abs(c.z - z0) < hh / 2 - .06: area += abs((p[1] - p[0]).cross(p[2] - p[0]).y if not side else (p[1] - p[0]).cross(p[2] - p[0]).x) / 2
                r = area / (w * hh)
                if r > .12: seen.setdefault((k, round(x, 2), round(y, 2), round(z0, 2)), [round(r, 2), []])[1].append(h)
for k, v in sorted(seen.items()): print("[WIN]", *k, v[0], ",".join(v[1]))
print("[WIN] toplam", len(seen))
