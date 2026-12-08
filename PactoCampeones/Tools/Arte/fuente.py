"""Atlas de la fuente (Inter Display ExtraBold, licencia SIL OFL) con relleno y contorno por separado."""
import os
from PIL import Image, ImageDraw, ImageFont
from kit import OUT, save

FONT = "/usr/share/fonts/opentype/inter/InterDisplay-ExtraBold.otf"
SIZE = 64
STROKE = 7
CHARS = "".join(chr(c) for c in range(32, 127)) + "áéíóúÁÉÍÓÚñÑüÜ¿¡ºª·×…–—«»"
HERE = os.path.dirname(os.path.abspath(__file__))
CS = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Pacto", "Scripts", "Game", "Generated", "FontData.cs"))


def generate():
    font = ImageFont.truetype(FONT, SIZE)
    ascent, descent = font.getmetrics()
    W = 1024
    fill = Image.new("RGBA", (W, 1024), (255, 255, 255, 0))
    stroke = Image.new("RGBA", (W, 1024), (255, 255, 255, 0))
    x, y, rowh = 2, 2, 0
    entries = []
    for ch in CHARS:
        adv = font.getlength(ch)
        bb = font.getbbox(ch, anchor="ls", stroke_width=STROKE)
        if ch == " ":
            entries.append((0, 0, 0, 0, 0, 0, adv))
            continue
        w, h = bb[2] - bb[0] + 2, bb[3] - bb[1] + 2
        if x + w > W:
            x = 2
            y += rowh + 2
            rowh = 0
        ox, oy = x - bb[0] + 1, y - bb[1] + 1
        ImageDraw.Draw(stroke).text((ox, oy), ch, font=font, anchor="ls", fill=(255, 255, 255, 255), stroke_width=STROKE, stroke_fill=(255, 255, 255, 255))
        ImageDraw.Draw(fill).text((ox, oy), ch, font=font, anchor="ls", fill=(255, 255, 255, 255))
        entries.append((x, y, w, h, bb[0] - 1, bb[1] - 1, adv))
        x += w + 2
        rowh = max(rowh, h)
    height = y + rowh + 2
    hpow = 1
    while hpow < height:
        hpow *= 2
    save(fill.crop((0, 0, W, hpow)), "fuente.png")
    save(stroke.crop((0, 0, W, hpow)), "fuente_borde.png")
    esc = CHARS.replace("\\", "\\\\").replace("\"", "\\\"")
    lines = [
        "// Generado por Tools/Arte/fuente.py. No editar a mano.",
        "namespace Pacto.Game",
        "{",
        "    public static class FontData",
        "    {",
        f"        public const int Size = {SIZE}, Ascent = {ascent}, Descent = {descent}, AtlasW = {W}, AtlasH = {hpow};",
        f"        public const string Chars = \"{esc}\";",
        "        // x, y (arriba a la izquierda en el atlas), ancho, alto, desplazamiento x, desplazamiento y (desde la línea base), avance",
        "        public static readonly float[] Glyphs =",
        "        {",
    ]
    for e in entries:
        lines.append("            " + ", ".join(f"{v:.1f}f" for v in e) + ",")
    lines += ["        };", "    }", "}", ""]
    os.makedirs(os.path.dirname(CS), exist_ok=True)
    with open(CS, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
