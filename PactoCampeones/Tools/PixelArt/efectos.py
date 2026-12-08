"""Retratos de los líderes y efectos animados (tiras de fotogramas en una fila)."""
import math, random
from PIL import Image
from px import *

INK = (24, 20, 37)


def ellipse(img, cx, cy, rx, ry, col, cond=None):
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            if ((x - cx) / max(rx, 0.1)) ** 2 + ((y - cy) / max(ry, 0.1)) ** 2 <= 1 and (cond is None or cond(x, y)):
                pset(img, x, y, col)


def strip(frames):
    w, h = frames[0].size
    out = new(w * len(frames), h)
    for i, f in enumerate(frames):
        out.alpha_composite(f, (i * w, 0))
    return out


# ------------------------------------------------------------------ retratos
LEADERS = {
    "Ayla": dict(skin=(240, 190, 150), hair=(110, 66, 42), style="hood", hood=(52, 112, 66), cloth=(70, 140, 70), trim=(176, 232, 112), acc="hoja", eyes=(52, 112, 66)),
    "Bruno": dict(skin=(196, 128, 100), hair=(228, 74, 48), style="barba", cloth=(150, 38, 46), trim=(152, 164, 182), acc="llama", eyes=INK),
    "Nerea": dict(skin=(246, 222, 210), hair=(226, 230, 244), style="larga", cloth=(72, 150, 226), trim=(160, 228, 252), acc="corona_hielo", eyes=(72, 150, 226)),
    "Vex": dict(skin=(236, 230, 206), hair=(78, 44, 116), style="calavera", hood=(78, 44, 116), cloth=(60, 36, 90), trim=(140, 86, 196), acc="none", eyes=(150, 255, 120)),
    "Sol": dict(skin=(236, 184, 140), hair=(240, 206, 120), style="larga", cloth=(236, 230, 206), trim=(250, 210, 80), acc="halo", eyes=(110, 66, 42)),
    "Tormenta": dict(skin=(226, 176, 140), hair=(40, 56, 110), style="corta", cloth=(90, 98, 120), trim=(160, 228, 252), acc="rayo", eyes=(160, 228, 252)),
}


def portrait(p):
    img = new(30, 30)
    skin, hair = p["skin"], p["hair"]
    # hombros
    ellipse(img, 15, 30, 13, 8, p["cloth"])
    ellipse(img, 15, 30, 13, 8, dark(p["cloth"], 0.25), lambda x, y: x > 19)
    for x in range(8, 23):
        pset(img, x, 23, p["trim"])
    if p["style"] in ("hood", "calavera"):
        ellipse(img, 15, 13, 10, 11, p["hood"])
        ellipse(img, 15, 13, 10, 11, dark(p["hood"], 0.25), lambda x, y: x > 18)
    if p["style"] == "larga":
        ellipse(img, 15, 15, 9, 11, hair)
        ellipse(img, 15, 15, 9, 11, dark(hair, 0.2), lambda x, y: x > 19)
    rect(img, 13, 18, 17, 22, dark(skin, 0.1))
    ellipse(img, 15, 13, 6.5, 7.5, skin)
    ellipse(img, 15, 13, 6.5, 7.5, dark(skin, 0.15), lambda x, y: x > 18)
    if p["style"] == "calavera":
        for (x, y) in ((12, 12), (13, 12), (17, 12), (18, 12), (12, 13), (13, 13), (17, 13), (18, 13)):
            pset(img, x, y, INK)
        pset(img, 12, 12, p["eyes"]); pset(img, 18, 12, p["eyes"])
        pset(img, 15, 15, INK)
        for x in range(12, 19):
            pset(img, x, 18, INK if x % 2 else skin)
        ellipse(img, 15, 7, 8, 4, p["hood"])
        return outline(img)
    # ojos y boca
    for x in (12, 18):
        rect(img, x, 12, x, 14, INK)
        pset(img, x, 12, p["eyes"])
        pset(img, x + (1 if x < 15 else -1), 12, (255, 255, 255))
    rect(img, 14, 17, 16, 17, dark(skin, 0.35))
    pset(img, 15, 15, dark(skin, 0.25))
    pset(img, 10, 15, (240, 140, 140)); pset(img, 20, 15, (240, 140, 140))
    if p["style"] == "barba":
        ellipse(img, 15, 18, 7, 5, hair, lambda x, y: y >= 16)
        rect(img, 13, 17, 17, 17, dark(skin, 0.35))
        rect(img, 10, 9, 20, 9, hair)
        rect(img, 11, 10, 13, 10, hair); rect(img, 17, 10, 19, 10, hair)
    elif p["style"] in ("larga", "corta"):
        ellipse(img, 15, 8, 8, 4.5, hair)
        for x in range(9, 22):
            if x % 3 == 0:
                pset(img, x, 11, hair)
        if p["style"] == "corta":
            rect(img, 8, 8, 9, 13, hair); rect(img, 21, 8, 22, 13, hair)
            pset(img, 22, 5, hair); pset(img, 8, 5, hair)
    elif p["style"] == "hood":
        ellipse(img, 15, 7, 9, 4, p["hood"])
        rect(img, 9, 10, 10, 16, hair); rect(img, 20, 10, 21, 16, hair)
    acc = p["acc"]
    if acc == "hoja":
        for (x, y) in ((22, 4), (23, 3), (23, 4), (24, 3), (22, 5), (24, 2)):
            pset(img, x, y, (176, 232, 112))
    elif acc == "llama":
        for k, (x, y) in enumerate(((5, 22), (5, 21), (6, 20), (5, 19), (6, 21), (4, 20))):
            pset(img, x, y, (252, 162, 52) if k % 2 else (228, 74, 48))
        for x in range(8, 23, 3):
            pset(img, x, 24, (200, 210, 230))
    elif acc == "corona_hielo":
        for x in range(9, 22, 3):
            rect(img, x, 3, x, 5, (160, 228, 252)); pset(img, x, 2, (255, 255, 255))
        rect(img, 9, 5, 21, 6, (72, 150, 226))
    elif acc == "halo":
        for x in range(9, 22):
            pset(img, x, 1, (250, 210, 80))
        pset(img, 8, 2, (250, 210, 80)); pset(img, 22, 2, (250, 210, 80))
    elif acc == "rayo":
        for (x, y) in ((24, 2), (23, 3), (22, 4), (23, 5), (24, 5), (23, 6), (22, 7)):
            pset(img, x, y, (250, 240, 120))
        pset(img, 11, 16, (160, 228, 252))
    return outline(img)


