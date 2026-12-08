#!/usr/bin/env python3
"""Segunda tanda de arte de Draft Showdown: efectos grandes, fondos, interfaz ornamentada y poses extra.

Lo llama generar_pixelart.py al final; también se puede ejecutar solo.

Escribe en Assets/Resources/DraftShowdown:
  heroes_extra.png  10 filas x 7 columnas de 16x16:
                    0 contorno blanco, 1 ataque azul, 2 ataque rojo, 3 golpeado azul, 4 golpeado rojo,
                    5 paso azul, 6 paso rojo
  fx32.png          filas de 6 fotogramas de 32x32 (ver FX32_ORDER)
  glow.png          brillo 16x16 en (0,0) y 32x32 en (16,0), blancos con alfa escalonado
  bg_sky.png        cielo 320x180 del título
  bg_far.png, bg_near.png, bg_front.png   capas de parallax (320 de ancho, repetibles)
  vignette.png      viñeta del tablero 160x112
  cloud.png         sombra de nube 64x40
  ui2.png           panel ornamentado, botones, cursores, antorcha, estandartes, sello de bloqueo...
"""
import math
import os
import random
from PIL import Image, ImageDraw

import generar_pixelart as gp

RES = gp.RES
P = gp.BASE

def rgba(c, a=255):
    return tuple(c[:3]) + (a,)

# ---------------------------------------------------------------- poses extra de los héroes
def shift_top(rows, dx, top=12):
    out = []
    for i, r in enumerate(rows):
        if i < top:
            r = ("." * dx + r[:16 - dx]) if dx > 0 else (r[-dx:] + "." * (-dx))
        out.append(r)
    return out

def step_pose(rows):
    """Fotograma de paso: piernas separadas un píxel."""
    out = list(rows)
    for i in range(12, 16):
        r = out[i]
        left, right = r[:8], r[8:]
        out[i] = (left[1:] + ".") + ("." + right[:-1])
    return out

def outline_img(rows):
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    solid = [[c != "." for c in r] for r in rows]
    for y in range(16):
        for x in range(16):
            if solid[y][x]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < 16 and 0 <= ny < 16 and solid[ny][nx]:
                    img.putpixel((x, y), (255, 255, 255, 255))
                    break
    return img

def heroes_extra():
    img = Image.new("RGBA", (16 * 7, 16 * len(gp.HERO_ORDER)), (0, 0, 0, 0))
    for row, name in enumerate(gp.HERO_ORDER):
        rows = gp.HEROES[name]
        img.alpha_composite(outline_img(rows), (0, row * 16))
        poses = [(shift_top(rows, 1), "blue"), (shift_top(rows, 1), "red"),
                 (shift_top(rows, -1), "blue"), (shift_top(rows, -1), "red"),
                 (step_pose(rows), "blue"), (step_pose(rows), "red")]
        for col, (fr, team) in enumerate(poses, start=1):
            gp.draw(img, fr, col * 16, row * 16, gp.pal(team), name=f"{name} pose {col}")
    img.save(os.path.join(RES, "heroes_extra.png"))
    return img

# ---------------------------------------------------------------- efectos 32x32 procedurales
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

def dither(x, y, k):
    """True si el píxel sobrevive con densidad k (0..1), con trama ordenada."""
    return (BAYER[y % 4][x % 4] + 0.5) / 16.0 < k

def cell():
    return Image.new("RGBA", (32, 32), (0, 0, 0, 0))

def put(im, x, y, c, a=255):
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((int(x), int(y)), rgba(c, a))

def fx_explosion():
    frames = []
    rng = random.Random(4)
    radii = [5, 9, 12, 14, 15, 15]
    for f, r in enumerate(radii):
        im = cell()
        for y in range(32):
            for x in range(32):
                d = math.hypot(x - 15.5, y - 15.5) + rng.uniform(-1.2, 1.2)
                if d > r:
                    continue
                k = d / r
                if f <= 1:
                    c = P["x"] if k < 0.35 else P["y"] if k < 0.6 else P["o"] if k < 0.85 else P["r"]
                elif f <= 3:
                    if k < 0.45 - f * 0.1:
                        c = P["y"]
                    elif k < 0.75:
                        c = P["o"]
                    else:
                        c = P["r"]
                    if not dither(x, y, 1.15 - f * 0.18 + k * 0.2):
                        c = P["M"] if f == 3 else c
                else:
                    if k < 0.55 or not dither(x, y, 0.75 - (f - 4) * 0.35):
                        continue
                    c = P["m"] if (x + y + f) % 3 else P["M"]
                put(im, x, y, c)
        frames.append(im)
    return frames

