#!/usr/bin/env python3
"""Genera todo el pixel art de Pacto de Campeones en Assets/Pacto/Resources/Pacto.

Uso (desde PactoCampeones):  python3 Tools/PixelArt/generar_pixelart.py
Necesita Pillow. Escribe también Generated/FontData.cs y Tools/PixelArt/preview.png.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from px import *
import unidades, interfaz, fondos, fuente, animacion, efectos


def strip(rows, team):
    """Tira de 8 fotogramas animados (24x24 cada uno) a partir del mapa del campeón."""
    raw = place(from_map(rows, team), (22, 22))
    out = Image.new("RGBA", (24 * animacion.FRAMES, 24), (0, 0, 0, 0))
    for k, f in enumerate(animacion.frames(raw)):
        out.alpha_composite(outline(f), (k * 24, 0))
    return out


def build_units():
    sheet = []
    for name, rows in unidades.UNITS.items():
        card = place(outline(from_map(rows, "azul")), (24, 24))
        save(card, "u_%s_carta" % name)
        # tus tropas, de espaldas y en azul; las del rival, de frente y en rojo
        for team, view in (("azul", animacion.back_map(name, rows)), ("rojo", rows)):
            st = strip(view, team)
            save(st, "u_%s_%s" % (name, team))
            save(white(st), "u_%s_%s_b" % (name, team))
            sheet.append(st)
    for name, rows in unidades.SPELLS.items():
        img = place(outline(from_map(rows)), (24, 24), bottom=False)
        save(img, "h_" + name)
        sheet.append(img)
    return sheet


def preview(sprites):
    cols = 10
    sheet = Image.new("RGBA", (cols * 28 * 2, 28 * ((len(sprites) + 1) // 2)), (60, 50, 80, 255))
    x = y = 0
    for s in sprites:
        if x + s.width + 2 > sheet.width:
            x, y = 0, y + 28
        sheet.alpha_composite(s, (x + 2, y + 2))
        x += s.width + 6
    sheet = sheet.crop((0, 0, sheet.width, y + 28))
    names = sorted(f for f in os.listdir(OUT) if f.endswith(".png") and not f.startswith(("u_", "h_", "bg_", "fuente")))
    extra = [Image.open(os.path.join(OUT, n)).convert("RGBA") for n in names]
    w = cols * 28
    x = y = 0
    line_h = 0
    strip = Image.new("RGBA", (w, 400), (60, 50, 80, 255))
    for e in extra:
        if x + e.width + 2 > w:
            x, y, line_h = 0, y + line_h + 2, 0
        strip.alpha_composite(e, (x, y))
        x += e.width + 2
        line_h = max(line_h, e.height)
    strip = strip.crop((0, 0, w, y + line_h + 2))
    bgs = [Image.open(os.path.join(OUT, n + ".png")).convert("RGBA") for n in ("bg_menu", "bg_taberna", "bg_arena_Pradera", "bg_arena_Tundra", "bg_arena_Desierto", "bg_arena_Volcan", "bg_arena_Ciudadela")]
    full = Image.new("RGBA", (max(w, sheet.width, 7 * 272), sheet.height + strip.height + 482), (60, 50, 80, 255))
    full.alpha_composite(sheet, (0, 0))
    full.alpha_composite(strip, (0, sheet.height))
    for i, b in enumerate(bgs):
        full.alpha_composite(b, (i * 272, sheet.height + strip.height + 2))
    full = full.resize((full.width * 2, full.height * 2), Image.NEAREST)
    full.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "preview.png"))


def main():
    os.makedirs(OUT, exist_ok=True)
    for f in os.listdir(OUT):
        if f.endswith(".png"):
            os.remove(os.path.join(OUT, f))
    sprites = build_units()
    interfaz.icons()
    interfaz.panels()
    interfaz.card_parts()
    interfaz.fx()
    fondos.arenas()
    efectos.build()
    fondos.menu()
    fondos.taberna()
    fuente.build()
    preview(sprites)
    print("Pixel art generado en", OUT)


if __name__ == "__main__":
    main()
