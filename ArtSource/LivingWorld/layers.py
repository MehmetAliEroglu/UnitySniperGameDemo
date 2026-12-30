"""Yüzey dizisinin tek kaynağı. ad: (metre/döşeme, düz yerde parlaklık, oyukta parlaklık, metaliklik)
Sıra = Texture2DArray katmanı. export() aynı tabloyu C# ve HLSL için yazar."""
LAYERS = {
    # zeminler (0-14) sırası Surface.shader içinde kullanılır
    "Grass": (2.4, .16, .08, 0), "DryGrass": (2.4, .14, .06, 0), "ForestFloor": (2.2, .22, .08, 0), "PineLitter": (2.0, .16, .06, 0),
    "Soil": (2.2, .16, .08, 0), "Mud": (2.4, .42, .66, 0), "Gravel": (2.0, .24, .10, 0), "Sand": (2.6, .22, .16, 0),
    "Snow": (3.0, .38, .26, 0), "Moss": (1.6, .14, .06, 0), "Cobble": (2.4, .34, .12, 0), "Asphalt": (3.0, .28, .14, 0),
    "DirtRoad": (2.6, .18, .10, 0), "Field": (6.4, .16, .08, 0), "RockFace": (5.0, .28, .12, 0),
    # yapılar
    "Plaster": (3.0, .20, .10, 0), "PlasterWorn": (3.0, .20, .10, 0), "Brick": (2.0, .22, .08, 0), "StoneBlock": (3.0, .28, .10, 0),
    "Concrete": (4.0, .30, .14, 0), "WoodPlank": (2.0, .26, .10, 0), "WoodFloor": (2.0, .52, .22, 0), "WoodBeam": (1.2, .30, .14, 0),
    "RoofTile": (2.6, .26, .08, 0), "RoofSlate": (2.4, .40, .14, 0), "Corrugated": (2.4, .46, .24, .55), "MetalPainted": (1.6, .56, .30, .1),
    "MetalRust": (1.6, .22, .10, .4), "TileCeramic": (1.2, .86, .30, 0), "Fabric": (.7, .12, .04, 0), "Rug": (1.0, .10, .04, 0),
    "Paint": (2.0, .30, .20, 0), "Plain": (1.0, .62, .55, 0),
    "Bark": (1.2, .20, .06, 0), "BarkPine": (1.4, .22, .06, 0), "BarkBirch": (1.0, .34, .16, 0), "WoodCut": (1.0, .20, .10, 0), "Fur": (.5, .18, .06, 0),
}
INDEX = {k: i for i, k in enumerate(LAYERS)}

# Doku dizisinin dışındaki sahte katmanlar: yaprak atlası (Leaf_C/Leaf_N) ve uzak ağaç kartları (Card_C/Card_N)
for k, i in dict(Leaf=40, Needle=41, Blade=42, Petal=43, Card=44).items(): INDEX[k] = i
SPECIAL = {"Leaf", "Needle", "Blade", "Petal", "Card"}