def portraits():
    for name, p in LEADERS.items():
        save(portrait(p), "l_" + name)


# ------------------------------------------------------------------ efectos animados
def impact():
    frames = []
    for k in range(4):
        f = new(13, 13)
        r = [3, 6, 5, 3][k]
        for a in range(8):
            ang = a * math.pi / 4
            for d in range(max(0, r - (2 if k > 1 else 4)), r + 1):
                pset(f, 6 + round(math.cos(ang) * d), 6 + round(math.sin(ang) * d), (255, 255, 255) if k < 2 else (250, 210, 80))
        if k < 2:
            ellipse(f, 6, 6, 2 - k, 2 - k, (255, 255, 255))
        frames.append(f)
    save(strip(frames), "fx_impacto")


def explosion(name, core, mid, outer, smoke, shards=False):
    rng = random.Random(7)
    frames = []
    for k in range(7):
        f = new(36, 36)
        r = [4, 8, 12, 14, 15, 15, 14][k]
        if shards:
            for a in range(12):
                ang = a * math.pi / 6 + 0.2
                L = r + 3
                for d in range(max(0, L - 7), L):
                    c = (255, 255, 255) if d > L - 3 else core
                    if k > 4:
                        c = mid
                    pset(f, 18 + round(math.cos(ang) * d), 18 + round(math.sin(ang) * d), c)
            if k < 3:
                ellipse(f, 18, 18, 6 - k * 2, 6 - k * 2, (255, 255, 255))
        else:
            if k < 5:
                ellipse(f, 18, 18, r, r, outer if k > 1 else mid)
                ellipse(f, 18, 18, r * 0.75, r * 0.75, mid)
                ellipse(f, 18, 18, r * 0.45 * (1 if k < 3 else 0.5), r * 0.45 * (1 if k < 3 else 0.5), core)
                # borde tramado
                for _ in range(40):
                    a = rng.random() * math.tau
                    pset(f, 18 + round(math.cos(a) * r), 18 + round(math.sin(a) * r), outer)
            else:
                for _ in range(7):
                    a = rng.random() * math.tau
                    d = r * 0.6
                    ellipse(f, 18 + math.cos(a) * d, 18 + math.sin(a) * d - (k - 4) * 2, 4 - (k - 5) * 1.5, 4 - (k - 5) * 1.5, smoke)
        frames.append(f)
    save(strip(frames), name)


def poof():
    frames = []
    for k in range(5):
        f = new(18, 18)
        for a in range(6):
            ang = a * math.pi / 3
            d = 2 + k * 1.6
            rr = [3, 3.5, 3, 2, 1][k]
            ellipse(f, 9 + math.cos(ang) * d, 9 + math.sin(ang) * d - k * 0.5, rr, rr, (236, 232, 244) if k < 3 else (180, 176, 196))
        frames.append(f)
    save(strip(frames), "fx_puf")


