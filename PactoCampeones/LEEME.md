# Pacto de Campeones

Juego de cartas con combates automáticos para PC, hecho en **Unity 6** (6000.1.4f1) con **pixel art** y en **vertical**. Es un juego original del género *draft auto-battler*: eliges cartas, montas un mazo de cuatro y las ves luchar solas en un campo vertical, con tu ejército abajo y el rival arriba.

## Cómo se juega

- **Draft:** cada ronda eliges 3 veces una carta entre 3. Tu mazo tiene 4 huecos.
  - Si coges una carta que ya tienes, sube de estrella (hasta 3) y se hace mucho más fuerte.
  - Con el mazo lleno, al coger otra distinta eliges cuál sustituir (clic derecho o Esc para cancelar).
- **Tipos de carta:**
  - Unidades: un campeón.
  - Grupos: varias unidades con una sola carta (Banda de trasgos x3, Lanceros del norte x2, Enjambre de murciélagos x4, Ballesteros de brasa x2).
  - Hechizos: actúan solos durante el combate (meteoros, ventisca, bendición, maldición).
  - Armas: se lanzan desde tu base.
    - Barril explosivo: cae sobre el grupo enemigo más denso.
    - Bomba de escarcha: daña y congela.
    - Tronco rodante: arrolla todo un carril, empuja y aturde.
  - En el menú, **Cartas** enseña la colección completa (23 cartas) con sus cifras y el campeón animado.
- **Combate:** los campeones luchan solos.
  - Tanques, luchadores y asesinos van delante; magos, tiradores y apoyos, detrás.
  - Cada ataque llena el maná; al llenarse, lanzan su habilidad.
  - Los hechizos actúan por su cuenta.
  - A los 28 s llega la **furia**: el daño sube cada segundo para que no haya combates eternos.
- **Vidas:** cada jugador empieza con 5.
  - Quien pierde un combate pierde 1 vida, o 2 si el rival acaba con 3 o más unidades vivas.
  - En un empate, los dos pierden 1.
- **Remontada:** si pierdes una ronda, en la siguiente tienes una opción más por elección (la extra, al menos rara) y un cambio de cartas.
- **Sinergias:** 2 cartas de la misma facción activan un bonus y 4, el bonus mayor.
  - Llama: ataque.
  - Escarcha: ralentizar.
  - Raíz: vida.
  - Sombra: robo de vida.
- **Ligas:** ganar da trofeos y perder los quita. Las ligas son Bronce, Plata, Oro, Diamante y Maestro, y el rival es más listo en las ligas altas.

**Controles:** ratón. Enter acepta, Esc vuelve, Espacio cambia la velocidad del combate (x1/x2) y F2 silencia el sonido.

## Abrir el proyecto

1. Abre la carpeta `PactoCampeones` con Unity 6000.1.4f1 o superior.
2. La primera vez se crea sola la escena `Assets/Pacto/Main.unity`. Pulsa **Play**.
3. Para compilar, usa el menú **Pacto de Campeones → Compilar para Windows**, que genera `Builds/Windows/PactoDeCampeones.exe`.

Todo se monta por código al arrancar, así que también funciona con Play en cualquier escena vacía.

Prueba automática: `PactoDeCampeones.exe -autotest -autotestOut capturas`. Juega una partida entera solo, guarda capturas y se cierra.

## Estructura

| Carpeta | Contenido |
|---|---|
| `Assets/Pacto/Scripts/Core` | Reglas puras en C#, sin Unity: cartas, draft, combate determinista a 30 pasos por segundo, IA del draft |
| `Assets/Pacto/Scripts/Game` | Pantallas, cartas, efectos, partículas, texto, sonido sintetizado y música |
| `Assets/Pacto/Scripts/Editor` | Importador de texturas, creación de la escena y compilación |
| `Assets/Pacto/Resources/Pacto` | Pixel art generado: campeones (azul y rojo), cartas, iconos, efectos, fondos y fuente |
| `Tools/PixelArt` | Scripts de Python (solo Pillow) que dibujan todo el pixel art a partir de mapas de caracteres |
| `Tools/CoreTests` | Pruebas del núcleo sin Unity, con 300 partidas IA contra IA para el equilibrio |

## Regenerar el arte

```bash
pip install pillow
python3 Tools/PixelArt/generar_pixelart.py
```

Cada sprite es un mapa de letras (una letra por color de la paleta), con contorno de 1 píxel añadido por código. Los campeones miden 24×24.

`Tools/PixelArt/animacion.py` saca de cada mapa una tira de 8 fotogramas: reposo, andar y atacar. Tus tropas salen de espaldas y en azul, porque suben hacia el rival. Las del rival salen de frente y en rojo. `Tools/PixelArt/preview.png` muestra una hoja con todo.

El juego se dibuja en una pantalla virtual de 270×480 píxeles que se escala a la ventana sin suavizado.

## Pruebas del núcleo

```bash
dotnet run --project Tools/CoreTests
```

## Créditos

- Código, arte, sonido y música: generados para este proyecto.
- Fuente: pixel art de 5×7 dibujada a mano para el proyecto (`Tools/PixelArt/fuente.py`).
