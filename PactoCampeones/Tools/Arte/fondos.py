"""Fondos de 1920x1080 (JPG): menú al atardecer, mesa del draft y campo de batalla."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from kit import hexc, save, vgrad, radial

W, H = 1920, 1080


def ridge(seed, base, amp, freq):
    rng = np.random.default_rng(seed)
    xs = np.arange(W, dtype=np.float32)
    y = np.full(W, base, np.float32)
    for k in range(1, 6):
        y += amp / k * np.sin(xs / W * math.tau * freq * k + rng.uniform(0, 6.28))
    return y


def layer_fill(img, ys, top_col, bot_col, blur=0):
    mask = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(mask)
    pts = [(x, float(ys[x])) for x in range(0, W, 4)] + [(W, H), (0, H)]
    d.polygon(pts, fill=255)
    top = int(min(ys))
    g = vgrad(W, H, [(0, top_col), (max(0.01, top / H), top_col), (1, bot_col)])
    if blur:
        mask = mask.filter(ImageFilter.GaussianBlur(blur))
    img.paste(g, (0, 0), mask)


def fog(img, y, h, col, alpha):
    band = Image.new("RGBA", (W, H), col + (0,))
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).rectangle([0, y - h / 2, W, y + h / 2], fill=alpha)
    band.putalpha(m.filter(ImageFilter.GaussianBlur(h / 2)))
    img.alpha_composite(band)


def stars(img, n, y_max, seed):
    rng = np.random.default_rng(seed)
    d = ImageDraw.Draw(img)
    for _ in range(n):
        x, y = rng.uniform(0, W), rng.uniform(0, y_max) ** 1.0
        r = rng.choice([1, 1, 1.5, 2, 2.5])
        a = int(rng.uniform(120, 255) * (1 - y / y_max) ** 0.5)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 250, 230, a))


def menu():
    img = vgrad(W, H, [(0, (22, 18, 64, 255)), (0.45, (92, 52, 130, 255)), (0.72, (240, 128, 96, 255)), (1, (255, 196, 120, 255))])
    stars(img, 260, 420, 1)
    sun = radial(W, H, W * 0.5, H * 0.66, 520, (255, 220, 160, 200), (255, 220, 160, 0), 1.4)
    img.alpha_composite(sun)
    img.alpha_composite(radial(W, H, W * 0.5, H * 0.66, 120, (255, 245, 210, 255), (255, 240, 200, 0), 2.5))
    # nubes
    cl = Image.new("RGBA", (W, H), (255, 190, 170, 0))
    m = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    rng = np.random.default_rng(4)
    for _ in range(26):
        x, y = rng.uniform(-100, W + 100), rng.uniform(380, 560)
        d.ellipse([x - 160, y - 26, x + 160, y + 26], fill=int(rng.uniform(40, 90)))
    cl.putalpha(m.filter(ImageFilter.GaussianBlur(18)))
    img.alpha_composite(cl)
    layer_fill(img, ridge(1, 640, 60, 1.3), (150, 92, 150, 255), (120, 80, 140, 255), 1)
    fog(img, 700, 120, (255, 170, 140), 90)
    layer_fill(img, ridge(2, 740, 70, 1.8), (96, 58, 120, 255), (70, 44, 100, 255), 1)
    fog(img, 790, 100, (220, 130, 150), 70)
    # castillo en la colina
    c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(c)
    col = (44, 28, 70, 255)
    bx, by = 1430, 760
    d.rectangle([bx, by - 120, bx + 220, by + 40], fill=col)
    for tx, th in ((bx - 30, 210), (bx + 90, 260), (bx + 230, 190)):
        d.rectangle([tx, by - th, tx + 50, by + 40], fill=col)
        d.polygon([(tx - 8, by - th), (tx + 25, by - th - 60), (tx + 58, by - th)], fill=col)
        d.rectangle([tx + 20, by - th + 30, tx + 30, by - th + 50], fill=(255, 200, 120, 255))
    img.alpha_composite(c)
    layer_fill(img, ridge(3, 860, 50, 1.1), (46, 30, 74, 255), (30, 20, 52, 255), 1)
    layer_fill(img, ridge(5, 980, 30, 2.2), (26, 18, 44, 255), (18, 12, 32, 255), 1)
    return img


def draft():
    img = radial(W, H, W / 2, H * 0.45, 1250, (66, 50, 120, 255), (12, 8, 28, 255), 1.0)
    # rombos sutiles
    pat = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(pat)
    s = 90
    for i in range(-2, W // s + 3):
        for j in range(-2, H // s + 3):
            cx, cy = i * s + (j % 2) * s / 2, j * s * 0.6
            d.polygon([(cx, cy - 22), (cx + 22, cy), (cx, cy + 22), (cx - 22, cy)], outline=26)
    lay = Image.new("RGBA", (W, H), (255, 220, 150, 0))
    lay.putalpha(pat)
    img.alpha_composite(lay)
    # haz de luz dorada desde arriba
    beam = Image.new("L", (W, H), 0)
    ImageDraw.Draw(beam).polygon([(W / 2 - 260, 0), (W / 2 + 260, 0), (W / 2 + 700, H), (W / 2 - 700, H)], fill=60)
    beam = beam.filter(ImageFilter.GaussianBlur(80))
    lay = Image.new("RGBA", (W, H), (255, 215, 150, 0))
    lay.putalpha(beam)
    img.alpha_composite(lay)
    # bokeh
    rng = np.random.default_rng(8)
    bok = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(bok)
    for _ in range(40):
        x, y, r = rng.uniform(0, W), rng.uniform(0, H), rng.uniform(10, 40)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 210, 160, int(rng.uniform(10, 30))))
    img.alpha_composite(bok.filter(ImageFilter.GaussianBlur(4)))
    # mesa: banda inferior más oscura
    img.alpha_composite(vgrad(W, H, [(0, (0, 0, 0, 0)), (0.62, (0, 0, 0, 0)), (0.66, (10, 6, 22, 120)), (1, (6, 4, 14, 200))]))
    return img


def arena():
    img = vgrad(W, H, [(0, (92, 170, 235, 255)), (0.28, (186, 226, 246, 255)), (0.36, (220, 238, 230, 255)), (1, (220, 238, 230, 255))])
    # nubes
    cl = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    m = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    rng = np.random.default_rng(2)
    for _ in range(18):
        x, y = rng.uniform(-100, W + 100), rng.uniform(40, 240)
        for k in range(5):
            r = rng.uniform(30, 70)
            d.ellipse([x + k * 40 - r, y - r * 0.7, x + k * 40 + r, y + r * 0.7], fill=200)
    cl.putalpha(m.filter(ImageFilter.GaussianBlur(10)))
    img.alpha_composite(cl)
    layer_fill(img, ridge(11, 300, 40, 1.5), (150, 190, 210, 255), (140, 180, 200, 255), 1)
    layer_fill(img, ridge(12, 350, 26, 3.0), (92, 150, 120, 255), (80, 136, 108, 255), 1)
    # árboles lejanos (copas redondas)
    tr = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(tr)
    for i in range(70):
        x = rng.uniform(0, W)
        y = 360 + rng.uniform(-10, 30)
        r = rng.uniform(26, 50)
        col = (54 + int(rng.uniform(0, 20)), 110 + int(rng.uniform(0, 30)), 80, 255)
        d.ellipse([x - r, y - r * 1.2, x + r, y + r * 0.6], fill=col)
    img.alpha_composite(tr.filter(ImageFilter.GaussianBlur(1.5)))
    # hierba
    grass = vgrad(W, H, [(0, (120, 190, 90, 255)), (0.36, (120, 190, 90, 255)), (0.6, (112, 182, 82, 255)), (1, (78, 146, 64, 255))])
    gm = Image.new("L", (W, H), 0)
    ImageDraw.Draw(gm).rectangle([0, 390, W, H], fill=255)
    img.paste(grass, (0, 0), gm.filter(ImageFilter.GaussianBlur(3)))
    # arena central más clara
    img.alpha_composite(radial(W, H, W / 2, 730, 820, (230, 220, 160, 110), (230, 220, 160, 0), 1.6).resize((W, H)))
    ov = Image.new("L", (W, H), 0)
    ImageDraw.Draw(ov).ellipse([180, 470, W - 180, 1000], fill=255)
    ring = Image.new("L", (W, H), 0)
    ImageDraw.Draw(ring).ellipse([180, 470, W - 180, 1000], outline=255, width=10)
    lay = Image.new("RGBA", (W, H), (240, 230, 190, 0))
    lay.putalpha(ring.filter(ImageFilter.GaussianBlur(3)).point(lambda v: v * 120 // 255))
    img.alpha_composite(lay)
    # matas de hierba, flores y piedras
    det = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(det)
    for _ in range(900):
        x, y = rng.uniform(0, W), rng.uniform(410, H)
        s = 0.5 + (y - 400) / 700
        col = (70 + int(rng.uniform(0, 40)), 140 + int(rng.uniform(0, 50)), 60, 200)
        for k in range(3):
            d.line([(x + k * 3 * s, y), (x + (k - 1) * 5 * s, y - 12 * s)], fill=col, width=max(1, int(2 * s)))
    for _ in range(140):
        x, y = rng.uniform(0, W), rng.uniform(420, H)
        s = 0.5 + (y - 400) / 700
        col = [(255, 240, 120), (255, 160, 190), (255, 255, 255), (180, 160, 255)][int(rng.integers(0, 4))]
        r = 3.5 * s
        d.ellipse([x - r, y - r, x + r, y + r], fill=col + (230,))
    for _ in range(26):
        x = rng.choice([rng.uniform(20, 220), rng.uniform(W - 220, W - 20)])
        y = rng.uniform(450, H - 30)
        s = 0.6 + (y - 400) / 600
        rx, ry = rng.uniform(26, 50) * s, rng.uniform(16, 26) * s
        d.ellipse([x - rx, y - ry, x + rx, y + ry * 0.7], fill=(130, 136, 150, 255))
        d.ellipse([x - rx * 0.7, y - ry * 0.9, x + rx * 0.4, y - ry * 0.2], fill=(170, 176, 186, 255))
    img.alpha_composite(det)
    # sombras suaves en los bordes
    img.alpha_composite(radial(W, H, W / 2, 700, 1300, (0, 0, 0, 0), (20, 30, 20, 160), 2.2))
    return img


def generate():
    save(menu(), "bg_menu.jpg", 88)
    save(draft(), "bg_draft.jpg", 88)
    save(arena(), "bg_arena.jpg", 88)
