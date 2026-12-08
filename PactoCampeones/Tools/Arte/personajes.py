"""Los campeones, dibujados por piezas con kit.py. Miran a la derecha; los pies tocan y = 242."""
import math
from PIL import ImageFilter, ImageChops
from kit import Canvas, hexc, light, dark, mix

SKIN = hexc("f2c29b")
SKIN_DARK = hexc("c98d66")
EYE = hexc("2a1f3d")


def legs(c, col, boot, spread=1.0, short=False):
    top = 200 if not short else 206
    for x, dx in ((114, -1), (138, 1)):
        x = 126 + (x - 126) * spread
        c.fill(c.m_rrect(x - 10, top, x + 10, 236, 8), col)
        c.fill(c.m_ellipse(x + 4, 236, 15, 8), boot, rim=1.2)


def torso(c, col, w=34, top=138, bottom=206, flare=0):
    pts = [(128 - w, top + 8), (128 - w + 6, top), (128 + w - 6, top), (128 + w, top + 8),
           (128 + w - 4 + flare, bottom), (128 - w + 4 - flare, bottom)]
    m = c.m_poly(pts)
    c.fill(m, col)
    return m


def arm(c, sx, sy, hx, hy, sleeve, hand=SKIN, width=17):
    c.fill(c.m_line([(sx, sy), ((sx + hx) / 2 + 2, (sy + hy) / 2 + 3), (hx, hy)], width, smooth=True), sleeve)
    c.fill(c.m_ellipse(hx, hy, 9, 9), hand, rim=1.2)


def head(c, cx=128, cy=96, r=44, skin=SKIN):
    c.fill(c.m_ellipse(cx, cy, r, r * 0.96), skin, shade=0.22)
    # oreja
    c.fill(c.m_ellipse(cx - r * 0.55, cy + 6, 8, 11), skin, shade=0.2)


def face(c, cx=128, cy=96, look=1, eye=EYE, angry=False, glow=None, closed=False):
    ex = [cx + 10 * look, cx + 31 * look]
    for i, x in enumerate(ex):
        rx, ry = (8.5, 11) if i == 0 else (7.5, 10.5)
        if glow:
            c.glow(x, cy + 2, 14, glow, 150)
            c.paint(c.m_ellipse(x, cy + 2, rx, ry * 0.75), glow)
            c.paint(c.m_ellipse(x, cy + 2, rx * 0.5, ry * 0.4), light(glow, 0.7))
            continue
        if closed:
            c.paint(c.m_line([(x - 7, cy + 2), (x, cy + 5), (x + 7, cy + 2)], 3), eye)
            continue
        c.paint(c.m_ellipse(x, cy + 2, rx, ry), (255, 255, 255, 255))
        c.paint(c.m_ellipse(x + 2 * look, cy + 4, rx * 0.7, ry * 0.72), eye)
        c.paint(c.m_ellipse(x + 4 * look, cy - 1, 2.8, 3.2), (255, 255, 255, 255))
        if angry:
            c.paint(c.m_line([(x - 9, cy - 14 + (3 if (i == 0) == (look > 0) else 0) - 2), (x + 9, cy - 14 + (0 if (i == 0) == (look > 0) else 3))], 4), dark(SKIN, 0.7))
    # boca y mejillas
    if not glow:
        c.paint(c.m_ellipse(cx + 3 * look, cy + 20, 7, 4.5), (255, 150, 150, 90))
        c.paint(c.m_ellipse(cx + 38 * look, cy + 18, 5, 3.5), (255, 150, 150, 90))
        c.paint(c.m_line([(cx + 16 * look, cy + 24), (cx + 21 * look, cy + 26), (cx + 26 * look, cy + 24)], 2.6), dark(SKIN, 0.6))