def fx_ring(color, inner):
    frames = []
    for f, r in enumerate([4, 7, 10, 12, 14, 15]):
        im = cell()
        th = 2.2 if f < 3 else 1.3
        for y in range(32):
            for x in range(32):
                d = math.hypot(x - 15.5, y - 15.5)
                if abs(d - r) < th:
                    if f >= 4 and not dither(x, y, 0.9 - (f - 4) * 0.4):
                        continue
                    put(im, x, y, color if abs(d - r) > th * 0.45 else inner)
        frames.append(im)
    return frames

def fx_column():
    frames = []
    for f, w in enumerate([2, 6, 10, 10, 6, 2]):
        im = cell()
        for y in range(32):
            for x in range(32):
                dx = abs(x - 15.5)
                if dx > w / 2:
                    continue
                k = dx / max(1, w / 2)
                c = P["x"] if k < 0.35 else P["e"] if k < 0.75 else P["E"]
                if f >= 4 and not dither(x, y, 0.8 - (f - 4) * 0.3):
                    continue
                put(im, x, y, c, 235 if c != P["x"] else 255)
        rng = random.Random(f)
        for _ in range(6):
            put(im, rng.randint(6, 25), rng.randint(0, 31), P["x"])
        frames.append(im)
    return frames

def fx_circle():
    frames = []
    for f in range(6):
        im = cell()
        for a in range(0, 360, 3):
            t = math.radians(a)
            put(im, 15.5 + 13 * math.cos(t), 15.5 + 6.5 * math.sin(t), P["Y"])
            put(im, 15.5 + 10 * math.cos(t), 15.5 + 5 * math.sin(t), P["y"])
        for k in range(6):
            t = math.radians(k * 60 + f * 12)
            x, y = 15.5 + 11.5 * math.cos(t), 15.5 + 5.7 * math.sin(t)
            for dx, dy in ((0, 0), (1, 0), (0, -1)):
                put(im, x + dx, y + dy, P["x"])
        frames.append(im)
    return frames

def fx_ice():
    frames = []
    rng = random.Random(9)
    spikes = [(math.radians(a + rng.uniform(-10, 10)), rng.uniform(0.7, 1.0)) for a in range(0, 360, 40)]
    for f, L in enumerate([4, 8, 12, 14, 14, 14]):
        im = cell()
        for ang, s in spikes:
            n = int(L * s)
            for i in range(n):
                x = 15.5 + math.cos(ang) * i
                y = 15.5 + math.sin(ang) * i
                if f >= 4 and i < n * (f - 3) * 0.4:
                    continue
                c = P["x"] if i > n - 3 else P["c"] if i > n * 0.4 else P["C"]
                put(im, x, y, c)
                if i < n - 2:
                    put(im, x + math.sin(ang), y - math.cos(ang), P["C"])
        frames.append(im)
    return frames

def fx_smoke(c1, c2):
    frames = []
    rng = random.Random(2)
    blobs = [(rng.uniform(-6, 6), rng.uniform(-6, 6), rng.uniform(3, 6)) for _ in range(5)]
    for f in range(6):
        im = cell()
        grow = 0.5 + f * 0.25
        dens = 1.0 if f < 3 else 1.0 - (f - 2) * 0.28
        for bx, by, br in blobs:
            cx, cy, r = 15.5 + bx * grow, 15.5 + by * grow - f, br * grow
            for y in range(32):
                for x in range(32):
                    d = math.hypot(x - cx, y - cy)
                    if d < r and dither(x, y, dens):
                        put(im, x, y, c1 if d < r * 0.6 and y < cy else c2)
        frames.append(im)
    return frames

def fx_whirl():
    frames = []
    for f in range(6):
        im = cell()
        for arm in range(3):
            base = arm * 120 + f * 40
            for a in range(0, 100, 2):
                t = math.radians(base + a)
                r = 13 - a * 0.03
                c = P["x"] if a > 80 else P["w"] if a > 40 else P["g"]
                if a < 30 and not dither(int(a), arm, 0.6):
                    continue
                put(im, 15.5 + r * math.cos(t), 15.5 + r * 0.7 * math.sin(t), c)
                put(im, 15.5 + (r - 1) * math.cos(t), 15.5 + (r - 1) * 0.7 * math.sin(t), c)
        frames.append(im)
    return frames

