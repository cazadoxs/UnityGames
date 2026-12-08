"""Fondos verticales de 270x480 en pixel art: campo de batalla, menú y taberna del draft."""
import math, random
from px import *
from unidades import UNITS

W, H = 270, 480


def tree(img, cx, by, r, rng, col=(52, 112, 66)):
    rect(img, cx - 1, by - r // 2, cx + 1, by, (98, 62, 38))
    for y in range(-r * 2, 1):
        for x in range(-r, r + 1):
            d = math.hypot(x, (y + r) * 0.9)
            if d <= r:
                c = col
                if x + y < -r * 1.2:
                    c = light(col, 0.25)
                elif x - y > r * 0.6:
                    c = dark(col, 0.25)
                if d > r - 1:
                    c = (24, 20, 37)
                pset(img, cx + x, by - r // 2 + y, c)


def arena():
    rng = random.Random(3)
    img = new(W, H)
    g1, g2 = (98, 170, 72), (88, 158, 66)
    for y in range(H):
        for x in range(W):
            c = g1 if ((x // 18) + (y // 18)) % 2 == 0 else g2
            pset(img, x, y, c)
    # camino central de tierra
    for y in range(40, 410):
        wob = int(2 * math.sin(y / 23))
        for x in range(118 + wob, 153 + wob):
            c = (196, 160, 104) if (x * 7 + y * 3) % 11 else (176, 140, 90)
            edge = x in (118 + wob, 152 + wob)
            pset(img, x, y, (150, 116, 74) if edge else c)
    # matas de hierba y flores
    for _ in range(420):
        x, y = rng.randrange(14, W - 14), rng.randrange(30, 420)
        if 114 < x < 156:
            continue
        k = rng.random()
        if k < 0.7:
            pset(img, x, y, (64, 130, 56)); pset(img, x + 1, y - 1, (64, 130, 56)); pset(img, x - 1, y - 1, (64, 130, 56))
        elif k < 0.85:
            pset(img, x, y, (250, 240, 120)); pset(img, x, y + 1, (52, 112, 66))
        else:
            pset(img, x, y, (240, 120, 150)); pset(img, x, y + 1, (52, 112, 66))
    # piedras en el borde del camino
    for _ in range(30):
        x, y = rng.choice([rng.randrange(108, 118), rng.randrange(153, 163)]), rng.randrange(50, 400)
        rect(img, x, y, x + 2, y + 1, (150, 144, 140)); pset(img, x, y, (200, 196, 190)); rect(img, x, y + 2, x + 2, y + 2, (92, 88, 92))
    # línea del centro
    for x in range(14, W - 14):
        if (x // 4) % 2 == 0:
            pset(img, x, 224, (230, 240, 200))
    # campamentos: arriba el rival (rojo), abajo tú (azul)
    for (y0, team) in ((26, (190, 56, 56)), (404, (60, 110, 210))):
        rect(img, 0, y0, W - 1, y0 + 21, (120, 112, 110))
        for bx in range(0, W, 10):
            for by in range(y0, y0 + 22, 6):
                off = 5 if (by // 6) % 2 else 0
                rect(img, bx + off, by, bx + off, by + 5, (92, 88, 92))
            rect(img, bx, y0 + 5, bx + 9, y0 + 5, (92, 88, 92))
        top = y0 + 21 if y0 < 200 else y0
        rect(img, 0, top, W - 1, top, (24, 20, 37))
        # almenas y estandartes
        for bx in range(20, W - 20, 46):
            by = y0 + 21 if y0 < 200 else y0 - 13
            rect(img, bx, by - 2 if y0 > 200 else by, bx, by + (13 if y0 < 200 else 13), (98, 62, 38))
            for k in range(10):
                w = 7 if k < 8 else 7 - (k - 7) * 2
                rect(img, bx + 1, (by + 1 if y0 < 200 else by + 1) + k, bx + max(1, w), (by + 1 if y0 < 200 else by + 1) + k, team if k % 4 else light(team, 0.25))
    # árboles en los lados
    for y in range(60, 420, 26):
        tree(img, 4 + rng.randrange(-2, 3), y + rng.randrange(-4, 5), 9, rng)
        tree(img, W - 5 + rng.randrange(-2, 3), y + 13 + rng.randrange(-4, 5), 9, rng)
    save(img, "bg_arena")


def menu():
    rng = random.Random(5)
    img = new(W, H)
    bands = [(34, 22, 64), (52, 32, 88), (82, 44, 110), (124, 58, 120), (176, 78, 112), (226, 112, 96), (246, 160, 96)]
    for y in range(H):
        k = min(len(bands) - 1, int(y / 330 * len(bands)))
        rect(img, 0, y, W - 1, y, bands[k])
        # tramado entre bandas
        if k + 1 < len(bands) and (y % int(330 / len(bands))) > 330 / len(bands) - 4:
            for x in range(y % 2, W, 2):
                pset(img, x, y, bands[k + 1])
    for _ in range(70):
        x, y = rng.randrange(W), rng.randrange(0, 170)
        pset(img, x, y, (255, 255, 230) if rng.random() < 0.6 else (190, 180, 255))
    # luna
    for y in range(-14, 15):
        for x in range(-14, 15):
            d = math.hypot(x, y)
            if d < 14:
                c = (255, 244, 210) if d < 12 else (240, 220, 170)
                if math.hypot(x - 5, y - 3) < 3 or math.hypot(x + 4, y + 5) < 2:
                    c = (226, 206, 160)
                pset(img, 210 + x, 70 + y, c)
    # montañas lejanas y cercanas
    for layer, (base, col, amp, f) in enumerate(((300, (90, 54, 118), 60, 0.021), (340, (60, 38, 90), 45, 0.034))):
        for x in range(W):
            top = base - int(amp * (0.5 + 0.5 * math.sin(x * f + layer * 2)) * (0.6 + 0.4 * math.sin(x * f * 2.7)))
            rect(img, x, top, x, H - 1, col)
            pset(img, x, top, light(col, 0.25))
    # castillo
    cx, by = 135, 352
    rect(img, cx - 40, by - 50, cx + 40, by, (36, 24, 56))
    for tx in (cx - 46, cx + 34):
        rect(img, tx, by - 74, tx + 12, by, (36, 24, 56))
        for k in range(0, 14, 4):
            rect(img, tx + k, by - 78, tx + k + 1, by - 74, (36, 24, 56))
        for k in range(8):
            rect(img, tx + 6 - k // 2, by - 86 + k, tx + 6 + k // 2, by - 86 + k, (36, 24, 56))
    rect(img, cx - 8, by - 92, cx + 8, by - 50, (36, 24, 56))
    for k in range(12):
        rect(img, cx - k // 2 - 1, by - 104 + k, cx + k // 2 + 1, by - 104 + k, (36, 24, 56))
    rect(img, cx, by - 114, cx, by - 104, (36, 24, 56))
    rect(img, cx + 1, by - 114, cx + 7, by - 110, (226, 68, 68))
    for (wx, wy) in ((cx - 30, by - 36), (cx - 14, by - 36), (cx + 12, by - 36), (cx + 28, by - 36), (cx - 2, by - 80), (cx - 41, by - 60), (cx + 39, by - 60)):
        rect(img, wx, wy, wx + 2, wy + 4, (255, 210, 100))
    for k in range(0, 80, 6):
        rect(img, cx - 40 + k, by - 54, cx - 37 + k, by - 50, (36, 24, 56))
    # colina en primer plano
    for x in range(W):
        top = 372 + int(8 * math.sin(x / 30))
        for y in range(top, H):
            c = (70, 130, 60) if ((x // 3 + y // 3) % 7) else (60, 116, 54)
            pset(img, x, y, c)
        pset(img, x, top, (130, 200, 100))
    for _ in range(200):
        x, y = rng.randrange(W), rng.randrange(380, H)
        pset(img, x, y, (52, 100, 48))
    save(img, "bg_menu")


def taberna():
    rng = random.Random(9)
    img = new(W, H)
    for y in range(H):
        plank = y // 14
        base = (92, 58, 40) if plank % 2 else (100, 64, 44)
        for x in range(W):
            c = base
            if (x + plank * 37) % 90 == 0:
                c = (58, 34, 24)
            elif (x * 3 + y * 7 + plank * 11) % 23 == 0:
                c = dark(base, 0.15)
            pset(img, x, y, c)
        if y % 14 == 0:
            rect(img, 0, y, W - 1, y, (52, 30, 22))
    # tapete de la mesa
    rect(img, 8, 40, W - 9, 300, (24, 20, 37))
    rect(img, 9, 41, W - 10, 299, (40, 96, 72))
    for y in range(42, 299):
        for x in range(10, W - 10):
            if (x + y) % 4 == 0:
                pset(img, x, y, (46, 106, 80))
    rect(img, 12, 44, W - 13, 44, (70, 140, 106))
    # viñeta tramada
    for y in range(H):
        for x in range(W):
            d = max(abs(x - W / 2) / (W / 2), abs(y - H / 2) / (H / 2))
            if d > 0.86 and (x + y) % 2 == 0:
                pset(img, x, y, (24, 16, 20))
            if d > 0.94:
                pset(img, x, y, (24, 16, 20))
    save(img, "bg_taberna")
