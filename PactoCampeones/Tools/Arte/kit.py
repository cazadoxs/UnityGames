"""Herramientas de dibujo para el arte de Pacto de Campeones.

Todo se dibuja a 4 veces el tamaño final (supersampling) y se reduce con Lanczos, así los bordes
salen suaves. Cada pieza se pinta como una máscara y se rellena con un degradado (luz arriba a la
izquierda, sombra abajo), con un borde interior más oscuro; al final la figura entera lleva un
contorno grueso.
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

SS = 4
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Pacto", "Resources", "Pacto"))
OUTLINE = (28, 20, 44)


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(len(a)))


def light(c, t):
    return mix(c, (255, 255, 255, c[3] if len(c) > 3 else 255), t)


def dark(c, t):
    return mix(c, (14, 10, 30, c[3] if len(c) > 3 else 255), t)


def catmull(points, closed=True, steps=10):
    """Curva suave que pasa por los puntos (Catmull-Rom)."""
    pts = list(points)
    n = len(pts)
    out = []
    rng = range(n) if closed else range(n - 1)
    for i in rng:
        p0 = pts[(i - 1) % n] if closed or i > 0 else pts[0]
        p1 = pts[i]
        p2 = pts[(i + 1) % n]
        p3 = pts[(i + 2) % n] if closed or i + 2 < n else pts[-1]
        for s in range(steps):
            t = s / steps
            t2, t3 = t * t, t * t * t
            x = 0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3)
            y = 0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)
            out.append((x, y))
    if not closed:
        out.append(pts[-1])
    return out


class Canvas:
    """Lienzo en coordenadas finales (se multiplican por SS internamente)."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))

    # ---------------------------------------------------------------- máscaras
    def mask(self):
        return Image.new("L", (self.w * SS, self.h * SS), 0)

    def _s(self, pts):
        return [(x * SS, y * SS) for x, y in pts]

    def m_poly(self, pts, smooth=True):
        m = self.mask()
        p = catmull(pts) if smooth else pts
        ImageDraw.Draw(m).polygon(self._s(p), fill=255)
        return m

    def m_ellipse(self, cx, cy, rx, ry, rot=0):
        if rot == 0:
            m = self.mask()
            ImageDraw.Draw(m).ellipse([(cx - rx) * SS, (cy - ry) * SS, (cx + rx) * SS, (cy + ry) * SS], fill=255)
            return m
        pts = []
        for i in range(48):
            a = i / 48 * math.tau
            x, y = math.cos(a) * rx, math.sin(a) * ry
            r = math.radians(rot)
            pts.append((cx + x * math.cos(r) - y * math.sin(r), cy + x * math.sin(r) + y * math.cos(r)))
        return self.m_poly(pts, smooth=False)

    def m_rrect(self, x0, y0, x1, y1, r):
        m = self.mask()
        ImageDraw.Draw(m).rounded_rectangle([x0 * SS, y0 * SS, x1 * SS, y1 * SS], radius=r * SS, fill=255)
        return m

    def m_line(self, pts, width, smooth=False):
        m = self.mask()
        p = catmull(pts, closed=False) if smooth else pts
        d = ImageDraw.Draw(m)
        d.line(self._s(p), fill=255, width=int(width * SS), joint="curve")
        r = width * SS / 2
        for x, y in (self._s([p[0], p[-1]])):
            d.ellipse([x - r, y - r, x + r, y + r], fill=255)
        return m

    # ---------------------------------------------------------------- pintura
    def fill(self, m, color, shade=0.28, rim=1.6, hi=0.18, grad_dir=(0.35, 1.0), rim_color=None):
        """Rellena la máscara con un degradado, borde interior y brillo."""
        bbox = m.getbbox()
        if not bbox:
            return
        x0, y0, x1, y1 = bbox
        W, H = self.w * SS, self.h * SS
        top = np.array(light(color, hi), dtype=np.float32)
        bot = np.array(dark(color, shade), dtype=np.float32)
        ys = np.arange(H, dtype=np.float32)[:, None]
        xs = np.arange(W, dtype=np.float32)[None, :]
        gx, gy = grad_dir
        span = max(1.0, (x1 - x0) * gx + (y1 - y0) * gy)
        t = ((xs - x0) * gx + (ys - y0) * gy) / span
        t = np.clip(t, 0, 1)[..., None]
        rgb = top * (1 - t) + bot * t
        arr = np.zeros((H, W, 4), dtype=np.float32)
        arr[..., :3] = rgb[..., :3] if rgb.shape[-1] >= 3 else rgb
        a = np.asarray(m, dtype=np.float32) / 255.0 * (color[3] / 255.0)
        arr[..., 3] = a * 255
        layer = Image.fromarray(arr.astype(np.uint8), "RGBA")
        self.img.alpha_composite(layer)
        if rim > 0:
            k = int(rim * SS) * 2 + 1
            inner = m.filter(ImageFilter.MinFilter(k))
            ring = ImageChops.subtract(m, inner)
            rc = rim_color or dark(color, 0.45)
            self.paint(ring, rc)

    def paint(self, m, color):
        """Pinta la máscara de un color liso."""
        layer = Image.new("RGBA", self.img.size, color[:3] + (0,))
        a = m if len(color) < 4 or color[3] == 255 else m.point(lambda v: v * color[3] // 255)
        layer.putalpha(a)
        self.img.alpha_composite(layer)

    def shine(self, cx, cy, rx, ry, alpha=110, rot=-20):
        """Brillo blanco suave (reflejo)."""
        m = self.m_ellipse(cx, cy, rx, ry, rot).filter(ImageFilter.GaussianBlur(SS * 1.2))
        self.paint(m, (255, 255, 255, alpha))

    def glow(self, cx, cy, r, color, alpha=160):
        """Halo suave que se apaga del todo antes de 1,3 veces el radio (sin recuadros)."""
        W, H = self.w * SS, self.h * SS
        ys = np.arange(H, dtype=np.float32)[:, None]
        xs = np.arange(W, dtype=np.float32)[None, :]
        d = np.sqrt((xs - cx * SS) ** 2 + (ys - cy * SS) ** 2) / (r * SS * 1.3)
        a = np.clip(1 - d, 0, 1) ** 2 * alpha
        self.paint(Image.fromarray(a.astype(np.uint8), "L"), color[:3] + (255,))

    def clip_to(self, m):
        """Recorta lo pintado a una máscara."""
        a = self.img.getchannel("A")
        self.img.putalpha(ImageChops.multiply(a, m))

    # ---------------------------------------------------------------- final
    def outline(self, width=3.0, color=OUTLINE):
        a = self.img.getchannel("A").point(lambda v: 255 if v > 150 else 0)
        k = int(width * SS) * 2 + 1
        grown = a.filter(ImageFilter.MaxFilter(k)).filter(ImageFilter.GaussianBlur(SS * 0.5))
        base = Image.new("RGBA", self.img.size, color + (0,))
        base.putalpha(grown)
        base.alpha_composite(self.img)
        self.img = base

    def result(self):
        return self.img.resize((self.w, self.h), Image.LANCZOS)


def white_version(img):
    """La misma silueta en blanco (para el destello al recibir un golpe)."""
    w = Image.new("RGBA", img.size, (255, 255, 255, 0))
    w.putalpha(img.getchannel("A"))
    return w


def save(img, name, quality=None):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name)
    if name.endswith(".jpg"):
        img.convert("RGB").save(path, quality=quality or 90, optimize=True)
    else:
        img.save(path, optimize=True)
    return path


