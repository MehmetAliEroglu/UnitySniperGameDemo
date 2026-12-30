"""Gösterge atlası (1024²): hız, devir, yakıt, sıcaklık kadranları, navigasyon ve klima ekranı. Chroot içindeki PIL ile üretilir."""
import math, random, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

F = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
A0, A1 = 225, -45     # derece: 0 değeri ve son değer (matematik açısı)


def make(path, vmax, rmax, accent=(255, 122, 32), red=.86, name="RANGER"):
    S = 2
    im = Image.new("RGB", (1024 * S, 1024 * S), (3, 4, 5))
    d = ImageDraw.Draw(im)
    font = lambda k: ImageFont.truetype(F, int(k * S))

    def at(cx, cy, r, a):
        return (cx + r * math.cos(math.radians(a)), cy - r * math.sin(math.radians(a)))

    def dial(cx, cy, R, vals, minor, title, unit, redfrom=None, fs=30):
        cx, cy, R = cx * S, cy * S, R * S
        d.ellipse((cx - R, cy - R, cx + R, cy + R), fill=(5, 6, 8))
        for i in range(18):
            k = 1 - i * .018
            c = 7 + i // 3
            d.ellipse((cx - R * k * .72, cy - R * k * .72, cx + R * k * .72, cy + R * k * .72), fill=(c, c + 1, c + 3))
        d.arc((cx - R * .95, cy - R * .95, cx + R * .95, cy + R * .95), -A0 % 360, (-A1) % 360 + 360 if (-A1) % 360 < (-A0) % 360 else -A1 % 360, fill=accent, width=int(3 * S))
        n = len(vals) - 1
        if redfrom is not None:
            a = A0 + (A1 - A0) * redfrom
            d.arc((cx - R * .93, cy - R * .93, cx + R * .93, cy + R * .93), -a, -A1, fill=(230, 24, 16), width=int(R * .075))
        for i in range(n * minor + 1):
            a = A0 + (A1 - A0) * i / (n * minor)
            big = i % minor == 0
            d.line([at(cx, cy, R * .93, a), at(cx, cy, R * (.79 if big else .86), a)], fill=(240, 244, 248) if big else (150, 156, 162), width=int((4 if big else 2) * S * R / (240 * S)))
            if big:
                x, y = at(cx, cy, R * .645, a)
                d.text((x, y), vals[i // minor], font=font(fs * R / (240 * S)), fill=(238, 242, 246), anchor="mm")
        if title:
            d.text((cx, cy + R * .40), title, font=font(22 * R / (240 * S)), fill=(150, 158, 166), anchor="mm")
        if unit:
            d.text((cx, cy - R * .30), unit, font=font(17 * R / (240 * S)), fill=accent, anchor="mm")

    st = 20
    dial(256, 256, 250, [str(v) for v in range(0, vmax + 1, st)], 4, "km/h", None, fs=30)
    dial(768, 256, 250, [str(v) for v in range(0, rmax + 1)], 5, "x1000 rpm", None, red, fs=40)
    dial(512 + 128, 640 + 128, 122, ["E", "", "½", "", "F"], 2, "FUEL", None, None, fs=62)
    dial(768 + 128, 640 + 128, 122, ["C", "", "", "", "H"], 2, "TEMP", None, .84, fs=62)
    # navigasyon (0,512)-(512,768)
    x0, y0, w, h = 0, 512 * S, 512 * S, 256 * S
    nav = Image.new("RGB", (w, h), (17, 24, 28))
    n = ImageDraw.Draw(nav)
    rnd = random.Random(7)
    for i in range(16):
        cx, cy, r = rnd.uniform(0, w), rnd.uniform(0, h), rnd.uniform(40, 150) * S
        for k in range(5):
            q = r * (1 - k * .17)
            n.ellipse((cx - q * 1.4, cy - q, cx + q * 1.4, cy + q), outline=(30, 44 + k * 4, 44), width=S)
    road = [(-10, 210), (90, 190), (170, 140), (260, 128), (350, 90), (430, 84), (530, 30)]
    for wd, c in ((13, (60, 70, 76)), (8, (110, 122, 130))):
        n.line([(a * S, b * S) for a, b in road], fill=c, width=wd * S, joint="curve")
        n.line([(a * S, b * S) for a, b in [(170, 140), (190, 60), (240, -10)]], fill=c, width=wd * S // 2, joint="curve")
        n.line([(a * S, b * S) for a, b in [(350, 90), (380, 170), (360, 270)]], fill=c, width=wd * S // 2, joint="curve")
    n.line([(a * S, b * S) for a, b in road[1:5]], fill=accent, width=5 * S, joint="curve")
    n.polygon([(256 * S, 108 * S), (270 * S, 142 * S), (256 * S, 134 * S), (242 * S, 142 * S)], fill=(255, 255, 255))
    n.rectangle((0, 0, w, 30 * S), fill=(8, 11, 13)); n.rectangle((0, h - 34 * S, w, h), fill=(8, 11, 13))
    n.text((14 * S, 15 * S), name + " NAV", font=font(15), fill=(215, 222, 228), anchor="lm")
    n.text((w - 14 * S, 15 * S), "14:32", font=font(15), fill=(215, 222, 228), anchor="rm")
    for i, t in enumerate(("MAP", "4x4", "AUDIO", "CAM", "SET")):
        n.text(((52 + i * 102) * S, h - 17 * S), t, font=font(14), fill=accent if i == 0 else (140, 150, 158), anchor="mm")
    im.paste(nav, (x0, y0))
    # klima (512,512)-(1024,640)
    d.text((600 * S, 565 * S), "21.5°", font=font(44), fill=(225, 234, 240), anchor="mm")
    d.text((768 * S, 556 * S), "A/C", font=font(26), fill=accent, anchor="mm")
    d.text((930 * S, 565 * S), "20.0°", font=font(44), fill=(225, 234, 240), anchor="mm")
    for i in range(7):
        d.rectangle(((726 + i * 13) * S, (606 - i * 4) * S, (734 + i * 13) * S, 612 * S), fill=accent if i < 4 else (50, 56, 60))
    im = im.resize((1024, 1024), Image.LANCZOS)
    im.save(path, optimize=True)


if __name__ == "__main__":
    make(sys.argv[1], 180, 7)
