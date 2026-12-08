"""Iconos, efectos, interfaz y cartas de Pacto de Campeones."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops
from kit import Canvas, hexc, light, dark, mix, save, radial, vgrad, SS, white_version

FACTION = {
    "llama": (hexc("ff7a2a"), hexc("7a1f16")),
    "escarcha": (hexc("62c6ff"), hexc("173d7a")),
    "raiz": (hexc("7fd35a"), hexc("1f4f22")),
    "sombra": (hexc("b07aff"), hexc("2c1650")),
}
GOLD = hexc("f5c542")


def star_pts(cx, cy, r1, r2, n=5, rot=-90):
    pts = []
    for i in range(n * 2):
        r = r1 if i % 2 == 0 else r2
        a = math.radians(rot + i * 180 / n)
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


# =========================================================================== iconos
def icon_heart(c=None):
    c = Canvas(128, 128)
    pts = [(64, 112), (18, 66), (16, 38), (36, 20), (64, 36), (92, 20), (112, 38), (110, 66)]
    c.fill(c.m_poly(pts), hexc("ff4f6a"), shade=0.35, hi=0.2)
    c.shine(42, 42, 14, 9)
    c.outline(4)
    return c.result()


def icon_sword():
    c = Canvas(128, 128)
    c.fill(c.m_poly([(30, 98), (96, 20), (108, 20), (108, 32), (40, 104)], smooth=False), hexc("e4e8f2"), hi=0.4, shade=0.4)
    c.fill(c.m_poly([(22, 84), (44, 106), (38, 112), (16, 90)], smooth=False), GOLD)
    c.fill(c.m_line([(30, 98), (14, 114)], 10), hexc("8a5a35"))
    c.fill(c.m_ellipse(12, 116, 7, 7), GOLD)
    c.outline(4)
    return c.result()


def icon_shield():
    c = Canvas(128, 128)
    c.fill(c.m_poly([(64, 12), (108, 26), (104, 72), (64, 116), (24, 72), (20, 26)]), hexc("5aa0ff"), shade=0.35)
    c.fill(c.m_poly([(64, 26), (94, 36), (90, 70), (64, 100), (38, 70), (34, 36)]), hexc("9cc8ff"), rim=1.4)
    c.shine(48, 40, 10, 14, rot=0)
    c.outline(4)
    return c.result()


def icon_star(empty=False):
    c = Canvas(128, 128)
    pts = star_pts(64, 68, 56, 25)
    if empty:
        c.fill(c.m_poly(pts, smooth=False), hexc("3a3456"), shade=0.2, hi=0.1)
    else:
        c.glow(64, 64, 50, hexc("ffd84a"), 90)
        c.fill(c.m_poly(pts, smooth=False), hexc("ffd24a"), shade=0.35, hi=0.35)
        c.shine(50, 50, 10, 6)
    c.outline(4)
    return c.result()


def icon_trophy():
    c = Canvas(128, 128)
    c.fill(c.m_line([(26, 34), (16, 50), (36, 70)], 9, smooth=True), GOLD)
    c.fill(c.m_line([(102, 34), (112, 50), (92, 70)], 9, smooth=True), GOLD)
    c.fill(c.m_poly([(28, 22), (100, 22), (94, 62), (64, 82), (34, 62)]), GOLD, shade=0.4, hi=0.3)
    c.fill(c.m_rrect(56, 78, 72, 98, 4), dark(GOLD, 0.2))
    c.fill(c.m_rrect(36, 96, 92, 112, 6), hexc("8a5a35"))
    c.shine(46, 36, 8, 14, rot=0)
    c.outline(4)
    return c.result()


def icon_crown():
    c = Canvas(128, 128)
    c.fill(c.m_poly([(16, 96), (12, 36), (40, 62), (64, 24), (88, 62), (116, 36), (112, 96)], smooth=False), GOLD, shade=0.4, hi=0.3)
    for x, col in ((40, "ff4f6a"), (64, "5aa0ff"), (88, "7fd35a")):
        c.fill(c.m_ellipse(x, 82, 8, 8), hexc(col), rim=1)
    c.outline(4)
    return c.result()


def icon_reroll():
    c = Canvas(128, 128)
    for a0, a1, col in ((200, 340, "7fd35a"), (20, 160, "5aa0ff")):
        pts = [(64 + math.cos(math.radians(a)) * 40, 64 + math.sin(math.radians(a)) * 40) for a in range(a0, a1 + 1, 10)]
        c.fill(c.m_line(pts, 16), hexc(col))
        ax, ay = pts[-1]
        ang = math.radians(a1 + 90)
        tip = (ax + math.cos(ang) * 18, ay + math.sin(ang) * 18)
        side = math.radians(a1)
        c.fill(c.m_poly([tip, (ax + math.cos(side) * 16, ay + math.sin(side) * 16), (ax - math.cos(side) * 16, ay - math.sin(side) * 16)], smooth=False), hexc(col))
    c.outline(4)
    return c.result()


def icon_skull():
    c = Canvas(128, 128)
    c.fill(c.m_ellipse(64, 56, 40, 38), hexc("efe6d2"), shade=0.3)
    c.fill(c.m_rrect(44, 76, 84, 104, 8), hexc("efe6d2"), shade=0.3)
    for x in (48, 80):
        c.paint(c.m_ellipse(x, 58, 11, 12), hexc("2a1f30"))
    c.paint(c.m_poly([(64, 70), (70, 82), (58, 82)], smooth=False), hexc("2a1f30"))
    c.outline(4)
    return c.result()


def icon_bolt():
    c = Canvas(128, 128)
    c.fill(c.m_poly([(72, 8), (28, 72), (60, 72), (50, 120), (100, 50), (66, 50), (84, 8)], smooth=False), hexc("ffd24a"), shade=0.35, hi=0.3)
    c.outline(4)
    return c.result()


def icon_swords():
    c = Canvas(128, 128)
    for flip in (False, True):
        def f(p):
            return [(128 - x, y) for x, y in p] if flip else p
        c.fill(c.m_poly(f([(26, 92), (90, 16), (104, 14), (102, 28), (36, 100)]), smooth=False), hexc("e4e8f2"), hi=0.4, shade=0.4)
        c.fill(c.m_poly(f([(18, 80), (44, 106), (38, 112), (12, 86)]), smooth=False), GOLD)
        c.fill(c.m_line(f([(26, 100), (12, 116)]), 9), hexc("8a5a35"))
    c.outline(4)
    return c.result()


def emblem(kind):
    c = Canvas(128, 128)
    a, b = FACTION[kind]
    c.fill(c.m_ellipse(64, 64, 56, 56), b, shade=0.3, hi=0.15)
    c.fill(c.m_ellipse(64, 64, 46, 46), mix(a, b, 0.55), rim=1.5)
    if kind == "llama":
        c.fill(c.m_poly([(64, 18), (88, 54), (90, 84), (64, 104), (38, 84), (42, 56), (54, 68)]), hexc("ff8a2a"), hi=0.5)
        c.fill(c.m_poly([(64, 52), (78, 76), (64, 96), (50, 78)]), hexc("ffe27a"), rim=0)
    elif kind == "escarcha":
        for i in range(3):
            ang = math.radians(i * 60)
            dx, dy = math.cos(ang) * 40, math.sin(ang) * 40
            c.fill(c.m_line([(64 - dx, 64 - dy), (64 + dx, 64 + dy)], 9), hexc("e6faff"))
        c.fill(c.m_ellipse(64, 64, 10, 10), hexc("bff0ff"))
    elif kind == "raiz":
        c.fill(c.m_poly([(64, 16), (94, 50), (92, 82), (64, 108), (36, 82), (34, 50)]), hexc("8be05e"), hi=0.4)
        c.paint(c.m_line([(64, 30), (64, 102)], 4), hexc("2f6a26"))
        for y in (52, 72):
            c.paint(c.m_line([(64, y + 10), (82, y)], 3), hexc("2f6a26"))
            c.paint(c.m_line([(64, y + 10), (46, y)], 3), hexc("2f6a26"))
    else:
        c.fill(c.m_ellipse(60, 64, 36, 36), hexc("e8d8ff"), hi=0.3)
        c.paint(c.m_ellipse(78, 54, 30, 32), mix(a, b, 0.55))
        for x, y in ((92, 34), (98, 86)):
            c.paint(c.m_poly(star_pts(x, y, 7, 3, 4), smooth=False), hexc("e8d8ff"))
    c.shine(44, 38, 12, 7)
    c.outline(4)
    return c.result()


# =========================================================================== hechizos
def spell_art(kind):
    c = Canvas(256, 256)
    if kind == "meteoro":
        for i, (x, y, r) in enumerate([(172, 84, 40), (88, 150, 26), (196, 190, 20)]):
            c.fill(c.m_poly([(x - r * 0.6, y - r * 0.6), (x - r * 3.2, y - r * 3.0), (x - r * 0.3, y - r * 1.4), (x + r * 0.2, y - r)]), hexc("ff9a3a"), shade=0.1, hi=0.5, rim=0)
            c.glow(x, y, r * 1.6, hexc("ff7a2a"), 170)
            c.fill(c.m_ellipse(x, y, r, r * 0.92), hexc("7a4a3a"), shade=0.4)
            c.paint(c.m_ellipse(x + r * 0.2, y + r * 0.2, r * 0.5, r * 0.4), hexc("ff6a2a"))
            c.paint(c.m_ellipse(x - r * 0.3, y - r * 0.2, r * 0.25, r * 0.2), hexc("ffd27a"))
    elif kind == "bendicion":
        c.glow(128, 120, 100, hexc("d8ff9a"), 140)
        for i in range(8):
            a = i * 45
            pts = [(128, 128), (128 + math.cos(math.radians(a - 12)) * 100, 128 + math.sin(math.radians(a - 12)) * 100),
                   (128 + math.cos(math.radians(a)) * 116, 128 + math.sin(math.radians(a)) * 116),
                   (128 + math.cos(math.radians(a + 12)) * 100, 128 + math.sin(math.radians(a + 12)) * 100)]
            c.fill(c.m_poly(pts), hexc("8be05e") if i % 2 == 0 else hexc("5fb548"), hi=0.3)
        c.fill(c.m_ellipse(128, 128, 40, 40), hexc("fff2a8"), hi=0.6, shade=0.15)
        c.shine(116, 114, 14, 9)
    elif kind == "ventisca":
        c.glow(128, 128, 110, hexc("bfefff"), 140)
        for i in range(6):
            ang = math.radians(i * 60)
            dx, dy = math.cos(ang), math.sin(ang)
            c.fill(c.m_line([(128, 128), (128 + dx * 100, 128 + dy * 100)], 14), hexc("e6faff"), hi=0.3)
            for k in (50, 76):
                bx, by = 128 + dx * k, 128 + dy * k
                for s in (-1, 1):
                    a2 = ang + s * math.radians(45)
                    c.fill(c.m_line([(bx, by), (bx + math.cos(a2) * 26, by + math.sin(a2) * 26)], 9), hexc("e6faff"))
        c.fill(c.m_ellipse(128, 128, 22, 22), hexc("9fe6ff"))
    else:
        c.glow(128, 128, 110, hexc("b07aff"), 160)
        c.fill(c.m_poly([(128, 40), (210, 128), (128, 216), (46, 128)]), hexc("3a1f66"), shade=0.3)
        c.fill(c.m_ellipse(128, 128, 56, 34), hexc("f3e8ff"))
        c.paint(c.m_ellipse(128, 128, 26, 30), hexc("b07aff"))
        c.paint(c.m_ellipse(128, 128, 10, 22), hexc("1a0f30"))
        c.paint(c.m_ellipse(136, 118, 6, 6), (255, 255, 255, 255))
        for a in range(0, 360, 45):
            x, y = 128 + math.cos(math.radians(a)) * 96, 128 + math.sin(math.radians(a)) * 96
            c.paint(c.m_poly(star_pts(x, y, 9, 3, 4), smooth=False), hexc("e0c8ff"))
    c.outline(4)
    return c.result()


# =========================================================================== efectos
def soft_circle(size, power=1.6):
    r = size / 2
    arr = radial(size, size, r - 0.5, r - 0.5, r, (255, 255, 255, 255), (255, 255, 255, 0), power)
    a = np.asarray(arr).astype(np.float32)
    a[..., 3] = (1 - np.clip(np.sqrt(((np.arange(size)[None, :] - r + 0.5) ** 2 + (np.arange(size)[:, None] - r + 0.5) ** 2)) / r, 0, 1)) ** power * 255
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def fx_ring(size=256, width=0.12):
    r = size / 2
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    d = np.sqrt((xx - r + 0.5) ** 2 + (yy - r + 0.5) ** 2) / r
    a = np.exp(-((d - 0.85) / width) ** 2) * (d < 1)
    arr = np.zeros((size, size, 4), np.float32)
    arr[..., :3] = 255
    arr[..., 3] = a * 255
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def fx_spark(size=128):
    c = Canvas(size, size)
    m = c.m_poly(star_pts(size / 2, size / 2, size * 0.48, size * 0.07, 4, rot=0), smooth=False).filter(ImageFilter.GaussianBlur(SS))
    c.paint(m, (255, 255, 255, 255))
    c.glow(size / 2, size / 2, size * 0.18, (255, 255, 255), 255)
    return c.result()


def fx_slash():
    c = Canvas(256, 128)
    outer = c.m_ellipse(128, 128, 120, 112)
    inner = c.m_ellipse(128, 150, 112, 112)
    m = ImageChops.subtract(outer, inner).filter(ImageFilter.GaussianBlur(SS * 1.2))
    # se afila hacia las puntas
    W, H = m.size
    xs = np.linspace(-1, 1, W)[None, :]
    taper = np.clip(1 - np.abs(xs) ** 2.2, 0, 1)
    arr = (np.asarray(m, np.float32) * taper).astype(np.uint8)
    c.paint(Image.fromarray(arr, "L"), (255, 255, 255, 255))
    return c.result()


def fx_smoke(seed):
    rng = np.random.default_rng(seed)
    c = Canvas(128, 128)
    m = c.mask()
    d = ImageDraw.Draw(m)
    for _ in range(9):
        x, y = rng.uniform(34, 94), rng.uniform(34, 94)
        r = rng.uniform(16, 30)
        d.ellipse([(x - r) * SS, (y - r) * SS, (x + r) * SS, (y + r) * SS], fill=200)
    m = m.filter(ImageFilter.GaussianBlur(SS * 5))
    c.paint(m, (255, 255, 255, 255))
    return c.result()


def fx_fireball():
    c = Canvas(128, 128)
    c.glow(64, 64, 56, hexc("ff7a2a"), 200)
    c.paint(c.m_poly([(64, 30), (20, 50), (6, 64), (20, 78), (64, 98), (96, 92), (108, 64), (96, 36)]).filter(ImageFilter.GaussianBlur(SS * 2)), hexc("ff6a1a"))
    c.paint(c.m_ellipse(80, 64, 26, 24).filter(ImageFilter.GaussianBlur(SS * 2)), hexc("ffc84a"))
    c.paint(c.m_ellipse(86, 62, 13, 12).filter(ImageFilter.GaussianBlur(SS * 1.5)), hexc("fffbe0"))
    return c.result()


def fx_arrow(frost=False):
    c = Canvas(128, 32)
    c.fill(c.m_line([(10, 16), (100, 16)], 5), hexc("e6faff") if frost else hexc("8a5a35"), rim=0.6)
    c.fill(c.m_poly([(96, 6), (124, 16), (96, 26)], smooth=False), hexc("bff0ff") if frost else hexc("d8dce8"), rim=0.8)
    for x in (10, 20):
        c.fill(c.m_poly([(x, 16), (x - 10, 4), (x + 6, 16), (x - 10, 28)], smooth=False), hexc("62c6ff") if frost else hexc("e8e0d0"), rim=0.6)
    if frost:
        c.glow(110, 16, 14, hexc("bff0ff"), 160)
    return c.result()


def fx_shard():
    c = Canvas(96, 48)
    c.glow(60, 24, 20, hexc("bff0ff"), 140)
    c.fill(c.m_poly([(8, 24), (60, 8), (92, 24), (60, 40)], smooth=False), hexc("cdf4ff"), hi=0.5, rim=1)
    return c.result()


def fx_leaf():
    c = Canvas(64, 64)
    c.fill(c.m_poly([(8, 56), (20, 20), (56, 8), (44, 44)]), hexc("8be05e"), hi=0.3, rim=1)
    c.paint(c.m_line([(12, 52), (50, 14)], 2), hexc("2f6a26"))
    return c.result()


def fx_orb(col):
    c = Canvas(96, 96)
    c.glow(48, 48, 44, col, 200)
    c.paint(c.m_ellipse(48, 48, 18, 18).filter(ImageFilter.GaussianBlur(SS * 2)), light(col, 0.5))
    c.paint(c.m_ellipse(48, 48, 8, 8), (255, 255, 255, 255))
    return c.result()


def fx_meteor():
    c = Canvas(192, 192)
    c.paint(c.m_poly([(120, 120), (20, 20), (80, 60), (40, 10), (140, 96)]).filter(ImageFilter.GaussianBlur(SS * 4)), hexc("ff8a2a", 200))
    c.glow(128, 128, 50, hexc("ff7a2a"), 200)
    c.fill(c.m_ellipse(130, 130, 34, 32), hexc("7a4a3a"), shade=0.4)
    c.paint(c.m_ellipse(138, 138, 16, 12), hexc("ff6a2a"))
    c.outline(3)
    return c.result()


def fx_snowflake():
    c = Canvas(64, 64)
    for i in range(3):
        ang = math.radians(i * 60)
        dx, dy = math.cos(ang) * 26, math.sin(ang) * 26
        c.paint(c.m_line([(32 - dx, 32 - dy), (32 + dx, 32 + dy)], 5), (255, 255, 255, 255))
    return c.result()


def fx_plus():
    c = Canvas(64, 64)
    c.fill(c.m_rrect(24, 6, 40, 58, 5), hexc("7dff7a"), hi=0.4, rim=1)
    c.fill(c.m_rrect(6, 24, 58, 40, 5), hexc("7dff7a"), hi=0.4, rim=1)
    c.paint(c.m_rrect(26, 26, 38, 38, 3), hexc("caffb8"))
    return c.result()


def fx_magic_circle():
    c = Canvas(256, 256)
    m = c.mask()
    d = ImageDraw.Draw(m)
    for r, w in ((120, 5), (100, 3), (60, 3)):
        d.ellipse([(128 - r) * SS, (128 - r) * SS, (128 + r) * SS, (128 + r) * SS], outline=255, width=w * SS)
    pts = star_pts(128, 128, 100, 100, 3)
    tri = [pts[0], pts[2], pts[4], pts[0]]
    d.line([(x * SS, y * SS) for x, y in tri], fill=255, width=3 * SS)
    pts2 = star_pts(128, 128, 100, 100, 3, rot=90)
    tri2 = [pts2[0], pts2[2], pts2[4], pts2[0]]
    d.line([(x * SS, y * SS) for x, y in tri2], fill=255, width=3 * SS)
    for i in range(12):
        a = math.radians(i * 30)
        x, y = 128 + math.cos(a) * 110, 128 + math.sin(a) * 110
        d.ellipse([(x - 4) * SS, (y - 4) * SS, (x + 4) * SS, (y + 4) * SS], fill=255)
    c.paint(m.filter(ImageFilter.GaussianBlur(SS * 0.8)), (255, 255, 255, 255))
    return c.result()


def fx_bubble():
    size = 256
    r = size / 2
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    d = np.sqrt((xx - r + 0.5) ** 2 + (yy - r + 0.5) ** 2) / r
    a = np.clip((d ** 4) * 0.9, 0, 1) * (d < 0.98) + np.exp(-((d - 0.96) / 0.03) ** 2) * 0.8
    hi = np.exp(-(((xx - r * 0.65) / (r * 0.18)) ** 2 + ((yy - r * 0.55) / (r * 0.1)) ** 2)) * 0.8
    arr = np.zeros((size, size, 4), np.float32)
    arr[..., :3] = 255
    arr[..., 3] = np.clip(a + hi, 0, 1) * 255
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


# =========================================================================== interfaz
def panel(fill_top, fill_bot, border, size=128, radius=34, bw=7):
    c = Canvas(size, size)
    c.fill(c.m_rrect(2, 2, size - 2, size - 2, radius), border, shade=0.35, hi=0.3, rim=1)
    m = c.m_rrect(2 + bw, 2 + bw, size - 2 - bw, size - 2 - bw, radius - bw)
    g = vgrad(size * SS, size * SS, [(0, fill_top), (1, fill_bot)])
    layer = g.copy()
    layer.putalpha(m)
    c.img.alpha_composite(layer)
    # brillo superior
    hl = c.m_rrect(2 + bw + 4, 2 + bw + 3, size - 2 - bw - 4, 2 + bw + 12, 6)
    c.paint(hl.filter(ImageFilter.GaussianBlur(SS)), (255, 255, 255, 40))
    return c.result()


def button(col, size=(160, 96), radius=30):
    w, h = size
    c = Canvas(w, h)
    c.fill(c.m_rrect(2, 8, w - 2, h - 2, radius), dark(col, 0.45), shade=0.2, hi=0, rim=0)  # labio
    c.fill(c.m_rrect(2, 2, w - 2, h - 10, radius), col, shade=0.25, hi=0.25, rim=1.4, rim_color=light(col, 0.35))
    c.paint(c.m_rrect(12, 8, w - 12, h / 2 - 6, radius * 0.6).filter(ImageFilter.GaussianBlur(SS * 1.5)), (255, 255, 255, 70))
    img = c.result()
    # contorno oscuro fino
    c2 = Canvas(w, h)
    c2.paint(c2.m_rrect(0, 0, w, h, radius + 2), hexc("1c1430"))
    out = c2.result()
    out.alpha_composite(img)
    return out


def capsule(size=(64, 24), col=(255, 255, 255, 255), inner=False):
    w, h = size
    c = Canvas(w, h)
    c.paint(c.m_rrect(0, 0, w, h, h / 2), col)
    if inner:
        c.paint(c.m_rrect(3, 2, w - 3, h / 2, h / 4).filter(ImageFilter.GaussianBlur(SS)), (255, 255, 255, 120))
    return c.result()


def card_body(kind):
    a, b = FACTION[kind]
    W, H = 300, 420
    c = Canvas(W, H)
    c.paint(c.m_rrect(0, 0, W, H, 28), hexc("1c1430"))
    # fondo de la ilustración: degradado radial con rayos
    art = Image.new("RGBA", (W * SS, H * SS))
    g = radial(W * SS, H * SS, W * SS / 2, 120 * SS, 230 * SS, light(a, 0.25), dark(b, 0.25), 1.1)
    art.alpha_composite(g.convert("RGBA"))
    rays = Image.new("L", (W * SS, H * SS), 0)
    d = ImageDraw.Draw(rays)
    cx, cy = W * SS / 2, 120 * SS
    for i in range(16):
        a0 = math.radians(i * 22.5)
        a1 = math.radians(i * 22.5 + 9)
        d.polygon([(cx, cy), (cx + math.cos(a0) * 900 * SS, cy + math.sin(a0) * 900 * SS), (cx + math.cos(a1) * 900 * SS, cy + math.sin(a1) * 900 * SS)], fill=40)
    rays = rays.filter(ImageFilter.GaussianBlur(SS * 3))
    lay = Image.new("RGBA", art.size, (255, 255, 255, 0))
    lay.putalpha(rays)
    art.alpha_composite(lay)
    m = c.m_rrect(10, 10, W - 10, 262, 20)
    art.putalpha(m)
    c.img.alpha_composite(art)
    # panel de texto
    m2 = c.m_rrect(10, 270, W - 10, H - 10, 18)
    tg = vgrad(W * SS, H * SS, [(0, (44, 34, 70, 255)), (1, (24, 18, 40, 255))])
    tg.putalpha(m2)
    c.img.alpha_composite(tg)
    c.paint(c.m_rrect(10, 270, W - 10, 276, 3), a)
    return c.result()


def card_border(col, col2):
    W, H = 300, 420
    c = Canvas(W, H)
    outer = c.m_rrect(0, 0, W, H, 28)
    inner = c.m_rrect(10, 10, W - 10, H - 10, 20)
    ring = ImageChops.subtract(outer, inner)
    c.fill(ring, col, shade=0.4, hi=0.35, rim=0.8, grad_dir=(0.6, 1))
    # adornos en las esquinas
    for x, y in ((14, 14), (W - 14, 14), (14, H - 14), (W - 14, H - 14)):
        c.fill(c.m_poly([(x, y - 12), (x + 12, y), (x, y + 12), (x - 12, y)], smooth=False), col2, hi=0.4, rim=1)
    inner2 = c.m_rrect(10, 10, W - 10, H - 10, 20)
    edge = ImageChops.subtract(inner2, c.m_rrect(13, 13, W - 13, H - 13, 18))
    c.paint(edge, (0, 0, 0, 120))
    return c.result()


def card_back():
    W, H = 300, 420
    c = Canvas(W, H)
    c.paint(c.m_rrect(0, 0, W, H, 28), hexc("1c1430"))
    g = radial(W * SS, H * SS, W * SS / 2, H * SS / 2, 260 * SS, hexc("4b3a8a"), hexc("1d1540"), 1.0)
    m = c.m_rrect(10, 10, W - 10, H - 10, 20)
    g = g.convert("RGBA")
    g.putalpha(m)
    c.img.alpha_composite(g)
    mm = c.mask()
    d = ImageDraw.Draw(mm)
    for i in range(-10, 20):
        x = i * 30 * SS
        d.line([(x, 0), (x + 420 * SS, 420 * SS)], fill=40, width=3 * SS)
        d.line([(x + 420 * SS, 0), (x, 420 * SS)], fill=40, width=3 * SS)
    mm = ImageChops.multiply(mm, m)
    c.paint(mm, GOLD)
    c.fill(c.m_poly(star_pts(150, 210, 70, 30, 4, rot=-90), smooth=False), GOLD, hi=0.3, rim=1.2)
    c.fill(c.m_ellipse(150, 210, 22, 22), hexc("b07aff"), hi=0.4, rim=1)
    img = c.result()
    img.alpha_composite(card_border(GOLD, hexc("fff1b0")))
    return img


def slot_empty():
    W, H = 300, 420
    c = Canvas(W, H)
    c.paint(c.m_rrect(0, 0, W, H, 28), (20, 14, 36, 140))
    m = c.mask()
    d = ImageDraw.Draw(m)
    per = 2 * (W + H)
    n = 40
    for i in range(n):
        t0 = i / n
        t1 = (i + 0.5) / n
        def pt(t):
            p = t * per
            if p < W: return (p, 6)
            p -= W
            if p < H: return (W - 6, p)
            p -= H
            if p < W: return (W - p, H - 6)
            p -= W
            return (6, H - p)
        a, b = pt(t0), pt(t1)
        d.line([(a[0] * SS, a[1] * SS), (b[0] * SS, b[1] * SS)], fill=200, width=5 * SS)
    c.paint(m.filter(ImageFilter.GaussianBlur(SS * 0.6)), (180, 170, 220, 255))
    c.paint(c.m_line([(150, 180), (150, 240)], 10), (180, 170, 220, 120))
    c.paint(c.m_line([(120, 210), (180, 210)], 10), (180, 170, 220, 120))
    return c.result()


def ribbon(col):
    W, H = 256, 96
    c = Canvas(W, H)
    c.fill(c.m_poly([(0, 24), (36, 24), (36, 84), (0, 84), (14, 54)], smooth=False), dark(col, 0.35), rim=1)
    c.fill(c.m_poly([(W, 24), (W - 36, 24), (W - 36, 84), (W, 84), (W - 14, 54)], smooth=False), dark(col, 0.35), rim=1)
    c.fill(c.m_rrect(22, 10, W - 22, 72, 8), col, shade=0.3, hi=0.25, rim=1.4)
    c.paint(c.m_rrect(30, 16, W - 30, 30, 6).filter(ImageFilter.GaussianBlur(SS)), (255, 255, 255, 60))
    c.outline(3)
    return c.result()


def vignette():
    w, h = 480, 270
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    a = np.clip((d - 0.55) / 0.75, 0, 1) ** 1.6
    arr = np.zeros((h, w, 4), np.float32)
    arr[..., :3] = (10, 6, 22)
    arr[..., 3] = a * 235
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def shadow():
    w, h = 128, 48
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    arr = np.zeros((h, w, 4), np.float32)
    arr[..., 3] = np.clip(1 - d, 0, 1) ** 0.8 * 150
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def generate():
    files = {}
    def put(img, name):
        save(img, name)
        files[name] = img
    put(icon_heart(), "i_corazon.png")
    put(icon_sword(), "i_espada.png")
    put(icon_shield(), "i_escudo.png")
    put(icon_star(), "i_estrella.png")
    put(icon_star(True), "i_estrella_vacia.png")
    put(icon_trophy(), "i_trofeo.png")
    put(icon_crown(), "i_corona.png")
    put(icon_reroll(), "i_cambiar.png")
    put(icon_skull(), "i_calavera.png")
    put(icon_bolt(), "i_rayo.png")
    put(icon_swords(), "i_espadas.png")
    for k in FACTION:
        put(emblem(k), f"e_{k}.png")
    for k in ("meteoro", "bendicion", "ventisca", "maldicion"):
        put(spell_art(k), f"h_{k}.png")
    put(soft_circle(128), "fx_brillo.png")
    put(fx_ring(), "fx_anillo.png")
    put(fx_spark(), "fx_chispa.png")
    put(fx_slash(), "fx_tajo.png")
    for i in range(3):
        put(fx_smoke(i + 1), f"fx_humo{i}.png")
    put(fx_fireball(), "fx_bola_fuego.png")
    put(fx_arrow(False), "fx_flecha.png")
    put(fx_arrow(True), "fx_flecha_hielo.png")
    put(fx_shard(), "fx_esquirla.png")
    put(fx_leaf(), "fx_hoja.png")
    put(fx_orb(hexc("b07aff")), "fx_orbe_sombra.png")
    put(fx_orb(hexc("ff8a2a")), "fx_orbe_fuego.png")
    put(fx_meteor(), "fx_meteoro.png")
    put(fx_snowflake(), "fx_copo.png")
    put(fx_plus(), "fx_cruz.png")
    put(fx_magic_circle(), "fx_circulo.png")
    put(fx_bubble(), "fx_burbuja.png")
    put(panel((46, 36, 84, 245), (26, 20, 48, 245), GOLD), "ui_panel.png")
    put(panel((60, 48, 104, 255), (38, 30, 70, 255), hexc("8a7ac0")), "ui_panel_claro.png")
    for name, col in (("verde", "5cc84a"), ("azul", "4a8cf0"), ("oro", "f5b83a"), ("rojo", "e84a4a"), ("gris", "6c6880"), ("morado", "9a5ae8")):
        put(button(hexc(col)), f"ui_boton_{name}.png")
    put(capsule((64, 24)), "ui_barra.png")
    put(capsule((64, 24), inner=True), "ui_barra_brillo.png")
    for k in FACTION:
        put(card_body(k), f"c_{k}.png")
    put(card_border(hexc("c8ccd8"), hexc("ffffff")), "c_borde_comun.png")
    put(card_border(hexc("4aa0ff"), hexc("c8ecff")), "c_borde_rara.png")
    put(card_border(hexc("c070ff"), hexc("ffd24a")), "c_borde_epica.png")
    put(card_back(), "c_dorso.png")
    put(slot_empty(), "c_hueco.png")
    put(ribbon(hexc("4a8cf0")), "ui_cinta_azul.png")
    put(ribbon(hexc("e84a4a")), "ui_cinta_roja.png")
    put(ribbon(hexc("f5b83a")), "ui_cinta_oro.png")
    put(vignette(), "ui_vineta.png")
    put(shadow(), "ui_sombra.png")
    put(capsule((16, 16)), "ui_punto.png")
    return files