# ============================================================================ RAÍZ
def guardian():
    c = Canvas(256, 256)
    moss, bark, stone = hexc("5d9b47"), hexc("8a5a35"), hexc("9aa0a6")
    arm(c, 104, 150, 92, 186, bark, width=20)
    legs(c, hexc("6b4a2e"), hexc("4a3324"), 1.15)
    torso(c, hexc("6f8f4a"), w=40, top=134)
    c.fill(c.m_rrect(90, 186, 166, 198, 5), bark, rim=1.2)  # cinturón
    c.fill(c.m_ellipse(128, 192, 8, 7), hexc("e0b44a"), rim=1)
    # hombreras de piedra con musgo
    for x in (96, 160):
        c.fill(c.m_ellipse(x, 142, 22, 17), stone)
        c.fill(c.m_ellipse(x, 133, 18, 8), moss, rim=1)
    head(c, cy=92)
    c.fill(c.m_poly([(92, 96), (94, 64), (128, 46), (164, 62), (168, 92), (150, 78), (110, 78)]), hexc("7a8a90"))  # yelmo
    c.fill(c.m_poly([(96, 64), (82, 38), (102, 54)]), hexc("e8dcc0"), rim=1)  # cuernos
    c.fill(c.m_poly([(160, 60), (178, 34), (166, 56)]), hexc("e8dcc0"), rim=1)
    c.fill(c.m_ellipse(128, 60, 30, 9), moss, rim=1)
    face(c, cy=98, angry=True)
    c.fill(c.m_poly([(112, 112), (128, 134), (156, 126), (166, 110), (150, 118), (128, 120)]), hexc("b06a3c"))  # barba
    # escudo de piedra
    c.fill(c.m_ellipse(170, 168, 40, 46), stone, shade=0.35)
    c.fill(c.m_ellipse(170, 168, 30, 36), hexc("7b8288"), rim=1)
    c.fill(c.m_poly([(170, 140), (186, 168), (170, 196), (154, 168)]), moss, rim=1.2)
    c.shine(158, 146, 12, 6)
    c.outline()
    return c.result()


def druida():
    c = Canvas(256, 256)
    robe, robe2 = hexc("4f8a3d"), hexc("3b6b30")
    # bastón detrás
    c.fill(c.m_line([(176, 70), (170, 236)], 9), hexc("8a5a35"))
    c.glow(178, 64, 26, hexc("b6ff8a"), 200)
    c.fill(c.m_ellipse(178, 64, 13, 13), hexc("9cf26a"), shade=0.2, hi=0.5)
    arm(c, 104, 150, 98, 190, robe2)
    c.fill(c.m_poly([(96, 144), (160, 144), (172, 238), (84, 238)]), robe, shade=0.35)  # túnica larga
    c.fill(c.m_poly([(120, 150), (136, 150), (140, 238), (116, 238)]), hexc("d9c79a"), rim=1)  # faja
    c.fill(c.m_rrect(94, 182, 162, 192, 4), hexc("8a5a35"), rim=1)
    head(c, cy=94)
    c.fill(c.m_poly([(84, 100), (86, 62), (128, 44), (170, 62), (172, 90), (150, 70), (110, 68), (100, 120)]), hexc("8c5a32"))  # pelo
    for i, (x, y) in enumerate([(98, 56), (116, 46), (138, 44), (158, 52)]):
        c.fill(c.m_ellipse(x, y, 11, 7, rot=-30 + i * 20), hexc("7fcf55"), rim=1)
    face(c, cy=96)
    arm(c, 152, 152, 172, 176, robe2)
    c.outline()
    return c.result()


def lobo():
    c = Canvas(256, 256)
    fur, fur2, mane = hexc("f2dcae"), hexc("d9b47a"), hexc("ff9b45")
    for x in (98, 112):  # patas traseras
        c.fill(c.m_rrect(x - 8, 190, x + 8, 238, 7), fur2)
    c.fill(c.m_poly([(62, 150), (40, 120), (34, 100), (56, 128), (78, 150)]), mane)  # cola
    c.fill(c.m_ellipse(124, 178, 56, 32), fur, shade=0.3)  # cuerpo
    for x in (150, 166):
        c.fill(c.m_rrect(x - 8, 188, x + 8, 238, 7), fur)
        c.fill(c.m_ellipse(x + 3, 236, 11, 6), fur2, rim=1)
    c.fill(c.m_poly([(140, 130), (186, 120), (196, 170), (150, 196), (124, 160)]), mane)  # melena
    c.fill(c.m_ellipse(176, 124, 34, 30), fur, shade=0.22)  # cabeza
    c.fill(c.m_poly([(160, 100), (164, 66), (180, 96)]), fur2)  # orejas
    c.fill(c.m_poly([(184, 98), (196, 64), (202, 100)]), fur2)
    c.fill(c.m_poly([(166, 96), (166, 78), (176, 96)]), hexc("f4a6a0"), rim=0)
    c.fill(c.m_poly([(190, 126), (226, 132), (226, 148), (196, 152)]), fur)  # hocico
    c.fill(c.m_ellipse(226, 136, 7, 6), hexc("3a2a3a"), rim=0)
    for x in (182, 202):
        c.paint(c.m_ellipse(x, 116, 6, 7), (255, 255, 255, 255))
        c.paint(c.m_ellipse(x + 2, 117, 4, 5), hexc("ff8a2a"))
        c.paint(c.m_ellipse(x + 3, 114, 1.6, 1.8), (255, 255, 255, 255))
    c.paint(c.m_line([(204, 150), (214, 154), (222, 150)], 2.4), hexc("6a4a3a"))
    c.shine(110, 160, 22, 8)
    c.outline()
    return c.result()


