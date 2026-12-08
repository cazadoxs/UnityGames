"""Iconos, emblemas, paneles, botones, piezas de carta y efectos en pixel art."""
import math
from px import *

ICONS = {
"i_corazon": [
".rr...rr.",
"rxrr.rrrr",
"rxrrrrrrr",
"rrrrrrrrR",
".rrrrrrR.",
"..rrrrR..",
"...rrR...",
"....R....",
],
"i_espada": [
"......ww",
".....wgw",
"....wgw.",
"...wgw..",
"y.wgw...",
".ygw....",
".bY.....",
"b.y.....",
],
"i_escudo": [
"gwwwwwwg",
"gTTyTTTG",
"gTTyTTTG",
"gyyyyyyG",
".gTTyTG.",
".gTTyTG.",
"..gTyG..",
"...gG...",
],
"i_estrella": [
"....y....",
"...yxy...",
"yyyyyyyyy",
".yyyyyyY.",
"..yyyyY..",
".yyYyYYY.",
".yY...YY.",
],
"i_estrella_vacia": [
"....G....",
"...GMG...",
"GGGGMGGGG",
".GMMMMMG.",
"..GMMMG..",
".GMGMGMG.",
".GG...GG.",
],
"i_trofeo": [
"yyyyyyyyy",
"YyxyyyyyY",
"YyxyyyyyY",
".YyyyyyY.",
"..YyyyY..",
"...YyY...",
"....y....",
"..YyyyY..",
".YYYYYYY.",
],
"i_corona": [
"y...y...y",
"yy.yyy.yy",
"yyyyyyyyy",
"yyryycyyy",
"YYYYYYYYY",
],
"i_cambiar": [
"..ccccc..",
".c.....cc",
"c.....ccc",
"c........",
"........c",
"ccc.....c",
"cc.....c.",
"..ccccc..",
],
"i_calavera": [
".uuuuuu.",
"uuuuuuuu",
"ukkuukku",
"ukkuukku",
"uuuuuuuu",
".uukkuu.",
"..uuuu..",
"..ukuk..",
],
"i_rayo": [
"....yy",
"...yy.",
"..yy..",
".yyyyy",
"...yy.",
"..yy..",
".yy...",
"yy....",
],
"i_reloj": [
"..www..",
".wgkgw.",
"wggkggw",
"wggkkgw",
"wgggggw",
".wgggw.",
"..www..",
],
"i_mas": [
"..e..",
"..e..",
"eeeee",
"..e..",
"..e..",
],
}

EMBLEMS = {
"e_llama": [
".....o.....",
"....oo.....",
"...orro..o.",
"...orrro.o.",
"..orryrroo.",
"..oryyyrro.",
".orryyyyro.",
".orryxyyro.",
"..orryyro..",
"...orrro...",
],
"e_escarcha": [
".....c.....",
"..c..c..c..",
"...c.c.c...",
"....ccc....",
"ccccxxxcccc",
"....ccc....",
"...c.c.c...",
"..c..c..c..",
".....c.....",
],
"e_raiz": [
"......eee..",
"....eelle..",
"...eellle..",
"..eelllee..",
"..elllee...",
".eellee....",
".elee......",
".ee........",
"b..........",
],
"e_sombra": [
"...vvvv....",
"..vvvv.....",
".vvvv......",
".vvv.......",
".vvv.......",
".vvvv......",
"..vvvvv..v.",
"...vvvvvv..",
"....vvvv...",
],
}

FACTION_COL = {"llama": (214, 86, 50), "escarcha": (64, 140, 214), "raiz": (78, 160, 70), "sombra": (126, 78, 186)}
RARITY_COL = {"comun": ((214, 206, 196), (150, 140, 132)), "rara": ((120, 200, 255), (50, 110, 200)), "epica": ((250, 200, 80), (170, 80, 220))}
BUTTON_COL = {"verde": (86, 186, 76), "azul": (70, 130, 220), "oro": (236, 176, 52), "rojo": (210, 70, 70), "gris": (120, 118, 134), "morado": (138, 86, 200)}