def fx_slash():
    frames = []
    for f in range(6):
        im = cell()
        if f >= 5:
            frames.append(im)
            continue
        span = [40, 110, 160, 170, 170][f]
        for a in range(0, span, 2):
            t = math.radians(-120 + a)
            for r, c in ((13, P["c"]), (12, P["x"]), (11, P["x"]), (10, P["w"])):
                if f >= 3 and a < (f - 2) * 70:
                    continue
                th = r - (1 - abs(a / max(1, span) - 0.5) * 2) * 3
                put(im, 15.5 + th * math.cos(t), 15.5 + th * math.sin(t), c)
        frames.append(im)
    return frames

def fx_sparkle(c):
    frames = []
    rng = random.Random(5)
    pts = [(rng.randint(4, 27), rng.randint(4, 27), rng.randint(0, 3)) for _ in range(9)]
    for f in range(6):
        im = cell()
        for x, y, ph in pts:
            k = (f + ph) % 6
            size = [0, 1, 2, 1, 0, 0][k]
            if size == 0:
                if k == 4:
                    put(im, x, y, c)
                continue
            put(im, x, y, P["x"])
            for i in range(1, size + 1):
                for dx, dy in ((i, 0), (-i, 0), (0, i), (0, -i)):
                    put(im, x + dx, y + dy, c)
        frames.append(im)
    return frames

FX32_ORDER = ["explosion", "onda", "columna", "circulo", "hielo", "humo", "torbellino", "tajo", "sombra", "destellos"]

def fx32():
    rows = [
        fx_explosion(),
        fx_ring(P["w"], P["c"]),
        fx_column(),
        fx_circle(),
        fx_ice(),
        fx_smoke(P["g"], P["m"]),
        fx_whirl(),
        fx_slash(),
        fx_smoke(P["p"], P["P"]),
        fx_sparkle(P["y"]),
    ]
    img = Image.new("RGBA", (32 * 6, 32 * len(rows)), (0, 0, 0, 0))
    for r, frames in enumerate(rows):
        for c, fr in enumerate(frames):
            img.alpha_composite(fr, (c * 32, r * 32))
    img.save(os.path.join(RES, "fx32.png"))
    return img

def glow():
    img = Image.new("RGBA", (48, 32), (0, 0, 0, 0))
    for size, ox in ((16, 0), (32, 16)):
        c = size / 2 - 0.5
        for y in range(size):
            for x in range(size):
                d = math.hypot(x - c, y - c) / (size / 2)
                if d >= 1:
                    continue
                a = [255, 170, 100, 50][min(3, int(d * 4))]
                img.putpixel((ox + x, y), (255, 255, 255, a))
    img.save(os.path.join(RES, "glow.png"))
    return img

# ---------------------------------------------------------------- fondos
def bg_sky():
    W, H = 320, 180
    img = Image.new("RGBA", (W, H))
    bands = [(18, 14, 36), (24, 18, 48), (32, 22, 62), (44, 28, 78), (62, 34, 92), (86, 42, 100), (118, 52, 104), (150, 70, 100)]
    for y in range(H):
        k = y / H * len(bands)
        i = int(k)
        frac = k - i
        c = bands[min(i, len(bands) - 1)]
        if i + 1 < len(bands) and dither(0, y, frac) and (y % 2 == 0):
            c = bands[i + 1]
        for x in range(W):
            cc = c
            if i + 1 < len(bands) and dither(x, y, frac):
                cc = bands[i + 1]
            img.putpixel((x, y), rgba(cc))
    rng = random.Random(11)
    for _ in range(90):
        x, y = rng.randint(0, W - 1), rng.randint(0, 110)
        img.putpixel((x, y), rgba((230, 230, 250) if rng.random() < 0.3 else (150, 140, 190)))
    # luna con halo escalonado
    mx, my = 256, 38
    for y in range(H):
        for x in range(W):
            d = math.hypot(x - mx, y - my)
            if d < 13:
                c = (246, 236, 210) if d < 12 else (220, 206, 180)
                if (x - mx + 4) ** 2 + (y - my + 3) ** 2 < 9 or (x - mx - 4) ** 2 + (y - my - 4) ** 2 < 5:
                    c = (214, 200, 176)
                img.putpixel((x, y), rgba(c))
            elif d < 22 and dither(x, y, 0.35 * (22 - d) / 9):
                img.putpixel((x, y), rgba((150, 110, 150)))
    img.save(os.path.join(RES, "bg_sky.png"))
    return img

