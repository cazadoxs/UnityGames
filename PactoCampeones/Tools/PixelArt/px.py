"""Utilidades de pixel art: paleta, mapas de caracteres, contorno automático y guardado."""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Pacto", "Resources", "Pacto")
GEN = os.path.join(ROOT, "Assets", "Pacto", "Scripts", "Game", "Generated")

PAL = {
    "k": (24, 20, 37),     # contorno
    "x": (255, 255, 255),
    "w": (226, 232, 240),  # acero claro
    "g": (152, 164, 182),  # acero
    "G": (90, 98, 120),    # acero oscuro
    "s": (240, 190, 150),  # piel
    "S": (196, 128, 100),
    "h": (110, 66, 42),    # pelo castaño
    "H": (240, 206, 120),  # rubio
    "j": (226, 230, 244),  # pelo blanco
    "b": (156, 102, 58),   # madera / cuero
    "B": (98, 62, 38),
    "y": (250, 210, 80),   # oro
    "Y": (190, 134, 44),
    "r": (228, 74, 48),    # rojo fuego
    "R": (150, 38, 46),
    "o": (252, 162, 52),   # naranja
    "c": (160, 228, 252),  # hielo
    "C": (72, 150, 226),
    "n": (40, 76, 156),
    "p": (140, 86, 196),   # morado
    "P": (78, 44, 116),
    "v": (196, 160, 246),  # violeta claro
    "e": (110, 190, 84),   # verde
    "E": (52, 112, 66),
    "l": (176, 232, 112),
    "m": (150, 144, 140),  # piedra
    "M": (92, 88, 92),
    "q": (236, 120, 150),  # rosa
    "u": (236, 230, 206),  # hueso
    "U": (176, 166, 140),
    "i": (150, 255, 120),  # brillo verde
    "f": (186, 186, 196),  # pelaje
    "F": (118, 118, 134),
}
TEAMS = {"azul": {"T": (70, 130, 230), "t": (36, 70, 150)}, "rojo": {"T": (226, 68, 68), "t": (134, 32, 46)}}


def palette(team="azul"):
    p = dict(PAL)
    p.update(TEAMS[team])
    return p


def from_map(rows, team="azul", pal=None):
    pal = pal or palette(team)
    w = max(len(r) for r in rows)
    img = Image.new("RGBA", (w, len(rows)), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in (".", " "):
                continue
            img.putpixel((x, y), pal[ch] + (255,))
    return img


def outline(img, color=(24, 20, 37)):
    """Añade un contorno de 1 píxel alrededor de lo opaco (vecinos en cruz)."""
    w, h = img.size
    out = Image.new("RGBA", (w + 2, h + 2), (0, 0, 0, 0))
    out.paste(img, (1, 1))
    src = out.load()
    res = out.copy()
    dst = res.load()
    for y in range(h + 2):
        for x in range(w + 2):
            if src[x, y][3] > 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w + 2 and 0 <= ny < h + 2 and src[nx, ny][3] > 128 and src[nx, ny][:3] != color:
                    dst[x, y] = color + (255,)
                    break
    return res


def place(img, size, bottom=True):
    """Centra en horizontal y apoya abajo (con 1 píxel libre) dentro de un lienzo size x size."""
    W, H = size
    c = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    x = (W - img.width) // 2
    y = H - img.height - 1 if bottom else (H - img.height) // 2
    c.alpha_composite(img, (x, max(0, y)))
    return c


def white(img):
    w = Image.new("RGBA", img.size, (255, 255, 255, 0))
    a = img.split()[3]
    w.putalpha(a)
    return w


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"))
    return img


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def rect(img, x0, y0, x1, y1, col):
    """Rectángulo relleno, coordenadas inclusivas."""
    px = img.load()
    for y in range(max(0, y0), min(img.height, y1 + 1)):
        for x in range(max(0, x0), min(img.width, x1 + 1)):
            px[x, y] = tuple(col) + ((255,) if len(col) == 3 else ())


def pset(img, x, y, col):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), tuple(col) + ((255,) if len(col) == 3 else ()))


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def light(c, t=0.3):
    return mix(c, (255, 255, 255), t)


def dark(c, t=0.3):
    return mix(c, (0, 0, 0), t)
