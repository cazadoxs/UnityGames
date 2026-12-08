"""Genera todo el arte de Pacto de Campeones en Assets/Pacto/Resources/Pacto.

    python3 Tools/Arte/generar_arte.py

Necesita Pillow y NumPy. Tarda un par de minutos.
"""
import os
import sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import personajes, interfaz, fondos, fuente
from kit import save, white_version, OUT

UNITS = ["GuardianRoca", "Druida", "LoboAlba", "CaballeroBrasa", "Piromante", "Diablillo", "ArqueraGlacial",
         "GolemHielo", "BrujaEscarcha", "Asesina", "Nigromante", "Espectro"]


def main():
    imgs = []
    for name, fn in zip(UNITS + ["Esqueleto"], personajes.ALL + [personajes.esqueleto]):
        im = fn()
        save(im, f"u_{name}.png")
        save(white_version(im), f"u_{name}_b.png")
        imgs.append(im)
        print("  campeón", name)
    files = interfaz.generate()
    print("  interfaz", len(files))
    fondos.generate()
    print("  fondos")
    fuente.generate()
    print("  fuente")
    # vista previa
    prev = Image.open(os.path.join(OUT, "bg_draft.jpg")).convert("RGBA").resize((1792, 1008))
    for i, im in enumerate(imgs):
        prev.alpha_composite(im, (20 + (i % 7) * 250, 20 + (i // 7) * 250))
    x = 20
    for n in ("c_llama.png", "c_escarcha.png", "c_raiz.png", "c_sombra.png", "c_dorso.png"):
        card = files[n].copy() if n in files else Image.open(os.path.join(OUT, n))
        if n != "c_dorso.png":
            card.alpha_composite(files["c_borde_epica.png"] if n == "c_sombra.png" else files["c_borde_rara.png"] if n == "c_escarcha.png" else files["c_borde_comun.png"])
        prev.alpha_composite(card.resize((210, 294)), (x, 540))
        x += 230
    prev.convert("RGB").save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "preview.jpg"), quality=85)
    print("Listo:", OUT)


if __name__ == "__main__":
    main()
