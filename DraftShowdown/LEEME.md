# Draft Showdown

Juego táctico por turnos en pixel art para **Unity 6** (6000.1.4f1, pipeline integrado, sin paquetes extra).
Primero se hace un **draft** contra la IA (bloqueos y elecciones por turnos) y después los dos equipos
de tres héroes se enfrentan en un **tablero de 10×7**. Partida única o al mejor de 3.

Todo está hecho desde cero: el pixel art sale de un script de Python, la fuente es propia,
los sonidos y la música se sintetizan al arrancar y la escena se construye por código.

## Cómo abrirlo

1. En Unity Hub: **Add → Add project from disk** y elige esta carpeta (`DraftShowdown`).
   La primera vez Unity genera `ProjectSettings` y `Library`; tarda un poco.
2. Al terminar de importar se crea sola la escena `Assets/DraftShowdown/Main.unity`
   (si no, menú **Draft Showdown → Crear escena principal**).
3. Pulsa **Play**. El juego también arranca solo en cualquier escena vacía.
4. Ejecutable: menú **Draft Showdown → Compilar para Windows** → `Builds/Windows/DraftShowdown.exe`.

## Cómo se juega

- **Draft:** cada equipo bloquea 1 héroe y luego se eligen 3 por cabeza en serpiente (A, B, B, A, A, B).
  Un héroe elegido o bloqueado ya no lo puede coger nadie. Clic en una carta para verla y **Enter**
  (o doble clic) para confirmar.
- **Batalla:** en tu turno cada héroe puede **moverse** y después **actuar** (atacar, habilidad o esperar).
  Clic en tu héroe → clic en casilla azul para moverte → clic en un rival marcado en rojo para atacar.
  Al pasar el ratón por un objetivo ves el daño que harías y si lo eliminas (KO).
- **Terreno:** arbustos +1 de defensa; rocas y agua no se pueden pisar; atraviesas a tus aliados, no a los rivales.
- **Victoria:** eliminar al equipo rival. Si se llega a la ronda 20, gana quien conserve más vida (en %).

| Tecla | Acción |
| --- | --- |
| Clic izquierdo | Seleccionar, mover, atacar, elegir objetivo |
| Clic derecho / Esc | Cancelar habilidad, deshacer el movimiento o deseleccionar |
| Q | Habilidad del héroe seleccionado |
| E | Esperar (terminar ese héroe) |
| Tab | Siguiente héroe que puede actuar |
| Espacio | Fin de turno (también termina solo cuando todos han actuado) |
| F1 / F2 | Ayuda en el menú / silenciar |

## Héroes

| Héroe | Rol | PV | ATQ | DEF | MOV | Alcance | Habilidad (recarga) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Caballero | Tanque | 30 | 6 | 3 | 3 | 1 | Muro de escudos: escudo 6 a él y aliados adyacentes (3) |
| Arquera | Tirador | 18 | 6 | 0 | 3 | 2-4 | Lluvia de flechas: 5 directo en cruz a 2-5 casillas (3) |
| Piromante | Mago | 16 | 7 | 0 | 3 | 2-3 | Bola de fuego: ataque +2 y quemadura 3×2 turnos (3) |
| Clériga | Apoyo | 22 | 4 | 1 | 3 | 1-2 | Sanación: cura 10 y quita quemadura y hielo (2) |
| Pícaro | Luchador | 20 | 7 | 1 | 5 | 1 | Paso sombrío: salta a la espalda de un rival y ataca +5 (3) |
| Berserker | Luchador | 24 | 7 | 1 | 4 | 1 | Torbellino: ataca +1 a todos los adyacentes (2). Furia: +1 ATQ por cada 25 % de vida perdida |
| Lancero | Luchador | 24 | 7 | 2 | 3 | 1-2 | Embestida: carga en línea, ataca +3 y empuja; +3 si choca (3) |
| Criomante | Mago | 18 | 6 | 0 | 3 | 2-3 | Congelar: 5 directo y el rival pierde su turno (3) |
| Gólem | Tanque | 36 | 5 | 4 | 2 | 1 | Pisotón: 5 directo a los adyacentes y los empuja; +2 si chocan (3) |
| Bardo | Apoyo | 20 | 6 | 1 | 3 | 1-2 | Himno de guerra: +3 ATQ y cura 4 a aliados a 2 casillas (3) |

Daño de un ataque = ATQ − DEF (mínimo 1). Los escudos absorben daño y caducan al empezar tu turno.
Todas las cifras están en `Scripts/Core/Heroes.cs`.

## Estructura

| Carpeta / archivo | Qué es |
| --- | --- |
| `Assets/DraftShowdown/Scripts/Core` | Reglas puras en C# sin Unity: draft, batalla, mapas simétricos, IA del draft y de combate |
| `Assets/DraftShowdown/Scripts/Game` | Presentación: pantalla virtual 320×180 pixel-perfect, fuente, sonido, pantallas (título, draft, batalla, resultado) |
| `Assets/DraftShowdown/Scripts/Editor` | Importador de texturas sin filtrado y menú «Draft Showdown» |
| `Assets/Resources/DraftShowdown` | Atlas PNG generados (héroes, terreno, efectos, iconos, interfaz, fuente) |
| `Tools/PixelArt/generar_pixelart.py` | Todo el pixel art dibujado como mapas de caracteres; genera los PNG, `FontData.cs` y `preview.png` |
| `Tools/CoreTests` | Pruebas del núcleo sin Unity, incluidas 240 partidas IA contra IA |

Cómo funciona por dentro: el núcleo (`Battle`) aplica las reglas y deja una lista de eventos
(mover, atacar, daño, empuje, estado, muerte...). `BattleScreen` los reproduce en orden con animaciones.
La IA de combate prueba cada casilla y cada acción sobre copias de la batalla y se queda con la mejor
puntuación (vida, bajas, peligro de la casilla, cobertura); la dificultad añade ruido y prudencia.

## Comprobaciones

```bash
# pruebas del núcleo (desde la carpeta DraftShowdown)
dotnet run --project Tools/CoreTests

# regenerar el pixel art (necesita Pillow)
python3 Tools/PixelArt/generar_pixelart.py
```

Prueba automática dentro del juego (IA contra IA, capturas de pantalla y cierre al terminar la serie):

```
DraftShowdown.exe -autotest -autotestOut C:\ruta\capturas
```

**Estado:** el núcleo pasa todas sus pruebas y todo el código (juego y editor) compila contra las
bibliotecas de referencia de Unity, pero **todavía no se ha abierto en el editor de Unity**:
la primera vez conviene darle a Play y revisar la consola.
