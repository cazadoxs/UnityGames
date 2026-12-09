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


THEMES = {
    "Pradera": dict(g=((98, 170, 72), (88, 158, 66)), path=((196, 160, 104), (176, 140, 90), (150, 116, 74)),
                    tuft=(64, 130, 56), flowers=((250, 240, 120), (240, 120, 150)), rock=((150, 144, 140), (200, 196, 190), (92, 88, 92)),
                    wall=((120, 112, 110), (92, 88, 92)), tree="arbol", line=(230, 240, 200)),
    "Tundra": dict(g=((228, 236, 248), (214, 226, 244)), path=((176, 206, 232), (160, 192, 224), (120, 156, 200)),
                   tuft=(190, 206, 228), flowers=((160, 228, 252), (255, 255, 255)), rock=((160, 190, 220), (232, 244, 255), (100, 130, 170)),
                   wall=((150, 160, 182), (110, 120, 146)), tree="pino", line=(120, 156, 200)),
    "Desierto": dict(g=((236, 202, 132), (226, 190, 118)), path=((206, 166, 104), (192, 152, 94), (160, 120, 72)),
                     tuft=(200, 160, 96), flowers=((120, 170, 80), (250, 240, 200)), rock=((196, 150, 100), (236, 206, 160), (140, 100, 64)),
                     wall=((196, 156, 104), (160, 120, 80)), tree="cactus", line=(250, 236, 200)),
    "Volcan": dict(g=((70, 52, 60), (60, 44, 52)), path=((96, 82, 88), (84, 72, 78), (50, 36, 44)),
                   tuft=(110, 60, 50), flowers=((252, 162, 52), (228, 74, 48)), rock=((40, 30, 40), (110, 96, 104), (24, 20, 30)),
                   wall=((70, 60, 70), (44, 36, 46)), tree="obsidiana", line=(252, 162, 52)),
    "Ciudadela": dict(g=((76, 66, 98), (68, 58, 88)), path=((112, 100, 130), (100, 88, 118), (60, 50, 76)),
                      tuft=(60, 50, 80), flowers=((196, 160, 246), (150, 255, 120)), rock=((120, 110, 140), (160, 150, 180), (50, 42, 66)),
                      wall=((90, 80, 110), (62, 54, 80)), tree="brasero", line=(196, 160, 246)),
}


def pine(img, cx, by, r):
    rect(img, cx - 1, by - 3, cx + 1, by, (98, 62, 38))
    for k in range(r * 2):
        w = (k * r) // (r * 2) + 1
        y = by - 3 - r * 2 + k
        for x in range(-w, w + 1):
            c = (52, 112, 90) if x < 0 else (40, 90, 76)
            if k % 4 == 0 or abs(x) == w:
                c = (236, 244, 255) if k % 4 == 0 else (24, 20, 37)
            pset(img, cx + x, y, c)


def cactus(img, cx, by, r):
    col, dk = (88, 150, 72), (60, 110, 56)
    rect(img, cx - 2, by - r * 2, cx + 2, by, col)
    rect(img, cx + 1, by - r * 2, cx + 2, by, dk)
    rect(img, cx - 6, by - r, cx - 3, by - r + 2, col)
    rect(img, cx - 6, by - r - 5, cx - 5, by - r + 2, col)
    rect(img, cx + 3, by - r - 3, cx + 6, by - r - 1, col)
    rect(img, cx + 5, by - r - 8, cx + 6, by - r - 1, dk)
    pset(img, cx, by - r * 2 - 1, (240, 120, 150))