def icons():
    for name, rows in ICONS.items():
        save(outline(from_map(rows)), name)
    for name, rows in EMBLEMS.items():
        save(outline(from_map(rows)), name)


def rounded(w, h, fill, border, light_edge=None, shade_edge=None, r=2):
    """Rectángulo con esquinas recortadas, borde de 1 píxel y biseles."""
    img = new(w, h)
    for y in range(h):
        for x in range(w):
            # esquinas recortadas
            cx = min(x, w - 1 - x)
            cy = min(y, h - 1 - y)
            if cx + cy < r - 1 + (1 if r > 1 else 0) and cx < r and cy < r and (cx + cy) < r:
                continue
            edge = x == 0 or y == 0 or x == w - 1 or y == h - 1 or (cx + cy == r and cx < r and cy < r)
            if edge:
                pset(img, x, y, border)
            else:
                pset(img, x, y, fill)
    if light_edge:
        for x in range(r, w - r):
            pset(img, x, 1, light_edge)
    if shade_edge:
        for x in range(r, w - r):
            pset(img, x, h - 2, shade_edge)
    return img


def panels():
    ink = (24, 20, 37)
    # panel oscuro (borde dorado apagado)
    p = new(12, 12)
    p.alpha_composite(rounded(12, 12, (44, 32, 72), ink, (78, 62, 116), (30, 22, 50)))
    for x in range(2, 10):
        pset(p, x, 1, (110, 90, 150))
    save(p, "ui_panel")
    # panel claro (pergamino)
    q = rounded(12, 12, (232, 214, 172), ink, (250, 238, 206), (186, 160, 120))
    save(q, "ui_panel_claro")
    # panel de vidrio para sobreponer
    g = rounded(12, 12, (20, 14, 36), (60, 48, 96))
    save(g, "ui_panel_oscuro")
    # botones: cara + canto inferior
    for name, c in BUTTON_COL.items():
        b = new(12, 14)
        b.alpha_composite(rounded(12, 14, dark(c, 0.45), ink))
        face = rounded(12, 12, c, ink, light(c, 0.35), dark(c, 0.15))
        b.alpha_composite(face, (0, 0))
        save(b, "ui_boton_" + name)
    # barra
    bar = new(5, 5)
    rect(bar, 0, 0, 4, 4, (255, 255, 255))
    rect(bar, 1, 1, 3, 1, (255, 255, 255))
    save(bar, "ui_barra")
    bs = new(5, 5)
    rect(bs, 0, 0, 4, 4, (210, 210, 210))
    rect(bs, 0, 0, 4, 1, (255, 255, 255))
    rect(bs, 0, 4, 4, 4, (160, 160, 160))
    save(bs, "ui_barra_brillo")
    # hueco vacío (borde discontinuo)
    s = new(12, 12)
    for i in range(12):
        if (i // 2) % 2 == 0:
            for (x, y) in ((i, 0), (i, 11), (0, i), (11, i)):
                pset(s, x, y, (150, 130, 190))
    rect(s, 1, 1, 10, 10, (20, 14, 36, 140))
    save(s, "ui_hueco")
    px1 = new(1, 1)
    pset(px1, 0, 0, (255, 255, 255))
    save(px1, "ui_pixel")


def card_parts():
    ink = (24, 20, 37)
    for f, c in FACTION_COL.items():
        # cuerpo de carta de la facción (9-slice, borde 4)
        b = new(12, 12)
        rect(b, 0, 0, 11, 11, dark(c, 0.15))
        rect(b, 1, 1, 10, 1, light(c, 0.3))
        rect(b, 1, 10, 10, 10, dark(c, 0.4))
        save(b, "c_" + f)
        # fondo de la ilustración: degradado vertical en bandas
        a = new(8, 16)
        top, bot = light(c, 0.35), dark(c, 0.2)
        for y in range(16):
            col = mix(top, bot, (y // 4) / 3)
            rect(a, 0, y, 7, y, col)
        save(a, "c_fondo_" + f)
    for r, (c1, c2) in RARITY_COL.items():
        m = new(12, 12)
        for y in range(12):
            for x in range(12):
                d = min(x, y, 11 - x, 11 - y)
                if d == 0:
                    pset(m, x, y, ink)
                elif d == 1:
                    pset(m, x, y, c1 if (x + y) % 2 == 0 or r == "comun" else c2)
                elif d == 2:
                    pset(m, x, y, c2)
        # remaches en las esquinas
        for (x, y) in ((2, 2), (9, 2), (2, 9), (9, 9)):
            pset(m, x, y, c1)
        save(m, "c_borde_" + r)
    # dorso de carta 48x64
    d = new(48, 64)
    rect(d, 0, 0, 47, 63, ink)
    rect(d, 1, 1, 46, 62, (70, 46, 110))
    rect(d, 3, 3, 44, 60, (52, 34, 86))
    for y in range(4, 60):
        for x in range(4, 44):
            if (x + y) % 6 == 0:
                pset(d, x, y, (84, 58, 130))
    for y in range(20, 44):
        for x in range(12, 36):
            if abs(x - 23.5) + abs(y - 31.5) <= 12:
                pset(d, x, y, (236, 176, 52) if abs(x - 23.5) + abs(y - 31.5) > 10 else (110, 70, 160))
    em = outline(from_map(["..y..", ".yxy.", "yyyyy", ".yyy.", "..y.."]))
    d.alpha_composite(em, (24 - em.width // 2, 32 - em.height // 2))
    save(d, "c_dorso")


def fx():
    # chispa
    s = new(5, 5)
    for (x, y) in ((2, 0), (2, 1), (0, 2), (1, 2), (2, 2), (3, 2), (4, 2), (2, 3), (2, 4)):
        pset(s, x, y, (255, 255, 255))
    save(s, "fx_chispa")
    # brillo suave
    g = new(16, 16)
    for y in range(16):
        for x in range(16):
            d = math.hypot(x - 7.5, y - 7.5) / 8
            if d < 1:
                a = int(255 * (1 - d) ** 1.6)
                a = (a // 32) * 32  # en escalones, como el pixel art
                if a > 0:
                    g.putpixel((x, y), (255, 255, 255, a))
    save(g, "fx_brillo")
    # anillo y círculo mágico
    r = new(32, 32)
    c = new(32, 32)
    for y in range(32):
        for x in range(32):
            d = math.hypot(x - 15.5, y - 15.5)
            if 13.5 <= d < 15.5:
                r.putpixel((x, y), (255, 255, 255, 255))
            if 14 <= d < 15.5 or (10 <= d < 11 and (x + y) % 2 == 0):
                c.putpixel((x, y), (255, 255, 255, 255))
    for k in range(6):
        a = k * math.pi / 3
        for t in range(-10, 11):
            x = 15.5 + math.cos(a) * 10 + math.cos(a + 2.1) * t * 0.85
            y = 15.5 + math.sin(a) * 10 + math.sin(a + 2.1) * t * 0.85
            if math.hypot(x - 15.5, y - 15.5) < 14:
                pset(c, int(x), int(y), (255, 255, 255))
    save(r, "fx_anillo")
    save(c, "fx_circulo")
    # burbuja de escudo
    b = new(28, 28)
    for y in range(28):
        for x in range(28):
            d = math.hypot(x - 13.5, y - 13.5)
            if 12.5 <= d < 13.5:
                b.putpixel((x, y), (220, 240, 255, 255))
            elif d < 12.5 and (x + y) % 3 == 0:
                b.putpixel((x, y), (180, 220, 255, 90))
    for (x, y) in ((8, 6), (7, 7), (6, 8), (6, 9)):
        pset(b, x, y, (255, 255, 255))
    save(b, "fx_burbuja")
    # humo en tres tamaños
    for i, rr in enumerate((3, 4, 5)):
        h = new(12, 12)
        for y in range(12):
            for x in range(12):
                d = math.hypot(x - 5.5, y - 5.5)
                if d < rr + 0.5:
                    h.putpixel((x, y), (255, 255, 255, 255) if d < rr - 1 else (200, 200, 210, 255))
        save(h, "fx_humo%d" % i)
    # tajo
    t = new(16, 10)
    for k in range(40):
        a = math.pi * (0.15 + 0.7 * k / 39)
        for w in range(3):
            x = 8 - math.cos(a) * (7 - w)
            y = 9 - math.sin(a) * (8 - w)
            pset(t, int(x), int(y), (255, 255, 255) if w < 2 else (200, 200, 220))
    save(t, "fx_tajo")
    maps = {
        "fx_flecha": ["......g..", "bbbbbbwg.", "......g.."],
        "fx_flecha_hielo": ["......c..", "CCCCCCxc.", "......c.."],
        "fx_esquirla": [".cxc..", "cxxxcc", ".ccC.."],
        "fx_hoja": ["..le.", ".lee.", "leeE.", "eeE..", "b...."],
        "fx_orbe_sombra": ["..vvv..", ".vpppv.", "vppPppv", "vpPPPpv", "vppPppv", ".vpppv.", "..vvv.."],
        "fx_orbe_fuego": [".ooo.", "oyyyo", "oyxyo", "oyyyo", ".ooo."],
        "fx_bola_fuego": ["...ooo...", ".oorrroo.", ".orryyro.", "orryyyyro", "oryyxyyro", "orryyyyro", ".orryyro.", ".oorrroo.", "...ooo..."],
        "fx_copo": ["..c..", "c.c.c", ".ccc.", "c.c.c", "..c.."],
        "fx_cruz": [".e.", "eee", ".e."],
        "fx_meteoro": ["......oo....", "....oorroo..", "...orryyro..", "..orryxyyro.", "..oryyyyyro.", "..orryyyrro.", "...orRRRro..", "...RRMRRR...", "..RMRRRMRR..", "..RRRMRRR...", "...RRRR.....", "............"],
        "fx_barril": ["....y.", "...o..", ".bbBbb", "bBbbbB", "GGGGGG", "bBrrbB", "GGGGGG", "bBbbbB", ".bbbb."],
        "fx_bomba_hielo": ["....y..", "...o...", "..GgG..", ".CcxcC.", "CcxccnC", "CccccnC", "CcccnnC", ".CnnnC.", "..CCC.."],
        "fx_virote": ["......o..", "bbbbbbyo.", "......o.."],
    }
    for name, rows in maps.items():
        img = from_map(rows)
        save(outline(img) if name in ("fx_meteoro", "fx_barril", "fx_flecha", "fx_flecha_hielo", "fx_bomba_hielo", "fx_virote") else img, name)
    # sombra
    sh = new(16, 6)
    for y in range(6):
        for x in range(16):
            if ((x - 7.5) / 8) ** 2 + ((y - 2.5) / 3) ** 2 < 1:
                sh.putpixel((x, y), (0, 0, 0, 255))
    save(sh, "ui_sombra")

    # tronco rodante visto desde arriba: 2 fotogramas con la corteza girando
    for f in range(2):
        t = new(46, 12)
        for y in range(1, 11):
            for x in range(2, 44):
                c = (156, 102, 58) if (y + f * 2) % 4 else (98, 62, 38)
                if y in (1, 10):
                    c = (98, 62, 38)
                pset(t, x, y, c)
            for x in (0, 1, 44, 45):
                pset(t, x, y, (190, 134, 44) if y in (2, 9) or x in (0, 45) else (240, 200, 120))
            pset(t, 1 if y % 3 else 0, y, (98, 62, 38))
        for x in range(4, 42, 9):
            pset(t, x + f * 4, 4 + (x % 3), (110, 190, 84))
        save(outline(t), "fx_tronco%d" % f)