# ============================================================================ LLAMA
def caballero():
    c = Canvas(256, 256)
    steel, red, gold = hexc("c9ccd6"), hexc("d8452e"), hexc("f0b43c")
    arm(c, 104, 150, 94, 186, steel, hand=steel)
    legs(c, hexc("8d93a3"), hexc("5d6270"))
    torso(c, red, w=36)
    c.fill(c.m_poly([(100, 142), (156, 142), (150, 184), (106, 184)]), steel)  # peto
    c.fill(c.m_poly([(128, 150), (140, 164), (128, 180), (116, 164)]), gold, rim=1)
    c.fill(c.m_rrect(92, 186, 164, 198, 5), hexc("5a3324"), rim=1)
    for x in (96, 160):
        c.fill(c.m_ellipse(x, 142, 19, 14), steel)
    # yelmo cerrado con penacho de fuego
    c.fill(c.m_poly([(150, 56), (132, 10), (160, 38), (170, 14), (176, 52)]), hexc("ff7a2a"), shade=0.2, hi=0.5)
    c.fill(c.m_poly([(156, 58), (146, 30), (164, 46)]), hexc("ffd24a"), rim=0)
    c.fill(c.m_ellipse(128, 94, 44, 44), steel, shade=0.32)
    c.fill(c.m_rrect(128, 88, 176, 100, 4), hexc("2b2238"), rim=0)  # visera
    c.paint(c.m_ellipse(150, 94, 12, 4), hexc("ffb04a"))
    c.paint(c.m_ellipse(150, 94, 5, 2), (255, 255, 220, 255))
    c.shine(110, 72, 14, 9)
    # espada encendida
    c.glow(200, 110, 34, hexc("ff7a2a"), 120)
    c.fill(c.m_poly([(170, 176), (226, 66), (236, 74), (180, 182)], smooth=False), hexc("eef1f8"), shade=0.45, hi=0.5, rim=1.2, rim_color=hexc("ff8a2a"))
    c.fill(c.m_rrect(160, 170, 190, 180, 4), gold, rim=1)
    arm(c, 152, 150, 172, 176, steel, hand=steel)
    c.outline()
    return c.result()


def piromante():
    c = Canvas(256, 256)
    robe, robe2, gold = hexc("c2352b"), hexc("8e2222"), hexc("f0b43c")
    arm(c, 104, 150, 96, 188, robe2)
    c.fill(c.m_poly([(98, 142), (158, 142), (170, 238), (86, 238)]), robe, shade=0.35)
    c.fill(c.m_poly([(86, 226), (170, 226), (172, 238), (84, 238)], smooth=False), gold, rim=1)
    c.fill(c.m_rrect(96, 182, 160, 192, 4), gold, rim=1)
    head(c, cy=98)
    c.fill(c.m_poly([(88, 104), (92, 74), (128, 62), (166, 74), (168, 96), (150, 84), (110, 84), (100, 124)]), hexc("3b2a2a"))  # pelo
    # sombrero con ala
    c.fill(c.m_ellipse(128, 70, 56, 13), robe2, shade=0.25)
    c.fill(c.m_poly([(96, 70), (128, 14), (148, 6), (140, 30), (162, 70)]), robe, shade=0.3)
    c.fill(c.m_rrect(100, 60, 158, 70, 4), gold, rim=1)
    face(c, cy=100)
    # bola de fuego en la mano
    c.glow(184, 164, 34, hexc("ff8a2a"), 200)
    c.fill(c.m_poly([(170, 170), (176, 140), (186, 154), (192, 132), (200, 168), (186, 184)]), hexc("ff6a1a"), hi=0.5, rim=0)
    c.fill(c.m_ellipse(185, 168, 10, 10), hexc("ffe27a"), hi=0.6, rim=0)
    arm(c, 152, 150, 174, 176, robe2)
    c.outline()
    return c.result()


