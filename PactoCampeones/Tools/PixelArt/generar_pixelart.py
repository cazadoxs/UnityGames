#!/usr/bin/env python3
"""Genera todo el pixel art de Pacto de Campeones en Assets/Pacto/Resources/Pacto.

Uso (desde PactoCampeones):  python3 Tools/PixelArt/generar_pixelart.py
Necesita Pillow. Escribe también Generated/FontData.cs y Tools/PixelArt/preview.png.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from px import *
import unidades, interfaz, fondos, fuente


def build_units():
    sheet = []
    for name, rows in unidades.UNITS.items():
        for team in ("azul", "rojo"):
            img = place(outline(from_map(rows, team)), (24, 24))
            save(img, "u_%s_%s" % (name, team))
            if team == "azul":
                save(white(img), "u_%s_b" % name)
                sheet.append(img)
            else:
                sheet.append(img)
    for name, rows in unidades.SPELLS.items():
        img = place(outline(from_map(rows)), (24, 24), bottom=False)
        save(img, "h_" + name)
        sheet.append(img)
    return sheet


def preview(sprites):
    cols = 10
    rows = (len(sprites) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * 28, rows * 28), (60, 50, 80, 255))
    for i, s in enumerate(sprites):
        sheet.alpha_composite(s, ((i % cols) * 28 + 2, (i // cols) * 28 + 2))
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
    bgs = [Image.open(os.path.join(OUT, n + ".png")).convert("RGBA") for n in ("bg_menu", "bg_taberna", "bg_arena")]
    full = Image.new("RGBA", (max(w, 3 * 272), sheet.height + strip.height + 482), (60, 50, 80, 255))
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
    fondos.arena()
    fondos.menu()
    fondos.taberna()
    fuente.build()
    preview(sprites)
    print("Pixel art generado en", OUT)


if __name__ == "__main__":
    main()
