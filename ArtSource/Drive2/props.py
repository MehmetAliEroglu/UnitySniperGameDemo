"""Servis pompası, tamir kiti ve yakıt bidonu. Araçlarla aynı malzeme/atlas hattını kullanır."""
import math
import numpy as np
from vb_geo import *

MATS = {
    "paint": dict(c=(.42, .045, .02), r=.34, m=.1, dirt=.8, wear=.7),
    "paint2": dict(c=(.50, .49, .45), r=.42, m=.05, dirt=.9, wear=.6),
    "jerry": dict(c=(.075, .085, .035), r=.5, m=.15, dirt=.9, wear=.9),
}


def pump(V):
    p = [rbox(1.02, .72, .14, .025, 3, "label", 3, (0, 0, .07)), rbox(.80, .50, .05, .012, 2, "steel", 2, (0, 0, .155))]
    # gövde: yuvarlatılmış ön yüzler, ayrı servis kapağı ve göğüs paneli
    p += [rbox(.74, .44, .86, .035, 4, "paint2", 3, (0, 0, .61)), rbox(.78, .48, .62, .045, 4, "paint", 3, (0, 0, 1.36))]
    for sg, d in ((-1, "-Y"), (1, "+Y")):
        y = sg * .222
        p += [rbox(.60, .014, .62, .006, 2, "paint2", 1, (0, y, .60)), rbox(.10, .012, .018, .004, 2, "chrome", 0, (.22, y + sg * .010, .72))]
        p += [bolt(.007, .005, "steel", "Y", 6, 0, (x, y + sg * .008, z)) for x in (-.27, .27) for z in (.32, .88)]
        p += [rbox(.09, .008, .008, .002, 1, "steel", 0, (x, y + sg * .008, .40 + k * .022)) for x in (-.15, -.04, .07) for k in range(5)]
        y = sg * .242
        # ekran çerçevesi, rakamlar ve ürün düğmeleri
        p += [rbox(.56, .022, .25, .010, 3, "plastic", 2, (0, y, 1.50)), rbox(.50, .010, .195, .005, 2, "gloss", 2, (0, y + sg * .010, 1.50))]
        for z, s, k in ((1.555, "0482.95", .052), (1.485, "0036.20", .052)):
            p += [facing(text(s, k, .002, "label", 1), d).move(-.03 * sg * -1, y + sg * .016, z)]
        for z, s in ((1.555, "TL"), (1.485, "LT")):
            p += [facing(text(s, .026, .002, "accent", 0), d).move(.19 * (-sg), y + sg * .016, z)]
        for i, (c, s) in enumerate((("accent", "95"), ("blue", "DZL"), ("red", "98"))):
            x = (i - 1) * .17
            p += [rbox(.125, .014, .085, .012, 3, c, 2, (x, y, 1.27)), facing(text(s, .042, .003, "plate", 1), d).move(x, y + sg * .009, 1.27)]
        p += [facing(text("RIDGE FUEL", .062, .004, "plate", 1), d).move(0, y + sg * .002, 1.145)]
        p += [rbox(.72, .006, .028, .002, 1, "accent", 2, (0, y - sg * .001, 1.085))]
    # tabela başlığı
    p += [rbox(.10, .08, .16, .01, 2, "steel", 2, (x, 0, 1.74)) for x in (-.25, .25)]
    p += [rbox(.92, .20, .24, .04, 4, "paint", 3, (0, 0, 1.91)), rbox(.86, .212, .17, .02, 3, "plate", 2, (0, 0, 1.91))]
    for d, sg in (("-Y", -1), ("+Y", 1)):
        p += [facing(text("SERVİS", .115, .004, "red", 2), d).move(0, sg * .108, 1.91)]
    # iki yanda tabanca, yuva ve sarkan hortum
    for sg in (1, -1):
        x = sg * .39
        p += [rbox(.05, .16, .30, .015, 3, "plastic", 2, (x, 0, 1.22)), rbox(.02, .10, .20, .008, 2, "inner", 1, (x + sg * .022, 0, 1.24))]
        n = [rbox(.045, .15, .05, .016, 3, "plastic", 2, (0, .02, .06)), tube(spline([(0, .08, .055), (0, .13, .045), (0, .17, -.01), (0, .185, -.07)], 5), .012, "alu", 12, lod=1),
             tube(spline([(0, -.05, .06), (0, -.075, -.02), (0, -.05, -.085), (0, .03, -.09)], 5), .010, "plastic", 10, lod=1),
             rbox(.016, .012, .085, .005, 2, "accent", 0, (0, -.01, -.02)), lathe([(.0001, -.03), (.020, -.03), (.023, 0), (.018, .025), (.0001, .025)], "Y", 14, "rubber", 1).move(0, .085, .055)]
        p += move(rot(n, "X", -28), x + sg * .055, 0, 1.24)
        q = [(x + sg * .055, -.06, 1.30), (x + sg * .15, -.12, 1.12), (x + sg * .19, -.10, .62), (x + sg * .15, .0, .34), (x + sg * .10, .09, .50), (x + sg * .05, .13, 1.00), (x - sg * .02, .14, 1.52)]
        p += [tube(spline(q, 9), .017, "hose", 12, lod=2), lathe([(.018, -.03), (.026, -.025), (.026, .025), (.018, .03)], "Y", 12, "steel", 1).move(x - sg * .015, .14, 1.52)]
    for x in (-.43, .43):       # koruma babaları
        p += [tube([(x, -.44, 0), (x, -.44, .62)], .045, "accent", 18, lod=2), rbox(.095, .095, .02, .009, 2, "accent", 1, (x, -.44, .63)),
              lathe([(.0465, -.04), (.0468, -.04), (.0468, .04), (.0465, .04)], "Z", 18, "plate", 1).move(x, -.44, .45)]
    V.add("Service", p, maxlod=3)


