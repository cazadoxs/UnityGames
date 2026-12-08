#!/usr/bin/env python3
"""Genera todo el pixel art de Draft Showdown a partir de mapas de caracteres.

Uso:  python3 Tools/PixelArt/generar_pixelart.py   (desde la carpeta DraftShowdown)

Escribe:
  Assets/Resources/DraftShowdown/heroes.png  (10 filas x 5 columnas de 16x16)
  Assets/Resources/DraftShowdown/tiles.png   (fila de 16x16)
  Assets/Resources/DraftShowdown/fx.png      (filas de efectos 16x16)
  Assets/Resources/DraftShowdown/icons.png   (iconos 8x8)
  Assets/Resources/DraftShowdown/ui.png      (paneles y botones 9-slice, emblema)
  Assets/Resources/DraftShowdown/font.png    (fuente 5x8 en celdas de 8x10)
  Assets/DraftShowdown/Scripts/Game/Generated/FontData.cs (juego de caracteres y anchos)
  Tools/PixelArt/preview.png                 (hoja de contacto ampliada, solo para revisar)

Las posiciones de cada sprite en los atlas están fijadas aquí y en Art.cs: si cambias una, cambia la otra.
"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RES = os.path.join(ROOT, "Assets", "Resources", "DraftShowdown")
GEN = os.path.join(ROOT, "Assets", "DraftShowdown", "Scripts", "Game", "Generated")

# ---------------------------------------------------------------- paleta
BASE = {
    ".": None,
    "k": (24, 20, 37),      # contorno
    "s": (238, 186, 146),   # piel
    "S": (190, 124, 98),    # piel sombra
    "w": (232, 236, 242),   # acero claro / blanco
    "g": (152, 164, 182),   # acero
    "G": (90, 98, 120),     # acero oscuro
    "b": (150, 98, 56),     # madera / cuero
    "B": (96, 60, 36),      # madera oscura
    "y": (246, 206, 82),    # oro
    "Y": (186, 132, 44),    # oro oscuro
    "r": (226, 72, 44),     # fuego
    "o": (250, 160, 52),    # naranja
    "c": (150, 226, 250),   # hielo claro
    "C": (70, 150, 226),    # hielo
    "p": (150, 92, 196),    # morado
    "P": (86, 46, 120),     # morado oscuro
    "e": (108, 186, 84),    # verde
    "E": (52, 112, 66),     # verde oscuro
    "h": (78, 48, 34),      # pelo castaño
    "H": (236, 206, 120),   # pelo rubio
    "m": (138, 132, 128),   # piedra
    "M": (86, 82, 86),      # piedra oscura
    "q": (210, 84, 120),    # rosa
    "x": (255, 255, 255),   # blanco puro
}
TEAMS = {
    "blue": {"T": (66, 126, 226), "t": (36, 66, 146)},
    "red":  {"T": (224, 66, 66),  "t": (132, 32, 44)},
}

def pal(team="blue"):
    p = dict(BASE)
    p.update(TEAMS[team])
    return p

def check(name, rows, w, h):
    assert len(rows) == h, f"{name}: {len(rows)} filas, se esperaban {h}"
    for i, r in enumerate(rows):
        assert len(r) == w, f"{name} fila {i}: {len(r)} columnas, se esperaban {w}: '{r}'"

def draw(img, rows, ox, oy, palette, w=16, h=16, name="?"):
    check(name, rows, w, h)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            c = palette.get(ch)
            if c is None:
                continue
            img.putpixel((ox + x, oy + y), c + (255,))

# ---------------------------------------------------------------- héroes (miran a la derecha)
HEROES = {}

HEROES["caballero"] = [
    "......tT........",
    ".....tTT........",
    ".....kkkk.......",
    "....kgwwgk......",
    "....kgkkkk......",
    "....kggggk....k.",
    ".....kggk....kwk",
    "...kkTTTTkk..kwk",
    "..kgkTTyTTtk.kwk",
    ".kgwgkTyTTtkkkwk",
    ".kgwgkTTTTtkYYYk",
    ".kgggkTTTTtk.kb.",
    "..kgk.kgggk..kk.",
    "...k..kgkgk.....",
    ".....kGGkGGk....",
    ".....kkk.kkk....",
]

HEROES["arquera"] = [
    "................",
    "......kkkk......",
    ".....kTTTTk..kk.",
    "....kTTTTTTk.kbk",
    "....kTsssTk...kb",
    "....kTsksTk...kb",
    "...HkTSssk..k.kb",
    "..HH.kkSk..kwkkb",
    "..H.kEEEEkssk.kb",
    "...kEEyEEk.k..kb",
    "...kEEEEEk...kb.",
    "...kBEEEBk..kb..",
    "....kbbbk...kk..",
    "....kb.bk.......",
    "...kBB.kBBk.....",
    "...kkk..kkk.....",
]

HEROES["piromante"] = [
    "......kk........",
    ".....kTTk.......",
    "....kTTTTk......",
    "...kTTTTTTk..r..",
    "..kkkkkkkkkk.or.",
    "....kSsssk..royr",
    "....ksksk...koyk",
    "....kSsssk...kbk",
    "...kTThhTTk.kbk.",
    "..kTTtTTtTTkkbk.",
    "..kTTtyytTTkkbk.",
    "...kTtTTtTk.kbk.",
    "...kTtTTtTk.kbk.",
    "..kTTTTTTTTkkbk.",
    "..ktTTtTTtTk.k..",
    "..kkkkkkkkkk....",
]

HEROES["clerigo"] = [
    "......kkk.......",
    ".....kwwwk......",
    "....kwxyxwk..k..",
    "....kwsssk..kyk.",
    "....kssksk.kyyyk",
    "....kSsssk..kyk.",
    ".....kSsk...kbk.",
    "...kkwwwwkk.kbk.",
    "..kwwwTyTwwkkbk.",
    "..kwwwyyywwksbk.",
    "..kswwTyTwk.kbk.",
    "...kwwTTTwk.kbk.",
    "...kwwwwwwk.kbk.",
    "..kwwwwwwwwkkbk.",
    "..kgwwgwwgwk.k..",
    "..kkkkkkkkkk....",
]

HEROES["picaro"] = [
    "................",
    "......kkkk......",
    ".....kGGGGk.....",
    "....kGGGGGGk....",
    "....kGkssskk....",
    "....kktktskk....",
    ".....kTTTTk.....",
    "....kGGTTGGk....",
    "...kGGGGGGGGk.k.",
    "..kskGGGGGGkkwk.",
    "..kgkGGyGGGkswk.",
    "..kwk.kGGGk.kk..",
    "...k.kGGkGGk....",
    "....kGGk.kGGk...",
    "...kBBk...kBBk..",
    "...kkk.....kkk..",
]

HEROES["berserker"] = [
    "................",
    ".....kk..kk.....",
    "....kwk..kwk....",
    "....kwkkkkwk....",
    ".....kgggggk....",
    "....kHsssssk....",
    "...kHHskskHk.kk.",
    "...kHHsssHHkkgGk",
    "..kssSHHHSsskgwk",
    "..ksskSssSksskgk",
    "..kssTTTTTTkskbk",
    "...kkTTyTTtkkbk.",
    ".....kbbbbk.kbk.",
    ".....kSk.kSk.k..",
    "....kBBk.kBBk...",
    "....kkk...kkk...",
]

HEROES["lancero"] = [
    ".............kk.",
    ".............kwk",
    ".......kkk..kwwk",
    "......kgggk..kk.",
    ".....kggggggk.kk",
    "......ksssk..kb.",
    "......kskSk.kb..",
    ".....kkTTTk.kb..",
    "....kgTTTTkskb..",
    "....kgTyTTtkb...",
    "....kgTTTTtkb...",
    ".....kTTTTkb....",
    ".....kgggkkb....",
    ".....kgkgk.k....",
    "....kGGkGGk.....",
    "....kkk.kkk.....",
]

HEROES["criomante"] = [
    "..............c.",
    "......kkk....cCc",
    ".....kcCck....c.",
    "....kcCCCck..kbk",
    "....kwwwwwk..kbk",
    "....kwssswk..kbk",
    "....kskskwk..kbk",
    "....kSsssk...kbk",
    "...kTTwwTTk.kbk.",
    "..kCCCCCCCCkkbk.",
    "..kCCTyyTCCkskk.",
    "...kCCCCCCk.kbk.",
    "...kCcCCcCk.kbk.",
    "..kCCCCCCCCk.k..",
    "..kcCCcCCcCk....",
    "..kkkkkkkkkk....",
]

HEROES["golem"] = [
    "................",
    ".....kkkkkk.....",
    "....kmmmmmmk....",
    "...kmmMmmmmmk...",
    "...kmmkcckcmk...",
    "...kMmmmmmmMk...",
    ".kkkkMmmmmMkkkk.",
    "kmmmkTTTTTTkmmmk",
    "kmMmkmtyytMkmMmk",
    "kmmMkMmmmmMkMmmk",
    "kmmmkkmMmmkkmmmk",
    ".kkk.kmmmMk.kkk.",
    ".....kmMmmk.....",
    "....kmmkkmmk....",
    "...kMmmk.kmmMk..",
    "...kkkk...kkkk..",
]

HEROES["bardo"] = [
    "................",
    "......kkkk..k...",
    ".....kqqqqk.kq..",
    "....kkkkkkkk.q..",
    ".....kssssk.....",
    ".....ksksSk.....",
    ".....kSsssk.....",
    "....kkTTTTkk....",
    "...kyTTyTTTsk...",
    "..kbbkTTTTkssk..",
    ".kbYbbkTTTk.....",
    ".kbbkbkTTTk.....",
    "..kbbk.kkkk.....",
    "...kk.kTkTk.....",
    ".....kBBkBBk....",
    ".....kkk.kkk....",
]

HERO_ORDER = ["caballero", "arquera", "piromante", "clerigo", "picaro",
              "berserker", "lancero", "criomante", "golem", "bardo"]

def bob(rows):
    """Segundo fotograma de reposo: la parte de arriba baja 1 píxel (respiración)."""
    top = rows[:12]
    legs = rows[12:]
    shifted = ["." * 16] + top[:11]
    # mantener la fila 11 original fusionada con lo bajado para no abrir hueco
    return shifted + legs

def silhouette(rows):
    return ["".join("x" if c != "." else "." for c in r) for r in rows]

# ---------------------------------------------------------------- terreno 16x16
TILES = {}
TILES["hierba0"] = [
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeeEeeeee",
    "eeeEeeeeeeeeeeee",
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeeeeeEee",
    "eEeeeeeEeeeeeeee",
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeEeeeeeee",
    "eeeeeEeeeeeeeeEe",
    "eeeeeeeeeeeeeeee",
    "eeEeeeeeeeeeeeee",
    "eeeeeeeeeeeEeeee",
    "eeeeeeeeeeeeeeee",
    "eeeeeeEeeeeeeeee",
    "eeeeeeeeeeeeeeee",
]
TILES["hierba1"] = [
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeeeeeeee",
    "eeeeEeeeeeeeEeee",
    "eeeEeEeeeeeEeEee",
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeeeeeeee",
    "eeeeeeeyeeeeeeee",
    "eeeeeeyYyeeeeeee",
    "eeeeeeeyeeeeeeee",
    "eeeeeeeeeeeeeeee",
    "eEeeeeeeeeeeeeee",
    "EeEeeeeeeeeeeEee",
    "eeeeeeeeeeeeEeEe",
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeEeeeeee",
    "eeeeeeeeeeeeeeee",
]
TILES["arbusto"] = [
    "eeeeeeeeeeeeeeee",
    "eeeeekkkkkkeeeee",
    "eeekkEEeEEEkkeee",
    "eekEEeeEEeeEEkee",
    "eekEeeEEEEeeEkee",
    "ekEEEEEeeEEEEEke",
    "ekEeEEeEEEeEeEke",
    "ekEEEeeEEeeEEEke",
    "ekEEEEEEEEEEEEke",
    "eekEEeEEEEeEEkee",
    "eekEEEEEEEEEEkee",
    "eeekkEEEEEEkkeee",
    "eeeEEkkkkkkEEeee",
    "eeeeEEEEEEEEeeee",
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeeeeeeee",
]
TILES["roca"] = [
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeeeeeeee",
    "eeeeekkkkkkeeeee",
    "eeeekmmmmmmkeeee",
    "eeekmmwmmmmMkeee",
    "eekmmwmmmmmMMkee",
    "eekmmmmmmmMMMkee",
    "ekmmmmmmmMMMMMke",
    "ekmmmmmmMMMMMMke",
    "ekMmmmmMMMMMMMke",
    "ekMMmmMMMMMMMMke",
    "eekMMMMMMMMMMkee",
    "eEEkkkkkkkkkkEEe",
    "eeEEEEEEEEEEEEee",
    "eeeeeeeeeeeeeeee",
    "eeeeeeeeeeeeeeee",
]
TILES["agua0"] = [
    "CCCCCCCCCCCCCCCC",
    "CCCCCCCCCCCCCCCC",
    "CCCccCCCCCCCCCCC",
    "CCcCCcCCCCCCCCCC",
    "CCCCCCCCCCCCcCCC",
    "CCCCCCCCCCCcCcCC",
    "CCCCCCCCCCCCCCCC",
    "CCCCCCCCCCCCCCCC",
    "CCCCCCccCCCCCCCC",
    "CCCCCcCCcCCCCCCC",
    "CCCCCCCCCCCCCCCC",
    "CCCCCCCCCCCCCCcC",
    "CcCCCCCCCCCCCcCc",
    "cCcCCCCCCCCCCCCC",
    "CCCCCCCCCCCCCCCC",
    "CCCCCCCCCCCCCCCC",
]
def shift_rows(rows, dx):
    return [r[-dx:] + r[:-dx] for r in rows]
TILES["agua1"] = shift_rows(TILES["agua0"], 3)
TILE_ORDER = ["hierba0", "hierba1", "arbusto", "roca", "agua0", "agua1"]
# después de estos 6, se añaden por código: 6 marco de movimiento, 7 marco de ataque,
# 8 marco de habilidad, 9 cursor, 10 seleccionado, 11 borde de agua (sombra)

def frame_tile(color, fill_alpha):
    t = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for y in range(16):
        for x in range(16):
            edge = x == 0 or y == 0 or x == 15 or y == 15
            if edge:
                t.putpixel((x, y), color + (230,))
            elif (x + y) % 2 == 0 and fill_alpha > 0:
                t.putpixel((x, y), color + (fill_alpha,))
    return t

def cursor_tile():
    t = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    w = (255, 255, 255, 255)
    k = BASE["k"] + (255,)
    for (cx, cy, sx, sy) in [(0, 0, 1, 1), (15, 0, -1, 1), (0, 15, 1, -1), (15, 15, -1, -1)]:
        for i in range(5):
            t.putpixel((cx + sx * i, cy), w)
            t.putpixel((cx, cy + sy * i), w)
        for i in range(1, 5):
            t.putpixel((cx + sx * i, cy + sy), k)
            t.putpixel((cx + sx, cy + sy * i), k)
    return t

def selected_tile():
    t = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    y = BASE["y"] + (255,)
    # elipse bajo los pies
    for x in range(3, 13):
        t.putpixel((x, 15), y)
    for x in range(2, 14):
        if x in (2, 13):
            t.putpixel((x, 14), y)
    for x in (3, 12):
        t.putpixel((x, 13), y)
    return t

def shadow_tile():
    t = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for x in range(3, 13):
        t.putpixel((x, 14), (0, 0, 0, 90))
        if 4 <= x <= 11:
            t.putpixel((x, 15), (0, 0, 0, 70))
            t.putpixel((x, 13), (0, 0, 0, 60))
    return t

# ---------------------------------------------------------------- efectos 16x16 (filas de 4 fotogramas)
FX = {}
FX["tajo"] = [[
    "................",
    "............xx..",
    "...........xx...",
    "..........xx....",
    ".........xx.....",
    "........xx......",
    ".......x........",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
], [
    "................",
    "............wx..",
    "...........wxx..",
    "..........wxx...",
    ".........wxx....",
    "........wxx.....",
    ".......wxx......",
    "......wxx.......",
    ".....wxx........",
    "....wxx.........",
    "...wxx..........",
    "...xx...........",
    "................",
    "................",
    "................",
    "................",
], [
    "................",
    "................",
    "................",
    "................",
    "................",
    "........w.......",
    ".......wx.......",
    "......wx........",
    ".....wx.........",
    "....wx..........",
    "...wx...........",
    "..wx............",
    "..x.............",
    "................",
    "................",
    "................",
], [
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "...g............",
    "..g.............",
    "................",
    "................",
    "................",
    "................",
]]
FX["golpe"] = [[
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    ".......xx.......",
    "......xxxx......",
    "......xxxx......",
    ".......xx.......",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
], [
    "................",
    "................",
    "................",
    ".......y........",
    "...y...y...y....",
    "....y..y..y.....",
    ".....yxxxy......",
    "...yyxxxxxyy....",
    "......xxxx......",
    ".....y.xx.y.....",
    "....y..y...y....",
    "...y...y........",
    "................",
    "................",
    "................",
    "................",
], [
    "................",
    "..y.....y.....y.",
    "...o....o....o..",
    "................",
    "................",
    ".o............o.",
    "................",
    "y..............y",
    "................",
    ".o............o.",
    "................",
    "................",
    "...o....o....o..",
    "..y.....y.....y.",
    "................",
    "................",
], [
    "................",
    "................",
    "o..............o",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "o..............o",
    "................",
    "................",
]]
FX["curar"] = [[
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "....e......e....",
    "...eee....eee...",
    "....e......e....",
    "................",
    "................",
    "................",
], [
    "................",
    "................",
    "................",
    "................",
    "........e.......",
    ".......exe......",
    "..e.....e.......",
    ".exe............",
    "..e.........e...",
    "...........exe..",
    "....e.......e...",
    "...exe..........",
    "....e...........",
    "................",
    "................",
    "................",
], [
    "........e.......",
    ".......exe......",
    "..e.....e.......",
    ".exe............",
    "..e.........e...",
    "...........exe..",
    "....e.......e...",
    "...exe..........",
    "....e...........",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
], [
    "..e.............",
    "............e...",
    "................",
    "....e...........",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
]]
FX["explosion"] = [[
    "................",
    "................",
    "................",
    "................",
    "................",
    "......oooo......",
    ".....oyyyyo.....",
    ".....oyxxyo.....",
    ".....oyxxyo.....",
    ".....oyyyyo.....",
    "......oooo......",
    "................",
    "................",
    "................",
    "................",
    "................",
], [
    "................",
    "................",
    "....r.rrrr.r....",
    "...rrooooorr....",
    "..rroyyyyyoorr..",
    "..royyxxxxyyor..",
    ".rroyxxxxxxyorr.",
    ".royyxxxxxxyyor.",
    ".royyxxxxxxyyor.",
    ".rroyxxxxxxyorr.",
    "..royyxxxxyyor..",
    "..rroyyyyyyorr..",
    "...rrooooooor...",
    "....r.rrrr.r....",
    "................",
    "................",
], [
    "....r......r....",
    "..r...rrrr...r..",
    "....rrooooor....",
    "..rroo.yy.oorr..",
    ".rro.y....y.orr.",
    ".ro.y......y.or.",
    "rro..........orr",
    "ro............or",
    "ro............or",
    "rro..........orr",
    ".ro.y......y.or.",
    ".rro.y....y.orr.",
    "..rroo.yy.oorr..",
    "....rrooooor....",
    "..r...rrrr...r..",
    "....r......r....",
], [
    "................",
    "...M........M...",
    "......MMMM......",
    "....MM....MM....",
    "...M........M...",
    "..M..........M..",
    "..M..........M..",
    ".M............M.",
    ".M............M.",
    "..M..........M..",
    "..M..........M..",
    "...M........M...",
    "....MM....MM....",
    "......MMMM......",
    "...M........M...",
    "................",
]]
FX["hielo"] = [[
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    ".......cc.......",
    "......cxxc......",
    "......cxxc......",
    ".......cc.......",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
], [
    "................",
    "................",
    "........c.......",
    "...c....c....c..",
    "....c...c...c...",
    ".....c..c..c....",
    "......cxxxc.....",
    "..cccccxxxccccc.",
    "......cxxxc.....",
    ".....c..c..c....",
    "....c...c...c...",
    "...c....c....c..",
    "........c.......",
    "................",
    "................",
    "................",
], [
    "................",
    "....kk....kk....",
    "...kcck..kcck...",
    "...kcwck.kcwck..",
    "..kccwckkccwck..",
    "..kcccwccwccck..",
    ".kccccccccccck..",
    ".kcCcccCcccCcck.",
    ".kcCCccCCccCCck.",
    ".kCCCcCCCcCCCCk.",
    ".kCCCCCCCCCCCCk.",
    "..kkkkkkkkkkkk..",
    "................",
    "................",
    "................",
    "................",
], [
    "................",
    "................",
    "................",
    "................",
    "...c........c...",
    "................",
    ".......c........",
    "..c.............",
    ".............c..",
    "................",
    ".....c....c.....",
    "................",
    "................",
    "................",
    "................",
    "................",
]]
FX["polvo"] = [[
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "...mm......mm...",
    "..mggm....mggm..",
    "...mm......mm...",
    "................",
], [
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "..m..........m..",
    ".mgm........mgm.",
    ".mggm......mggm.",
    "..mm........mm..",
    "................",
    "................",
], [
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    ".m............m.",
    "mgm..........mgm",
    ".m............m.",
    "................",
    "................",
    "................",
    "................",
    "................",
], [
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "m..............m",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
]]
FX["proyectiles"] = [[  # flecha
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    ".ww.........k...",
    "..bbbbbbbbbbgk..",
    ".ww.........k...",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
], [  # bola de fuego 1
    "................",
    "................",
    "................",
    "................",
    "................",
    "........rrr.....",
    ".....rroooor....",
    "..r.roooyyyor...",
    "...rooyyxxyor...",
    "..r.roooyyyor...",
    ".....rroooor....",
    "........rrr.....",
    "................",
    "................",
    "................",
    "................",
], [  # bola de fuego 2
    "................",
    "................",
    "................",
    "................",
    "................",
    "....r...rrr.....",
    "......rroooor...",
    "...rrroooyyyor..",
    ".....rooyyxxyor.",
    "...rrroooyyyor..",
    "......rroooor...",
    "....r...rrr.....",
    "................",
    "................",
    "................",
    "................",
], [  # esquirla de hielo
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "...........k....",
    "..c.c...kkkck...",
    ".c.ckkkkcccwck..",
    "..c.c...kkkck...",
    "...........k....",
    "................",
    "................",
    "................",
    "................",
    "................",
]]
FX["aura"] = [[  # escudo
    "................",
    "....kkkkkkkk....",
    "...kwwccccwwk...",
    "...kwccccccwk...",
    "...kccccccccck..",
    "...kccccccccck..",
    "...kcccccccck...",
    "....kccccccck...",
    "....kcccccck....",
    ".....kcccck.....",
    "......kcck......",
    ".......kk.......",
    "................",
    "................",
    "................",
    "................",
], [  # nota musical
    "................",
    "........kkkk....",
    "........kyyyk...",
    "........ky.yk...",
    "........ky..k...",
    "........ky......",
    "........ky......",
    ".....kkkky......",
    "....kyyyyy......",
    "....kyyyyk......",
    ".....kkkk.......",
    "................",
    "................",
    "................",
    "................",
    "................",
], [  # brasa
    "................",
    "................",
    "................",
    "................",
    ".......r........",
    "......ror.......",
    ".....royor......",
    ".....royyor.....",
    "....royxyor.....",
    "....roxxyor.....",
    ".....royor......",
    "......rr........",
    "................",
    "................",
    "................",
    "................",
], [  # calavera
    "................",
    "................",
    ".....kkkkkk.....",
    "....kwwwwwwk....",
    "...kwwwwwwwwk...",
    "...kwkkwwkkwk...",
    "...kwkkwwkkwk...",
    "...kwwwkkwwwk...",
    "....kwwwwwwk....",
    ".....kwkwkwk....",
    ".....kkkkkk.....",
    "................",
    "................",
    "................",
    "................",
    "................",
]]
FX_ORDER = ["tajo", "golpe", "curar", "explosion", "hielo", "polvo", "proyectiles", "aura"]

# ---------------------------------------------------------------- iconos 8x8
ICONS = {
    "espada": ["......kw", ".....kwk", "....kwk.", ".k.kwk..", "..kwk...", "..kk....", ".kYk....", "k.k....."],
    "escudo": ["kkkkkkk.", "kTTwTTk.", "kTwwwTk.", "kTTwTTk.", ".kTwTk..", ".kTTTk..", "..kTk...", "...k...."],
    "bota":   ["..kkk...", "..kbk...", "..kbk...", "..kbk...", "..kbbk..", "..kbbbkk", "..kbbbbk", "..kkkkkk"],
    "corazon": [".kk.kk..", "kqqkqqk.", "kqxqqqk.", "kqqqqqk.", ".kqqqk..", "..kqk...", "...k....", "........"],
    "arco":   ["..kk....", "..kbk..w", "...kbkw.", "...kbw..", "...kwbk.", "..wkbk..", ".w.kbk..", "..kk...."],
    "estrella": ["...k....", "...y....", "..kyk...", "kyyyyyk.", ".kyyyk..", ".kykyk..", "ky...yk.", "........"],
    "reloj":  ["kkkkkkk.", ".kwwwk..", "..kyk...", "...k....", "..kwk...", ".kyyyk..", "kkkkkkk.", "........"],
    "fuego":  ["...r....", "..ror...", "..rorr..", ".royor..", ".royyor.", ".royxor.", "..ryyr..", "...rr..."],
    "copo":   ["...c....", ".c.c.c..", "..ccc...", "cccxccc.", "..ccc...", ".c.c.c..", "...c....", "........"],
    "subir":  ["...k....", "..kyk...", ".kyyyk..", "kyyyyyk.", "..kyk...", "..kyk...", "..kyk...", "..kkk..."],
    "burbuja": [".kkkkk..", "kcwcccck", "kwccccck", "kcccccck", "kcccccck", "kcccccck", ".kkkkkk.", "........"],
    "calavera": [".kkkkk..", "kwwwwwk.", "kwkwkwk.", "kwkwkwk.", "kwwwwwk.", ".kwkwk..", ".kkkkk..", "........"],
    "corona": ["........", "y..y..y.", "yy.y.yy.", "yyyyyyy.", "yYyYyYy.", "yyyyyyy.", "YYYYYYY.", "........"],
    "prohibido": ["..rrr...", ".r...r..", "r...r.r.", "r..r..r.", "r.r...r.", ".r...r..", "..rrr...", "........"],
    "rayo":   ["....yk..", "...yk...", "..yk....", ".yyyyk..", "...yk...", "..yk....", ".yk.....", "........"],
    "diana":  ["..kkk...", ".krrrk..", "krwwwrk.", "krwrwrk.", "krwwwrk.", ".krrrk..", "..kkk...", "........"],
}
ICON_ORDER = ["espada", "escudo", "bota", "corazon", "arco", "estrella", "reloj", "fuego",
              "copo", "subir", "burbuja", "calavera", "corona", "prohibido", "rayo", "diana"]

# ---------------------------------------------------------------- UI (ui.png, 128x64)
# (0,0)   panel 9-slice 12x12, borde 4
# (16,0)  botón normal 12x12, borde 4
# (32,0)  botón encima 12x12
# (48,0)  botón pulsado/desactivado 12x12
# (64,0)  carta 12x12 (borde 4), para el draft
# (80,0)  carta resaltada
# (96,0)  píxel blanco 1x1 en (96,0)
# (0,16)  emblema 32x32 (espadas cruzadas)
# (32,16) marco de retrato 20x20 (borde 3)
PANEL = [
    ".kkkkkkkkkk.",
    "kGGGGGGGGGGk",
    "kGMMMMMMMMGk",
    "kGMPPPPPPMGk",
    "kGMPPPPPPMGk",
    "kGMPPPPPPMGk",
    "kGMPPPPPPMGk",
    "kGMPPPPPPMGk",
    "kGMPPPPPPMGk",
    "kGMMMMMMMMGk",
    "kGGGGGGGGGGk",
    ".kkkkkkkkkk.",
]
BUTTON = [
    ".kkkkkkkkkk.",
    "kyyyyyyyyyyk",
    "kyYYYYYYYYbk",
    "kyYYYYYYYYbk",
    "kyYYYYYYYYbk",
    "kyYYYYYYYYbk",
    "kyYYYYYYYYbk",
    "kyYYYYYYYYbk",
    "kyYYYYYYYYbk",
    "kybbbbbbbbbk",
    "kBBBBBBBBBBk",
    ".kkkkkkkkkk.",
]
BUTTON_HOVER = [r.replace("Y", "y").replace("y", "y") for r in BUTTON]
BUTTON_HOVER = [
    ".kkkkkkkkkk.",
    "kxxxxxxxxxxk",
    "kxyyyyyyyyYk",
    "kxyyyyyyyyYk",
    "kxyyyyyyyyYk",
    "kxyyyyyyyyYk",
    "kxyyyyyyyyYk",
    "kxyyyyyyyyYk",
    "kxyyyyyyyyYk",
    "kxYYYYYYYYYk",
    "kbbbbbbbbbbk",
    ".kkkkkkkkkk.",
]
BUTTON_OFF = [
    "............",
    ".kkkkkkkkkk.",
    "kGGGGGGGGGGk",
    "kGMMMMMMMMGk",
    "kGMMMMMMMMGk",
    "kGMMMMMMMMGk",
    "kGMMMMMMMMGk",
    "kGMMMMMMMMGk",
    "kGMMMMMMMMGk",
    "kGMMMMMMMMGk",
    "kGGGGGGGGGGk",
    ".kkkkkkkkkk.",
]
CARD = [
    ".kkkkkkkkkk.",
    "kmwwwwwwwwmk",
    "kwMMMMMMMMGk",
    "kwMkkkkkkMGk",
    "kwMkkkkkkMGk",
    "kwMkkkkkkMGk",
    "kwMkkkkkkMGk",
    "kwMkkkkkkMGk",
    "kwMkkkkkkMGk",
    "kwMMMMMMMMGk",
    "kmGGGGGGGGmk",
    ".kkkkkkkkkk.",
]
CARD_HI = [r.replace("w", "y").replace("m", "Y").replace("G", "Y").replace("M", "b") for r in CARD]
EMBLEM = [
    "kk............................kk",
    "kwk..........................kwk",
    "kgwk........................kwgk",
    ".kgwk......................kwgk.",
    "..kgwk....................kwgk..",
    "...kgwk..................kwgk...",
    "....kgwk................kwgk....",
    ".....kgwk..............kwgk.....",
    "......kgwk............kwgk......",
    ".......kgwk..........kwgk.......",
    "........kgwk........kwgk........",
    ".........kgwk......kwgk.........",
    "..........kgwk....kwgk..........",
    "...........kgwk..kwgk...........",
    "............kgwkkwgk............",
    ".............kgwwgk.............",
    ".............kgwwgk.............",
    "............kwgkkgwk............",
    "...........kwgk..kgwk...........",
    "......kk..kwgk....kgwk..kk......",
    "......kyk.kgk......kgk.kyk......",
    ".......kykk..........kkyk.......",
    "........kyyk........kyyk........",
    "........kYyyk......kyyYk........",
    ".......kbkYyyk....kyyYkbk.......",
    "......kbk.kkYk....kYkk.kbk......",
    ".....kbk....kk....kk....kbk.....",
    "....kbk..................kbk....",
    "...kYk....................kYk...",
    "...kyk....................kyk...",
    "....k......................k....",
    "................................",
]
PORTRAIT = [
    ".kkkkkkkkkkkkkkkkkk.",
    "kyyyyyyyyyyyyyyyyyyk",
    "kyYYYYYYYYYYYYYYYYbk",
    "kyYkkkkkkkkkkkkkkYbk",
] + ["kyYkkkkkkkkkkkkkkYbk"] * 12 + [
    "kyYkkkkkkkkkkkkkkYbk",
    "kyYYYYYYYYYYYYYYYYbk",
    "kybbbbbbbbbbbbbbbbbk",
    ".kkkkkkkkkkkkkkkkkk.",
]

# ---------------------------------------------------------------- fuente 5x8 (fila 0 = acentos)
GLYPHS = {
 "A": [".###.","#...#","#...#","#####","#...#","#...#","#...#"],
 "B": ["####.","#...#","#...#","####.","#...#","#...#","####."],
 "C": [".###.","#...#","#....","#....","#....","#...#",".###."],
 "D": ["####.","#...#","#...#","#...#","#...#","#...#","####."],
 "E": ["#####","#....","#....","####.","#....","#....","#####"],
 "F": ["#####","#....","#....","####.","#....","#....","#...."],
 "G": [".###.","#...#","#....","#.###","#...#","#...#",".###."],
 "H": ["#...#","#...#","#...#","#####","#...#","#...#","#...#"],
 "I": [".###.","..#..","..#..","..#..","..#..","..#..",".###."],
 "J": ["..###","...#.","...#.","...#.","#..#.","#..#.",".##.."],
 "K": ["#...#","#..#.","#.#..","##...","#.#..","#..#.","#...#"],
 "L": ["#....","#....","#....","#....","#....","#....","#####"],
 "M": ["#...#","##.##","#.#.#","#.#.#","#...#","#...#","#...#"],
 "N": ["#...#","#...#","##..#","#.#.#","#..##","#...#","#...#"],
 "O": [".###.","#...#","#...#","#...#","#...#","#...#",".###."],
 "P": ["####.","#...#","#...#","####.","#....","#....","#...."],
 "Q": [".###.","#...#","#...#","#...#","#.#.#","#..#.",".##.#"],
 "R": ["####.","#...#","#...#","####.","#.#..","#..#.","#...#"],
 "S": [".####","#....","#....",".###.","....#","....#","####."],
 "T": ["#####","..#..","..#..","..#..","..#..","..#..","..#.."],
 "U": ["#...#","#...#","#...#","#...#","#...#","#...#",".###."],
 "V": ["#...#","#...#","#...#","#...#","#...#",".#.#.","..#.."],
 "W": ["#...#","#...#","#...#","#.#.#","#.#.#","#.#.#",".#.#."],
 "X": ["#...#","#...#",".#.#.","..#..",".#.#.","#...#","#...#"],
 "Y": ["#...#","#...#",".#.#.","..#..","..#..","..#..","..#.."],
 "Z": ["#####","....#","...#.","..#..",".#...","#....","#####"],
 "0": [".###.","#...#","#..##","#.#.#","##..#","#...#",".###."],
 "1": ["..#..",".##..","..#..","..#..","..#..","..#..",".###."],
 "2": [".###.","#...#","....#","...#.","..#..",".#...","#####"],
 "3": ["####.","....#","....#",".###.","....#","....#","####."],
 "4": ["...#.","..##.",".#.#.","#..#.","#####","...#.","...#."],
 "5": ["#####","#....","####.","....#","....#","#...#",".###."],
 "6": [".###.","#....","#....","####.","#...#","#...#",".###."],
 "7": ["#####","....#","...#.","..#..","..#..","..#..","..#.."],
 "8": [".###.","#...#","#...#",".###.","#...#","#...#",".###."],
 "9": [".###.","#...#","#...#",".####","....#","....#",".###."],
 " ": [".....",".....",".....",".....",".....",".....","....."],
 ".": [".....",".....",".....",".....",".....",".....","#...."],
 ",": [".....",".....",".....",".....",".....","#....","#...."],
 ":": [".....","#....",".....",".....",".....","#....","....."],
 ";": [".....","#....",".....",".....",".....","#....","#...."],
 "!": ["#....","#....","#....","#....","#....",".....","#...."],
 "¡": ["#....",".....","#....","#....","#....","#....","#...."],
 "?": [".###.","#...#","....#","...#.","..#..",".....","..#.."],
 "¿": ["..#..",".....","..#..",".#...","#....","#...#",".###."],
 "-": [".....",".....",".....","###..",".....",".....","....."],
 "+": [".....","..#..","..#..","#####","..#..","..#..","....."],
 "/": ["....#","....#","...#.","..#..",".#...","#....","#...."],
 "(": [".#...","#....","#....","#....","#....","#....",".#..."],
 ")": ["#....",".#...",".#...",".#...",".#...",".#...","#...."],
 "%": ["##..#","##..#","...#.","..#..",".#...","#..##","#..##"],
 "'": ["#....","#....",".....",".....",".....",".....","....."],
 '"': ["#.#..","#.#..",".....",".....",".....",".....","....."],
 ">": ["#....",".#...","..#..","...#.","..#..",".#...","#...."],
 "<": ["...#.","..#..",".#...","#....",".#...","..#..","...#."],
 "=": [".....",".....","####.",".....","####.",".....","....."],
 "#": [".#.#.",".#.#.","#####",".#.#.","#####",".#.#.",".#.#."],
 "*": [".....","#.#.#",".###.","#####",".###.","#.#.#","....."],
 "_": [".....",".....",".....",".....",".....",".....","#####"],
 "x": [".....",".....","#...#",".#.#.","..#..",".#.#.","#...#"],
}
ACCENTS = {"Á": ("A", "...#."), "É": ("E", "...#."), "Í": ("I", "...#."),
           "Ó": ("O", "...#."), "Ú": ("U", "...#."), "Ñ": ("N", ".###."), "Ü": ("U", ".#.#.")}
CELL_W, CELL_H = 8, 10
FONT_COLS = 16

def glyph_rows(ch):
    if ch in ACCENTS:
        base, acc = ACCENTS[ch]
        return [acc] + GLYPHS[base]
    return ["....."] + GLYPHS[ch]

def glyph_advance(ch, rows):
    if ch == " ":
        return 4
    if ch.isalnum() or ch in ACCENTS or ch in "?¿%#*_x+<>":
        if ch not in "1" and ch.isalnum() or ch in ACCENTS or ch in "?¿%#*_x+":
            return 6
    cols = [x for x in range(5) if any(r[x] == "#" for r in rows)]
    return (max(cols) + 2) if cols else 4

def build_font():
    chars = list(GLYPHS.keys()) + list(ACCENTS.keys())
    rows_needed = (len(chars) + FONT_COLS - 1) // FONT_COLS
    img = Image.new("RGBA", (FONT_COLS * CELL_W, rows_needed * CELL_H), (0, 0, 0, 0))
    advances = []
    for i, ch in enumerate(chars):
        rows = glyph_rows(ch)
        assert len(rows) == 8 and all(len(r) == 5 for r in rows), ch
        cx, cy = (i % FONT_COLS) * CELL_W, (i // FONT_COLS) * CELL_H
        for y, r in enumerate(rows):
            for x, c in enumerate(r):
                if c == "#":
                    img.putpixel((cx + x, cy + y), (255, 255, 255, 255))
        adv = glyph_advance(ch, rows[1:])
        if ch == "1":
            adv = 6
        advances.append(adv)
    return img, chars, advances

def write_font_cs(chars, advances):
    os.makedirs(GEN, exist_ok=True)
    esc = "".join("\\\"" if c == '"' else ("\\\\" if c == "\\" else c) for c in chars)
    with open(os.path.join(GEN, "FontData.cs"), "w", encoding="utf-8") as f:
        f.write("// Generado por Tools/PixelArt/generar_pixelart.py. No editar a mano.\n")
        f.write("namespace DraftShowdown.Game\n{\n")
        f.write("    public static class FontData\n    {\n")
        f.write(f"        public const int CellW = {CELL_W};\n        public const int CellH = {CELL_H};\n")
        f.write(f"        public const int Cols = {FONT_COLS};\n        public const int GlyphH = 8;\n")
        f.write(f"        public const string Chars = \"{esc}\";\n")
        f.write("        public static readonly int[] Advance = { " + ", ".join(str(a) for a in advances) + " };\n")
        f.write("    }\n}\n")

# ---------------------------------------------------------------- montaje
def main():
    os.makedirs(RES, exist_ok=True)

    # héroes: columnas 0 azul reposo, 1 azul respira, 2 rojo reposo, 3 rojo respira, 4 silueta blanca
    heroes = Image.new("RGBA", (16 * 5, 16 * len(HERO_ORDER)), (0, 0, 0, 0))
    for row, name in enumerate(HERO_ORDER):
        rows = HEROES[name]
        check(name, rows, 16, 16)
        frames = [(rows, "blue"), (bob(rows), "blue"), (rows, "red"), (bob(rows), "red")]
        for col, (fr, team) in enumerate(frames):
            draw(heroes, fr, col * 16, row * 16, pal(team), name=name)
        draw(heroes, silhouette(rows), 4 * 16, row * 16, BASE, name=name + " silueta")
    heroes.save(os.path.join(RES, "heroes.png"))

    tiles = Image.new("RGBA", (16 * 12, 16), (0, 0, 0, 0))
    for i, name in enumerate(TILE_ORDER):
        draw(tiles, TILES[name], i * 16, 0, pal(), name=name)
    tiles.paste(frame_tile((90, 170, 255), 70), (6 * 16, 0))
    tiles.paste(frame_tile((255, 80, 80), 70), (7 * 16, 0))
    tiles.paste(frame_tile((255, 214, 80), 90), (8 * 16, 0))
    tiles.paste(cursor_tile(), (9 * 16, 0))
    tiles.paste(selected_tile(), (10 * 16, 0))
    tiles.paste(shadow_tile(), (11 * 16, 0))
    tiles.save(os.path.join(RES, "tiles.png"))

    fx = Image.new("RGBA", (16 * 4, 16 * len(FX_ORDER)), (0, 0, 0, 0))
    for row, name in enumerate(FX_ORDER):
        for col, fr in enumerate(FX[name]):
            draw(fx, fr, col * 16, row * 16, pal(), name=f"{name}[{col}]")
    fx.save(os.path.join(RES, "fx.png"))

    icons = Image.new("RGBA", (8 * len(ICON_ORDER), 8), (0, 0, 0, 0))
    for i, name in enumerate(ICON_ORDER):
        draw(icons, ICONS[name], i * 8, 0, pal(), 8, 8, name)
    icons.save(os.path.join(RES, "icons.png"))

    ui = Image.new("RGBA", (128, 64), (0, 0, 0, 0))
    for i, rows in enumerate([PANEL, BUTTON, BUTTON_HOVER, BUTTON_OFF, CARD, CARD_HI]):
        draw(ui, rows, i * 16, 0, pal(), 12, 12, f"ui{i}")
    ui.putpixel((96, 0), (255, 255, 255, 255))
    draw(ui, EMBLEM, 0, 16, pal(), 32, 32, "emblema")
    draw(ui, PORTRAIT, 32, 16, pal(), 20, 20, "retrato")
    ui.save(os.path.join(RES, "ui.png"))

    font, chars, adv = build_font()
    font.save(os.path.join(RES, "font.png"))
    write_font_cs(chars, adv)

    # hoja de contacto para revisar a ojo
    sheets = [heroes, tiles, fx, icons, ui, font]
    W = max(s.width for s in sheets) + 8
    H = sum(s.height + 8 for s in sheets)
    prev = Image.new("RGBA", (W, H), (40, 44, 60, 255))
    y = 4
    for s in sheets:
        prev.alpha_composite(s, (4, y))
        y += s.height + 8
    prev = prev.resize((W * 4, H * 4), Image.NEAREST)
    prev.save(os.path.join(os.path.dirname(__file__), "preview.png"))
    print("Pixel art generado en", RES)
    import generar_efectos
    generar_efectos.main()

if __name__ == "__main__":
    main()