def radial(w, h, cx, cy, r, inner, outer, power=1.0):
    ys = np.arange(h, dtype=np.float32)[:, None]
    xs = np.arange(w, dtype=np.float32)[None, :]
    d = np.sqrt((xs - cx) ** 2 + (ys - cy) ** 2) / r
    t = np.clip(d, 0, 1) ** power
    a = np.array(inner, dtype=np.float32)
    b = np.array(outer, dtype=np.float32)
    arr = a * (1 - t[..., None]) + b * t[..., None]
    return Image.fromarray(arr.astype(np.uint8), "RGBA" if len(inner) == 4 else "RGB")


def vgrad(w, h, stops):
    """Degradado vertical con paradas [(t, color), ...]."""
    ys = np.linspace(0, 1, h, dtype=np.float32)
    arr = np.zeros((h, w, len(stops[0][1])), dtype=np.float32)
    for i in range(len(stops) - 1):
        t0, c0 = stops[i]
        t1, c1 = stops[i + 1]
        sel = (ys >= t0) & (ys <= t1)
        k = ((ys[sel] - t0) / max(1e-6, t1 - t0))[:, None]
        row = np.array(c0, dtype=np.float32) * (1 - k) + np.array(c1, dtype=np.float32) * k
        arr[sel, :, :] = row[:, None, :]
    return Image.fromarray(arr.astype(np.uint8), "RGBA" if len(stops[0][1]) == 4 else "RGB")