def diablillo():
    c = Canvas(256, 256)
    red, red2 = hexc("e0453a"), hexc("a82a2a")
    # alas y cola
    c.fill(c.m_poly([(100, 150), (52, 112), (60, 150), (40, 160), (76, 172), (104, 172)]), hexc("6a2a3a"))
    c.fill(c.m_line([(104, 210), (70, 222), (60, 196)], 6, smooth=True), red2)
    c.fill(c.m_poly([(54, 182), (66, 186), (58, 200)], smooth=False), red2, rim=1)
    legs(c, red2, hexc("3a2230"), 0.9, short=True)
    c.fill(c.m_ellipse(128, 186, 30, 28), red, shade=0.3)  # barriga
    c.fill(c.m_ellipse(134, 192, 16, 14), hexc("f08a6a"), rim=0)
    head(c, cy=118, r=46, skin=red)
    c.fill(c.m_poly([(102, 84), (88, 48), (112, 74)]), hexc("f2e2c0"), rim=1)  # cuernos
    c.fill(c.m_poly([(150, 76), (168, 42), (162, 80)]), hexc("f2e2c0"), rim=1)
    face(c, cy=116, angry=True)
    c.paint(c.m_poly([(140, 140), (170, 136), (164, 148), (146, 150)]), (255, 255, 255, 255))  # sonrisa
    arm(c, 150, 170, 170, 192, red, hand=red, width=14)
    c.outline()
    return c.result()


# ============================================================================ ESCARCHA
def arquera():
    c = Canvas(256, 256)
    cloak, cloak2, ice = hexc("6fb7e6"), hexc("3f7fb8"), hexc("c8f0ff")
    c.fill(c.m_poly([(92, 132), (70, 220), (110, 210), (124, 140)]), cloak2)  # capa
    arm(c, 104, 150, 96, 186, cloak2)
    legs(c, hexc("3a4f6e"), hexc("2a3550"))
    torso(c, hexc("e6f2fb"), w=30)
    c.fill(c.m_poly([(98, 142), (160, 142), (154, 168), (104, 168)]), cloak, rim=1)
    c.fill(c.m_rrect(98, 186, 158, 196, 4), hexc("7a5a40"), rim=1)
    head(c, cy=96)
    c.fill(c.m_poly([(84, 102), (86, 66), (128, 48), (168, 64), (170, 84), (148, 74), (112, 74), (96, 130), (84, 136)]), hexc("eef6ff"))  # pelo blanco
    c.fill(c.m_poly([(80, 96), (90, 50), (128, 36), (166, 50), (172, 72), (150, 60), (106, 62), (92, 110)]), cloak)  # capucha
    face(c, cy=98)
    # arco de hielo
    c.glow(186, 140, 40, hexc("bfefff"), 90)
    c.fill(c.m_line([(176, 72), (198, 104), (200, 140), (198, 176), (176, 208)], 7, smooth=True), ice, hi=0.5)
    c.paint(c.m_line([(176, 72), (176, 208)], 1.6), (255, 255, 255, 220))
    arm(c, 152, 150, 186, 150, cloak2)
    c.outline()
    return c.result()


def golem():
    c = Canvas(256, 256)
    ice, ice2, glow = hexc("9fd8f2"), hexc("5ea9d6"), hexc("8ff6ff")
    for x in (102, 150):
        c.fill(c.m_poly([(x - 18, 196), (x + 18, 196), (x + 20, 240), (x - 20, 240)]), ice2)
    c.fill(c.m_poly([(62, 120), (194, 112), (204, 200), (56, 204)]), ice, shade=0.35)
    c.fill(c.m_poly([(100, 150), (140, 140), (150, 180), (110, 190)]), hexc("d8f6ff"), rim=1)
    c.glow(126, 166, 18, glow, 170)
    c.fill(c.m_poly([(70, 130), (40, 150), (36, 210), (66, 206), (78, 160)]), ice2)  # brazo
    c.fill(c.m_poly([(92, 66), (168, 60), (178, 122), (88, 126)]), ice, shade=0.3)  # cabeza
    for x, y in ((92, 70), (120, 52), (150, 58), (170, 74)):
        c.fill(c.m_poly([(x - 10, y + 12), (x, y - 14), (x + 10, y + 12)], smooth=False), hexc("e6faff"), rim=1)
    face(c, cx=118, cy=92, glow=glow)
    c.fill(c.m_poly([(186, 120), (222, 140), (224, 206), (190, 210), (180, 160)]), ice2)
    c.fill(c.m_ellipse(208, 208, 22, 16), ice, rim=1.2)
    c.shine(96, 82, 14, 8)
    c.shine(80, 140, 14, 8)
    c.outline()
    return c.result()