def kit(V):
    p = [rbox(.46, .22, .15, .018, 4, "paint", 3, (0, 0, .085)), rbox(.468, .228, .075, .020, 4, "paint", 3, (0, 0, .20), taper=(.96, .82)), rbox(.474, .234, .010, .004, 2, "steel", 2, (0, 0, .163))]
    p += [tube(spline([(-.13, 0, .235), (-.125, 0, .275), (0, 0, .288), (.125, 0, .275), (.13, 0, .235)], 6), .009, "chrome", 12, lod=2),
          lathe([(.012, -.055), (.015, -.05), (.015, .05), (.012, .055)], "X", 14, "rubber", 1).move(0, 0, .287)]
    for x in (-.15, .15):
        p += [rbox(.045, .012, .06, .004, 2, "chrome", 2, (x, -.118, .165)), rbox(.030, .010, .022, .003, 2, "steel", 0, (x, -.125, .150))]
        p += [rbox(.05, .012, .016, .003, 1, "steel", 1, (x, .118, .165))]
    p += [rbox(.10, .006, .10, .004, 2, "plate", 2, (0, -.110, .085)), rbox(.066, .010, .022, .002, 1, "red", 2, (0, -.110, .085)), rbox(.022, .010, .066, .002, 1, "red", 2, (0, -.110, .085))]
    p += [facing(text("REPAIR", .026, .002, "plate", 0), "-Y").move(-.155, -.111, .085), facing(text("KIT 04", .026, .002, "plate", 0), "-Y").move(.155, -.111, .085)]
    p += [rbox(.03, .03, .012, .005, 2, "rubber", 0, (x, y, .006)) for x in (-.19, .19) for y in (-.08, .08)]
    V.add("Kit", p, maxlod=3)


def can(V):
    p = [rbox(.345, .165, .43, .035, 5, "jerry", 3, (0, 0, .225))]
    for sg in (1, -1):          # preslenmiş çapraz kaburgalar ve çevre dikişi
        y = sg * .083
        for a, dy in ((37, 0), (-37, -.0022)):   # eş düzlemde çakışırsa kesişimde siyah leke oluşur
            p += [rbox(.36, .012, .030, .006, 3, "jerry", 2).rot("Y", a * 1.3).move(0, y + sg * dy, .22)]
        p += [rbox(.27, .010, .018, .005, 2, "jerry", 1, (0, y, z)) for z in (.055, .385)]
    p += [rbox(.352, .010, .436, .034, 5, "jerry", 1, (0, 0, .225))]
    for y in (-.05, 0, .05):    # üçlü tutamak
        p += [tube(spline([(-.115, y, .435), (-.105, y, .487), (-.02, y, .492), (.045, y, .487), (.055, y, .435)], 5), .0095, "jerry", 10, lod=2 if y == 0 else 1)]
    p += [tube([(.105, 0, .43), (.128, 0, .475)], .030, "jerry", 18, lod=2), lathe([(.0001, -.004), (.033, -.004), (.035, .004), (.033, .014), (.0001, .016)], "Z", 18, "steel", 2).rot("Y", 27).move(.133, 0, .483),
          rbox(.012, .05, .055, .004, 2, "steel", 1, (.163, 0, .455)), tube([(.10, -.03, .47), (.10, .03, .47)], .005, "steel", 8, lod=0)]
    p += [facing(text("20 L", .042, .002, "accent", 1), "-Y").move(0, -.091, .335), facing(text("DIESEL", .030, .002, "plate", 0), "-Y").move(0, -.090, .105)]
    V.add("Can", p, maxlod=3)


def props(V):
    V.override = dict(MATS)
    pump(V); kit(V); can(V)
    # atlas bake'inde birbirlerini gölgelemesinler
    for n in V.nodes.values():
        n["isolate"] = True
    V.gauge = (120, 9)
    V.eye = (0, -.9, 1.4)