def ridge(W, H, seed, base, amp, col, snow=None, trees=False):
    rng = random.Random(seed)
    waves = [(rng.choice([1, 2, 3, 4, 5, 7]), rng.uniform(0, 6.28), rng.uniform(0.4, 1)) for _ in range(5)]
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for x in range(W):
        h = base + sum(a * math.sin(2 * math.pi * k * x / W + p) for k, p, a in waves) * amp / 3
        top = int(H - h)
        for y in range(max(0, top), H):
            c = col
            if snow and y < top + 3 and h > base + amp * 0.35:
                c = snow
            img.putpixel((x, y), rgba(c))
    if trees:
        for x in range(0, W, 6):
            h = rng.randint(8, 14)
            surface = next((y for y in range(H) if img.getpixel((x, y))[3] > 0), H)
            for i in range(h):
                half = i // 3
                for dx in range(-half, half + 1):
                    put(img, (x + dx) % W, surface - h + i, col)
    return img

def bg_layers():
    far = ridge(320, 90, 1, 46, 26, (58, 40, 92), snow=(120, 100, 150))
    near = ridge(320, 70, 2, 30, 16, (40, 28, 70), trees=True)
    front = ridge(320, 46, 3, 16, 6, (22, 18, 38), trees=True)
    # castillo con ventanas encendidas en la capa delantera
    d = ImageDraw.Draw(front)
    col = rgba((22, 18, 38))
    for (x, w, h) in [(196, 10, 34), (208, 26, 22), (236, 10, 30), (218, 6, 30)]:
        d.rectangle([x, 46 - h, x + w - 1, 45], fill=col)
        for bx in range(x, x + w, 3):
            d.rectangle([bx, 46 - h - 2, bx + 1, 46 - h - 1], fill=col)
    for (x, y) in [(199, 18), (200, 26), (239, 22), (220, 22), (224, 32), (213, 34), (228, 34)]:
        front.putpixel((x, y), rgba((250, 200, 90)))
        front.putpixel((x, y + 1), rgba((210, 140, 60)))
    far.save(os.path.join(RES, "bg_far.png"))
    near.save(os.path.join(RES, "bg_near.png"))
    front.save(os.path.join(RES, "bg_front.png"))
    return far, near, front

def vignette():
    W, H = 160, 112
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for y in range(H):
        for x in range(W):
            dx = abs(x - (W - 1) / 2) / (W / 2)
            dy = abs(y - (H - 1) / 2) / (H / 2)
            d = max(dx, dy * 1.05) ** 3
            if d > 0.35:
                a = 40 if d < 0.55 else 70 if d < 0.75 else 100
                img.putpixel((x, y), (18, 12, 30, a))
    img.save(os.path.join(RES, "vignette.png"))
    return img

def cloud():
    img = Image.new("RGBA", (64, 40), (0, 0, 0, 0))
    rng = random.Random(8)
    blobs = [(rng.uniform(14, 50), rng.uniform(12, 28), rng.uniform(8, 14)) for _ in range(6)]
    for y in range(40):
        for x in range(64):
            v = max((1 - math.hypot(x - bx, (y - by) * 1.3) / r) for bx, by, r in blobs)
            if v > 0:
                a = 60 if v > 0.45 else 36 if v > 0.2 else 18
                img.putpixel((x, y), (10, 8, 30, a))
    img.save(os.path.join(RES, "cloud.png"))
    return img

# ---------------------------------------------------------------- interfaz ornamentada (ui2.png 256x96)
def panel16():
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    ink, Yd, Y, hi = P["k"], (120, 84, 40), P["Y"], P["y"]
    fill = (36, 30, 62)
    inner = (48, 40, 80)
    for y in range(16):
        for x in range(16):
            e = min(x, y, 15 - x, 15 - y)
            if e == 0:
                c = ink
            elif e == 1:
                c = hi if (y == 1 or x == 1) and not (x == 15 - 1 or y == 15 - 1) else Yd
            elif e == 2:
                c = Y
            elif e == 3:
                c = ink
            elif e == 4:
                c = inner
            else:
                c = fill
            im.putpixel((x, y), rgba(c))
    for (x, y) in ((0, 0), (15, 0), (0, 15), (15, 15)):
        im.putpixel((x, y), (0, 0, 0, 0))
    # remaches dorados en las esquinas
    for (x, y) in ((2, 2), (12, 2), (2, 12), (12, 12)):
        for dx in range(2):
            for dy in range(2):
                im.putpixel((x + dx, y + dy), rgba(hi if dx == 0 and dy == 0 else Y))
    return im