def bruja():
    c = Canvas(256, 256)
    dress, dress2, crystal = hexc("3b5bb8"), hexc("253a80"), hexc("b8f2ff")
    c.fill(c.m_line([(180, 60), (174, 236)], 8), hexc("c9d8ea"))
    c.glow(181, 54, 26, crystal, 200)
    c.fill(c.m_poly([(181, 26), (194, 54), (181, 78), (168, 54)], smooth=False), crystal, hi=0.6)
    arm(c, 104, 150, 98, 188, dress2)
    c.fill(c.m_poly([(100, 142), (156, 142), (178, 238), (78, 238)]), dress, shade=0.35)
    c.fill(c.m_poly([(80, 224), (176, 224), (178, 238), (78, 238)], smooth=False), hexc("dff4ff"), rim=1)
    c.fill(c.m_rrect(100, 176, 156, 186, 4), hexc("dff4ff"), rim=1)
    head(c, cy=96, skin=hexc("f5dbe4"))
    c.fill(c.m_poly([(84, 104), (84, 66), (128, 50), (170, 66), (172, 92), (150, 74), (110, 74), (98, 150), (82, 150)]), hexc("d6e6ff"))  # pelo
    for i, (x, h) in enumerate([(100, 26), (114, 40), (128, 50), (142, 40), (156, 26)]):
        c.fill(c.m_poly([(x - 8, 64), (x, 64 - h), (x + 8, 64)], smooth=False), crystal, hi=0.5, rim=1)
    face(c, cy=98, angry=True)
    arm(c, 152, 150, 174, 172, dress2)
    c.outline()
    return c.result()


# ============================================================================ SOMBRA
def asesina():
    c = Canvas(256, 256)
    cloth, cloth2, purple = hexc("3d2f5a"), hexc("251c3a"), hexc("a45cff")
    c.fill(c.m_poly([(94, 136), (66, 160), (58, 214), (100, 196)]), hexc("5a2a7a"))  # bufanda
    c.fill(c.m_poly([(70, 168), (40, 150), (86, 184)], smooth=False), hexc("c8ccd8"), rim=1)  # daga trasera
    arm(c, 104, 150, 82, 172, cloth2)
    legs(c, cloth2, hexc("15101f"))
    torso(c, cloth, w=30)
    c.fill(c.m_rrect(98, 184, 158, 194, 4), purple, rim=1)
    head(c, cy=96, skin=hexc("e8c0a4"))
    c.fill(c.m_poly([(82, 104), (86, 60), (128, 40), (170, 58), (174, 96), (160, 132), (96, 132)]), cloth)  # capucha
    c.fill(c.m_poly([(112, 108), (176, 104), (172, 124), (114, 128)]), cloth2, rim=0)  # máscara
    c.fill(c.m_rrect(116, 86, 176, 104, 8), hexc("e8c0a4"), rim=0)
    for x in (140, 162):
        c.paint(c.m_ellipse(x, 95, 6, 5), (255, 255, 255, 255))
        c.paint(c.m_ellipse(x + 1, 96, 4, 3.6), purple)
    c.paint(c.m_line([(134, 85), (148, 88)], 3), cloth2)
    c.paint(c.m_line([(156, 88), (170, 85)], 3), cloth2)
    c.glow(200, 168, 28, purple, 110)
    c.fill(c.m_poly([(172, 182), (222, 148), (228, 156), (180, 190)], smooth=False), hexc("dde0ea"), hi=0.4, rim=1)
    arm(c, 152, 150, 172, 182, cloth2)
    c.outline()
    return c.result()


