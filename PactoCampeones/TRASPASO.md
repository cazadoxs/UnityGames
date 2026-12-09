# Traspaso: Pacto de Campeones (para continuar en otra sesión)

## Qué es
Juego **original** de cartas con combates automáticos (*draft auto-battler*) en **pixel art vertical** para **Android**, hecho en **Unity 6 (6000.1.4f1)**. Inspirado en la mecánica de Draft Showdown, pero con nombre, personajes y arte propios (no copiar nombre, personajes ni arte del original).

- Repositorio: `cazadoxs/unitygames`, rama **`claude/pacto-campeones`**, carpeta **`PactoCampeones/`**.
- Idioma del juego y de las respuestas: **español**.
- Detalles de juego, modos, controles y compilación: `PactoCampeones/LEEME.md`.

## Estado actual (todo subido a la rama)
- Draft de 3 elecciones por ronda, mazo de 4 huecos, estrellas 1-3, 23 cartas en 4 facciones (Llama, Escarcha, Raíz, Sombra), sinergias, vidas y remontada.
- Combate automático determinista a 30 pasos/s (`Assets/Pacto/Scripts/Core/Battle.cs`), tu ejército abajo y el rival arriba.
- 6 líderes con poder de un uso por combate y 5 arenas por liga con reglas propias (`Core/Leaders.cs`).
- Menú, selección de líder, camino de ligas con copas, resultados con desbloqueos (`Game/TitleScreen.cs`, `Game/MenuScreens.cs`, `Game/ResultScreen.cs`).
- Modos: clasificatoria contra IA (con personalidad según líder), a dos en el mismo móvil y red LAN por lockstep TCP 7777 (`Core/Lockstep.cs`).
- Adaptado a Android: táctil (toque para ver, otro para elegir), vertical, zona segura, 60 fps; menú **Pacto de Campeones → Compilar APK (Android)** / **AAB** / **Configurar Android** (`Scripts/Editor/PactoEditor.cs`).
- Todo se construye por código. Pantalla virtual 270×480 (PPU 1) escalada sin suavizado. El arte lo generan scripts de Python en `Tools/PixelArt` (`python3 Tools/PixelArt/generar_pixelart.py`) y se guarda en `Assets/Pacto/Resources/Pacto`.

## Verificación
- Pruebas del núcleo (sin Unity): `dotnet run --project Tools/CoreTests` desde `PactoCampeones/` → 417/417 correctas (equilibrio de cartas y líderes, determinismo y una partida en red entre dos clientes).
- **Nunca se ha abierto en Unity.** Lo primero es abrirlo, pulsar Play con la vista Game en vertical (1080×1920) y arreglar cualquier error de consola.

## Lo que pide el usuario ahora
1. **Abrir el proyecto en el Unity de su PC** y comprobar que funciona.
2. El juego **"se ve soso"**. Quiere que se descargue este vídeo de referencia, se analice **fotograma a fotograma** y se mejore el proyecto **hasta que quede perfecto**:
   **https://youtu.be/4vKFvhaWXsA**
   - Desde la sesión en la nube no se pudo: YouTube está bloqueado en su red y la cuenta de vidIQ no tenía créditos.
   - En el PC: descargarlo (por ejemplo `yt-dlp -f "bv*[height<=720]+ba/b" -o ref.mp4 https://youtu.be/4vKFvhaWXsA`), sacar fotogramas (`ffmpeg -i ref.mp4 -vf fps=4 frames/f_%04d.png`) y revisarlos por pantallas: menú, draft, combate, efectos y resultados.
   - Tomar del vídeo el **estilo y la sensación**: composición, paleta, tamaño de las tropas, efectos, animación de la interfaz, transiciones y ritmo. **No copiar** su arte, personajes ni nombres. Aplicarlo al pixel art propio (scripts de `Tools/PixelArt`) y a las pantallas (`Assets/Pacto/Scripts/Game`).

## Normas del proyecto
- Commits en la rama `claude/pacto-campeones`. No crear PR salvo que se pida.
- Borrar `__pycache__` antes de `git add`. No se suben archivos `.meta`.
- Tras cambiar el núcleo, pasar `dotnet run --project Tools/CoreTests`.
