# Pacto de Campeones

Juego de cartas con combates automáticos para **Android** (móvil en vertical), hecho en **Unity 6** (6000.1.4f1) con **pixel art** y en **vertical**. Es un juego original del género *draft auto-battler*: eliges cartas, montas un mazo de cuatro y las ves luchar solas en un campo vertical, con tu ejército abajo y el rival arriba.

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
- **Ligas y copas:** ganar da trofeos y perder los quita. Las ligas son Bronce, Plata, Oro, Diamante y Maestro, y el rival es más listo en las ligas altas.
  - Cada liga tiene su **arena** con sus propias reglas y desbloquea un **líder**.
  - Alcanzar una liga por primera vez te da su **copa**. Los líderes y copas dependen de tu récord, así que no se pierden aunque bajes.
  - **Camino de ligas** (pulsa el panel de liga del menú): las cinco ligas con su arena, su regla y su líder.

### Líderes y poderes

Antes de jugar eliges un líder (panel de líder del menú). Su poder se usa **una vez por combate**, cuando se ha cargado (4 s): pulsa su retrato abajo o la tecla **Q**. Al usarlo, la batalla se para un instante y su retrato cruza la pantalla.

| Líder | Se desbloquea | Poder |
|---|---|---|
| Ayla, la Guardabosques | desde el principio | **Raíces:** daño y 2,5 s de aturdimiento al grupo enemigo más denso |
| Bruno, el Forjallamas | desde el principio | **Grito de guerra:** tus tropas pegan un 50 % más fuerte y más rápido durante 5 s |
| Nerea, la Reina del Hielo | 200 trofeos (Plata) | **Tormenta de hielo:** daña y frena a todos los enemigos y congela a los del centro |
| Vex, el Señor de los Huesos | 500 (Oro) | **Legión de huesos:** 3 esqueletos de 2 estrellas en tu primera línea |
| Sol, la Sanadora | 900 (Diamante) | **Luz sagrada:** cura un 40 % y da escudo a tus tropas |
| Kael, el Llamatormentas | 1400 (Maestro) | **Rayo divino:** seis rayos sobre los enemigos más fuertes |

### Arenas

| Liga | Arena | Regla |
|---|---|---|
| Bronce | Pradera del Alba | Sin reglas especiales |
| Plata | Tundra Helada | Todos se mueven un 20 % más despacio |
| Oro | Dunas de Sal | Dos pozos de arenas movedizas frenan a la mitad |
| Diamante | Caldera Roja | Cada 6 s brotan géiseres de lava que dañan a los dos bandos (aviso previo en rojo) |
| Maestro | Ciudadela Umbría | La furia llega a los 18 s en vez de a los 28 s |

### Rivales con personalidad

El rival de la IA lleva un líder de tu liga o de una inferior y drafta con su estilo: prefiere las cartas de la facción de su líder y un tipo de juego (Bruno agresivo, Ayla muralla, Sol resistente, Nerea control, Vex enjambre, Kael artillería). Usa su poder cuando más daño hace: con varios enemigos juntos, cuando su ejército está tocado, etc.

### Modos de juego

- **Jugar (clasificatoria):** contra la IA, con trofeos y en la arena de tu liga.
- **A dos (mismo móvil):** J1 y J2 se pasan el móvil. Primero elige J1, luego una pantalla pide pasárselo a J2 para que no vea las cartas. En combate, J1 usa su poder tocando su retrato de abajo y J2 tocando el de arriba. No da trofeos.
- **En red (LAN):** dos móviles en la **misma wifi**. Uno pulsa *Crear partida* y ve su IP; el otro pulsa *Unirse* y la escribe con el teclado numérico de la pantalla. Cada uno ve su propio ejército abajo. No da trofeos.
  - Funciona por *lockstep*: los dos ordenadores simulan el mismo combate (es determinista) y solo se envían las cartas elegidas y cuándo se usa el poder. Usa TCP en el puerto **7777**.
  - Algunas wifis públicas o de invitados aíslan los dispositivos entre sí; en ese caso no se ven. Una solución es que un móvil comparta datos (zona wifi) y el otro se conecte a ella.
  - **Límites:** no hay servidor de emparejamiento, así que por internet solo funciona abriendo el puerto 7777 en el router de quien crea la partida (o con una VPN tipo LAN como ZeroTier o Tailscale). Los dos tienen que tener la misma versión del juego.