def button16(state):
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    if state == "normal":
        top, body, bot, edge = (90, 74, 140), (64, 52, 108), (40, 32, 72), P["Y"]
    elif state == "hover":
        top, body, bot, edge = (255, 236, 150), P["y"], P["Y"], P["x"]
    elif state == "down":
        top, body, bot, edge = P["Y"], P["Y"], (120, 84, 40), P["y"]
    else:
        top, body, bot, edge = (80, 78, 90), (62, 60, 72), (44, 42, 52), (90, 88, 100)
    oy = 1 if state == "down" else 0
    for y in range(16):
        for x in range(16):
            e = min(x, y - oy, 15 - x, 15 - y)
            if y < oy:
                continue
            if e == 0:
                c = P["k"]
            elif e == 1:
                c = edge
            elif y - oy <= 3:
                c = top
            elif y >= 13:
                c = bot
            else:
                c = body
            im.putpixel((x, y), rgba(c))
    for (x, y) in ((0, oy), (15, oy), (0, 15), (15, 15)):
        im.putpixel((x, y), (0, 0, 0, 0))
    if state != "down":
        for x in range(1, 15):
            im.putpixel((x, 15), rgba((10, 8, 20)))
    return im

CURSORS = {
    "puntero": [
        "kk..........",
        "kxk.........",
        "kxxk........",
        "kxxxk.......",
        "kxxxxk......",
        "kxxxxxk.....",
        "kxxxxxxk....",
        "kxxxxkkkk...",
        "kxxkxk......",
        "kxk.kxk.....",
        "kk..kxk.....",
        ".....kk.....",
    ],
    "ataque": [
        "........kkk.",
        ".......kwwk.",
        "......kwwk..",
        ".....kwwk...",
        "kk..kwwk....",
        "kyk.kwk.....",
        ".kykwk......",
        "..kyk.......",
        ".kykyk......",
        "kbk.kyk.....",
        "kk...kk.....",
        "............",
    ],
    "mover": [
        "....kk......",
        "...kxxk.....",
        "..kxxxxk....",
        ".kkkxxkkk...",
        "...kxxk.....",
        "...kxxk.....",
        "..kbbbbk....",
        "..kbbbbbk...",
        "..kbbbbbbk..",
        "..kkkkkkkk..",
        "............",
        "............",
    ],
    "habilidad": [
        ".....kk.....",
        ".....yy.....",
        "....kyyk....",
        "kkkkyyyykkkk",
        "kyyyyxxyyyyk",
        ".kkyyyyyykk.",
        "..kyyyyyyk..",
        "..kyykkyyk..",
        ".kyyk..kyyk.",
        ".kyk....kyk.",
        ".kk......kk.",
        "............",
    ],
    "prohibido": [
        "...kkkkkk...",
        "..krrrrrrk..",
        ".krrkkkkrrk.",
        "krrk...krrrk",
        "krk...krrkrk",
        "krk..krrk.rk",
        "krk.krrk..rk",
        "krkkrrk...rk",
        "krrrrk...krk",
        ".krrkkkkrrk.",
        "..krrrrrrk..",
        "...kkkkkk...",
    ],
}
CURSOR_ORDER = ["puntero", "ataque", "mover", "habilidad", "prohibido"]

ARROW = [
    "kk......",
    "kyk.....",
    "kyyk....",
    "kyyyk...",
    "kyyyk...",
    "kyyk....",
    "kyk.....",
    "kk......",
]

TORCH = [
    "........",
    "........",
    "........",
    "........",
    "........",
    "........",
    "...kk...",
    "..kYyk..",
    "..kbbk..",
    "...kbk..",
    "...kbk..",
    "...kbk..",
    "...kbk..",
    "...kBk..",
    "...kBk..",
    "...kk...",
]
FLAMES = [
    ["...r....", "..ror...", "..royr..", ".royxor.", ".royyor.", "..rrrr.."],
    ["....r...", "...ror..", "..roor..", ".royyor.", ".roxyor.", "..rrrr.."],
    ["...r.r..", "..ror...", "..royor.", ".royxyr.", ".royyor.", "..rrrr.."],
]

