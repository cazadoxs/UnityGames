"""Animación procedural de los campeones a partir de su mapa de píxeles.

Cada campeón sale en una tira de 8 fotogramas de 24x24:
  0-1 reposo (respira), 2-5 andar (pierna izquierda, apoyo, pierna derecha, apoyo), 6-7 ataque (carga y golpe).
Tus tropas se ven de espaldas (avanzan hacia arriba) y las del rival, de frente.
"""
from PIL import Image

FRAMES = 8
FACE = set("sSkyqix")

# relleno de la nuca para la vista de espaldas y letras de cara de cada campeón
BACK = {
    "GuardianRoca": ("m", "ky"),
    "Druida": ("e", "sSkj"),
    "LoboAlba": ("f", "kywq"),
    "CaballeroBrasa": ("g", "kow"),
    "Piromante": ("h", "sSk"),
    "Diablillo": ("r", "ky"),
    "ArqueraGlacial": ("H", "sSkq"),
    "GolemHielo": ("c", "xn"),
    "BrujaEscarcha": ("j", "sSkq"),
    "Asesina": ("p", "kv"),
    "Nigromante": ("P", "ki"),
    "Espectro": ("v", "ki"),
    "Esqueleto": ("u", "kU"),
    "BandaTrasgos": ("e", "ky"),
    "Lanceros": ("h", "sSk"),
    "Murcielagos": ("P", "kqi"),
    "Ballesteros": ("R", "sSk"),
}


def back_map(name, rows):
    """Vista de espaldas: la cara se tapa con pelo, casco o capucha y el dibujo se refleja."""
    fill, face = BACK.get(name, ("h", "sSk"))
    rows = [list(r.ljust(max(len(x) for x in rows), ".")) for r in rows]
    # la cabeza va desde arriba hasta la última fila con ojos
    eye_rows = [y for y, r in enumerate(rows) if "k" in r or any(c in r for c in face if c not in "sS")]
    last = min(max(eye_rows) + 2, len(rows) * 6 // 10) if eye_rows else len(rows) // 3
    top = [x for x, c in enumerate(rows[0]) if c != "."]
    cx = (min(top) + max(top)) // 2 if top else len(rows[0]) // 2
    for y in range(0, last + 1):
        r = rows[y]
        # tramo continuo alrededor del centro de la cabeza (así no se toca el arma)
        if r[cx] == ".":
            continue
        a = cx
        while a > 0 and r[a - 1] != ".":
            a -= 1
        b = cx
        while b < len(r) - 1 and r[b + 1] != ".":
            b += 1
        for x in range(a, b + 1):
            if r[x] in face:
                r[x] = fill
    return ["".join(r)[::-1] for r in rows]


def _legs(img):
    """Filas de las piernas (abajo, con hueco entre ellas) y columna que las separa."""
    w, h = img.size
    px = img.load()
    rows = []
    split = None
    for y in range(h - 1, max(-1, h - 6), -1):
        xs = [x for x in range(w) if px[x, y][3] > 0]
        if not xs:
            continue
        runs = []
        for x in xs:
            if runs and x == runs[-1][1] + 1:
                runs[-1][1] = x
            else:
                runs.append([x, x])
        if len(runs) < 2:
            break
        mid = (runs[0][1] + runs[-1][0]) // 2
        if split is None:
            split = mid
        rows.append(y)
    return (min(rows) if rows else h, split)


def _shift(img, dx, dy, region=None):
    """Mueve los píxeles (de una región x0,y0,x1,y1) sin salirse del lienzo."""
    w, h = img.size
    out = img.copy()
    x0, y0, x1, y1 = region or (0, 0, w, h)
    part = img.crop((x0, y0, x1, y1))
    clear = Image.new("RGBA", (x1 - x0, y1 - y0), (0, 0, 0, 0))
    out.paste(clear, (x0, y0))
    out.alpha_composite(part, (max(0, x0 + dx), max(0, y0 + dy)))
    return out


def frames(img):
    """img: campeón sin contorno, ya colocado en su lienzo (sin el píxel libre de abajo)."""
    w, h = img.size
    bbox = img.getbbox()
    top, bottom = bbox[1], bbox[3]
    leg_top, split = _legs(img)
    has_legs = split is not None
    waist = leg_top if has_legs else top + (bottom - top) * 6 // 10
    out = []

    # reposo: el torso baja 1 píxel (se come una fila de la cintura)
    out.append(img)
    out.append(_shift(img, 0, 1, (0, 0, w, waist)).copy() if waist > top + 2 else img)
    if waist > top + 2:
        idle1 = img.copy()
        idle1.paste(Image.new("RGBA", (w, waist), (0, 0, 0, 0)), (0, 0))
        idle1.alpha_composite(img.crop((0, 0, w, waist - 1)), (0, 1))
        out[1] = idle1

    # andar
    def step(left):
        f = _shift(img, 0, -1)
        if has_legs:
            # la pierna de apoyo se queda en el suelo: se repite su última fila
            x0, x1 = (split, w) if left else (0, split)
            foot = img.crop((x0, bottom - 1, x1, bottom))
            f.alpha_composite(foot, (x0, bottom - 1))
        return f
    out += [step(True), img, step(False), img]

    # ataque: se agacha y luego se estira hacia delante
    crouch = img.copy()
    crouch.paste(Image.new("RGBA", (w, waist), (0, 0, 0, 0)), (0, 0))
    crouch.alpha_composite(img.crop((0, 0, w, waist - 1)), (0, 1))
    stretch = img.copy()
    stretch.paste(Image.new("RGBA", (w, waist), (0, 0, 0, 0)), (0, 0))
    stretch.alpha_composite(img.crop((0, 0, w, waist)), (0, -1))
    stretch.alpha_composite(img.crop((0, waist - 1, w, waist)), (0, waist - 1))
    out += [crouch, stretch]
    return out