**Controles (táctil):**
- En el draft, toca una carta para verla y explicarla; tócala otra vez para elegirla. Al sustituir, toca fuera para cancelar.
- En combate, toca el retrato de tu líder para usar su poder y el botón X1/X2 para la velocidad.
- El botón atrás de Android hace de «volver». El sonido se quita con el botón del menú principal.
- También funciona en PC para probarlo: ratón, Enter, Esc, Q (poder), P (poder de J2), Espacio (velocidad) y F2 (sonido).

## Abrir el proyecto

1. Instala Unity 6000.1.4f1 o superior **con el módulo Android Build Support** (incluye OpenJDK y el SDK/NDK de Android; se añade desde Unity Hub → Instalaciones → Añadir módulos).
2. Abre la carpeta `PactoCampeones`. La primera vez se crea sola la escena `Assets/Pacto/Main.unity` y se dejan puestos los ajustes de Android.
3. Cambia la plataforma a Android: **File → Build Profiles → Android → Switch Platform**.
4. Para probar en el editor, pulsa **Play** con la vista Game en una resolución vertical (por ejemplo 1080×1920).
5. Para compilar:
   - **Pacto de Campeones → Compilar APK (Android)** genera `Builds/Android/PactoDeCampeones.apk`. Pásalo al móvil e instálalo (hay que permitir «instalar apps de origen desconocido»). También puedes usar *Build And Run* con el móvil conectado por USB y la depuración USB activada.
   - **Pacto de Campeones → Compilar AAB para Google Play** genera el `.aab` para la tienda. Antes hay que crear y elegir una keystore en *Player Settings → Publishing Settings* para firmarlo.
   - **Pacto de Campeones → Configurar Android** vuelve a aplicar los ajustes: vertical, IL2CPP + ARM64 (lo que exige Google Play), Android 7.0 o superior y permiso de red para el modo LAN.
   - También queda **Compilar para Windows** para probar en PC.

En el móvil la imagen se escala para llenar la pantalla respetando la muesca y las barras del sistema, va a 60 fps y la pantalla no se apaga durante la partida.

Todo se monta por código al arrancar, así que también funciona con Play en cualquier escena vacía.

Prueba automática (en PC): `PactoDeCampeones.exe -autotest -autotestOut capturas`. Juega una partida entera solo, guarda capturas y se cierra.

Prueba en el editor: menú **Pacto de Campeones → Probar en vertical (1080x1920)** pone la vista Game en vertical y pulsa Play. Para que además juegue sola y guarde capturas, desde la línea de comandos:
`Unity.exe -projectPath PactoCampeones -executeMethod Pacto.EditorTools.PactoAutoPrueba.Run -autotest -autotestOut capturas` (al acabar cierra el editor).

## Estructura

| Carpeta | Contenido |
|---|---|
| `Assets/Pacto/Scripts/Core` | Reglas puras en C#, sin Unity: cartas, draft, combate determinista a 30 pasos por segundo, arenas, líderes y poderes, IA del draft y red LAN (`Lockstep.cs`) |
| `Assets/Pacto/Scripts/Game` | Pantallas, cartas, efectos, partículas, texto, sonido sintetizado y música |
| `Assets/Pacto/Scripts/Editor` | Importador de texturas, creación de la escena y compilación |
| `Assets/Pacto/Resources/Pacto` | Pixel art generado: campeones (azul y rojo), cartas, iconos, efectos, fondos y fuente |
| `Tools/PixelArt` | Scripts de Python (solo Pillow) que dibujan todo el pixel art a partir de mapas de caracteres |
| `Tools/CoreTests` | Pruebas del núcleo sin Unity: 300 partidas IA contra IA para el equilibrio de cartas y líderes, y una partida en red completa entre dos clientes en este mismo ordenador |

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