def banner(team, wave):
    p = gp.pal(team)
    rows = [
        "kkkkkkkkkkkk",
        "kYyyyyyyyyYk",
        "kTTTTTTTTTTk",
        "kTTTTTTTTTTk",
        "kTTTTyyTTTTk",
        "kTTTyyyyTTTk",
        "kTTTTyyTTTTk",
        "kTTTyTTyTTTk",
        "kTTTTTTTTTTk",
        "ktTTTTTTTTtk",
        "ktTTTTTTTTtk",
        "ktTTTTTTTTtk",
        "kttTTTTTTttk",
        "kttTTTTTTttk",
        "ktttTTTTtttk",
        "kttttTTttttk",
        "kttttkkttttk",
        "ktttk..ktttk",
        "kttk....kttk",
        "ktk......ktk",
        "kk........kk",
        "............",
        "............",
        "............",
    ]
    im = Image.new("RGBA", (12, 24), (0, 0, 0, 0))
    gp.draw(im, rows, 0, 0, p, 12, 24, "estandarte")
    if wave:
        out = Image.new("RGBA", (12, 24), (0, 0, 0, 0))
        for y in range(24):
            dx = 1 if (y // 4) % 2 == 1 and y > 2 else 0
            for x in range(12):
                px = im.getpixel((x, y))
                if px[3] and 0 <= x + dx < 12:
                    out.putpixel((x + dx, y), px)
        im = out
    return im

def stamp_x():
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    for i in range(4, 28):
        for t in range(-3, 4):
            for (x, y) in ((i + t, i), (31 - i + t, i)):
                c = P["k"] if abs(t) == 3 else P["r"] if abs(t) >= 1 else (255, 140, 120)
                if 0 <= x < 32:
                    cur = im.getpixel((x, y))
                    if cur[3] == 0 or c != P["k"]:
                        im.putpixel((x, y), rgba(c))
    return im

def slot_glow():
    im = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    for y in range(24):
        for x in range(24):
            e = min(x, y, 23 - x, 23 - y)
            if e < 3 and dither(x, y, [0.9, 0.5, 0.25][e]):
                im.putpixel((x, y), rgba(P["y"], 220))
    return im

def ui2():
    img = Image.new("RGBA", (256, 96), (0, 0, 0, 0))
    img.alpha_composite(panel16(), (0, 0))
    for i, st in enumerate(["normal", "hover", "down", "off"]):
        img.alpha_composite(button16(st), (16 + i * 16, 0))
    for i, name in enumerate(CURSOR_ORDER):
        gp.draw(img, CURSORS[name], 80 + i * 12, 0, P, 12, 12, name)
    gp.draw(img, ARROW, 144, 0, P, 8, 8, "flecha")
    gp.draw(img, ["." + r[:-1] for r in ARROW], 152, 0, P, 8, 8, "flecha2")
    for f in range(3):
        gp.draw(img, TORCH, f * 8, 16, P, 8, 16, "antorcha")
        flame = Image.new("RGBA", (8, 6), (0, 0, 0, 0))
        gp.draw(flame, FLAMES[f], 0, 0, P, 8, 6, "llama")
        img.alpha_composite(flame, (f * 8, 16 + 1))
    img.alpha_composite(banner("blue", False), (32, 16))
    img.alpha_composite(banner("red", False), (44, 16))
    img.alpha_composite(banner("blue", True), (56, 16))
    img.alpha_composite(banner("red", True), (68, 16))
    img.alpha_composite(stamp_x(), (80, 16))
    img.alpha_composite(slot_glow(), (112, 16))
    img.save(os.path.join(RES, "ui2.png"))
    return img

def main():
    sheets = [heroes_extra(), fx32(), glow(), ui2(), vignette(), cloud()]
    sky = bg_sky()
    far, near, front = bg_layers()
    title = sky.copy()
    title.alpha_composite(far, (0, 180 - 90 - 30))
    title.alpha_composite(near, (0, 180 - 70 - 14))
    title.alpha_composite(front, (0, 180 - 46))
    sheets.append(title)
    W = max(s.width for s in sheets) + 8
    H = sum(s.height + 8 for s in sheets)
    prev = Image.new("RGBA", (W, H), (40, 44, 60, 255))
    y = 4
    for s in sheets:
        prev.alpha_composite(s, (4, y))
        y += s.height + 8
    prev.resize((W * 3, H * 3), Image.NEAREST).save(os.path.join(os.path.dirname(__file__), "preview_efectos.png"))
    print("Efectos, fondos e interfaz generados en", RES)

if __name__ == "__main__":
    main()