def lightning():
    rng = random.Random(11)
    frames = []
    for k in range(3):
        f = new(24, 220)
        x = 12
        pts = []
        for y in range(0, 220, 10):
            pts.append((x, y))
            x = max(3, min(20, x + rng.randrange(-5, 6)))
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            for t in range(11):
                xx = round(x0 + (x1 - x0) * t / 10)
                yy = round(y0 + (y1 - y0) * t / 10)
                for dx in (-1, 0, 1):
                    pset(f, xx + dx, yy, (160, 228, 252) if dx else (255, 255, 255))
            if rng.random() < 0.4:
                bx, by = x0, y0
                for t in range(rng.randrange(4, 9)):
                    bx += rng.choice((-1, 1)); by += 1
                    pset(f, bx, by, (160, 228, 252))
        frames.append(f)
    save(strip(frames), "fx_rayo")


def roots():
    frames = []
    for k in range(5):
        f = new(40, 28)
        hgt = [4, 10, 16, 18, 12][k]
        for i, x in enumerate((6, 12, 19, 26, 33)):
            h = max(0, hgt - (i % 2) * 4)
            for y in range(h):
                w = max(1, (h - y) // 5 + 1)
                for dx in range(-w, w + 1):
                    c = (98, 62, 38) if dx <= 0 else (70, 44, 28)
                    pset(f, x + dx + (y // 4) * (1 if i % 2 else -1), 27 - y, c)
            if h > 6:
                pset(f, x + (h // 4) * (1 if i % 2 else -1), 27 - h, (176, 232, 112))
                pset(f, x + 1 + (h // 4) * (1 if i % 2 else -1), 26 - h, (110, 190, 84))
        frames.append(outline(f))
    save(strip(frames), "fx_raices")


def geyser():
    frames = []
    for k in range(6):
        f = new(22, 60)
        h = [8, 26, 46, 56, 40, 16][k]
        w = [3, 5, 6, 6, 5, 3][k]
        for y in range(h):
            ww = w - (1 if y > h - 6 else 0)
            for dx in range(-ww, ww + 1):
                c = (255, 230, 140) if abs(dx) < ww - 2 else (252, 162, 52) if abs(dx) < ww else (228, 74, 48)
                pset(f, 11 + dx + int(math.sin((y + k * 5) / 4) * 1.5), 59 - y, c)
        for i in range(k * 2):
            pset(f, 11 + ((i * 7) % 13) - 6, 59 - h - (i * 5) % 8, (252, 162, 52))
        frames.append(f)
    save(strip(frames), "fx_geiser")


def rune():
    f = new(64, 32)
    for a in range(360):
        t = math.radians(a)
        for rr in (31, 30, 22):
            x, y = 32 + math.cos(t) * rr, 16 + math.sin(t) * rr * 0.5
            pset(f, round(x), round(y), (255, 255, 255) if rr != 22 else (200, 200, 220))
    for k in range(6):
        t = k * math.pi / 3
        x, y = 32 + math.cos(t) * 26, 16 + math.sin(t) * 13
        rect(f, round(x) - 1, round(y) - 1, round(x) + 1, round(y) + 1, (255, 255, 255))
    for k in range(3):
        t0, t1 = k * 2 * math.pi / 3, k * 2 * math.pi / 3 + 2 * math.pi / 3 * 2
        for s in range(40):
            tt = t0 + (t1 - t0) * s / 40
            pass
    for k in range(6):
        a, b = k * math.pi / 3, (k + 2) * math.pi / 3
        for s in range(30):
            u = s / 30
            x = 32 + (math.cos(a) * (1 - u) + math.cos(b) * u) * 22
            y = 16 + (math.sin(a) * (1 - u) + math.sin(b) * u) * 11
            pset(f, round(x), round(y), (220, 220, 240))
    save(f, "fx_runa")


def light_column():
    f = new(24, 120)
    for y in range(120):
        a = int(255 * (y / 120) ** 0.7)
        for x in range(24):
            d = abs(x - 11.5) / 12
            if d < 1:
                c = (255, 250, 220) if d < 0.35 else (250, 210, 80)
                if (x + y) % 2 == 0 or d < 0.6:
                    f.putpixel((x, y), c + (int(a * (1 - d * 0.6)),))
    save(f, "fx_luz")


def build():
    portraits()
    impact()
    explosion("fx_explosion", (255, 250, 220), (252, 162, 52), (228, 74, 48), (110, 100, 110))
    explosion("fx_estallido_hielo", (230, 248, 255), (160, 228, 252), (72, 150, 226), (200, 230, 250), shards=True)
    explosion("fx_explosion_sombra", (230, 210, 255), (196, 160, 246), (140, 86, 196), (78, 44, 116))
    poof()
    lightning()
    roots()
    geyser()
    rune()
    light_column()