def obsidian(img, cx, by, r):
    for k in range(r * 2):
        w = max(0, (r * 2 - k) // 4)
        for x in range(-w, w + 1):
            pset(img, cx + x, by - k, (40, 30, 52) if x <= 0 else (24, 20, 37))
        if k % 5 == 2:
            pset(img, cx - w, by - k, (252, 162, 52))


def brazier(img, cx, by, r):
    rect(img, cx - 1, by - 10, cx + 1, by, (60, 50, 76))
    rect(img, cx - 4, by - 13, cx + 4, by - 10, (40, 34, 56))
    for k, c in enumerate(((150, 255, 120), (110, 210, 90), (200, 255, 180))):
        rect(img, cx - 2 + k % 2, by - 18 + k * 2, cx + 2 - k % 2, by - 15 + k, c)


FLOOR = {
    # suelo claro y cálido (tono base, tono 2, tono 3, motas)
    "Pradera": ((206, 186, 146), (194, 172, 132), (180, 158, 118), (156, 134, 98)),
    "Tundra": ((226, 234, 246), (212, 224, 240), (196, 210, 232), (160, 180, 214)),
    "Desierto": ((238, 208, 148), (228, 194, 132), (214, 178, 116), (184, 146, 92)),
    "Volcan": ((104, 84, 86), (92, 74, 78), (80, 62, 68), (58, 44, 52)),
    "Ciudadela": ((128, 118, 146), (116, 106, 136), (102, 92, 122), (76, 68, 96)),
}
RIM = {
    # borde del ruedo: claro, medio, oscuro
    "Pradera": ((120, 190, 86), (86, 150, 66), (52, 104, 56)),
    "Tundra": ((246, 250, 255), (176, 200, 228), (110, 136, 178)),
    "Desierto": ((216, 160, 96), (180, 124, 72), (130, 86, 54)),
    "Volcan": ((252, 162, 52), (200, 80, 46), (110, 36, 40)),
    "Ciudadela": ((176, 150, 222), (120, 100, 168), (70, 56, 110)),
}
STANDS = {
    # gradas detrás del público
    "Pradera": ((116, 78, 52), (96, 62, 42)),
    "Tundra": ((96, 110, 140), (80, 92, 122)),
    "Desierto": ((150, 104, 64), (126, 86, 54)),
    "Volcan": ((54, 38, 46), (42, 30, 38)),
    "Ciudadela": ((62, 52, 84), (50, 42, 70)),
}
BAYER = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))
# ruedo: rectángulo redondeado
X0, X1, Y0, Y1, RAD = 17, 252, 49, 403, 16


def inside(x, y, pad=0):
    x0, x1, y0, y1, r = X0 + pad, X1 - pad, Y0 + pad, Y1 - pad, max(1, RAD - pad)
    if x < x0 or x > x1 or y < y0 or y > y1:
        return False
    cx = min(max(x, x0 + r), x1 - r)
    cy = min(max(y, y0 + r), y1 - r)
    return (x - cx) ** 2 + (y - cy) ** 2 <= r * r


def noise(rng, gw, gh):
    g = [[rng.random() for _ in range(gw + 1)] for _ in range(gh + 1)]

    def f(x, y):
        fx, fy = x / W * gw, y / H * gh
        ix, iy = int(fx), int(fy)
        tx, ty = fx - ix, fy - iy
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
        a = g[iy][ix] + (g[iy][ix + 1] - g[iy][ix]) * tx
        b = g[iy + 1][ix] + (g[iy + 1][ix + 1] - g[iy + 1][ix]) * tx
        return a + (b - a) * ty
    return f