def nigromante():
    c = Canvas(256, 256)
    robe, robe2, green = hexc("4b3466"), hexc("2c1f40"), hexc("7dff9e")
    c.fill(c.m_line([(180, 70), (174, 236)], 8), hexc("5a4a44"))
    c.glow(181, 58, 30, green, 160)
    c.fill(c.m_ellipse(181, 58, 17, 15), hexc("efe6d2"), shade=0.3)  # calavera
    for x in (175, 188):
        c.paint(c.m_ellipse(x, 58, 4, 5), robe2)
        c.paint(c.m_ellipse(x, 58, 2, 2.5), green)
    c.paint(c.m_rrect(172, 68, 190, 76, 2), robe2)
    arm(c, 104, 150, 98, 188, robe2)
    c.fill(c.m_poly([(96, 140), (160, 140), (172, 238), (84, 238)]), robe, shade=0.35)
    c.fill(c.m_poly([(118, 140), (138, 140), (136, 238), (120, 238)]), hexc("7a5aa0"), rim=1)
    c.fill(c.m_rrect(96, 180, 160, 190, 4), hexc("c9b27a"), rim=1)
    head(c, cy=98, skin=hexc("d9d6c8"))
    c.fill(c.m_poly([(80, 106), (84, 60), (128, 36), (172, 58), (176, 104), (156, 80), (104, 80), (96, 140), (80, 140)]), robe2)  # capucha
    face(c, cy=100, glow=green)
    arm(c, 152, 150, 174, 174, robe2)
    c.outline()
    return c.result()


def espectro():
    c = Canvas(256, 256)
    body, body2, glow = hexc("8a6ad8"), hexc("4e3a96"), hexc("c8a4ff")
    # guadaña detrás
    c.fill(c.m_line([(194, 40), (160, 232)], 7), hexc("4a3a3a"))
    c.fill(c.m_poly([(194, 40), (238, 54), (246, 84), (220, 64), (196, 58)]), hexc("d8dce8"), hi=0.4, rim=1)
    c.glow(128, 150, 70, glow, 90)
    c.fill(c.m_poly([(84, 110), (172, 110), (182, 190), (170, 232), (152, 206), (136, 236), (118, 206), (100, 234), (80, 200)]), body, shade=0.4, hi=0.3)
    c.fill(c.m_poly([(80, 112), (84, 58), (128, 32), (172, 56), (178, 114), (128, 124)]), body2)
    c.fill(c.m_ellipse(132, 96, 34, 28), hexc("150f24"), rim=0)
    face(c, cx=118, cy=92, glow=hexc("f0d0ff"))
    for y in (150, 176):  # cadenas
        c.paint(c.m_line([(92, y), (164, y + 10)], 4), hexc("9a9aa8"))
    arm(c, 156, 140, 178, 170, body2, hand=body, width=15)
    c.outline()
    return c.result()


def esqueleto():
    c = Canvas(256, 256)
    bone, bone2 = hexc("efe6d2"), hexc("c9bd9e")
    arm(c, 108, 152, 98, 186, bone, hand=bone, width=9)
    legs(c, bone2, hexc("5a4a40"), 0.9)
    c.fill(c.m_poly([(104, 140), (152, 140), (146, 192), (110, 192)]), hexc("6a5a50"))  # harapos
    for y in (150, 162, 174):
        c.fill(c.m_rrect(108, y, 148, y + 6, 3), bone, rim=0.8)
    c.fill(c.m_ellipse(128, 96, 40, 38), bone, shade=0.25)
    c.fill(c.m_rrect(112, 116, 150, 136, 6), bone2)
    for x in (116, 126, 136, 146):
        c.paint(c.m_line([(x, 122), (x, 134)], 1.6), hexc("6a5a50"))
    for x in (124, 150):
        c.paint(c.m_ellipse(x, 98, 9, 10), hexc("2a1f30"))
        c.paint(c.m_ellipse(x + 1, 99, 3, 3), hexc("ff5a5a"))
    c.fill(c.m_poly([(168, 176), (214, 120), (222, 126), (176, 184)], smooth=False), hexc("a8a0a0"), rim=1)
    c.fill(c.m_rrect(160, 172, 184, 180, 3), hexc("6a4a30"), rim=1)
    arm(c, 150, 152, 170, 178, bone, hand=bone, width=9)
    c.outline()
    return c.result()


ALL = [guardian, druida, lobo, caballero, piromante, diablillo, arquera, golem, bruja, asesina, nigromante, espectro]
