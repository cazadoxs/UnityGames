using System.Collections.Generic;
using DraftShowdown.Core;
using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>Pantalla virtual de 320x180 píxeles. Las coordenadas de diseño van desde arriba a la izquierda.</summary>
    public static class V
    {
        public const int W = 320, H = 180, PPU = 16;

        /// <summary>Posición en el mundo de algo cuyo pivote está abajo a la izquierda y mide <paramref name="h"/> de alto.</summary>
        public static Vector3 World(float x, float yTop, float h = 0) => new Vector3(x / PPU, (H - yTop - h) / PPU, 0);

        /// <summary>Posición en el mundo de un punto (por ejemplo, los pies de un héroe).</summary>
        public static Vector3 Point(float x, float y) => new Vector3(x / PPU, (H - y) / PPU, 0);

        public static Color C(int r, int g, int b, int a = 255) => new Color(r / 255f, g / 255f, b / 255f, a / 255f);

        public static readonly Color Ink = C(24, 20, 37);
        public static readonly Color White = C(240, 242, 246);
        public static readonly Color Grey = C(150, 156, 172);
        public static readonly Color DarkGrey = C(86, 82, 96);
        public static readonly Color Gold = C(246, 206, 82);
        public static readonly Color Blue = C(96, 156, 246);
        public static readonly Color Red = C(240, 96, 96);
        public static readonly Color Green = C(118, 214, 96);
        public static readonly Color Cyan = C(150, 226, 250);
        public static readonly Color Orange = C(250, 160, 52);
        public static readonly Color Purple = C(64, 40, 92);

        public static Color TeamColor(Team t) => t == Team.Blue ? Blue : Red;
    }

    public enum Icon
    {
        Espada, Escudo, Bota, Corazon, Arco, Estrella, Reloj, Fuego,
        Copo, Subir, Burbuja, Calavera, Corona, Prohibido, Rayo, Diana
    }

    /// <summary>Carga los atlas generados por Tools/PixelArt y corta los sprites en tiempo de ejecución.</summary>
    public static class Art
    {
        static Texture2D _heroes, _tiles, _fx, _icons, _ui, _font;
        static readonly Dictionary<long, Sprite> Cache = new Dictionary<long, Sprite>();
        static bool _loaded;

        public static Sprite Panel, Button, ButtonHover, ButtonOff, Card, CardHi, Pixel, Emblem, Portrait;

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _heroes = Tex("heroes");
            _tiles = Tex("tiles");
            _fx = Tex("fx");
            _icons = Tex("icons");
            _ui = Tex("ui");
            _font = Tex("font");
            var b4 = new Vector4(4, 4, 4, 4);
            Panel = Cut(_ui, 0, 0, 12, 12, Vector2.zero, b4);
            Button = Cut(_ui, 16, 0, 12, 12, Vector2.zero, b4);
            ButtonHover = Cut(_ui, 32, 0, 12, 12, Vector2.zero, b4);
            ButtonOff = Cut(_ui, 48, 0, 12, 12, Vector2.zero, b4);
            Card = Cut(_ui, 64, 0, 12, 12, Vector2.zero, b4);
            CardHi = Cut(_ui, 80, 0, 12, 12, Vector2.zero, b4);
            Pixel = Cut(_ui, 96, 0, 1, 1, Vector2.zero, Vector4.zero);
            Emblem = Cut(_ui, 0, 16, 32, 32, Vector2.zero, Vector4.zero);
            Portrait = Cut(_ui, 32, 16, 20, 20, Vector2.zero, new Vector4(3, 3, 3, 3));
        }

        static Texture2D Tex(string name)
        {
            var t = Resources.Load<Texture2D>("DraftShowdown/" + name);
            if (t == null)
            {
                Debug.LogError($"Falta Resources/DraftShowdown/{name}.png. Ejecuta Tools/PixelArt/generar_pixelart.py");
                t = new Texture2D(16, 16);
            }
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        /// <summary>Corta un sprite usando coordenadas de arriba a la izquierda (como en el script de Python).</summary>
        static Sprite Cut(Texture2D t, int x, int yTop, int w, int h, Vector2 pivot, Vector4 border)
        {
            var s = Sprite.Create(t, new Rect(x, t.height - yTop - h, w, h), pivot, V.PPU, 0, SpriteMeshType.FullRect, border);
            s.name = $"{t.name}_{x}_{yTop}";
            return s;
        }

        static Sprite Cached(long key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s)) { s = make(); Cache[key] = s; }
            return s;
        }

        /// <summary>Héroe con el pivote en los pies. frame 0/1 = reposo/respiración.</summary>
        public static Sprite Hero(HeroId id, Team team, int frame)
        {
            int col = (team == Team.Blue ? 0 : 2) + (frame & 1);
            return Cached(1000 + (int)id * 10 + col, () => Cut(_heroes, col * 16, (int)id * 16, 16, 16, new Vector2(0.5f, 0), Vector4.zero));
        }

        /// <summary>El mismo héroe con el pivote abajo a la izquierda, para retratos de interfaz.</summary>
        public static Sprite HeroUi(HeroId id, Team team)
        {
            int col = team == Team.Blue ? 0 : 2;
            return Cached(2000 + (int)id * 10 + col, () => Cut(_heroes, col * 16, (int)id * 16, 16, 16, Vector2.zero, Vector4.zero));
        }

        public static Sprite HeroFlash(HeroId id) =>
            Cached(3000 + (int)id, () => Cut(_heroes, 64, (int)id * 16, 16, 16, new Vector2(0.5f, 0), Vector4.zero));

        /// <summary>0-1 hierba, 2 arbusto, 3 roca, 4-5 agua, 6 movimiento, 7 ataque, 8 habilidad, 9 cursor, 10 selección, 11 sombra.</summary>
        public static Sprite Tile(int i) => Cached(4000 + i, () => Cut(_tiles, i * 16, 0, 16, 16, Vector2.zero, Vector4.zero));

        /// <summary>Filas: 0 tajo, 1 golpe, 2 curar, 3 explosión, 4 hielo, 5 polvo, 6 proyectiles, 7 auras.</summary>
        public static Sprite Fx(int row, int frame) =>
            Cached(5000 + row * 10 + frame, () => Cut(_fx, frame * 16, row * 16, 16, 16, new Vector2(0.5f, 0.5f), Vector4.zero));

        public static Sprite IconSprite(Icon i) => Cached(6000 + (int)i, () => Cut(_icons, (int)i * 8, 0, 8, 8, Vector2.zero, Vector4.zero));

        public static Sprite Glyph(int index) => Cached(7000 + index, () =>
            Cut(_font, (index % FontData.Cols) * FontData.CellW, (index / FontData.Cols) * FontData.CellH, FontData.CellW, FontData.GlyphH,
                Vector2.zero, Vector4.zero));

        public static Icon RoleIcon(Role r) => r switch
        {
            Role.Tanque => Icon.Escudo,
            Role.Luchador => Icon.Espada,
            Role.Tirador => Icon.Arco,
            Role.Mago => Icon.Fuego,
            _ => Icon.Corazon,
        };

        public static Icon StatusIcon(StatusKind k) => k switch
        {
            StatusKind.Shield => Icon.Burbuja,
            StatusKind.Burn => Icon.Fuego,
            StatusKind.Frozen => Icon.Copo,
            _ => Icon.Subir,
        };
    }

    /// <summary>Atajos para crear sprites en coordenadas de la pantalla virtual.</summary>
    public static class Gfx
    {
        public static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        public static SpriteRenderer Sprite(Transform parent, Sprite s, float x, float yTop, int order, string name = "spr", float scale = 1)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            go.transform.localScale = new Vector3(scale, scale, 1);
            if (s != null) go.transform.position = V.World(x, yTop, s.rect.height * scale);
            return sr;
        }

        /// <summary>Rectángulo de color liso (un píxel blanco escalado).</summary>
        public static SpriteRenderer Rect(Transform parent, float x, float yTop, float w, float h, Color c, int order, string name = "rect")
        {
            var sr = Sprite(parent, Art.Pixel, x, yTop, order, name);
            sr.color = c;
            SetRect(sr, x, yTop, w, h);
            return sr;
        }

        public static void SetRect(SpriteRenderer sr, float x, float yTop, float w, float h)
        {
            sr.transform.localScale = new Vector3(Mathf.Max(0, w), Mathf.Max(0, h), 1);
            sr.transform.position = V.World(x, yTop, h);
        }

        /// <summary>Panel 9-slice.</summary>
        public static SpriteRenderer Nine(Transform parent, Sprite s, float x, float yTop, float w, float h, int order, string name = "panel")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(w / V.PPU, h / V.PPU);
            sr.sortingOrder = order;
            go.transform.position = V.World(x, yTop, h);
            return sr;
        }

        public static void Place(Transform t, float x, float yTop, float h) => t.position = V.World(x, yTop, h);
    }
}