def arena(theme="Pradera", name=None):
    rng = random.Random(3 + len(theme))
    img = new(W, H)
    f1, f2, f3, fd = FLOOR[theme]
    rl, rm, rd = RIM[theme]
    sa, sb = STANDS[theme]
    n1, n2 = noise(rng, 7, 12), noise(rng, 19, 34)
    for y in range(H):
        for x in range(W):
            if not inside(x, y):
                # gradas: tablones horizontales
                c = sa if (y // 9) % 2 == 0 else sb
                if y % 9 == 0:
                    c = dark(sb, 0.25)
                pset(img, x, y, c)
                continue
            v = n1(x, y) * 0.65 + n2(x, y) * 0.35
            # viñeta suave hacia el borde del ruedo
            d = min(x - X0, X1 - x, y - Y0, Y1 - y)
            v -= max(0, (10 - d)) * 0.03
            t = v * 16 + BAYER[y % 4][x % 4] / 16 * 3 - 1.5
            c = f1 if t > 7.5 else f2 if t > 4.5 else f3
            pset(img, x, y, c)
    # baldosas en la ciudadela
    if theme == "Ciudadela":
        for y in range(Y0, Y1):
            for x in range(X0, X1):
                if inside(x, y, 2) and ((y - Y0) % 22 == 0 or (x - X0 + ((y - Y0) // 22) * 11) % 22 == 0):
                    pset(img, x, y, fd)
    # motas, piedrecitas y huellas
    for _ in range(260):
        x, y = rng.randrange(X0, X1), rng.randrange(Y0, Y1)
        if not inside(x, y, 3):
            continue
        k = rng.random()
        if k < 0.55:
            pset(img, x, y, fd)
        elif k < 0.85:
            pset(img, x, y, fd); pset(img, x + 1, y, fd); pset(img, x, y - 1, light(f1, 0.35))
        else:
            rect(img, x, y, x + 2, y + 1, f3); pset(img, x, y, light(f1, 0.4)); rect(img, x, y + 2, x + 2, y + 2, fd)
    if theme == "Volcan":
        # grietas de lava
        for _ in range(16):
            x, y = rng.randrange(X0 + 10, X1 - 10), rng.randrange(70, 380)
            for k in range(rng.randrange(10, 26)):
                if inside(x, y, 4):
                    pset(img, x, y, (252, 162, 52) if k % 3 else (228, 74, 48))
                    pset(img, x + 1, y, (150, 38, 46))
                x += rng.choice((-1, 0, 1)); y += rng.choice((0, 1))
    if theme == "Pradera":
        for _ in range(70):
            x, y = rng.randrange(X0, X1), rng.randrange(Y0, Y1)
            if inside(x, y, 3) and not inside(x, y, 14):
                tc = (110, 170, 80)
                pset(img, x, y, tc); pset(img, x + 1, y - 1, tc); pset(img, x - 1, y - 1, tc)
    if theme == "Tundra":
        for _ in range(40):
            x, y = rng.randrange(X0, X1), rng.randrange(Y0, Y1)
            if inside(x, y, 6):
                rect(img, x, y, x + rng.randrange(3, 9), y, (240, 248, 255))
    if theme == "Desierto":
        # pozos de arenas movedizas (los mismos que usa la simulación)
        for cx in (135 - 66, 135 + 66):
            for y in range(-14, 15):
                for x in range(-28, 29):
                    d = math.hypot(x / 28, y / 13)
                    if d < 1:
                        ring = int(d * 6 + math.atan2(y, x) * 1.2) % 3
                        c = ((196, 150, 92), (178, 134, 80), (210, 166, 104))[ring]
                        if d > 0.9:
                            c = (150, 108, 66)
                        pset(img, cx + x, 224 + y, c)
    # línea central discontinua y círculo
    lc = light(f1, 0.35) if theme != "Volcan" else (130, 104, 104)
    for x in range(X0 + 4, X1 - 4):
        if (x // 4) % 2 == 0 and not (theme == "Desierto" and (41 <= x <= 97 or 173 <= x <= 229)):
            pset(img, x, 224, lc)
    if theme != "Desierto":
        for a in range(0, 360, 4):
            pset(img, 135 + round(22 * math.cos(math.radians(a))), 224 + round(14 * math.sin(math.radians(a))), lc)
    # borde del ruedo: muro bajo redondeado con luz arriba y sombra hacia dentro
    for y in range(H):
        for x in range(W):
            if inside(x, y) and not inside(x, y, 1):
                pset(img, x, y, (24, 20, 37))
            elif inside(x, y, 1) and not inside(x, y, 4):
                pset(img, x, y, rl if not inside(x, y, 2) else rm if not inside(x, y, 3) else rd)
            elif inside(x, y, 4) and not inside(x, y, 6) and (x + y) % 2 == 0:
                pset(img, x, y, dark(img.getpixel((x, y))[:3], 0.18))
    # tablas de los marcadores arriba y abajo (el texto del juego va encima)
    for (ya, yb) in ((0, 34), (424, H - 1)):
        for y in range(ya, yb + 1):
            c = (44, 30, 40) if (y // 6) % 2 else (52, 36, 46)
            rect(img, 0, y, W - 1, y, c)
        rect(img, 0, yb if ya == 0 else ya, W - 1, yb if ya == 0 else ya, (24, 20, 37))
    # estandartes de cada bando en las gradas: rojo arriba, azul abajo
    for (y0, team) in ((35, (190, 56, 56)), (405, (60, 110, 210))):
        for bx in range(34, W - 30, 50):
            rect(img, bx, y0, bx, y0 + 12, (98, 62, 38))
            for k in range(11):
                w = 9 if k < 8 else 9 - (k - 7) * 3
                rect(img, bx + 1, y0 + 1 + k, bx + max(1, w), y0 + 1 + k, team if k % 4 else light(team, 0.3))
            rect(img, bx + 3, y0 + 5, bx + 6, y0 + 8, light(team, 0.55))
    save(img, name or ("bg_arena_" + theme))


SKIN = ((240, 190, 150), (214, 160, 120), (176, 120, 86), (120, 80, 58), (250, 214, 180))
HAIR = ((110, 66, 42), (240, 206, 120), (40, 30, 30), (226, 230, 244), (190, 80, 40), (90, 60, 120))
SHIRT = ((226, 68, 68), (70, 130, 230), (250, 210, 80), (110, 190, 84), (140, 86, 196), (236, 120, 150), (252, 162, 52), (226, 232, 240))


def fan(img, x, y, rng_vals, up):
    """Un espectador de 7x9: cuerpo, cabeza, pelo u horquilla; con 'up' salta y levanta los brazos."""
    skin, hair, shirt, hat, arms = rng_vals
    dy = -1 if up else 0
    k = (24, 20, 37)
    rect(img, x, y + 5, x + 6, y + 8, k)
    rect(img, x + 1, y + 5, x + 5, y + 8, shirt)
    rect(img, x + 1, y + dy, x + 5, y + 5 + dy, k)
    rect(img, x + 2, y + 1 + dy, x + 4, y + 4 + dy, skin)
    rect(img, x + 2, y + 1 + dy, x + 4, y + 1 + dy, hair)
    if hat:
        rect(img, x + 1, y + dy, x + 5, y + dy, hair)
    pset(img, x + 2, y + 3 + dy, k); pset(img, x + 4, y + 3 + dy, k)
    if up and arms:
        rect(img, x, y + 1, x, y + 4, skin); rect(img, x + 6, y + 1, x + 6, y + 4, skin)
        pset(img, x, y, k); pset(img, x + 6, y, k)


def publico():
    """Dos fotogramas del público de las gradas (capa transparente encima del fondo de la arena)."""
    rng = random.Random(77)
    fans = []
    for y in range(35, 410, 8):
        for x in (0, 7):
            fans.append((x, y + (3 if x else 0)))
            fans.append((W - 7 - x, y + (0 if x else 3)))
    # filas de arriba y de abajo, entre los estandartes
    for (ya, yb) in ((36, 39), (406, 414)):
        for x in range(16, W - 22, 7):
            if any(bx - 7 <= x <= bx + 10 for bx in range(34, W - 30, 50)):
                continue
            fans.append((x, ya + (x // 7) % 2))
            fans.append((x + 3, yb - (x // 7) % 2))
    vals = [(rng.choice(SKIN), rng.choice(HAIR), rng.choice(SHIRT), rng.random() < 0.3, rng.random() < 0.5) for _ in fans]
    jump = [rng.random() < 0.55 for _ in fans]
    for frame in (0, 1):
        img = new(W, H)
        # los de atrás primero para que se solapen bien
        order = sorted(range(len(fans)), key=lambda i: fans[i][1])
        for i in order:
            x, y = fans[i]
            fan(img, x, y, vals[i], frame == 1 and jump[i])
        # que no tapen el borde del ruedo
        for y in range(H):
            for xx in range(W):
                if inside(xx, y, -1):
                    img.putpixel((xx, y), (0, 0, 0, 0))
        save(img, "bg_publico%d" % frame)


def arenas():
    for th in THEMES:
        arena(th)
    publico()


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
        base = (112, 72, 48) if plank % 2 else (122, 80, 52)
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
    # tapete cálido con rombos suaves
    rect(img, 9, 41, W - 10, 299, (178, 96, 62))
    for y in range(42, 299):
        for x in range(10, W - 10):
            if ((x + y) // 8 + (x - y + 1000) // 8) % 2 == 0:
                pset(img, x, y, (190, 106, 68))
            if (x + y) % 4 == 0 and y < 60:
                pset(img, x, y, (206, 124, 78))
    rect(img, 12, 44, W - 13, 44, (232, 160, 104))
    # viñeta tramada
    for y in range(H):
        for x in range(W):
            d = max(abs(x - W / 2) / (W / 2), abs(y - H / 2) / (H / 2))
            if d > 0.86 and (x + y) % 2 == 0:
                pset(img, x, y, (24, 16, 20))
            if d > 0.94:
                pset(img, x, y, (24, 16, 20))
    save(img, "bg_taberna")
