"""python3 ripple.py <çıktı.jpg>: döşenebilir su yüzeyi. XY normal, B yükseklik (köpük deseni)."""
import sys, numpy as np
from PIL import Image
N = 512; r = np.random.default_rng(7); k = np.fft.fftfreq(N) * N; X, Y = np.meshgrid(k, k); K = np.hypot(X, Y) + 1e-6
A = np.where((K > 3) & (K < 90), K ** -2.0, 0) * (.35 + (np.abs(Y) / K) ** 2); h = np.real(np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) * A)); h = h / h.std(); h = np.sign(h) * np.abs(h) ** .85 + .25 * np.maximum(h, 0) ** 1.6; h -= h.mean()
gx, gy = np.roll(h, -1, 1) - np.roll(h, 1, 1), np.roll(h, 1, 0) - np.roll(h, -1, 0); s = 1.9 / np.hypot(gx, gy).std() / 3; n = np.dstack([-gx * s, -gy * s, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True); hh = np.clip(.5 + h / 5, 0, 1)
Image.fromarray((np.dstack([n[..., 0] * .5 + .5, n[..., 1] * .5 + .5, hh]) * 255).astype(np.uint8)).save(sys.argv[1], quality=94); print(n[..., 2].min())
