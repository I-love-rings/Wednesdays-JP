# 言語選択画面の日本の国旗（手描き風）を描く。ゲームのポルトガル国旗と同じ 345x271。
# ゲームの画像は使わず、輪郭のぎざぎざも乱数で作る。
#   py -3 src\make_flag.py 出力.png
import sys, random, math
from PIL import Image, ImageFilter
dst = sys.argv[1]
W, H = 345, 271
random.seed(20261210)
# 輪郭: 少し内側の角丸長方形に、ぼかしたノイズを足してしきい値で切る（クレヨンの塗り端のような形）
base = Image.new("L", (W, H), 0)
bp = base.load()
m = 10
for y in range(H):
    for x in range(W):
        dx = max(m - x, x - (W - 1 - m), 0); dy = max(m - y, y - (H - 1 - m), 0)
        d = math.hypot(dx, dy)
        bp[x, y] = max(0, min(255, int(255 - d * 40)))
edge = Image.effect_noise((W, H), 90).filter(ImageFilter.GaussianBlur(1.2))
ep = edge.load()
alpha = Image.new("L", (W, H), 0); ap = alpha.load()
for y in range(H):
    for x in range(W):
        dx = min(x, W - 1 - x); dy = min(y, H - 1 - y); d = min(dx, dy)
        v = bp[x, y] / 255.0
        if d > 14: a = 255
        else:
            t = (d / 14.0) + (ep[x, y] - 128) / 256.0 * 1.2
            a = 255 if t > 0.55 else (0 if t < 0.35 else int((t - 0.35) / 0.2 * 255))
            if 0 < a < 255 and random.random() < 0.25: a = 0
        ap[x, y] = a
img = Image.new("RGBA", (W, H))
px = img.load()
noise = Image.effect_noise((W, H), 40).filter(ImageFilter.GaussianBlur(0.6)).load()
cx, cy = W * 0.5, H * 0.5
R = H * 0.3
jag = [R + random.uniform(-3.0, 3.0) for _ in range(720)]
for i in range(1, 720):
    jag[i] = jag[i] * 0.5 + jag[i - 1] * 0.5
for y in range(H):
    for x in range(W):
        a = ap[x, y]
        if a == 0:
            px[x, y] = (0, 0, 0, 0); continue
        n = (noise[x, y] - 128) / 128.0
        dx, dy = x - cx, y - cy
        d = math.hypot(dx, dy)
        r = jag[int((math.degrees(math.atan2(dy, dx)) + 360) * 2) % 720]
        if d < r - 1.5 or (d < r + 1.5 and random.random() < 0.5 + (r - d) / 3):
            c = (int(230 + 12 * n), int(36 + 14 * n), int(50 + 14 * n))
            if random.random() < 0.03: c = (245, 120, 120)
        else:
            v = int(241 + 9 * n); c = (v, v, v)
            if random.random() < 0.02: c = (225, 225, 225)
        px[x, y] = (max(0, min(255, c[0])), max(0, min(255, c[1])), max(0, min(255, c[2])), a)
img.save(dst)
print("saved", dst, W, H)
