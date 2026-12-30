"""python3 smooth.py <giriş klasörü> <çıkış klasörü>: az örnekli Cycles karelerinde cam benekleri için yuvarlanan kılavuz süzgeci"""
import sys, numpy as np
from pathlib import Path
from multiprocessing import Pool
from PIL import Image
from scipy.ndimage import gaussian_filter as gf
def joint(I, G, r, ss, sr):
    a = np.zeros_like(I); w = np.zeros(I.shape[:2] + (1,), "f4")
    for y in range(-r, r + 1):
        for x in range(-r, r + 1):
            k = np.exp(-(x * x + y * y) / (2 * ss * ss)); D = np.roll(G, (y, x), (0, 1)) - G; q = (k * np.exp(-(D * D).sum(2, keepdims=True) / (2 * sr * sr))).astype("f4"); a += np.roll(I, (y, x), (0, 1)) * q; w += q
    return a / w
def one(p):
    I = np.asarray(Image.open(p).convert("RGB"), "f4") / 255; g = gf(I, (1.7, 1.7, 0))
    for _ in range(3): g = joint(I, g, 4, 2.4, .07)
    light = joint(I, gf(I, (.8, .8, 0)), 2, 1.2, .06)
    l = I.mean(2); hp = np.abs(l - gf(l, 1.0)); m = np.clip((gf(hp, 5) / (gf(l, 5) + .05) - .10) / .07, 0, 1)[..., None]       # yalnız yoğun benekli bölge
    Image.fromarray((np.clip(light * (1 - m) + g * m, 0, 1) * 255 + .5).astype("u1")).save(Path(sys.argv[2]) / Path(p).name, quality=96)
if __name__ == "__main__":
    Path(sys.argv[2]).mkdir(parents=True, exist_ok=True)
    with Pool(4) as q: q.map(one, sorted(map(str, Path(sys.argv[1]).glob("*.jpg"))))
